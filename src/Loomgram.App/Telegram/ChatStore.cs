using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace Loomgram.Telegram;

internal sealed record FolderRow(int Id, string Title, int Unread);
internal sealed record ChatRow(long Id, string Title, int Unread, MessageRow Preview)
{
    public override string ToString() => nameof(ChatRow);
}
internal sealed record MessageRow(long Id, string Text, string Time, bool Mine, long Sender)
{
    public override string ToString() => nameof(MessageRow);
}
internal sealed record ChatSnapshot(FolderRow[] Folders, int Folder, ChatRow[] Chats, long Chat, MessageRow[] History);

// Owned exclusively by the TDLib receive thread. UI snapshots never retain JSON updates.
internal sealed class ChatStore(Action<JsonObject> send)
{
    private const int PageSize = 100, HistoryLimit = 50;
    private readonly Dictionary<long, ChatRow> chats = new();
    private readonly Dictionary<int, Dictionary<long, long>> positions = new();
    private readonly Dictionary<int, int> unread = new();
    private readonly List<(int Id, string Title)> folders = [(0, "Все чаты")];
    private readonly SortedDictionary<long, MessageRow> history = new();
    private readonly HashSet<int> complete = new();
    private int folder;
    private int visibleLimit = PageSize;
    private long chat, serial, listRequest, historyRequest;
    private bool ready;
    public bool Dirty { get; private set; }

    private static int ListId(JsonNode list) => (string)list?["@type"] switch
    {
        "chatListMain" => 0,
        "chatListFolder" => (int)list["chat_folder_id"],
        _ => -1
    };

    private Dictionary<long, long> Orders(int id)
    {
        if (!positions.TryGetValue(id, out var orders)) positions[id] = orders = new();
        return orders;
    }

    private void Position(long id, JsonNode position)
    {
        int list = ListId(position["list"]);
        if (list < 0) return;
        // tdjson serializes int64 (including order) as decimal strings.
        if (long.TryParse(position["order"]?.ToString(), CultureInfo.InvariantCulture, out var order) && order > 0)
            Orders(list)[id] = order;
        else Orders(list).Remove(id);
    }

    private void ReplacePositions(long id, JsonNode data)
    {
        foreach (var list in positions.Values) list.Remove(id);
        if (data is JsonArray array) foreach (var p in array) Position(id, p);
    }

    public void Start()
    {
        ready = true;
        SelectFolder(0);
    }

    public void SelectFolder(int id)
    {
        if (!ready || !folders.Any(f => f.Id == id)) return;
        if (folder != id)
        {
            folder = id;
            visibleLimit = PageSize;
            listRequest = 0;
            if (!Orders(id).ContainsKey(chat)) ClearHistory();
        }
        Dirty = true;
        LoadMore();
    }

    public void NextPage(int id)
    {
        if (id != folder || listRequest != 0 || !ready) return;
        if (Orders(id).Count >= visibleLimit) visibleLimit += PageSize;
        LoadMore();
        Dirty = true;
    }

    private void LoadMore()
    {
        if (listRequest != 0 || complete.Contains(folder)) return;
        int remaining = Math.Min(PageSize, visibleLimit - Orders(folder).Count);
        if (remaining <= 0) return;
        listRequest = --serial;
        send(new JsonObject
        {
            ["@type"] = "loadChats", ["@extra"] = listRequest, ["limit"] = remaining,
            ["chat_list"] = folder == 0 ? new JsonObject { ["@type"] = "chatListMain" } :
                new JsonObject { ["@type"] = "chatListFolder", ["chat_folder_id"] = folder }
        });
    }

    private void ClearHistory()
    {
        chat = historyRequest = 0;
        history.Clear();
    }

    public void SelectChat(long id)
    {
        if (!ready || !Orders(folder).ContainsKey(id)) return;
        ClearHistory();
        chat = id;
        RequestHistory(0);
    }

    private void RequestHistory(long before)
    {
        historyRequest = --serial;
        send(new JsonObject
        {
            ["@type"] = "getChatHistory", ["chat_id"] = chat, ["from_message_id"] = before,
            ["offset"] = 0, ["limit"] = HistoryLimit - history.Count, ["only_local"] = false,
            ["@extra"] = historyRequest
        });
    }

    private static string Text(JsonNode content)
    {
        string text = content?["text"] is JsonObject formatted ? (string)formatted["text"] :
            content?["caption"] is JsonObject caption ? (string)caption["text"] : null;
        if (!string.IsNullOrEmpty(text)) return text;
        return (string)content?["@type"] switch
        {
            "messagePhoto" => "Фото", "messageVideo" => "Видео",
            "messageVoiceNote" => "Голосовое сообщение", "messageVideoNote" => "Видеосообщение",
            "messageSticker" => "Стикер", "messageAnimation" => "GIF",
            "messageAudio" => "Аудио", "messageDocument" => "Файл", "messagePoll" => "Опрос",
            "messageCall" => "Звонок", "messageContact" => "Контакт", "messageLocation" => "Геопозиция",
            _ => "Неподдерживаемое сообщение"
        };
    }

    private static MessageRow ReadMessage(JsonNode message)
    {
        if (message == null) return null;
        var sender = message["sender_id"];
        var time = DateTimeOffset.FromUnixTimeSeconds((long)message["date"]).ToLocalTime();
        return new MessageRow((long)message["id"], Text(message["content"]),
            time.ToString(time.Date == DateTime.Today ? "HH:mm" : "dd.MM.yy HH:mm", CultureInfo.InvariantCulture),
            (bool)message["is_outgoing"], (long?)sender?["user_id"] ?? (long?)sender?["chat_id"] ?? 0);
    }

    public void Apply(JsonObject update)
    {
        string kind = (string)update["@type"];
        long request = (long?)update["@extra"] ?? 0;
        if (request < 0 && request == listRequest)
        {
            listRequest = 0;
            if (kind == "ok") LoadMore();
            else if ((int?)update["code"] == 404) complete.Add(folder);
            Dirty = true;
            return;
        }
        if (request < 0 && request == historyRequest)
        {
            historyRequest = 0;
            if (update["messages"] is JsonArray rows)
            {
                int previous = history.Count;
                foreach (var row in rows)
                    if ((long)row["chat_id"] == chat) history.TryAdd((long)row["id"], ReadMessage(row));
                if (history.Count > previous && history.Count < HistoryLimit)
                    RequestHistory(history.First().Key);
            }
            Dirty = true;
            return;
        }

        long id = (long?)update["chat_id"] ?? 0;
        chats.TryGetValue(id, out var current);
        switch (kind)
        {
            case "updateChatFolders":
                folders.Clear();
                foreach (var f in update["chat_folders"].AsArray())
                    folders.Add(((int)f["id"], (string)f["name"]["text"]["text"]));
                folders.Insert(Math.Clamp((int)update["main_chat_list_position"], 0, folders.Count), (0, "Все чаты"));
                if (ready && !folders.Any(f => f.Id == folder)) SelectFolder(0);
                break;
            case "updateUnreadChatCount":
                unread[ListId(update["chat_list"])] = (int)update["unread_count"];
                break;
            case "updateNewChat":
                var c = update["chat"];
                id = (long)c["id"];
                chats[id] = new ChatRow(id, (string)c["title"] ?? "", (int)c["unread_count"], ReadMessage(c["last_message"]));
                ReplacePositions(id, c["positions"]);
                break;
            case "updateChatPosition":
                Position(id, update["position"]);
                break;
            case "updateChatLastMessage" when current != null:
                chats[id] = current with { Preview = ReadMessage(update["last_message"]) };
                ReplacePositions(id, update["positions"]);
                break;
            case "updateChatDraftMessage":
                ReplacePositions(id, update["positions"]);
                break;
            case "updateChatTitle" when current != null:
                chats[id] = current with { Title = (string)update["title"] };
                break;
            case "updateChatReadInbox" when current != null:
                chats[id] = current with { Unread = (int)update["unread_count"] };
                break;
            case "updateNewMessage" or "updateMessageSendSucceeded" or "updateMessageSendFailed":
                var message = update["message"];
                if (chat == 0 || (long)message["chat_id"] != chat) return;
                if ((long?)update["old_message_id"] is long old) history.Remove(old);
                history[(long)message["id"]] = ReadMessage(message);
                break;
            case "updateMessageContent" when current != null:
                long mid = (long)update["message_id"];
                var text = Text(update["new_content"]);
                if (current.Preview?.Id == mid) chats[id] = current with { Preview = current.Preview with { Text = text } };
                if (chat == id && history.TryGetValue(mid, out var existing)) history[mid] = existing with { Text = text };
                break;
            case "updateDeleteMessages" when current != null:
                foreach (var deleted in update["message_ids"].AsArray())
                {
                    if (chat == id) history.Remove((long)deleted);
                    if (current.Preview?.Id == (long)deleted) chats[id] = current with { Preview = null };
                }
                break;
            default: return;
        }
        Dirty = true;
    }

    public ChatSnapshot Snapshot()
    {
        Dirty = false;
        var tabs = folders.Select(f => new FolderRow(f.Id, f.Title, unread.GetValueOrDefault(f.Id))).ToArray();
        var rows = Orders(folder).Where(p => chats.ContainsKey(p.Key)).OrderByDescending(p => p.Value)
            .ThenByDescending(p => p.Key).Take(visibleLimit).Select(p => chats[p.Key]).ToArray();
        if (chat != 0 && !rows.Any(c => c.Id == chat)) ClearHistory();
        while (history.Count > HistoryLimit) history.Remove(history.First().Key);
        return new ChatSnapshot(tabs, folder, rows, chat, history.Values.ToArray());
    }
}

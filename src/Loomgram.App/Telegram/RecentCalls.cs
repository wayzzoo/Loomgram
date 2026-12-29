using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Loomgram.Telegram;

internal sealed record CallRow(long Chat, long Id, DateTimeOffset Time, bool Outgoing, bool Failed,
    bool Group, int Seconds, string Title = "", int Photo = 0)
{
    public override string ToString() => nameof(CallRow);
}

internal sealed record CallPage(CallRow[] Rows, bool Ready, bool More, bool Failed);

internal sealed class RecentCalls(TimeProvider clock)
{
    private readonly Dictionary<(long Chat, long Message), CallRow> calls = new();
    private string offset;
    private long request;
    private bool visible, ready, failed;

    public void Show(bool value)
    {
        visible = value;
        ready = false;
        failed = false;
        request = 0;
        offset = "";
        calls.Clear();
    }

    public JsonObject Next(long ticket)
    {
        if (!visible || request != 0 || (ready && offset == "")) return null;
        request = ticket;
        return new JsonObject
        {
            ["@type"] = "searchCallMessages", ["offset"] = offset, ["limit"] = 50,
            ["only_missed"] = false, ["@extra"] = ticket
        };
    }

    public bool Apply(long ticket, JsonObject update)
    {
        if (!visible) return false;
        if (ticket != 0 && ticket == request)
        {
            request = 0;
            if (update["messages"] is not JsonArray messages)
            {
                offset = "";
                failed = true;
                return true;
            }
            foreach (var message in messages) Add(message);
            string next = (string)update["next_offset"] ?? "";
            offset = next == offset ? "" : next;
            ready = true;
            return true;
        }
        if ((string)update["@type"] == "updateNewMessage") return Add(update["message"]);
        if ((string)update["@type"] != "updateDeleteMessages" || (bool?)update["from_cache"] == true)
            return false;
        bool removed = false;
        foreach (var id in update["message_ids"].AsArray())
            removed |= calls.Remove(((long)update["chat_id"], (long)id));
        return removed;
    }

    private bool Add(JsonNode message)
    {
        var content = message?["content"];
        string kind = (string)content?["@type"];
        if (kind is not ("messageCall" or "messageGroupCall")) return false;
        long chat = (long)message["chat_id"], id = (long)message["id"];
        bool outgoing = (bool)message["is_outgoing"];
        bool missed = (bool?)content["was_missed"] == true ||
            (string)content["discard_reason"]?["@type"] is "callDiscardReasonMissed" or "callDiscardReasonDeclined";
        calls[(chat, id)] = new CallRow(chat, id,
            TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds((long)message["date"]), clock.LocalTimeZone),
            outgoing, !outgoing && missed, kind == "messageGroupCall", (int?)content["duration"] ?? 0);
        return true;
    }

    public CallPage Snapshot(Dictionary<long, ChatRow> chats)
    {
        if (!visible) return new CallPage([], false, false, false);
        var rows = calls.Values.OrderByDescending(row => row.Time).ThenByDescending(row => row.Id)
            .Select(row => chats.TryGetValue(row.Chat, out var chat)
                ? row with { Title = chat.Title, Photo = chat.Photo }
                : row with { Title = "Неизвестный контакт" }).ToArray();
        return new CallPage(rows, ready, offset != "", failed);
    }
}

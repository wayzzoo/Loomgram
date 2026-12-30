using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;

namespace Loomgram.Telegram;

internal sealed record FolderRow(int Id, string Title, int Unread, bool HasArchive = false);

internal sealed record UserRow(
    long Id,
    string FirstName,
    string LastName,
    string Status,
    long LastOnline,
    long Expires,
    string Kind, bool Contact, int Photo, string Username
)
{
    public string Name => Kind == "userTypeDeleted" ? "Удалённый аккаунт" : $"{FirstName} {LastName}".Trim();
    public override string ToString() => nameof(UserRow);
}

internal sealed record ChatWallpaper(
    int File,
    bool Blurred,
    bool Moving,
    int DarkDimming)
{
    public override string ToString() => nameof(ChatWallpaper);
}


internal readonly record struct AttachmentPermissions(
    bool Photos,
    bool Videos,
    bool Documents,
    bool Audio)
{
    public bool Any => Photos || Videos || Documents || Audio;
    public bool Allows(string kind) => kind switch
    {
        "photo" => Photos,
        "video" => Videos,
        "document" => Documents,
        "audio" => Audio,
        _ => false
    };
}
internal sealed record ChatRow(long Id, string Title, int Unread, MessageRow Preview, int Photo,
    bool SupportsText, bool Allowed, long Outbox,
    long UserId = 0, string Status = "", bool Group = false, string Activity = "", bool Outside = false,
    bool Pinned = false, bool Muted = false, bool Marked = false, string Draft = "",
    int DraftDate = 0, bool PlainDraft = false,
    bool AllowsStills = false, long Inbox = 0,
    ChatWallpaper Wallpaper = null,
    AttachmentPermissions Attachments = default, long Supergroup = 0, bool Slow = false, long BasicGroup = 0,
    bool Protected = false)
{
    public string ComposerDraft => PlainDraft && SupportsText && Allowed ? Draft : "";
    public override string ToString() => nameof(ChatRow);
}
internal sealed record Still(int File, int Width, int Height, string Caption, bool Above);

internal sealed record OutgoingPhoto(
    long Token,
    int Width,
    int Height,
    long Size,
    long Uploaded = 0,
    int FileId = 0,
    string Caption = "")
{
    public override string ToString() => nameof(OutgoingPhoto);

    public double Progress =>
        Size > 0
            ? Math.Clamp((double)Uploaded / Size, 0, 1)
            : 0;
}

internal enum PlaybackKind { Video, Round, Voice, Audio }
internal sealed record PlaybackInfo(
    PlaybackKind Kind,
    int File,
    int Duration,
    int Width,
    int Height,
    int Thumbnail = 0,
    VoiceWaveform Waveform = null)
{
    public override string ToString() => nameof(PlaybackInfo);
}
internal readonly record struct EmojiReaction(string Emoji, int Count, bool Chosen)
{
    public override string ToString() => nameof(EmojiReaction);
}
internal sealed record MessageRow(long Id, string Text, DateTimeOffset Time, bool Mine, long Sender,
    Still Media, bool Ephemeral, string Sending, long Reply, string Author = "",
    TextRun[] Runs = null, bool Edited = false, bool AllowsStill = false, bool UnreadStart = false,
    PlaybackInfo Playback = null,
    OutgoingPhoto Upload = null,
    int AuthorPhoto = 0, StaticSticker Sticker = null, EmojiReaction[] Reactions = null, bool Protected = false)
{
    public override string ToString() => nameof(MessageRow);
}
internal sealed record ContactRow(long Id, string Name, int Photo, string Status)
{
    public override string ToString() => nameof(ContactRow);
}
// CanCopy refers to TDLib forwarding with copy options, not clipboard access.
internal sealed record MessageActions(long Chat, long Message, long Generation,
    bool CanCopy, bool CanEdit, bool CanDeleteForSelf, bool CanDeleteForAll, bool CanSave, bool CanReply)
{
    public override string ToString() => nameof(MessageActions);
}
internal sealed record ChatSnapshot(FolderRow[] Folders, int Folder, ChatRow[] Chats, long Chat,
    MessageRow[] History, ContactRow[] Contacts, long ResolvedContact, string Query, long[] Matches, CallPage Calls,
    UserRow Account, long ContactTicket, OutgoingPhoto ActiveUpload = null, MessageActions Actions = null)
{
    public override string ToString() => nameof(ChatSnapshot);
}

// Owned exclusively by the TDLib receive thread. UI snapshots never retain JSON updates.
internal sealed class ChatStore(Action<JsonObject> send, TimeProvider clock = null)
{
    private const int PageSize = 100, HistoryLimit = 100;
    internal const int Archive = -2;
    private int archiveCount;
    private const long PreviewLimit = 4 * 1024 * 1024;
    // TDLib's default before the account option arrives (OptionManager.cpp).
    private const int DefaultCaptionLimit = 1024;
    private int captionLimit = DefaultCaptionLimit;
    private readonly TimeProvider timeSource = clock ?? TimeProvider.System;
    private readonly Dictionary<long, ChatRow> chats = new();

    private readonly Dictionary<long, UserRow> users = new();
    private readonly RecentCalls calls = new(clock ?? TimeProvider.System);
    private readonly Dictionary<long, (long Sender, string Text, long Until)> activities = new();
    private long nextRefresh = long.MaxValue;
    private DateTimeOffset slowRefresh = DateTimeOffset.MaxValue;
    private readonly Dictionary<long, long> groupRequests = new();
    private readonly Dictionary<long, long> pendingCounts = new();
    private readonly Dictionary<long, long> pendingSlowMode = new();
    private readonly Dictionary<(bool Super, long Id), string> memberLabels = new();
    private readonly Dictionary<long, DateTimeOffset> slowUntil = new();

    private bool Slow(ChatRow row)
    {
        if (!slowUntil.TryGetValue(row.Supergroup, out var until) || until <= timeSource.GetUtcNow()) return false;
        if (until < slowRefresh) slowRefresh = until;
        return true;
    }
    private long self, contactsRequest, contactRequest, requestedUser, resolvedContact, searchRequest;
    private long resolvedTicket;
    private bool contactsVisible;
    private string query = "";
    private long[] matches = [];

    private readonly Dictionary<long, (int File, long Limit, Func<bool> Allowed, Action<string> Done)> downloads = new();

    private readonly Dictionary<long, PlaybackRequest> playbackDownloads = new();
    internal Action<int> FileCompleted { get; set; }

    private sealed record PlaybackRequest(
        long ChatId,
        long MessageId,
        PlaybackInfo Source,
        Action<string> Done
    );

    private readonly Dictionary<int, Dictionary<long, long>> positions = new();
    private readonly HashSet<(int Folder, long Chat)> pins = new();
    private readonly Dictionary<long, long> muteUntil = new();
    private readonly Dictionary<string, long> scopeMuteUntil = new();
    private readonly HashSet<long> channels = new();
    private readonly Dictionary<int, int> unread = new();
    private readonly List<(int Id, string Title)> folders = [(0, "Все чаты")];
    private readonly SortedDictionary<long, MessageRow> history = new();
    private readonly Queue<long> finishedPhotos = new();
    // Published arrays are immutable. Presence and list changes can share them.
    private MessageRow[] historySnapshot;
    private long propertiesRequest, selectedMessage;
    private MessageActions actions;
    private readonly HashSet<int> complete = new();
    private int folder;
    private int visibleLimit = PageSize;
    private long chat, serial, listRequest, historyRequest;
    private int historyTarget;
    private long historyCursor;
    // Only the outstanding page can predate these updates. A null entry means deleted.
    private Dictionary<long, PageChange> pageChanges;
    private sealed class PageChange
    {
        internal EmojiReaction[] Reactions;
        internal JsonNode Content;
        internal bool Edited, Hidden;
    }

    private PageChange PendingChange(long id)
    {
        if (historyRequest == 0 || (historyCursor != 0 && id > historyCursor)) return null;
        pageChanges ??= new();
        if (!pageChanges.TryGetValue(id, out var change)) pageChanges[id] = change = new PageChange();
        return change;
    }
    private int retryCount;
    private DateTimeOffset? retryAt;
    private bool exhausted;
    private long viewed;
    private long openingInbox;
    private long openingLast;
    private int openingUnread;
    private sealed class SendRequest(long chatId, Action<bool> done, OutgoingPhoto photo)
    {
        public long Chat => chatId;
        public Action<bool> Done => done;
        public OutgoingPhoto Photo => photo;

        // The temporary message ID is only known once sendMessage replies.
        public readonly Dictionary<long, (bool? Completed, OutgoingPhoto Candidate)> Earlier = new();
        private readonly Dictionary<int, Transfer> transfers = new();

        public void Observe(int id, Transfer transfer)
        {
            if (Photo == null || (!transfer.Complete && transfer.Bytes <= 0)) return;
            if (!transfers.TryGetValue(id, out var previous) && transfers.Count >= 32) return;
            transfers[id] = new Transfer(transfer.Total > 0 ? transfer.Total : previous.Total,
                Math.Max(previous.Bytes, transfer.Bytes), previous.Complete || transfer.Complete);
        }

        public OutgoingPhoto Reconcile(OutgoingPhoto upload) =>
            upload != null && transfers.TryGetValue(upload.FileId, out var transfer)
                ? WithTransferredBytes(upload, transfer) : upload;
    }

    private readonly Dictionary<long, SendRequest> sends = new();
    private readonly Dictionary<(long Chat, long Message), (Action<bool> Done, bool Photo)> pending = new();
    private bool ready;
    public bool Dirty { get; private set; }

    private static int ListId(JsonNode list) => (string)list?["@type"] switch
    {
        "chatListMain" => 0,
        "chatListArchive" => Archive,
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
        if (list == -1) return;
        // tdjson serializes int64 (including order) as decimal strings.
        if (long.TryParse(position["order"]?.ToString(), CultureInfo.InvariantCulture, out var order) && order > 0)
        {
            Orders(list)[id] = order;
            if ((bool?)position["is_pinned"] == true) pins.Add((list, id));
            else pins.Remove((list, id));
        }
        else
        {
            Orders(list).Remove(id);
            pins.Remove((list, id));
        }
    }

    private void ReplacePositions(long id, JsonNode data)
    {
        foreach (var (key, list) in positions)
        {
            list.Remove(id);
            pins.Remove((key, id));
        }
        if (data is JsonArray array) foreach (var p in array) Position(id, p);
    }

    public void Start()
    {
        ready = true;
        SelectFolder(0);
    }

    public void SelectFolder(int id)
    {
        if (!ready || (id != Archive && !folders.Any(f => f.Id == id))) return;
        CancelContact();
        if (folder != id)
        {
            Search("");
            folder = id;
            visibleLimit = PageSize;
            listRequest = 0;
            if (!Orders(id).ContainsKey(chat)) ClearHistory();
        }
        Dirty = true;
        LoadMore();
    }

    public void ShowContacts(bool visible)
    {
        contactsVisible = visible;
        Dirty = true;
        if (!visible) CancelContact();
        else if (ready && contactsRequest == 0)
        {
            contactsRequest = --serial;
            send(new JsonObject { ["@type"] = "getContacts", ["@extra"] = contactsRequest });
        }
    }

    public void ShowCalls(bool visible)
    {
        calls.Show(visible);
        if (visible) MoreCalls();
        Dirty = true;
    }

    public void MoreCalls()
    {
        if (ready && calls.Next(--serial) is { } next) send(next);
    }

    private void CancelContact()
    {
        requestedUser = contactRequest = resolvedContact = resolvedTicket = 0;
    }

    public void ResolveContact(long userId)
    {
        CancelContact();
        if (!ready || !contactsVisible || !users.TryGetValue(userId, out var user) ||
            !user.Contact || userId == self || user.Kind == "userTypeDeleted") return;
        requestedUser = userId;
        contactRequest = --serial;
        send(new JsonObject
        {
            ["@type"] = "createPrivateChat", ["@extra"] = contactRequest,
            ["user_id"] = userId, ["force"] = false
        });
    }

    public void Search(string text)
    {
        if (!ready) return;
        query = text.Trim();
        matches = [];
        searchRequest = 0;
        Dirty = true;
        if (query == "") return;
        searchRequest = --serial;
        send(new JsonObject { ["@type"] = "searchChats", ["query"] = query,
            ["limit"] = 100, ["@extra"] = searchRequest });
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
                folder == Archive ? new JsonObject { ["@type"] = "chatListArchive" } :
                new JsonObject { ["@type"] = "chatListFolder", ["chat_folder_id"] = folder }
        });
    }

    private void OpenChat(long chatId)
    {
        if (chats.TryGetValue(chatId, out var row) && row.Supergroup != 0 && row.SupportsText)
        {
            long request = --serial;
            groupRequests.Add(request, row.Supergroup);
            pendingCounts[row.Supergroup] = request;
            pendingSlowMode[row.Supergroup] = request;
            send(new JsonObject { ["@type"] = "getSupergroupFullInfo", ["supergroup_id"] = row.Supergroup, ["@extra"] = request });
        }
        send(new JsonObject
        {
            ["@type"] = "openChat",
            ["chat_id"] = chatId
        });
    }

    private void CloseChat(long chatId)
    {
        send(new JsonObject
        {
            ["@type"] = "closeChat",
            ["chat_id"] = chatId
        });
    }

    private void ClearHistory()
    {
        ClearSelection();
        if (chat != 0) CloseChat(chat);
        chat = historyRequest = 0;
        pageChanges = null;
        historyTarget = HistoryLimit;
        retryCount = 0;
        retryAt = null;
        exhausted = false;
        viewed = 0;
        openingUnread = 0;
        openingInbox = 0;
        openingLast = 0;
        history.Clear();
        finishedPhotos.Clear();
        historySnapshot = null;
    }

    public void SelectChat(long id)
    {
        if (!ready || !chats.ContainsKey(id) ||
            (!Orders(folder).ContainsKey(id) && resolvedContact != id && (folder == Archive || !matches.Contains(id)))) return;
        CancelContact();
        if (chat == id) return;
        ClearHistory();
        chat = id;
        openingInbox = chats[id].Inbox;
        openingLast = chats[id].Preview?.Id ?? 0;
        openingUnread = chats[id].Unread;
        Dirty = true;
        OpenChat(chat);
        RequestHistory(0);
    }

    private void ClearSelection()
    {
        if (actions != null) Dirty = true;
        selectedMessage = propertiesRequest = 0;
        actions = null;
    }

    public void SelectMessage(long chatId, long messageId)
    {
        if (chatId != chat) return;
        ClearSelection();
        if (!ready || chat == 0 || messageId == 0 ||
            !history.TryGetValue(messageId, out var row) || row.Sending != "" || row.Ephemeral) return;

        selectedMessage = messageId;
        // The unique TDLib ticket also distinguishes reselecting the same row.
        propertiesRequest = --serial;
        send(new JsonObject
        {
            ["@type"] = "getMessageProperties", ["chat_id"] = chat,
            ["message_id"] = messageId, ["@extra"] = propertiesRequest
        });
    }

    public void Older(long id, long oldest)
    {
        if (id != chat || chat == 0 || exhausted || historyRequest != 0 || retryAt != null ||
            history.Count == 0 || history.First().Key != oldest) return;
        historyTarget = history.Count + HistoryLimit - 1;
        RequestHistory(oldest);
    }

    public void Viewed(long id, long last)
    {
        if (id != chat || chat == 0 || last <= viewed || history.Count == 0 ||
            history.Last().Key != last || history[last].Ephemeral || history[last].Mine ||
            chats[id].Unread == 0) return;
        viewed = last;
        send(new JsonObject
        {
            ["@type"] = "viewMessages", ["chat_id"] = id, ["message_ids"] = new JsonArray(JsonValue.Create(last)),
            ["source"] = new JsonObject { ["@type"] = "messageSourceChatHistory" }, ["force_read"] = true
        });
    }

    public void SendText(long id, string body, long reply, Action<bool> done)
        => SendContent(id, body, reply, null, null, done);

    public void SendAttachment(long id, string body, long reply, string kind, string path, Action<bool> done, int width = 0, int height = 0, OutgoingPhoto upload = null)
    {
        if (string.IsNullOrEmpty(kind) || string.IsNullOrWhiteSpace(path) || !System.IO.Path.IsPathFullyQualified(path))
        {
            done(false);
            return;
        }
        SendContent(id, body, reply, kind, path, done, width, height, upload);
    }

    private bool FitsCaption(string text)
    {
        if (text == null) return false;
        if (text.Length <= captionLimit) return true;
        // TDLib counts Unicode code points, unlike UTF-16 entity offsets.
        int remaining = captionLimit;
        foreach (var rune in text.EnumerateRunes())
            if (--remaining < 0) return false;
        return true;
    }

    private void SendContent(long id, string body, long reply, string kind, string path, Action<bool> done, int width = 0, int height = 0, OutgoingPhoto upload = null)
    {
        if (!ready || id == 0 || id != chat || !chats.TryGetValue(id, out var row) ||
            !row.SupportsText || (kind == null ? !row.Allowed || string.IsNullOrWhiteSpace(body)
                : !row.Attachments.Allows(kind) || Slow(row) || !FitsCaption(body)) ||
            (reply != 0 && (!history.TryGetValue(reply, out var target) || target.Sending != "" || target.Ephemeral)) ||
            sends.Values.Any(s => s.Chat == id) || pending.Keys.Any(s => s.Chat == id))
        {
            done(false);
            return;
        }
        var formatted = new JsonObject { ["@type"] = "formattedText", ["text"] = body, ["entities"] = new JsonArray() };
        JsonObject content;
        if (kind == null)
        {
            content = new JsonObject
            {
                ["@type"] = "inputMessageText",
                ["clear_draft"] = false,
                ["text"] = formatted
            };
        }
        else
        {
            string media = char.ToUpperInvariant(kind[0]) + kind[1..];
            content = new JsonObject
            {
                ["@type"] = "inputMessage" + media,
                [kind] = new JsonObject
                {
                    ["@type"] = "input" + media,
                    [kind] = new JsonObject { ["@type"] = "inputFileLocal", ["path"] = path }
                },
                ["caption"] = formatted
            };

            if (kind is "photo" or "video" && width > 0 && height > 0)
            {
                content[kind]["width"] = width;
                content[kind]["height"] = height;
            }
        }
        long request = --serial;
        sends.Add(request, new SendRequest(id, done, kind == "photo" && upload != null
            ? upload with { Caption = body, FileId = 0, Uploaded = 0 } : null));
        send(new JsonObject
        {
            ["@type"] = "sendMessage", ["@extra"] = request, ["chat_id"] = id,
            ["reply_to"] = reply == 0 ? null : new JsonObject
            {
                ["@type"] = "inputMessageReplyToMessage", ["message_id"] = reply
            },
            ["input_message_content"] = content
        });
    }

    public void Tick()
    {
        var now = timeSource.GetUtcNow();
        if (now.ToUnixTimeSeconds() >= nextRefresh || now >= slowRefresh) Dirty = true;
        if (retryAt <= now)
        {
            retryAt = null;
            RequestHistory(historyCursor);
        }
    }

    private void RequestHistory(long before)
    {
        historyCursor = before;
        historyRequest = --serial;
        send(new JsonObject
        {
            ["@type"] = "getChatHistory", ["chat_id"] = chat, ["from_message_id"] = before,
            ["offset"] = 0, ["limit"] = Math.Clamp(historyTarget - history.Count + (before == 0 ? 0 : 1), 2, HistoryLimit),
            ["only_local"] = false,
            ["@extra"] = historyRequest
        });
    }

    private long MuteDeadline(JsonNode settings) =>
        timeSource.GetUtcNow().ToUnixTimeSeconds() + ((int?)settings?["mute_for"] ?? 0);

    private void SetMute(long id, JsonNode settings)
    {
        if (settings == null || (bool?)settings["use_default_mute_for"] == true) muteUntil.Remove(id);
        else muteUntil[id] = MuteDeadline(settings);
    }

    private bool IsMuted(ChatRow row)
    {
        string scope = row.Group ? "notificationSettingsScopeGroupChats" :
            channels.Contains(row.Id) ? "notificationSettingsScopeChannelChats" : "notificationSettingsScopePrivateChats";
        long until = muteUntil.GetValueOrDefault(row.Id, scopeMuteUntil.GetValueOrDefault(scope));
        if (until <= timeSource.GetUtcNow().ToUnixTimeSeconds()) return false;
        nextRefresh = Math.Min(nextRefresh, until);
        return true;
    }

    private static ChatRow WithDraft(ChatRow row, JsonNode draft)
    {
        // A deletion has no date. Keep the last known timestamp as a lower
        // bound so a delayed copy cannot resurrect the cleared draft.
        if (draft == null) return row with { Draft = "", PlainDraft = false };
        int date = (int?)draft["date"] ?? 0;
        if (date < row.DraftDate) return row;

        var content = draft["content"];
        var formatted = (string)content?["@type"] == "draftMessageContentText" ? content["text"] : null;
        string text = (string)formatted?["text"] ?? "";
        var preview = content?["link_preview_options"];
        var entities = formatted?["entities"] as JsonArray;
        if (entities?.Any(e => (string)e?["type"]?["@type"] == "textEntityTypeSpoiler") == true)
            text = "";
        bool plain = date > 0 && !string.IsNullOrWhiteSpace(text) && !text.Contains('\n') && !text.Contains('\r') &&
            entities is { Count: 0 } &&
            draft["reply_to"] == null && draft["suggested_post_info"] == null &&
            draft["effect_id"]?.ToString() is null or "0" &&
            (preview == null || ((bool?)preview["is_disabled"] != true &&
                (string)preview["url"] is null or "" && (bool?)preview["force_small_media"] != true &&
                (bool?)preview["force_large_media"] != true && (bool?)preview["show_above_text"] != true));
        // A timestamp has only second precision. On conflicting copies,
        // avoid importing an ambiguous draft into the plain text field.
        if (date > 0 && date == row.DraftDate && (!row.PlainDraft || row.Draft != text))
        {
            if (row.Draft == "") return row;
            plain = false;
        }
        return row with { Draft = text, DraftDate = date, PlainDraft = plain };
    }

    private static MessageRow WithContent(MessageRow row, JsonNode content)
    {
        var body = MessageText.Read(content?["text"] as JsonObject ?? content?["caption"] as JsonObject);
        var media = row.AllowsStill ? ReadStill(content, body.Body) : null;
        var runs = body.Runs;
        return row with { Text = body.Body.Length > 0 ? body.Body : Description(content), Media = media,
            Runs = runs, Playback = row.AllowsStill ? ReadPlayback(content) : null, Upload = null,
            Sticker = row.AllowsStill ? StaticSticker.Read(content) : null };
    }

    private SendRequest SendingTo(long destination)
    {
        foreach (var request in sends.Values)
            if (request.Chat == destination) return request;
        return null;
    }

    private void InvalidateEarlyMessage(long destination, long message, bool? completed = null)
    {
        var request = SendingTo(destination);
        if (request == null || request.Earlier.GetValueOrDefault(message).Completed.HasValue) return;
        request.Earlier[message] = (completed, null);
    }

    private void RememberFinishedPhoto(long destination, long temporary)
    {
        if (destination != chat || finishedPhotos.Contains(temporary)) return;
        if (finishedPhotos.Count >= 64) finishedPhotos.Dequeue();
        finishedPhotos.Enqueue(temporary);
    }

    private bool IsLatePhoto(JsonNode message, long key) =>
        (string)message["sending_state"]?["@type"] == "messageSendingStatePending" &&
        (finishedPhotos.Contains(key) || (SendingTo(chat) is { Photo: not null } request &&
            request.Earlier.TryGetValue(key, out var earlier) && earlier.Completed.HasValue));

    private static OutgoingPhoto TrackPhoto(MessageRow row, JsonNode content, OutgoingPhoto upload, bool initial)
    {
        if (upload == null || !row.Mine || !row.AllowsStill || row.Sending != "messageSendingStatePending" ||
            (string)content?["@type"] != "messagePhoto" || (bool?)content["has_spoiler"] == true ||
            (bool?)content["is_secret"] == true) return null;

        JsonNode file = null;
        int best = 0;
        bool ambiguous = false;
        if (content["photo"]?["sizes"] is JsonArray sizes)
        {
            foreach (var size in sizes)
            {
                var candidate = size?["photo"];
                string type = (string)size?["type"];
                if (type == "t" || (int?)candidate?["id"] is not > 0) continue;
                // TDLib PhotoSize.cpp uses 'i' for local input and can reuse a remote size type.
                int rank = type == "i" ? 3 :
                    (int?)size["width"] == upload.Width && (int?)size["height"] == upload.Height ? 2 : 1;
                if (rank < best) continue;
                if (rank == best)
                {
                    if ((int)candidate["id"] != (int)file["id"]) ambiguous = true;
                    continue;
                }
                best = rank;
                ambiguous = false;
                file = candidate;
            }
        }
        if (ambiguous) return null;
        if (file == null) return initial ? upload : null;
        int id = (int)file["id"];
        if (!initial && upload.FileId != id) return null;
        return WithTransferredBytes(upload with { FileId = id }, Transfer.Read(file));
    }

    private readonly record struct Transfer(long Total, long Bytes, bool Complete)
    {
        public static Transfer Read(JsonNode file)
        {
            var remote = file["remote"];
            return new Transfer((long?)file["size"] ?? 0, (long?)remote?["uploaded_size"] ?? 0,
                (bool?)remote?["is_uploading_completed"] == true);
        }
    }

    private static OutgoingPhoto WithTransferredBytes(OutgoingPhoto upload, Transfer transfer)
    {
        long total = transfer.Total > 0 ? transfer.Total : upload.Size;
        if (total <= 0) return upload;
        long bytes = transfer.Complete ? total : Math.Max(upload.Uploaded, transfer.Bytes);
        bytes = Math.Clamp(bytes, 0, total);
        return upload.Size == total && upload.Uploaded == bytes ? upload :
            upload with { Size = total, Uploaded = bytes };
    }

    private MessageRow PendingPhoto()
    {
        foreach (var key in pending.Keys)
            if (key.Chat == chat && history.TryGetValue(key.Message, out var row) && row.Upload != null)
                return row;
        return null;
    }

    private void UpdateUpload(JsonNode file)
    {
        if (chat == 0 || (pending.Count == 0 && sends.Count == 0) || (int?)file?["id"] is not int id || id <= 0) return;
        if (SendingTo(chat) is { } request)
        {
            request.Observe(id, Transfer.Read(file));
            return;
        }
        var row = PendingPhoto();
        if (row?.Upload is not { } photo || photo.FileId != id) return;
        var next = WithTransferredBytes(photo, Transfer.Read(file));
        if (next == photo) return;
        // History holds the preview as published. Live counters travel separately in ActiveUpload.
        history[row.Id] = row with { Upload = next };
        Dirty = true;
    }

    // Original files are never routed through the photo downloader.
    private static PlaybackInfo ReadPlayback(JsonNode content)
    {
        if (content == null || (bool?)content["has_spoiler"] == true || (bool?)content["is_secret"] == true)
            return null;
        var (key, kind) = (string)content["@type"] switch
        {
            "messageVideo" => ("video", PlaybackKind.Video),
            "messageVideoNote" => ("video_note", PlaybackKind.Round),
            "messageVoiceNote" => ("voice_note", PlaybackKind.Voice),
            "messageAudio" => ("audio", PlaybackKind.Audio),
            _ => (null, default(PlaybackKind))
        };
        if (key == null || content[key] is not JsonObject item) return null;
        string fileKey = kind == PlaybackKind.Voice ? "voice" : kind == PlaybackKind.Round ? "video" : key;
        int file = (int?)item[fileKey]?["id"] ?? 0;
        int duration = (int?)item["duration"] ?? 0;
        int side = kind == PlaybackKind.Round ? (int?)item["length"] ?? 0 : 0;
        int width = kind == PlaybackKind.Video ? (int?)item["width"] ?? 0 : side;
        int height = kind == PlaybackKind.Video ? (int?)item["height"] ?? 0 : side;
        if (file <= 0 || duration < 0 || width < 0 || height < 0) return null;
        int thumbnail = 0;

        if (kind == PlaybackKind.Round)
        {
            var thumb = item["thumbnail"];
            var thumbFile = thumb?["file"];
            var thumbId = (int?)thumbFile?["id"] ?? 0;
            var thumbWidth = (int?)thumb?["width"] ?? 0;
            var thumbHeight = (int?)thumb?["height"] ?? 0;

            if ((string)thumb?["format"]?["@type"] is
                "thumbnailFormatJpeg" or "thumbnailFormatPng" &&
                thumbId > 0 &&
                thumbId != file &&
                thumbWidth is > 0 and <= 4096 &&
                thumbHeight is > 0 and <= 4096 &&
                FitsPreview(thumbFile))
            {
                thumbnail = thumbId;
            }
        }

        return new PlaybackInfo(
            kind, file, duration, width, height, thumbnail,
            kind == PlaybackKind.Voice ? VoiceWaveform.Read(item["waveform"]) : null
        );
    }

    private static string Description(JsonNode content)
    {
        return (string)content?["@type"] switch
        {
            "messagePhoto" => "Фото", "messageVideo" => "Видео",
            "messageVoiceNote" => "Голосовое сообщение", "messageVideoNote" => "Видеосообщение",
            "messageSticker" => "Стикер", "messageAnimation" => "GIF",
            "messageAudio" => (string)content["audio"]?["title"] is { Length: > 0 } title ? title : "Аудио",
            "messageDocument" => (string)content["document"]?["file_name"] is { Length: > 0 } name ? name : "Файл",
            "messagePoll" => MessageText.Read(content["poll"]?["question"]).Body is { Length: > 0 } question ? question : "Опрос",
            "messageStory" => "История", "messageVenue" => "Место", "messagePaidMedia" => "Платные медиа",
            "messagePinMessage" => "Закреплено сообщение",
            "messageVideoChatStarted" => "Видеочат начался", "messageVideoChatEnded" => "Видеочат завершён",
            "messageChatChangeTitle" => "Изменено название чата", "messageChatChangePhoto" => "Изменено фото чата",
            "messageChatDeletePhoto" => "Фото чата удалено", "messageChatAddMembers" => "Добавлены участники",
            "messageChatJoinByLink" or "messageChatJoinByRequest" => "Новый участник",
            "messageChatDeleteMember" => "Изменился состав участников",
            "messageExpiredPhoto" or "messageExpiredVideo" or "messageExpiredVoiceNote" or
                "messageExpiredVideoNote" => "Срок просмотра истёк",
            "messageCall" => "Звонок", "messageContact" => "Контакт", "messageLocation" => "Геопозиция",
            _ => "Неподдерживаемое сообщение"
        };
    }

    private static bool FitsPreview(JsonNode file, long limit = PreviewLimit)
    {
        long size = (long?)file?["size"] ?? 0;
        long expected = (long?)file?["expected_size"] ?? 0;
        return size >= 0 && size <= limit && expected >= 0 && expected <= limit;
    }

    private static Still ReadStill(JsonNode content, string caption)
    {
        if ((bool?)content?["has_spoiler"] == true || (bool?)content?["is_secret"] == true)
            return null;
        bool video = (string)content?["@type"] == "messageVideo";
        if (!video && (string)content?["@type"] != "messagePhoto") return null;
        int originalVideo = (int?)content["video"]?["video"]?["id"] ?? 0;
        bool above = (bool?)content["show_caption_above_media"] == true;
        Still Candidate(JsonNode size, string key)
        {
            var file = size?[key];
            int width = (int?)size?["width"] ?? 0, height = (int?)size?["height"] ?? 0;
            int id = (int?)file?["id"] ?? 0;
            if (id <= 0 || id == originalVideo || width is <= 0 or > 4096 || height is <= 0 or > 4096 || !FitsPreview(file))
                return null;
            return new Still(id, width, height, caption, above);
        }

        if (content[video ? "cover" : "photo"]?["sizes"] is JsonArray sizes)
        {
            var best = sizes.Select(s => Candidate(s, "photo")).Where(s => s != null)
                .MinBy(s => Math.Abs(Math.Max(s.Width, s.Height) - 800));
            if (best != null) return best;
        }
        if (!video) return null;
        var thumbnail = content["video"]?["thumbnail"];
        return (string)thumbnail?["format"]?["@type"] is "thumbnailFormatJpeg" or "thumbnailFormatPng"
            ? Candidate(thumbnail, "file") : null;
    }

    private static EmojiReaction[] ReadReactions(JsonNode interaction)
    {
        var summary = interaction?["reactions"];
        if ((bool?)summary?["are_tags"] == true ||
            summary?["reactions"] is not JsonArray { Count: > 0 } entries) return [];

        var result = new List<EmojiReaction>(entries.Count);
        foreach (var entry in entries)
        {
            var type = entry?["type"];
            if ((string)type?["@type"] != "reactionTypeEmoji" ||
                (string)type["emoji"] is not { Length: > 0 } emoji ||
                (int?)entry["total_count"] is not int count || count <= 0) continue;
            result.Add(new EmojiReaction(emoji, count, (bool?)entry["is_chosen"] == true));
        }
        return result.ToArray();
    }

    private MessageRow ReadMessage(JsonNode message, bool historyRow = false, PageChange change = null)
    {
        if (message == null) return null;
        var sender = message["sender_id"];
        bool ephemeral = message["self_destruct_type"] != null || (double?)message["self_destruct_in"] > 0;
        bool allowsStill = historyRow && !ephemeral && change?.Hidden != true && message["ephemeral_content"] == null &&
            ((double?)message["auto_delete_in"] ?? 0) == 0 &&
            chats.GetValueOrDefault((long)message["chat_id"])?.AllowsStills == true;
        var time = LocalTime((long)message["date"]);
        return WithContent(new MessageRow((long)message["id"], "",
            time,
            (bool)message["is_outgoing"], (long?)sender?["user_id"] ?? (long?)sender?["chat_id"] ?? 0,
            null, ephemeral, (string)message["sending_state"]?["@type"] ?? "",
            (long?)message["reply_to"]?["chat_id"] == (long?)message["chat_id"] ?
                (long?)message["reply_to"]?["message_id"] ?? 0 : 0,
            Edited: change?.Edited == true || (int?)message["edit_date"] > 0, AllowsStill: allowsStill,
            Protected: (bool?)message["can_be_saved"] == false,
            Reactions: historyRow ? change?.Reactions ?? ReadReactions(message["interaction_info"]) : null),
            change?.Content ?? message["content"]);
    }

    private static AttachmentPermissions ReadAttachmentPermissions(JsonNode permissions)
    {
        return new AttachmentPermissions(
            Photos: (bool?)permissions?["can_send_photos"] == true,
            Videos: (bool?)permissions?["can_send_videos"] == true,
            Documents: (bool?)permissions?["can_send_documents"] == true,
            Audio: (bool?)permissions?["can_send_audios"] == true
        );
    }

    private static ChatWallpaper ReadWallpaper(JsonNode value)
    {
        if (value == null)
            return null;

        var background = value["background"];
        var type = background?["type"];

        if ((string)type?["@type"] != "backgroundTypeWallpaper")
            return null;

        var document = background?["document"]?["document"];
        int file = (int?)document?["id"] ?? 0;

        if (file <= 0)
            return null;

        return new ChatWallpaper(
            file,
            (bool?)type["is_blurred"] ?? false,
            (bool?)type["is_moving"] ?? false,
            Math.Clamp((int?)value["dark_theme_dimming"] ?? 0, 0, 100)
        );
    }

    private static int SmallPhoto(JsonNode photo) => (int?)photo?["small"]?["id"] ?? 0;



    private PlaybackInfo ResolvePlayback(long chatId, long messageId)
    {
        if (!ready || chatId == 0 || chatId != chat)
            return null;

        if (!history.TryGetValue(messageId, out var message))
            return null;

        if (message.Playback?.Kind == PlaybackKind.Voice &&
            (message.Protected || message.Sending != "" || chats[chatId].Protected)) return null;
        return message.Playback;
    }

    private bool CanLoadPhoto(int file) => ready && file > 0 &&
        (history.Values.Any(m =>
            m.Media?.File == file ||
            m.Playback?.Thumbnail == file) ||
        chats.Values.Any(c => c.Photo == file) ||
        users.Values.Any(u =>
            u.Photo == file && (u.Contact || u.Id == self ||
                (chats.GetValueOrDefault(chat)?.Group == true &&
                 history.Values.Any(m => !m.Mine && m.Sender == u.Id)))));


    private bool CanLoadWallpaper(long chatId, int file)
    {
        return ready &&
            chatId != 0 &&
            chatId == chat &&
            file > 0 &&
            chats.TryGetValue(chatId, out var current) &&
            current.Wallpaper?.File == file;
    }

    public void DownloadPhoto(int file, Action<string> done) =>
        DownloadImage(file, () => CanLoadPhoto(file), done);

    public void DownloadWallpaper(long chatId, int file, Action<string> done) =>
        DownloadImage(file, () => CanLoadWallpaper(chatId, file), done);

    public void DownloadSticker(long chatId, long messageId, StaticSticker sticker, Action<string> done)
    {
        // A replaced message can have the same file ID, even after reopening a chat.
        DownloadImage(sticker?.File ?? 0, () => ready && chat != 0 && chat == chatId &&
            sticker != null && ReferenceEquals(history.GetValueOrDefault(messageId)?.Sticker, sticker), done,
            StaticSticker.MaxBytes);
    }

    private void DownloadImage(int file, Func<bool> allowed, Action<string> done, long limit = PreviewLimit)
    {
        if (!allowed())
        {
            done(null);
            return;
        }

        long request = --serial;
        downloads.Add(request, (file, limit, allowed, done));

        send(new JsonObject
        {
            ["@type"] = "downloadFile",
            ["@extra"] = request,
            ["file_id"] = file,
            ["priority"] = 4,
            ["offset"] = 0,
            ["limit"] = limit,
            ["synchronous"] = true
        });
    }


    public void DownloadPlayback(long chatId, long messageId, PlaybackInfo expected, Action<string> done)
    {
        var playback = ResolvePlayback(chatId, messageId);

        if (playback == null || !ReferenceEquals(playback, expected) || playback.Kind == PlaybackKind.Audio)
        {
            done(null);
            return;
        }

        long request = --serial;

        playbackDownloads.Add(request, new PlaybackRequest(
            chatId,
            messageId,
            playback,
            done
        ));

        send(new JsonObject
        {
            ["@type"] = "downloadFile",
            ["@extra"] = request,
            ["file_id"] = playback.File,
            ["priority"] = 16,
            ["offset"] = 0,
            ["limit"] = 0,
            ["synchronous"] = true
        });
    }

    private void UpdateCount(bool super, long id, JsonNode group)
    {
        if (id == 0 || group?["member_count"] is not JsonNode value) return;
        if (super) pendingCounts.Remove(id);
        int count = (int)value;
        var key = (super, id);
        if (count <= 0)
        {
            if (memberLabels.Remove(key)) Dirty = true;
            return;
        }
        string word = count % 100 is 11 or 12 or 13 or 14 ? "участников" : (count % 10) switch
        {
            1 => "участник",
            2 or 3 or 4 => "участника",
            _ => "участников"
        };
        string label = $"{count} {word}";
        if (memberLabels.GetValueOrDefault(key) == label) return;
        memberLabels[key] = label;
        Dirty = true;
    }

    public void Apply(JsonObject update)
    {
        string kind = (string)update["@type"];
        long request = (long?)update["@extra"] ?? 0;
        if (request < 0 && request == propertiesRequest)
        {
            propertiesRequest = 0;
            if (kind == "messageProperties" && history.TryGetValue(selectedMessage, out var selected) &&
                chats.TryGetValue(chat, out var selectedChat))
            {
                bool Flag(string key) => update[key] is JsonValue value &&
                    value.TryGetValue<bool>(out var enabled) && enabled;
                bool canSave = !selectedChat.Protected && !selected.Protected && Flag("can_be_saved") &&
                    !Flag("has_protected_content_by_current_user") && !Flag("has_protected_content_by_other_user");
                actions = new MessageActions(chat, selectedMessage, request,
                    !selectedChat.Protected && Flag("can_be_copied"), Flag("can_be_edited"),
                    Flag("can_be_deleted_only_for_self"), Flag("can_be_deleted_for_all_users"),
                    canSave, Flag("can_be_replied"));
                Dirty = true;
            }
            return;
        }
        if (kind is "updateBasicGroup" or "updateSupergroup")
        {
            bool super = kind == "updateSupergroup";
            var data = update[super ? "supergroup" : "basic_group"];
            // A zero in the brief supergroup record means TDLib has no count here.
            if (super && (int?)data?["member_count"] == 0) return;
            if ((bool?)data?["is_channel"] != true)
                UpdateCount(super, (long?)data?["id"] ?? 0, data);
            return;
        }
        if (kind == "updateSupergroupFullInfo" || groupRequests.ContainsKey(request))
        {
            bool response = groupRequests.Remove(request, out var group);
            if (!response) group = (long?)update["supergroup_id"] ?? 0;
            var info = response ? update : update["supergroup_full_info"];
            if (!response || pendingCounts.GetValueOrDefault(group) == request)
            {
                if (response) pendingCounts.Remove(group);
                if (!response || kind == "supergroupFullInfo") UpdateCount(true, group, info);
            }
            // TDLib can refresh either field independently while a full request is pending.
            if (response)
            {
                if (pendingSlowMode.GetValueOrDefault(group) != request) return;
                pendingSlowMode.Remove(group);
                if (kind != "supergroupFullInfo") return;
            }
            if (group != 0 && info?["slow_mode_delay_expires_in"] is JsonNode delay)
            {
                if (!response) pendingSlowMode.Remove(group);
                slowUntil[group] = timeSource.GetUtcNow().AddSeconds((double)delay);
                Dirty = true;
            }
            return;
        }
        if (calls.Apply(request, update)) Dirty = true;
        if (request < 0 && playbackDownloads.Remove(request, out var playback))
        {
            var local = update["local"];
            var currentPlayback = ResolvePlayback(playback.ChatId, playback.MessageId);

            bool valid = kind == "file" &&
                (int?)update["id"] == playback.Source.File &&
                ReferenceEquals(currentPlayback, playback.Source) &&
                (bool?)local?["is_downloading_completed"] == true;

            playback.Done(valid ? (string)local["path"] : null);
            return;
        }
        if (request < 0 && sends.Remove(request, out var outgoing))
        {
            if (kind != "message" || (long?)update["chat_id"] != outgoing.Chat)
            {
                outgoing.Done(false);
                return;
            }
            var sent = ReadMessage(update, historyRow: true);
            bool observed = outgoing.Earlier.TryGetValue(sent.Id, out var earlier);
            if (earlier.Completed is bool completed)
            {
                if (outgoing.Photo != null) RememberFinishedPhoto(outgoing.Chat, sent.Id);
                outgoing.Done(completed);
                return;
            }

            if (sent.Sending == "messageSendingStatePending")
            {
                pending[(outgoing.Chat, sent.Id)] = (outgoing.Done, outgoing.Photo != null);
                if (observed)
                {
                    if (outgoing.Chat != chat || earlier.Candidate == null ||
                        !history.TryGetValue(sent.Id, out var existingRow)) return;
                    var matched = TrackPhoto(sent, update["content"], earlier.Candidate, false);
                    if (matched == null) return;
                    sent = existingRow with { Upload = matched };
                }
                else if (outgoing.Photo != null)
                    sent = sent with { Upload = TrackPhoto(sent, update["content"], outgoing.Photo, true) };
                if (sent.Upload != null) sent = sent with { Upload = outgoing.Reconcile(sent.Upload) };
            }
            else
            {
                outgoing.Done(sent.Sending == "");
                if (observed) return;
            }
            if (outgoing.Chat == chat)
            {
                if (sent.Id == selectedMessage) ClearSelection();
                history[sent.Id] = sent;
                historySnapshot = null;
                Dirty = true;
            }
            return;
        }
        if (request < 0 && downloads.Remove(request, out var download))
        {
            var local = update["local"];

            bool valid = kind == "file" &&
                (int?)update["id"] == download.File &&
                FitsPreview(update, download.Limit) &&
                download.Allowed() &&
                (bool?)local?["is_downloading_completed"] == true;

            download.Done(valid ? (string)local["path"] : null);
            return;
        }
        if (request < 0 && request == contactsRequest)
        {
            contactsRequest = 0;
            if (update["user_ids"] is JsonArray ids)
            {
                var contacts = ids.Select(n => (long)n).ToHashSet();
                foreach (var (key, user) in users)
                    if (user.Contact != contacts.Contains(key))
                        users[key] = user with { Contact = !user.Contact };
            }
            Dirty = true;
            return;
        }
        if (request < 0 && request == contactRequest)
        {
            contactRequest = 0;
            if (kind == "chat" && (long?)update["id"] is long contact &&
                chats.TryGetValue(contact, out var peer) && peer.UserId == requestedUser)
            {
                resolvedContact = contact;
                resolvedTicket = request;
            }
            Dirty = true;
            return;
        }
        if (request < 0 && request == searchRequest)
        {
            searchRequest = 0;
            if (update["chat_ids"] is JsonArray ids)
                matches = ids.Select(n => (long)n).Where(chats.ContainsKey).Distinct().ToArray();
            Dirty = true;
            return;
        }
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
            var changes = pageChanges;
            pageChanges = null;
            if (update["messages"] is JsonArray rows)
            {
                retryCount = 0;
                long next = historyCursor;
                foreach (var row in rows)
                {
                    if ((long)row["chat_id"] != chat) continue;
                    long key = (long)row["id"];
                    if (next == 0 || key < next) next = key;
                    if (history.ContainsKey(key) || IsLatePhoto(row, key)) continue;
                    PageChange latest = null;
                    if (changes != null && changes.TryGetValue(key, out latest) && latest == null) continue;
                    history.Add(key, ReadMessage(row, historyRow: true, change: latest));
                    historySnapshot = null;
                }
                // A live update can arrive before the first history page.
                if (next == historyCursor)
                {
                    exhausted = true;
                    if (openingUnread > 0) historySnapshot = null;
                }
                else if (history.Count < historyTarget)
                    RequestHistory(next);
            }
            else if (kind == "error" && (int?)update["code"] is 500 or 502 or 503 or 504 &&
                     retryCount < 3)
            {
                retryAt = timeSource.GetUtcNow().AddSeconds(1 << retryCount++);
            }
            Dirty = true;
            return;
        }

        long id = (long?)update["chat_id"] ?? 0;
        chats.TryGetValue(id, out var current);
        if (id == chat && selectedMessage != 0 &&
            (kind == "updateChatPermissions" ||
             (kind is "updateMessageContent" or "updateMessageEdited" or "updateMessageEphemeralContent" &&
              (long?)update["message_id"] == selectedMessage)))
            ClearSelection();
        switch (kind)
        {
            case "updateOption" when (string)update["name"] == "message_caption_length_max":
                var option = update["value"];
                captionLimit = (string)option?["@type"] == "optionValueInteger" &&
                    int.TryParse(option["value"]?.ToString(), CultureInfo.InvariantCulture, out int limit) && limit > 0
                    ? limit : DefaultCaptionLimit;
                return;
            case "updateOption" when (string)update["name"] == "my_id":
                long.TryParse(update["value"]?["value"]?.ToString(), CultureInfo.InvariantCulture, out self);
                break;
            case "updateChatAction" when current != null && update["topic_id"] == null:
            {
                if (update["sender_id"]?["user_id"] is not JsonNode sender) return;
                long actor = (long)sender;
                string label = (string)update["action"]?["@type"] switch
                {
                    "chatActionTyping" => "печатает…",
                    "chatActionRecordingVoiceNote" => "записывает голосовое…",
                    "chatActionRecordingVideoNote" => "записывает видеосообщение…",
                    "chatActionRecordingVideo" => "записывает видео…",
                    "chatActionUploadingPhoto" => "отправляет фото…",
                    "chatActionUploadingDocument" => "отправляет файл…",
                    "chatActionUploadingVideo" or "chatActionUploadingVideoNote" => "отправляет видео…",
                    "chatActionUploadingVoiceNote" => "отправляет голосовое…",
                    "chatActionChoosingSticker" => "выбирает стикер…",
                    _ => ""
                };
                if (label == "")
                {
                    if (!activities.TryGetValue(id, out var previous) || previous.Sender != actor) return;
                    activities.Remove(id);
                }
                else activities[id] = (actor, label, timeSource.GetUtcNow().ToUnixTimeSeconds() + 6);
                break;
            }
            case "updateUser":
                {
                    var user = update["user"];
                    var status = user["status"];
                    long userId = (long)user["id"];
                    var previousUser = users.GetValueOrDefault(userId);

                    users[userId] = new UserRow(
                        userId,
                        (string)user["first_name"] ?? "",
                        (string)user["last_name"] ?? "",
                        (string)status?["@type"] ?? "",
                        (int?)status?["was_online"] ?? 0,
                        (int?)status?["expires"] ?? 0,
                        (string)user["type"]?["@type"] ?? "",
                        (bool?)user["is_contact"] == true, SmallPhoto(user["profile_photo"]),
                        user["usernames"]?["active_usernames"] is JsonArray { Count: > 0 } names
                            ? (string)names[0] ?? "" : ""
                    );
                    if (historySnapshot != null && chats.GetValueOrDefault(chat)?.Group == true &&
                        (previousUser?.Name != users[userId].Name || previousUser?.Photo != users[userId].Photo) &&
                        historySnapshot.Any(m => m.Sender == userId))
                        historySnapshot = null;
                    break;

                }

            case "updateUserStatus":
                {
                    long userId = (long)update["user_id"];
                    var status = update["status"];

                    if (users.TryGetValue(userId, out var user))
                    {
                        users[userId] = user with
                        {
                            Status = (string)status?["@type"] ?? "",
                            LastOnline = (int?)status?["was_online"] ?? 0,
                            Expires = (int?)status?["expires"] ?? 0,
                        };
                    }
                    break;
                }
            case "updateChatFolders":
                folders.Clear();
                foreach (var f in update["chat_folders"].AsArray())
                    folders.Add(((int)f["id"], (string)f["name"]["text"]["text"]));
                folders.Insert(Math.Clamp((int)update["main_chat_list_position"], 0, folders.Count), (0, "Все чаты"));
                if (ready && folder != Archive && !folders.Any(f => f.Id == folder)) SelectFolder(0);
                break;
            case "updateUnreadChatCount":
                if (ListId(update["chat_list"]) == Archive) archiveCount = (int?)update["total_count"] ?? 0;
                unread[ListId(update["chat_list"])] = (int)update["unread_count"];
                break;
            case "updateNewChat":
                var c = update["chat"];
                id = (long)c["id"];
                var type = (string)c["type"]?["@type"];
                if ((bool?)c["type"]?["is_channel"] == true) channels.Add(id);
                else channels.Remove(id);
                SetMute(id, c["notification_settings"]);
                bool supports = type is "chatTypePrivate" or "chatTypeBasicGroup" ||
                    (type == "chatTypeSupergroup" && (bool?)c["type"]["is_channel"] == false &&
                     (bool?)c["view_as_topics"] != true);
                var created = new ChatRow(id, (string)c["title"] ?? "", (int)c["unread_count"],
                    ReadMessage(c["last_message"]), SmallPhoto(c["photo"]), supports,
                    (bool?)c["permissions"]?["can_send_basic_messages"] == true, (long?)c["last_read_outbox_message_id"] ?? 0,
                    type == "chatTypePrivate"
                        ? (long?)c["type"]["user_id"] ?? 0
                        : 0, Group: type == "chatTypeBasicGroup" ||
                            (type == "chatTypeSupergroup" && (bool?)c["type"]["is_channel"] == false),
                    Marked: (bool?)c["is_marked_as_unread"] == true,
                    AllowsStills: type is "chatTypePrivate" or "chatTypeBasicGroup" or "chatTypeSupergroup",
                    Inbox: (long?)c["last_read_inbox_message_id"] ?? 0,
                    Wallpaper: ReadWallpaper(c["background"]),
                    Attachments: ReadAttachmentPermissions(c["permissions"]),
                    Supergroup: (long?)c["type"]?["supergroup_id"] ?? 0,
                    BasicGroup: (long?)c["type"]?["basic_group_id"] ?? 0,
                    Protected: (bool?)c["has_protected_content"] == true);
                if (id == chat) ClearSelection();
                chats[id] = WithDraft(created, c["draft_message"]);
                if (id == chat || historySnapshot?.Any(m => m.Sender == id) == true) historySnapshot = null;
                ReplacePositions(id, c["positions"]);
                break;
            case "updateChatBackground" when current != null:
                chats[id] = current with
                {
                    Wallpaper = ReadWallpaper(update["background"])
                };
                break;
            case "updateChatPhoto" when current != null:
                chats[id] = current with { Photo = SmallPhoto(update["photo"]) };
                if (historySnapshot?.Any(m => m.Sender == id) == true)
                    historySnapshot = null;
                break;
            case "updateChatPosition":
                Position(id, update["position"]);
                break;
            case "updateChatLastMessage" when current != null:
                chats[id] = current with { Preview = ReadMessage(update["last_message"]) };
                ReplacePositions(id, update["positions"]);
                break;
            case "updateScopeNotificationSettings" when (update["scope"]?["@type"] != null):
                scopeMuteUntil[(string)update["scope"]["@type"]] = MuteDeadline(update["notification_settings"]);
                break;
            case "updateChatNotificationSettings":
                SetMute(id, update["notification_settings"]);
                break;
            case "updateChatIsMarkedAsUnread" when current != null:
                chats[id] = current with { Marked = (bool)update["is_marked_as_unread"] };
                break;
            case "updateChatDraftMessage" when current != null:
                var changed = WithDraft(current, update["draft_message"]);
                if (ReferenceEquals(current, changed)) return;
                chats[id] = changed;
                if (update["positions"] is JsonArray positionsForDraft) ReplacePositions(id, positionsForDraft);
                break;
            case "updateChatTitle" when current != null:
                chats[id] = current with { Title = (string)update["title"] };
                if (historySnapshot?.Any(m => m.Sender == id) == true) historySnapshot = null;
                break;
            case "updateChatReadInbox" when current != null:
                chats[id] = current with { Unread = (int)update["unread_count"],
                    Inbox = (long?)update["last_read_inbox_message_id"] ?? current.Inbox };
                break;
            case "updateChatHasProtectedContent" when current != null:
                chats[id] = current with { Protected = (bool)update["has_protected_content"] };
                if (id == chat) ClearSelection();
                break;
            case "updateChatPermissions" when current != null:
                chats[id] = current with
                {
                    Allowed = (bool?)update["permissions"]?["can_send_basic_messages"] == true,
                    Attachments = ReadAttachmentPermissions(update["permissions"])
                };
                break;
            case "updateChatReadOutbox" when current != null:
                chats[id] = current with { Outbox = (long)update["last_read_outbox_message_id"] };
                break;
            case "updateFile":
                UpdateUpload(update["file"]);
                if ((bool?)update["file"]?["local"]?["is_downloading_completed"] == true &&
                    (int?)update["file"]["id"] is int fileId && fileId > 0)
                    FileCompleted?.Invoke(fileId);
                return;
            case "updateNewMessage" or "updateMessageSendSucceeded" or "updateMessageSendFailed":
                var message = update["message"];
                long destination = (long)message["chat_id"];
                if (activities.TryGetValue(destination, out var activity) &&
                    activity.Sender == (long?)message["sender_id"]?["user_id"])
                {
                    activities.Remove(destination);
                    Dirty = true;
                }
                if ((long?)update["old_message_id"] is long temporary)
                {
                    bool succeeded = kind == "updateMessageSendSucceeded";
                    if (pending.Remove((destination, temporary), out var done))
                    {
                        if (done.Photo) RememberFinishedPhoto(destination, temporary);
                        done.Done(succeeded);
                    }
                    else InvalidateEarlyMessage(destination, temporary, succeeded);
                }
                if (chat == 0 || (long)message["chat_id"] != chat) return;
                if (kind == "updateNewMessage" && IsLatePhoto(message, (long)message["id"])) return;
                if ((long?)update["old_message_id"] is long old)
                {
                    if (old == selectedMessage) ClearSelection();
                    history.Remove(old);
                }
                var incoming = ReadMessage(message, historyRow: true);
                if (kind == "updateNewMessage" && incoming.Sending == "messageSendingStatePending" &&
                    SendingTo(destination) is { } sending)
                {
                    bool seen = sending.Earlier.TryGetValue(incoming.Id, out var previous);
                    if (seen && previous.Candidate == null) return;
                    var candidate = TrackPhoto(incoming, message["content"], seen ? previous.Candidate : sending.Photo, !seen);
                    sending.Earlier[incoming.Id] = (null, candidate);
                }
                if (kind == "updateNewMessage" && history.TryGetValue(incoming.Id, out var prior) &&
                    pending.TryGetValue((chat, incoming.Id), out var delivery) && delivery.Photo)
                {
                    if (prior.Upload == null && incoming.Sending == "messageSendingStatePending") return;
                    incoming = incoming with { Upload = TrackPhoto(incoming, message["content"], prior.Upload, false) };
                }
                if (incoming.Id == selectedMessage) ClearSelection();
                history[incoming.Id] = incoming;
                historySnapshot = null;
                break;
            case "updateMessageEphemeralContent" when update["ephemeral_content"] != null:
                long hiddenId = (long)update["message_id"];
                InvalidateEarlyMessage(id, hiddenId);
                if (chat != id) return;
                if (history.TryGetValue(hiddenId, out var hidden))
                {
                    history[hiddenId] = hidden with { Media = null, Playback = null, Sticker = null,
                        Runs = null, AllowsStill = false, Upload = null };
                    historySnapshot = null;
                }
                else if (PendingChange(hiddenId) is { } hiddenChange) hiddenChange.Hidden = true;
                break;
            case "updateMessageInteractionInfo" when chat == id:
                long target = (long)update["message_id"];
                if (!history.TryGetValue(target, out var original))
                {
                    if (PendingChange(target) is { } interactionChange)
                        interactionChange.Reactions = ReadReactions(update["interaction_info"]);
                    return;
                }
                var reactions = ReadReactions(update["interaction_info"]);
                if (original.Reactions.AsSpan().SequenceEqual(reactions)) return;
                history[target] = original with { Reactions = reactions };
                historySnapshot = null;
                break;
            case "updateMessageContent" when current != null:
                long mid = (long)update["message_id"];
                InvalidateEarlyMessage(id, mid);
                if (current.Preview?.Id == mid) chats[id] = current with { Preview = WithContent(current.Preview, update["new_content"]) };
                if (chat == id && history.TryGetValue(mid, out var existing))
                {
                    history[mid] = WithContent(existing, update["new_content"]);
                    historySnapshot = null;
                }
                else if (chat == id && PendingChange(mid) is { } contentChange)
                    contentChange.Content = update["new_content"]?.DeepClone();
                break;
            case "updateMessageEdited" when chat == id && (int?)update["edit_date"] > 0:
                long editedId = (long)update["message_id"];
                if (history.TryGetValue(editedId, out var edited))
                {
                    history[editedId] = edited with { Edited = true };
                    historySnapshot = null;
                }
                else if (PendingChange(editedId) is { } editChange) editChange.Edited = true;
                break;
            case "updateDeleteMessages" when current != null:
                foreach (var deleted in update["message_ids"].AsArray())
                {
                    if (id == chat && historyRequest != 0 && (historyCursor == 0 || (long)deleted <= historyCursor))
                        (pageChanges ??= new())[(long)deleted] = null;
                    if (pending.Remove((id, (long)deleted), out var cancelled))
                    {
                        if (cancelled.Photo) RememberFinishedPhoto(id, (long)deleted);
                        cancelled.Done(false);
                    }
                    else InvalidateEarlyMessage(id, (long)deleted, false);
                    if (chat == id && history.Remove((long)deleted))
                    {
                        if ((long)deleted == selectedMessage) ClearSelection();
                        historySnapshot = null;
                    }
                    if (current.Preview?.Id == (long)deleted) chats[id] = current with { Preview = null };
                }
                break;
            default: return;
        }
        Dirty = true;
    }

    private static string MinutesAgo(int minutes)
    {
        string word = (minutes % 100) switch
        {
            11 or 12 or 13 or 14 => "минут",
            _ => (minutes % 10) switch
            {
                1 => "минуту",
                2 or 3 or 4 => "минуты",
                _ => "минут"
            }
        };

        return $"был(а) {minutes} {word} назад";
    }

    private DateTimeOffset LocalTime(long timestamp) =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(timestamp), timeSource.LocalTimeZone);

    private string FormatLastSeen(long timestamp)
    {
        var last = LocalTime(timestamp);
        var now = timeSource.GetLocalNow();
        var diff = now - last;
        if (diff.TotalMinutes < 60)
            nextRefresh = Math.Min(nextRefresh, timestamp + 60 * (1 + Math.Max(0, (int)diff.TotalMinutes)));

        if (diff.TotalMinutes < 1)
            return "был(а) только что";

        if (diff.TotalMinutes < 60)
            return MinutesAgo((int)diff.TotalMinutes);

        if (last.Date == now.Date)
            return $"был(а) сегодня в {last:HH:mm}";

        if (last.Date == now.Date.AddDays(-1))
            return $"был(а) вчера в {last:HH:mm}";

        var ru = CultureInfo.GetCultureInfo("ru-RU");
        return "был(а) " + last.ToString("d MMMM 'в' HH:mm", ru);
    }

    private string GetUserStatus(long userId)
    {
        if (!users.TryGetValue(userId, out var user))
            return "";

        if (user.Kind == "userTypeBot") return "бот";
        if (user.Kind == "userTypeDeleted") return "";
        long now = timeSource.GetUtcNow().ToUnixTimeSeconds();
        if (user.Status == "userStatusOnline" && user.Expires > now)
            nextRefresh = Math.Min(nextRefresh, user.Expires);

        return user.Status switch
        {
            "userStatusOnline" when user.Expires > now => "в сети",
            "userStatusRecently" => "был(а) недавно",
            "userStatusLastWeek" => "был(а) на этой неделе",
            "userStatusLastMonth" => "был(а) в этом месяце",
            "userStatusOffline" when user.LastOnline > 0 =>
                FormatLastSeen(user.LastOnline),
            _ => ""
        };
    }

    private string Author(long sender) =>
        users.TryGetValue(sender, out var user) ? user.Name : chats.GetValueOrDefault(sender)?.Title ?? "";

    private MessageRow WithAuthor(MessageRow message)
    {
        if (message == null || message.Mine)
            return message;
        
        int photo = users.TryGetValue(message.Sender, out var user)
            ? user.Photo
            : chats.GetValueOrDefault(message.Sender)?.Photo ?? 0;

        return message with
        {
            Author = Author(message.Sender),
            AuthorPhoto = photo
        };
    }
    private ChatRow Present(ChatRow row)
    {
        string activity = "";
        if (activities.TryGetValue(row.Id, out var action))
        {
            string name = row.Group ? Author(action.Sender) : "";
            activity = name == "" ? action.Text : name + " " + action.Text;
        }
        return row with
        {
            Status = activity != "" ? activity : !row.Group ? GetUserStatus(row.UserId) :
                memberLabels.GetValueOrDefault((row.Supergroup != 0,
                    row.Supergroup != 0 ? row.Supergroup : row.BasicGroup), ""),
            Activity = activity,
            Pinned = pins.Contains((folder, row.Id)),
            Muted = IsMuted(row),
            Slow = Slow(row),
            Preview = row.Group ? WithAuthor(row.Preview) : row.Preview
        };
    }

    public ChatSnapshot Snapshot()
    {
        Dirty = false;
        var now = timeSource.GetLocalNow();
        var zone = timeSource.LocalTimeZone;
        var midnight = now.Date.AddDays(1);
        // A clock change can skip midnight or repeat it. Refresh at the first valid occurrence.
        while (zone.IsInvalidTime(midnight)) midnight = midnight.AddMinutes(1);
        var offset = zone.IsAmbiguousTime(midnight)
            ? zone.GetAmbiguousTimeOffsets(midnight).Max() : zone.GetUtcOffset(midnight);
        nextRefresh = new DateTimeOffset(midnight, offset).ToUnixTimeSeconds();
        slowRefresh = DateTimeOffset.MaxValue;
        foreach (var (key, action) in activities)
        {
            if (action.Until <= now.ToUnixTimeSeconds()) activities.Remove(key);
            else nextRefresh = Math.Min(nextRefresh, action.Until);
        }
        bool hasArchive = archiveCount > 0 || Orders(Archive).Count > 0;
        var tabs = folders.Select(f => new FolderRow(f.Id, f.Title, unread.GetValueOrDefault(f.Id),
            f.Id == 0 && hasArchive)).ToArray();
        var rows = Orders(folder).Where(p => chats.ContainsKey(p.Key)).OrderByDescending(p => p.Value)
            .ThenByDescending(p => p.Key)
            .Take(visibleLimit)
            .Select(p => Present(chats[p.Key]))
            .ToList();
        var listed = rows.Select(row => row.Id).ToHashSet();
        var results = folder == Archive ? matches.Where(Orders(Archive).ContainsKey).ToArray() : matches;
        foreach (long key in results.Append(chat).Append(resolvedContact))
            if (key != 0 && listed.Add(key) && chats.TryGetValue(key, out var extra))
                rows.Add(Present(extra) with { Outside = true });
        ContactRow[] contacts = contactsVisible ? users.Values
            .Where(user => user.Contact && user.Id != self && user.Kind != "userTypeDeleted")
            .Select(user => new ContactRow(user.Id, user.Name, user.Photo, GetUserStatus(user.Id)))
            .OrderBy(user => user.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(user => user.Id).ToArray() : [];
        if (historySnapshot == null)
        {
            historySnapshot = chat != 0 && chats[chat].Group
                ? history.Values.Select(WithAuthor).ToArray() : history.Values.ToArray();
            // A partial page may contain only the end of the unread range.
            if (openingUnread > 0 && historySnapshot.Length > 0 &&
                (historySnapshot[0].Id <= openingInbox || exhausted ||
                 (openingLast > openingInbox && historySnapshot.Count(m =>
                     !m.Mine && m.Id > openingInbox && m.Id <= openingLast) == openingUnread)))
            {
                int first = Array.FindIndex(historySnapshot, m => !m.Mine && m.Id > openingInbox &&
                    (openingLast == 0 || m.Id <= openingLast));
                if (first >= 0) historySnapshot[first] = historySnapshot[first] with { UnreadStart = true };
            }
        }
        return new ChatSnapshot(tabs, folder, rows.ToArray(), chat, historySnapshot, contacts,
            resolvedContact, searchRequest == 0 ? query : "", results, calls.Snapshot(chats), users.GetValueOrDefault(self),
            resolvedTicket, PendingPhoto()?.Upload, actions);
    }
}

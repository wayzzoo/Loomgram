using System.Text.Json.Nodes;
using Loomgram.Telegram;

var midnight = new DateTime(2026, 1, 2);
if (HistoryDate.Title(midnight, midnight.AddHours(12)) != "Сегодня" ||
    HistoryDate.Title(midnight.AddSeconds(-1), midnight) != "01 января" ||
    HistoryDate.Title(midnight.AddDays(-2), midnight) != "31 декабря 2025")
    throw new Exception("History date boundary");

var requests = new Queue<JsonObject>();
var clock = new TestClock();
var store = new ChatStore(requests.Enqueue, clock);
store.Apply(JsonNode.Parse("""
    {"@type":"updateNewChat","chat":{"id":100,"type":{"@type":"chatTypePrivate","user_id":100},
     "permissions":{"can_send_basic_messages":true,"can_send_photos":true,"can_send_videos":false},
     "title":"Fixture","unread_count":60,"last_read_inbox_message_id":40,
     "positions":[{"list":{"@type":"chatListMain"},"order":"12345"}]}}
    """).AsObject());
store.Start();
Take("loadChats");
store.SelectChat(100);
Take("openChat");
Check(store.Snapshot().Chats.Single().Attachments is
    { Photos: true, Videos: false, Documents: false, Audio: false, Any: true });
store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = Message(100) });
Page(0, 100, 100);
Page(100, 51, 100);
Check(!store.Snapshot().History.Any(m => m.UnreadStart));
Page(51, 1, 51);
Check(store.Snapshot().History.Single(m => m.UnreadStart).Id == 41);
store.SelectChat(100);
Check(requests.Count == 0);
store.Older(100, 1);
store.Apply(new JsonObject { ["@type"] = "error", ["code"] = 503,
    ["@extra"] = Take("getChatHistory")["@extra"].DeepClone() });
store.Tick();
Check(requests.Count == 0);
clock.Advance(1);
store.Tick();
Page(1, 1, 1);
store.Older(100, 1);
Check(requests.Count == 0);
Check(store.Snapshot().History.Select(m => m.Id).SequenceEqual(Enumerable.Range(1, 100).Select(i => (long)i)));
store.Viewed(100, 50);
store.Viewed(100, 100);
store.Viewed(100, 100);
Check((long)Take("viewMessages")["message_ids"][0] == 100);
Apply("""{"@type":"updateChatReadInbox","chat_id":100,"unread_count":0,"last_read_inbox_message_id":100}""");
Check(store.Snapshot().History.Single(m => m.UnreadStart).Id == 41);
Check(store.Snapshot().Chats.First().Inbox == 100);
var styled = MessageText.Read(JsonNode.Parse("""
    {"text":"A😀bc","entities":[
      {"offset":1,"length":3,"type":{"@type":"textEntityTypeBold"}},
      {"offset":1,"length":2,"type":{"@type":"textEntityTypeBold"}},
      {"offset":3,"length":2,"type":{"@type":"textEntityTypeItalic"}},
      {"offset":2,"length":1,"type":{"@type":"textEntityTypeCode"}}]}
    """));
Check(styled.Runs is [{ Body: "A" }, { Body: "😀", Style: TextStyle.Bold },
    { Body: "b", Style: TextStyle.Bold | TextStyle.Italic }, { Body: "c", Style: TextStyle.Italic }]);
Check(MessageText.Read(JsonNode.Parse("""
    {"text":"😀hidden","entities":[{"offset":1,"length":2,"type":{"@type":"textEntityTypeSpoiler"}}]}
    """)).Body == "•••");
store.Apply(new JsonObject { ["@type"] = "updateChatLastMessage", ["chat_id"] = 100L,
    ["last_message"] = Message(100), ["positions"] = JsonNode.Parse("""
        [{"list":{"@type":"chatListMain"},"order":"12345"}]
        """) });
Apply("""{"@type":"updateMessageEdited","chat_id":100,"message_id":100,"edit_date":1000000001}""");
Apply("""
    {"@type":"updateMessageContent","chat_id":100,"message_id":100,"new_content":{
      "@type":"messagePhoto","photo":{"sizes":[{"width":80,"height":60,"photo":{"id":42}}]},
      "caption":{"text":"aSECRETb","entities":[
        {"offset":1,"length":6,"type":{"@type":"textEntityTypeSpoiler"}},
        {"offset":2,"length":3,"type":{"@type":"textEntityTypeUnderline"}}]}}}
    """);
var masked = store.Snapshot();
Check(masked.History.Single(m => m.UnreadStart).Id == 41);
Check(masked.History.Last() is { Edited: true, Text: "a•••b", Media.Caption: "a•••b" });
Check(masked.Chats.First().Preview.Text == "a•••b");
Check(string.Concat(masked.History.Last().Runs.Select(run => run.Body)) == "a•••b");
Apply("""
    {"@type":"updateMessageContent","chat_id":100,"message_id":100,
     "new_content":{"@type":"messageText","text":{"text":"plain","entities":[]}}}
    """);
Check(store.Snapshot().History.Last() is { Edited: true, Text: "plain", Media: null, Runs: null });
bool? result = null;
store.SendText(100, "Hello", 99, ok => result = ok);
var request = Take("sendMessage");
Check((bool)request["input_message_content"]["clear_draft"] == false);
Check((long)request["reply_to"]["message_id"] == 99);
Check((string)request["input_message_content"]["text"]["text"] == "Hello");
var temporary = Message(101);
temporary["sending_state"] = new JsonObject { ["@type"] = "messageSendingStatePending" };
temporary["@extra"] = request["@extra"].DeepClone();
store.Apply(temporary);
Check(result == null);
store.Apply(new JsonObject
{
    ["@type"] = "updateMessageSendSucceeded", ["message"] = Message(102), ["old_message_id"] = 101L
});
Check(result == true && store.Snapshot().History.Length == 101);
store.SendText(100, "Retry", 0, ok => result = ok);
store.Apply(new JsonObject { ["@type"] = "error", ["@extra"] = Take("sendMessage")["@extra"].DeepClone() });
Check(result == false);
store.Apply(JsonNode.Parse("""
    {"@type":"updateChatPermissions","chat_id":100,"permissions":{
        "can_send_basic_messages":false,"can_send_videos":true,"can_send_documents":true}}
    """).AsObject());
Check(store.Snapshot().Chats.Single().Attachments is
    { Photos: false, Videos: true, Documents: true, Audio: false, Any: true });
store.SendText(100, "Blocked", 0, ok => Check(!ok));
Check(requests.Count == 0);
Apply("""{"@type":"updateChatPermissions","chat_id":100,"permissions":{"can_send_audios":true}}""");
Check(store.Snapshot().Chats.Single().Attachments is
    { Photos: false, Videos: false, Documents: false, Audio: true, Any: true });
void Apply(string json) => store.Apply(JsonNode.Parse(json).AsObject());
Apply("""{"@type":"updateUser","user":{"id":100,"first_name":"Example","status":{"@type":"userStatusOnline","expires":1750000020}}}""");
Check(store.Snapshot().Chats.Single().Status == "в сети");
Apply("""{"@type":"updateChatAction","chat_id":100,"sender_id":{"user_id":100},"action":{"@type":"chatActionTyping"}}""");
Check(store.Snapshot().Chats.Single().Status == "печатает…");
clock.Advance(6);
store.Tick();
Check(store.Dirty && store.Snapshot().Chats.Single().Status == "в сети");
clock.Advance(14);
store.Tick();
Check(store.Dirty && store.Snapshot().Chats.Single().Status == "");
Apply("""{"@type":"updateUserStatus","user_id":100,"status":{"@type":"userStatusOffline","was_online":1750000021}}""");
Check(store.Snapshot().Chats.Single().Status == "был(а) только что");
clock.Advance(60);
store.Tick();
Check(store.Dirty && store.Snapshot().Chats.Single().Status == "был(а) 1 минуту назад");
Apply("""
    {"@type":"updateNewChat","chat":{"id":-5,"type":{"@type":"chatTypeBasicGroup"},"title":"Group","unread_count":0,
     "positions":[{"list":{"@type":"chatListMain"},"order":"77"}],
     "last_message":{"id":1,"sender_id":{"user_id":100},"date":1000000000,"is_outgoing":false}}}
    """);
Check(store.Snapshot().Chats.Last().Preview.Author == "Example");
Apply("""{"@type":"updateChatAction","chat_id":-5,"sender_id":{"user_id":100},"action":{"@type":"chatActionRecordingVoiceNote"}}""");
Check(store.Snapshot().Chats.Last().Activity == "Example записывает голосовое…");
Apply("""{"@type":"updateChatAction","chat_id":-5,"sender_id":{"user_id":100},"action":{"@type":"chatActionCancel"}}""");
Check(store.Snapshot().Chats.Last().Activity == "");
Apply("""{"@type":"updateOption","name":"my_id","value":{"value":"100"}}""");
Check(store.Snapshot().Account is { Id: 100, Name: "Example" });
Apply("""{"@type":"updateUser","user":{"id":200,"first_name":"Contact","is_contact":true,"profile_photo":{"small":{"id":44}}}}""");
store.ShowContacts(true);
store.Apply(new JsonObject { ["@type"] = "users", ["@extra"] = Take("getContacts")["@extra"].DeepClone(),
    ["user_ids"] = new JsonArray(100L, 200L) });
Check(store.Snapshot().Contacts.Single() is { Id: 200, Photo: 44 });
store.ResolveContact(200);
var create = Take("createPrivateChat");
Check((long)create["user_id"] == 200 && !(bool)create["force"]);
Apply("""{"@type":"updateNewChat","chat":{"id":200,"type":{"@type":"chatTypePrivate","user_id":200},"title":"Contact","unread_count":0,"positions":[]}}""");
store.Apply(new JsonObject { ["@type"] = "chat", ["@extra"] = create["@extra"].DeepClone(), ["id"] = 200L });
var directory = store.Snapshot();
Check(directory.ResolvedContact == 200 && directory.Chats.Last() is { Id: 200, Outside: true });
store.SelectChat(200);
Check((long)Take("closeChat")["chat_id"] == 100);
Check((long)Take("openChat")["chat_id"] == 200);
Take("getChatHistory");
Check(store.Snapshot().History.Length == 0);
store.ResolveContact(200);
var repeat = Take("createPrivateChat");
store.Apply(new JsonObject { ["@type"] = "chat", ["@extra"] = repeat["@extra"].DeepClone(), ["id"] = 200L });
var reopened = store.Snapshot();
Check(reopened.ResolvedContact == 200 && reopened.ContactTicket != directory.ContactTicket);
store.SelectChat(200);
Check(requests.Count == 0);
store.ShowContacts(false);
Check(store.Snapshot() is { Chat: 200, Contacts.Length: 0 });
store.Search("old");
var oldSearch = Take("searchChats");
store.Search("Contact");
store.Apply(new JsonObject { ["@type"] = "chats", ["@extra"] = Take("searchChats")["@extra"].DeepClone(),
    ["chat_ids"] = new JsonArray(200L) });
store.Apply(new JsonObject { ["@type"] = "chats", ["@extra"] = oldSearch["@extra"].DeepClone(),
    ["chat_ids"] = new JsonArray(100L) });
Check(store.Snapshot() is { Query: "Contact", Matches: [200] });
store.Search("");
Check(store.Snapshot() is { Chat: 200, Matches.Length: 0 });
Apply("""{"@type":"updateScopeNotificationSettings","scope":{"@type":"notificationSettingsScopePrivateChats"},"notification_settings":{"mute_for":60}}""");
Apply("""{"@type":"updateChatIsMarkedAsUnread","chat_id":100,"is_marked_as_unread":true}""");
Apply("""
    {"@type":"updateChatDraftMessage","chat_id":100,"draft_message":{"content":{"@type":"draftMessageContentText",
    "text":{"text":"Draft"}}},"positions":[{"list":{"@type":"chatListMain"},"order":"12345","is_pinned":true}]}
    """);
Check(store.Snapshot().Chats.First() is { Draft: "Draft", Pinned: true, Muted: true, Marked: true });
Apply("""{"@type":"updateChatNotificationSettings","chat_id":100,"notification_settings":{"use_default_mute_for":false,"mute_for":0}}""");
Apply("""{"@type":"updateChatPosition","chat_id":100,"position":{"list":{"@type":"chatListMain"},"order":"12345","is_pinned":false}}""");
Check(store.Snapshot().Chats.First() is { Muted: false, Pinned: false });
clock.Advance(61);
store.Tick();
Check(store.Dirty && !store.Snapshot().Chats.Last().Muted);
store.ShowCalls(true);
var callSearch = Take("searchCallMessages");
Check((string)callSearch["offset"] == "");
var callPage = JsonNode.Parse("""
    {"@type":"foundMessages","next_offset":"next","messages":[
      {"chat_id":100,"id":501,"date":1000000000,"is_outgoing":false,
       "content":{"@type":"messageCall","discard_reason":{"@type":"callDiscardReasonMissed"}}},
      {"chat_id":200,"id":501,"date":1000000100,"is_outgoing":true,
       "content":{"@type":"messageCall","duration":95}}]}
    """).AsObject();
callPage["@extra"] = callSearch["@extra"].DeepClone();
store.Apply(callPage);
Check(store.Snapshot().Calls is { Ready: true, More: true, Rows: [{ Seconds: 95 }, { Failed: true }] });
store.MoreCalls();
var more = Take("searchCallMessages");
Check((string)more["offset"] == "next");
store.ShowCalls(false);
callPage["@extra"] = more["@extra"].DeepClone();
store.Apply(callPage);
Check(store.Snapshot().Calls.Rows.Length == 0);
Apply("""{"@type":"updateChatPermissions","chat_id":100,"permissions":{"can_send_basic_messages":true}}""");
Check(store.Snapshot().Chats.Single(c => c.Id == 100) is { Allowed: true, Attachments.Any: false });
ChatRow Draft(int date, string value, Action<JsonObject> change = null)
{
    var update = JsonNode.Parse("""
        {"@type":"updateChatDraftMessage","chat_id":100,
         "positions":[{"list":{"@type":"chatListMain"},"order":"12345"}],
         "draft_message":{"@type":"draftMessage","effect_id":"0","content":{"@type":"draftMessageContentText",
         "text":{"@type":"formattedText","entities":[]}}}}
        """).AsObject();
    var draft = update["draft_message"].AsObject();
    draft["date"] = date;
    draft["content"]["text"]["text"] = value;
    change?.Invoke(draft);
    if (value == null) update["draft_message"] = null;
    store.Apply(update);
    return store.Snapshot().Chats.First(c => c.Id == 100);
}
Check(Draft(10, "  plain  ").ComposerDraft == "  plain  ");
Check(Draft(9, "old").ComposerDraft == "  plain  ");
Check(Draft(10, "ambiguous").ComposerDraft == "");
Check(Draft(11, "bold", d => d["content"]["text"]["entities"] =
    JsonNode.Parse("""[{"type":{"@type":"textEntityTypeBold"}}]""")) is { ComposerDraft: "", Draft: "bold" });
Check(Draft(12, "hidden", d => d["content"]["text"]["entities"] =
    JsonNode.Parse("""[{"type":{"@type":"textEntityTypeSpoiler"}}]""")) is { ComposerDraft: "", Draft: "" });
Check(Draft(13, "reply", d => d["reply_to"] = new JsonObject()).ComposerDraft == "");
Check(Draft(14, "effect", d => d["effect_id"] = "42").ComposerDraft == "");
Check(Draft(15, "custom", d => d["content"]["link_preview_options"] =
    new JsonObject { ["is_disabled"] = true }).ComposerDraft == "");
Check(Draft(16, "voice", d => d["content"]["@type"] = "draftMessageContentVoiceNote").ComposerDraft == "");
Check(Draft(17, "two\nlines").ComposerDraft == "");
Check(Draft(18, "new").ComposerDraft == "new");
Check(Draft(0, null).ComposerDraft == "");
Check(Draft(18, "new").ComposerDraft == "");
Check(Draft(19, "latest").ComposerDraft == "latest");
Check(requests.Count == 0);
CheckMedia();
CheckArchive();
CheckLongHistory();
Console.WriteLine("History, sending, activity, contacts, search, markers, calls, drafts, media and archive passed.");

static void CheckLongHistory()
{
    var queue = new Queue<JsonObject>();
    var store = new ChatStore(queue.Enqueue);
    void Apply(string json) => store.Apply(JsonNode.Parse(json).AsObject());
    Apply("""{"@type":"updateNewChat","chat":{"id":-5,"type":{"@type":"chatTypeBasicGroup"},"title":"Group","unread_count":0,"positions":[{"list":{"@type":"chatListMain"},"order":"77"}]}}""");
    Apply("""{"@type":"updateUser","user":{"id":11,"first_name":"Original"}}""");
    store.Start();
    store.SelectChat(-5);
    queue.Dequeue();
    queue.Dequeue();
    const int count = 100 + 20 * 99;
    for (long last = count; last >= 100; last -= 99)
    {
        var request = queue.Dequeue();
        Check((string)request["@type"] == "getChatHistory" && (int)request["limit"] == 100);
        Check((long)request["from_message_id"] == (last == count ? 0 : last));
        var rows = new JsonArray();
        for (long id = last; id > last - 100; id--)
        {
            var message = Message(id);
            message["chat_id"] = -5L;
            message["is_outgoing"] = false;
            message["sender_id"] = new JsonObject { ["user_id"] = 11L };
            rows.Add(message);
        }
        store.Apply(new JsonObject { ["@type"] = "messages", ["@extra"] = request["@extra"].DeepClone(), ["messages"] = rows });
        if (last > 100) store.Older(-5, last - 99);
    }
    var first = store.Snapshot().History;
    Check(first.Length == count && first[0].Id == 1 && first[^1].Id == count && first[0].Author == "Original");
    var start = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 20; i++)
    {
        Apply("""{"@type":"updateUserStatus","user_id":11,"status":{"@type":"userStatusRecently"}}""");
        Check(ReferenceEquals(store.Snapshot().History, first));
    }
    var bytes = GC.GetAllocatedBytesForCurrentThread() - start;
    Console.WriteLine($"20 presence updates over {count} messages: {bytes} allocated bytes.");
    Apply("""{"@type":"updateUser","user":{"id":11,"first_name":"Updated"}}""");
    Check(store.Snapshot().History[0].Author == "Updated" && first[0].Author == "Original");
    Apply("""{"@type":"updateDeleteMessages","chat_id":-5,"message_ids":[1],"is_permanent":true}""");
    Check(store.Snapshot().History[0].Id == 2 && first[0].Id == 1);
}

static void CheckArchive()
{
    var queue = new Queue<JsonObject>();
    var store = new ChatStore(queue.Enqueue);
    void Apply(string json) => store.Apply(JsonNode.Parse(json).AsObject());
    Apply("""{"@type":"updateChatFolders","chat_folders":[{"id":7,"name":{"text":{"text":"Work"}}}],"main_chat_list_position":1}""");
    Apply("""{"@type":"updateUnreadChatCount","chat_list":{"@type":"chatListArchive"},"total_count":2,"unread_count":1}""");
    store.Start();
    var main = queue.Dequeue();
    Check(store.Snapshot().Folders is [{ Id: 7 }, { Id: 0, HasArchive: true }]);
    Apply("""{"@type":"updateNewChat","chat":{"id":1,"title":"First","unread_count":0,"positions":[{"list":{"@type":"chatListMain"},"order":"4"}]}}""");
    Apply("""{"@type":"updateNewChat","chat":{"id":2,"title":"Second","unread_count":0,"positions":[{"list":{"@type":"chatListArchive"},"order":"3"},{"list":{"@type":"chatListFolder","chat_folder_id":7},"order":"1"}]}}""");
    Apply("""{"@type":"updateNewChat","chat":{"id":3,"title":"Third","unread_count":0,"positions":[{"list":{"@type":"chatListArchive"},"order":"7","is_pinned":true}]}}""");
    Check(store.Snapshot().Chats is [{ Id: 1 }]);
    store.Search("old");
    var old = queue.Dequeue();
    store.SelectFolder(ChatStore.Archive);
    var archive = queue.Dequeue();
    Check((string)archive["chat_list"]["@type"] == "chatListArchive");
    store.Apply(new JsonObject { ["@type"] = "error", ["code"] = 404, ["@extra"] = main["@extra"].DeepClone() });
    store.Apply(new JsonObject { ["@type"] = "chats", ["chat_ids"] = new JsonArray(1L), ["@extra"] = old["@extra"].DeepClone() });
    Check(store.Snapshot() is { Folder: ChatStore.Archive, Matches.Length: 0, Chats: [{ Id: 3, Pinned: true }, { Id: 2 }] });
    store.Search("a");
    store.Apply(new JsonObject { ["@type"] = "chats", ["chat_ids"] = new JsonArray(2L, 1L, 3L, 2L),
        ["@extra"] = queue.Dequeue()["@extra"].DeepClone() });
    Check(store.Snapshot().Matches.SequenceEqual(new long[] { 2, 3 }));
    Apply("""{"@type":"updateChatPosition","chat_id":3,"position":{"list":{"@type":"chatListArchive"},"order":"0"}}""");
    Check(store.Snapshot() is { Matches: [2], Chats: [{ Id: 2 }] });
    store.SelectChat(3);
    Check(store.Snapshot().Chat == 0 && queue.Count == 0);
    Apply("""{"@type":"updateChatFolders","chat_folders":[{"id":7,"name":{"text":{"text":"Work"}}}],"main_chat_list_position":0}""");
    Check(store.Snapshot().Folder == ChatStore.Archive);
    store.SelectFolder(7);
    Check(store.Snapshot() is { Matches.Length: 0, Chats: [{ Id: 2, Pinned: false }] });
    store.SelectFolder(0);
    Check(store.Snapshot().Chats is [{ Id: 1 }]);
}

static void CheckMedia()
{
    var queue = new Queue<JsonObject>();
    var media = new ChatStore(queue.Enqueue);
    media.Start();
    void Open(string type, long id)
    {
        var chat = JsonNode.Parse("""
            {"@type":"updateNewChat","chat":{"title":"Fixture","type":{},"unread_count":0,
             "positions":[{"list":{"@type":"chatListMain"},"order":"12345"}]}}
            """).AsObject();
        chat["chat"]["id"] = id;
        chat["chat"]["type"]["@type"] = type;
        media.Apply(chat);
        media.SelectChat(id);
        Check(media.Snapshot().Chat == id);
        queue.Clear();
    }

    Still Preview(Action<JsonObject> change = null)
    {
        var message = Message(10);
        message["chat_id"] = media.Snapshot().Chat;
        message["content"] = JsonNode.Parse("""
            {"@type":"messageVideo","caption":{"text":"Caption"},"show_caption_above_media":true,
             "cover":{"sizes":[{"width":800,"height":450,"photo":{"id":1,"size":4194305}},
                                {"width":640,"height":360,"photo":{"id":2,"size":2048}}]},
             "video":{"video":{"id":4},"thumbnail":{"format":{"@type":"thumbnailFormatJpeg"},
                 "file":{"id":3},"width":320,"height":180}}}
            """);
        change?.Invoke(message);
        media.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = message });
        return media.Snapshot().History.Single().Media;
    }

    void RoundPreview(int thumbnailId, long size)
    {
        Preview(m => m["content"] = new JsonObject
        {
            ["@type"] = "messageVideoNote",
            ["video_note"] = new JsonObject
            {
                ["duration"] = 12,
                ["length"] = 384,
                ["video"] = new JsonObject { ["id"] = 50 },
                ["thumbnail"] = new JsonObject
                {
                    ["format"] = new JsonObject
                    {
                        ["@type"] = "thumbnailFormatJpeg"
                    },
                    ["width"] = 160,
                    ["height"] = 160,
                    ["file"] = new JsonObject
                    {
                        ["id"] = thumbnailId,
                        ["size"] = size
                    }
                }
            }
        });
    }

    Open("chatTypePrivate", 100);
    PlaybackInfo Playback() => media.Snapshot().History.Single().Playback;

    RoundPreview(51, 2048);

    Check(Playback() is
    {
        Kind: PlaybackKind.Round,
        File: 50,
        Thumbnail: 51,
        Duration: 12
    });

    RoundPreview(50, 2048);
    Check(Playback()?.Thumbnail == 0);



    RoundPreview(51, 4194305);
    Check(Playback()?.Thumbnail == 0);


    foreach (var (type, key, file, kind) in new[]
    {
        ("messageVoiceNote", "voice_note", "voice", PlaybackKind.Voice),
        ("messageVideoNote", "video_note", "video", PlaybackKind.Round),
        ("messageAudio", "audio", "audio", PlaybackKind.Audio)
    })
    {
        Preview(m => m["content"] = new JsonObject
        {
            ["@type"] = type,
            [key] = new JsonObject { [file] = new JsonObject { ["id"] = 17 }, ["duration"] = 8, ["length"] = 240 }
        });
        Check(Playback() is { File: 17, Duration: 8 } info && info.Kind == kind &&
            info.Width == (kind == PlaybackKind.Round ? 240 : 0) && info.Width == info.Height);
        media.DownloadPhoto(17, path => Check(path == null));
        Check(queue.Count == 0);
    }
    Check(Preview() is { File: 2, Width: 640, Height: 360, Above: true, Caption: "Caption" });
    Check(Playback() is { Kind: PlaybackKind.Video, File: 4 });
    Check(Preview(m => m["content"]["cover"]["sizes"][1]["photo"]["expected_size"] = 5000000L) is { File: 3 });
    Check(Preview(m =>
    {
        m["content"]["@type"] = "messagePhoto";
        m["content"]["photo"] = m["content"]["cover"].DeepClone();
    }) is { File: 2, Caption: "Caption" });
    Check(Preview(m =>
    {
        m["content"]["cover"] = null;
        m["content"]["video"]["thumbnail"]["format"]["@type"] = "thumbnailFormatMpeg4";
    }) == null);
    Check(Preview(m => m["content"]["has_spoiler"] = true) == null && Playback() == null);
    Check(Preview(m => m["content"]["is_secret"] = true) == null && Playback() == null);
    Check(Preview(m => m["self_destruct_type"] = new JsonObject()) == null);
    Check(Preview(m => m["self_destruct_in"] = 5.0) == null);
    Check(Preview(m => m["auto_delete_in"] = 10.0) == null);
    Check(Preview(m => m["ephemeral_content"] = new JsonObject()) == null);
    Check(Preview(m => m["content"] = JsonNode.Parse("""
        {"@type":"messageDocument","document":{"document":{"id":5},"thumbnail":{"file":{"id":6}}}}
        """)) == null);
    foreach (int file in new[] { 4, 5, 6 }) media.DownloadPhoto(file, path => Check(path == null));
    Check(queue.Count == 0);
    Check(Preview()?.File == 2);
    string Complete(long size, Action beforeCompletion = null)
    {
        string result = "pending";
        media.DownloadPhoto(2, path => result = path);
        var request = queue.Dequeue();
        Check((int)request["file_id"] == 2 && (long)request["limit"] == 4194304);
        beforeCompletion?.Invoke();
        media.Apply(new JsonObject { ["@type"] = "file", ["id"] = 2, ["size"] = size,
            ["@extra"] = request["@extra"].DeepClone(),
            ["local"] = new JsonObject { ["is_downloading_completed"] = true, ["path"] = "fixture" } });
        return result;
    }
    Check(Complete(2048) == "fixture");
    Check(Complete(4194305) == null);
    Check(Complete(2048, () => media.Apply(JsonNode.Parse("""
        {"@type":"updateMessageEphemeralContent","chat_id":100,"message_id":10,"ephemeral_content":{}}
        """).AsObject())) == null);
    Check(media.Snapshot().History.Single().Media == null && Playback() == null);
    Check(Preview()?.File == 2);

    string CompletePlayback(bool error = false, Action beforeCompletion = null)
    {
        string result = "pending";

        media.DownloadPlayback(100, 10, path => result = path);

        var request = queue.Dequeue();

        Check((string)request["@type"] == "downloadFile");
        Check((int)request["file_id"] == 4);
        Check((int)request["limit"] == 0);
        Check((int)request["priority"] == 16);

        beforeCompletion?.Invoke();

        media.Apply(new JsonObject
        {
            ["@type"] = error ? "error" : "file",
            ["@extra"] = request["@extra"].DeepClone(),
            ["id"] = 4,
            ["local"] = new JsonObject
            {
                ["is_downloading_completed"] = true,
                ["path"] = "fixture.mp4"
            }
        });

        return result;
    }

    Check(CompletePlayback() == "fixture.mp4");
    Check(CompletePlayback(error: true) == null);
    Check(CompletePlayback(beforeCompletion: () =>
        Open("chatTypePrivate", 200)) == null);
    Open("chatTypeSecret", 300);
    Check(Preview() == null && Playback() == null && queue.Count == 0);
}

JsonObject Take(string type)
{
    var request = requests.Dequeue();
    Check((string)request["@type"] == type);
    return request;
}

void Page(long cursor, long first, long last)
{
    var request = Take("getChatHistory");
    Check((long)request["from_message_id"] == cursor);
    Check((int)request["limit"] <= 100 && (int)request["limit"] >= last - first + 1);
    var rows = new JsonArray();
    for (long i = last; i >= first; i--) rows.Add(Message(i));
    store.Apply(new JsonObject
    {
        ["@type"] = "messages", ["@extra"] = request["@extra"].DeepClone(), ["messages"] = rows
    });
}

static JsonObject Message(long id) => new()
{
    ["@type"] = "message", ["id"] = id, ["chat_id"] = 100L, ["date"] = 1000000000L,
    ["is_outgoing"] = id > 100, ["content"] = new JsonObject { ["@type"] = "messagePhoto" }
};

static void Check(bool condition)
{
    if (!condition) throw new InvalidOperationException("Unexpected chat store state.");
}

sealed class TestClock : TimeProvider
{
    private DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(1750000000);
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(int seconds) => now = now.AddSeconds(seconds);
}

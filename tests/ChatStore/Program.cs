using System.Text.Json.Nodes;
using Loomgram.Telegram;

var midnight = new DateTime(2026, 1, 2);
if (HistoryDate.Title(midnight, midnight.AddHours(12)) != "Сегодня" ||
    HistoryDate.Title(midnight.AddSeconds(-1), midnight) != "01 января" ||
    HistoryDate.Title(midnight.AddDays(-2), midnight) != "31 декабря 2025")
    throw new Exception("History date boundary");

var requests = new Queue<JsonObject>();
var clock = new TestClock();
{
    var sent = new List<JsonObject>();
    var timer = new TestClock();
    timer.AdvanceMilliseconds(900);
    var group = new ChatStore(sent.Add, timer);
    group.Apply(JsonNode.Parse("""
        {"@type":"updateNewChat","chat":{"id":80,"type":{"@type":"chatTypeSupergroup","supergroup_id":22,"is_channel":false},
         "permissions":{"can_send_photos":true},"title":"Group","unread_count":0,
         "positions":[{"list":{"@type":"chatListMain"},"order":"12345"}]}}
        """).AsObject());
    group.Start();
    group.SelectChat(80);
    var info = sent.Single(x => (string)x["@type"] == "getSupergroupFullInfo");
    group.Apply(new JsonObject { ["@type"] = "supergroupFullInfo", ["@extra"] = info["@extra"].DeepClone(),
        ["slow_mode_delay_expires_in"] = 2.5, ["member_count"] = 21 });
    Check(group.Snapshot().Chats.Single() is { Slow: true, Status: "21 участник" });
    group.SendAttachment(80, "", 0, "photo", @"C:\fixture\photo.jpg", ok => Check(!ok));
    Check(!sent.Any(x => (string)x["@type"] == "sendMessage"));
    // 2.1 s into the 2.5 s delay: the fractional deadline has not passed yet.
    timer.AdvanceMilliseconds(2100);
    group.Tick();
    Check(group.Snapshot().Chats.Single().Slow);
    group.SendAttachment(80, "", 0, "photo", @"C:\fixture\photo.jpg", ok => Check(!ok));
    Check(!sent.Any(x => (string)x["@type"] == "sendMessage"));
    // First tick at the deadline refreshes the snapshot.
    timer.AdvanceMilliseconds(400);
    group.Tick();
    Check(group.Dirty && !group.Snapshot().Chats.Single().Slow);
    group.Apply(JsonNode.Parse("""
        {"@type":"updateSupergroupFullInfo","supergroup_id":22,"supergroup_full_info":{"slow_mode_delay_expires_in":1}}
        """).AsObject());
    Check(group.Snapshot().Chats.Single().Slow);
    timer.Advance(1);
    group.Tick();
    Check(group.Dirty && !group.Snapshot().Chats.Single().Slow);
    // A zero delay and an unrelated group's delay do not slow this chat.
    group.Apply(JsonNode.Parse("""
        {"@type":"updateSupergroupFullInfo","supergroup_id":22,"supergroup_full_info":{"slow_mode_delay_expires_in":0}}
        """).AsObject());
    Check(!group.Snapshot().Chats.Single().Slow);
    group.Apply(JsonNode.Parse("""
        {"@type":"updateSupergroupFullInfo","supergroup_id":99,"supergroup_full_info":{"slow_mode_delay_expires_in":5}}
        """).AsObject());
    Check(!group.Snapshot().Chats.Single().Slow);
}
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
void TestAttachment(string kind, string type, string mediaType, string caption = "Caption",
    int width = 1280, int height = 720)
{
    result = null;
    store.SendAttachment(100, caption, 99, kind, @"C:\fixture\sample", ok => result = ok, width, height);
    var outgoing = Take("sendMessage");
    var content = outgoing["input_message_content"];
    Check((long)outgoing["reply_to"]["message_id"] == 99);
    Check((string)content["@type"] == type && (string)content[kind]["@type"] == mediaType);
    Check(content["width"] == null && content["height"] == null);
    if ((kind == "photo" || kind == "video") && width > 0 && height > 0)
        Check((int)content[kind]["width"] == width && (int)content[kind]["height"] == height);
    else
        Check(content[kind]["width"] == null && content[kind]["height"] == null);
    var file = content[kind][kind];
    Check((string)file["@type"] == "inputFileLocal" && (string)file["path"] == @"C:\fixture\sample");
    Check((string)content["caption"]["text"] == caption);
    store.SendAttachment(100, "", 0, kind, @"C:\fixture\sample", ok => Check(!ok));
    Check(requests.Count == 0);
    store.Apply(new JsonObject { ["@type"] = "error", ["@extra"] = outgoing["@extra"].DeepClone() });
    Check(result == false);
}
TestAttachment("photo", "inputMessagePhoto", "inputPhoto", "");
TestAttachment("photo", "inputMessagePhoto", "inputPhoto");
TestAttachment("photo", "inputMessagePhoto", "inputPhoto", width: 0);
void RejectCaption(string caption)
{
    bool? accepted = null;
    store.SendAttachment(100, caption, 0, "photo", @"C:\fixture\sample", ok => accepted = ok);
    Check(accepted == false && requests.Count == 0);
}
string defaultCaption = new string('a', 1023) + "📷";
TestAttachment("photo", "inputMessagePhoto", "inputPhoto", defaultCaption);
RejectCaption(defaultCaption + "a");
Apply("""{"@type":"updateOption","name":"message_caption_length_max","value":{"@type":"optionValueInteger","value":"3"}}""");
TestAttachment("photo", "inputMessagePhoto", "inputPhoto", "abc");
TestAttachment("photo", "inputMessagePhoto", "inputPhoto", "a📷b");
RejectCaption("abcd");
RejectCaption("a📷bc");
Apply("""{"@type":"updateOption","name":"message_caption_length_max","value":{"@type":"optionValueInteger","value":2048}}""");
TestAttachment("photo", "inputMessagePhoto", "inputPhoto", new string('a', 2048));
RejectCaption(new string('a', 2049));
Apply("""{"@type":"updateOption","name":"message_caption_length_max","value":{"@type":"optionValueEmpty"}}""");
RejectCaption(new string('a', 1025));
var upload = new OutgoingPhoto(7, 1280, 720, 4096);
Check(upload.Progress == 0 && (upload with { Uploaded = 1024 }).Progress == 0.25);
Check((upload with { Size = 0 }).Progress == 0 && (upload with { Uploaded = 5000 }).Progress == 1);
long temporaryId = 200;
foreach (string mode in new[] { "normal", "spoiler", "secret", "timer", "incoming" })
{
    result = null;
    store.SendAttachment(100, "", 0, "photo", @"C:\fixture\photo.png", ok => result = ok,
        upload.Width, upload.Height, upload);
    var pendingPhoto = Message(temporaryId);
    pendingPhoto["@extra"] = Take("sendMessage")["@extra"].DeepClone();
    pendingPhoto["sending_state"] = new JsonObject { ["@type"] = "messageSendingStatePending" };
    if (mode == "spoiler") pendingPhoto["content"]["has_spoiler"] = true;
    if (mode == "secret") pendingPhoto["content"]["is_secret"] = true;
    if (mode == "timer") pendingPhoto["auto_delete_in"] = 30.0;
    if (mode == "incoming") pendingPhoto["is_outgoing"] = false;
    store.Apply(pendingPhoto);
    var stagedPhoto = store.Snapshot().History.Single(m => m.Id == temporaryId);
    Check(result == null && stagedPhoto.Upload == (mode == "normal" ? upload : null));
    store.Apply(new JsonObject
    {
        ["@type"] = "updateMessageSendSucceeded", ["message"] = Message(temporaryId + 1),
        ["old_message_id"] = temporaryId
    });
    Check(result == true && store.Snapshot().History.All(m => m.Upload == null && m.Id != temporaryId));
    temporaryId += 2;
}
foreach (string mode in new[] { "hide", "replace", "changedId", "spoiler", "finish", "delete", "ambiguous" })
{
    result = null;
    store.SendAttachment(100, "Caption", 0, "photo", @"C:\fixture\photo.png", ok => result = ok,
        upload.Width, upload.Height, upload);
    var pendingPhoto = Message(temporaryId);
    pendingPhoto["@extra"] = Take("sendMessage")["@extra"].DeepClone();
    pendingPhoto["sending_state"] = new JsonObject { ["@type"] = "messageSendingStatePending" };
    pendingPhoto["content"]["photo"] = JsonNode.Parse("""
        {"sizes":[{"width":1280,"height":720,"photo":{"id":75,"size":2048,"remote":{"uploaded_size":512}}},
                  {"width":80,"height":45,"photo":{"id":74,"size":100}}]}
        """);
    store.Apply(pendingPhoto);
    OutgoingPhoto Current() => store.Snapshot().ActiveUpload;
    var beforeTransfer = store.Snapshot();
    Check(Current() is { FileId: 75, Size: 2048, Uploaded: 512, Progress: 0.25 });
    Apply("""{"@type":"updateFile","file":{"id":74,"remote":{"uploaded_size":100}}}""");
    Check(!store.Dirty);
    Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"uploaded_size":1536}}}""");
    Check(store.Dirty && Current() is { Uploaded: 1536, Progress: 0.75 });
    Check(ReferenceEquals(beforeTransfer.History, store.Snapshot().History));
    Check(beforeTransfer.ActiveUpload.Uploaded == 512 && beforeTransfer.History.Single(m => m.Id == temporaryId).Upload.Uploaded == 512);
    Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"uploaded_size":1024}}}""");
    Check(!store.Dirty);
    pendingPhoto.Remove("@extra");
    var originalPending = pendingPhoto.DeepClone();
    void Repeat() => store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = pendingPhoto.DeepClone() });
    Repeat();
    Check(Current() is { Token: 7, Uploaded: 1536, Caption: "Caption" });
    Check(Current().ToString() == nameof(OutgoingPhoto));
    switch (mode)
    {
        case "hide":
            store.Apply(new JsonObject { ["@type"] = "updateMessageEphemeralContent", ["chat_id"] = 100L,
                ["message_id"] = temporaryId, ["ephemeral_content"] = new JsonObject() });
            break;
        case "replace":
            store.Apply(new JsonObject { ["@type"] = "updateMessageContent", ["chat_id"] = 100L,
                ["message_id"] = temporaryId, ["new_content"] = new JsonObject { ["@type"] = "messageExpiredPhoto" } });
            break;
        case "changedId":
            pendingPhoto["content"]["photo"]["sizes"][0]["photo"]["id"] = 81;
            Repeat();
            break;
        case "ambiguous":
            pendingPhoto["content"]["photo"]["sizes"].AsArray().Add(JsonNode.Parse(
                """{"width":1280,"height":720,"photo":{"id":81}}"""));
            Repeat();
            break;
        case "spoiler":
            pendingPhoto["content"]["has_spoiler"] = true;
            Repeat();
            break;
        case "finish":
            Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"is_uploading_completed":true}}}""");
            Check(Current() is { Progress: 1 } && result == null);
            break;
        case "delete":
            store.Apply(new JsonObject { ["@type"] = "updateDeleteMessages", ["chat_id"] = 100L,
                ["message_ids"] = new JsonArray(temporaryId) });
            break;
    }
    if (mode is not ("finish" or "delete"))
    {
        Check(Current() == null);
        var invalidated = store.Snapshot().History;
        store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = originalPending.DeepClone() });
        Check(ReferenceEquals(invalidated, store.Snapshot().History));
        Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"uploaded_size":2048}}}""");
        Check(!store.Dirty && Current() == null);
    }
    if (mode != "delete")
        store.Apply(new JsonObject { ["@type"] = mode == "finish" ? "updateMessageSendSucceeded" : "updateMessageSendFailed",
            ["message"] = Message(temporaryId + 1), ["old_message_id"] = temporaryId });
    Check(result == (mode == "finish") && store.Snapshot().History.All(m => m.Upload == null && m.Id != temporaryId));
    var finished = store.Snapshot().History;
    store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = originalPending });
    Check(ReferenceEquals(finished, store.Snapshot().History));
    Check(Current() == null);
    temporaryId += 2;
}
foreach (var (sizes, expected) in new (string, int?)[]
{
    ("""[{"type":"t","width":1500,"height":1200,"photo":{"id":71}},{"type":"i","photo":{"id":72}}]""", 72),
    ("""[{"type":"i","photo":{"id":72}},{"type":"x","width":1280,"height":720,"photo":{"id":73}}]""", 72),
    ("""[{"type":"x","width":1280,"height":720,"photo":{"id":73}},{"type":"y","width":1600,"height":900,"photo":{"id":74}}]""", 73),
    ("""[{"type":"i","photo":{"id":72}},{"type":"i","photo":{"id":75}}]""", null),
    ("""[{"type":"t","width":80,"height":45,"photo":{"id":71}}]""", 0)
})
{
    store.SendAttachment(100, "", 0, "photo", @"C:\fixture\photo.png", ok => Check(!ok), upload.Width, upload.Height, upload);
    var pending = Message(temporaryId);
    pending["@extra"] = Take("sendMessage")["@extra"].DeepClone();
    pending["sending_state"] = new JsonObject { ["@type"] = "messageSendingStatePending" };
    pending["content"]["photo"] = new JsonObject { ["sizes"] = JsonNode.Parse(sizes) };
    store.Apply(pending);
    Check(store.Snapshot().ActiveUpload?.FileId == expected);
    store.Apply(new JsonObject { ["@type"] = "updateDeleteMessages", ["chat_id"] = 100L,
        ["message_ids"] = new JsonArray(temporaryId) });
    Check(store.Snapshot().ActiveUpload == null);
    temporaryId += 2;
}
foreach (string mode in new[] { "hide", "replace", "delete", "success", "failure", "otherChat", "otherId", "spoiler",
    "differentFile", "sameFile", "fileFirst", "fileAfterMessage", "fileComplete", "unrelatedFile", "overflow", "retained" })
{
    result = null;
    int calls = 0;
    store.SendAttachment(100, "Caption", 0, "photo", @"C:\fixture\photo.png", ok => { calls++; result = ok; },
        upload.Width, upload.Height, upload);
    var pendingPhoto = Message(temporaryId);
    pendingPhoto["sending_state"] = new JsonObject { ["@type"] = "messageSendingStatePending" };
    pendingPhoto["content"]["photo"] = JsonNode.Parse("""
        {"sizes":[{"width":1280,"height":720,"photo":{"id":75,"size":2048,"remote":{"uploaded_size":512}}}]}
        """);
    var early = pendingPhoto.DeepClone();
    if (mode == "spoiler") early["content"]["has_spoiler"] = true;
    if (mode == "differentFile") early["content"]["photo"]["sizes"][0]["photo"]["id"] = 81;
    if (mode == "sameFile") early["content"]["photo"]["sizes"][0]["photo"]["remote"]["uploaded_size"] = 1024L;
    if (mode is "fileFirst" or "retained")
        Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"uploaded_size":1536}}}""");
    if (mode is "overflow" or "retained")
    {
        for (int fileId = 100; fileId < 140; fileId++)
            store.Apply(new JsonObject { ["@type"] = "updateFile", ["file"] = new JsonObject {
                ["id"] = fileId, ["remote"] = new JsonObject { ["uploaded_size"] = 2048L } } });
        Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"uploaded_size":1800}}}""");
    }
    store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = early });
    Check(store.Snapshot().History.Single(m => m.Id == temporaryId).Upload == null);
    if (mode is "fileAfterMessage" or "hide" or "differentFile")
        Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"uploaded_size":1536}}}""");
    if (mode == "fileComplete")
        Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"is_uploading_completed":true}}}""");
    if (mode == "unrelatedFile")
        Apply("""{"@type":"updateFile","file":{"id":74,"remote":{"uploaded_size":1600}}}""");
    Apply("""{"@type":"updateFile","file":{"id":75,"remote":{"uploaded_size":100}}}""");
    Check(!store.Dirty && store.Snapshot().ActiveUpload == null);
    switch (mode)
    {
        case "hide" or "otherChat" or "otherId":
            store.Apply(new JsonObject { ["@type"] = "updateMessageEphemeralContent",
                ["chat_id"] = mode == "otherChat" ? 101L : 100L,
                ["message_id"] = mode == "otherId" ? temporaryId + 10 : temporaryId,
                ["ephemeral_content"] = new JsonObject() });
            break;
        case "replace":
            store.Apply(new JsonObject { ["@type"] = "updateMessageContent", ["chat_id"] = 100L,
                ["message_id"] = temporaryId, ["new_content"] = new JsonObject { ["@type"] = "messageExpiredPhoto" } });
            break;
        case "delete":
            store.Apply(new JsonObject { ["@type"] = "updateDeleteMessages", ["chat_id"] = 100L,
                ["message_ids"] = new JsonArray(temporaryId) });
            break;
        case "success" or "failure":
            store.Apply(new JsonObject { ["@type"] = mode == "success" ? "updateMessageSendSucceeded" : "updateMessageSendFailed",
                ["message"] = Message(temporaryId + 1), ["old_message_id"] = temporaryId });
            break;
    }
    Check(calls == 0);
    pendingPhoto["@extra"] = Take("sendMessage")["@extra"].DeepClone();
    store.Apply(pendingPhoto);
    var row = store.Snapshot().History.SingleOrDefault(m => m.Id == temporaryId);
    if (mode is "delete" or "success" or "failure")
    {
        Check(calls == 1 && result == (mode == "success") && row == null);
        pendingPhoto.Remove("@extra");
        store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = pendingPhoto });
        Check(store.Snapshot().History.All(m => m.Id != temporaryId) && calls == 1);
    }
    else
    {
        Check(calls == 0 && row != null);
        if (mode is "otherChat" or "otherId" or "sameFile" or "fileFirst" or "fileAfterMessage" or "fileComplete" or "unrelatedFile" or "overflow" or "retained")
        {
            long expected = mode switch
            {
                "fileFirst" or "fileAfterMessage" => 1536,
                "sameFile" => 1024,
                "fileComplete" => 2048,
                "retained" => 1800,
                _ => 512
            };
            Check(row.Upload is { Token: 7, FileId: 75 } && row.Upload.Uploaded == expected);
        }
        else
            Check(row.Upload == null && (mode == "differentFile" ? row.Media?.File == 81 : row.Media == null));
        if (mode == "hide") Check(!row.AllowsStill);
        store.Apply(new JsonObject { ["@type"] = "updateMessageSendFailed", ["message"] = Message(temporaryId + 1),
            ["old_message_id"] = temporaryId });
        Check(calls == 1 && result == false);
    }
    temporaryId += 2;
}
store.SendAttachment(101, "", 0, "photo", @"C:\fixture\sample", ok => Check(!ok));
store.SendAttachment(100, "", 0, "document", @"C:\fixture\sample", ok => Check(!ok));
store.SendAttachment(100, "", 0, "photo", "relative", ok => Check(!ok));
store.SendAttachment(100, new string('a', 1025), 0, "photo", @"C:\fixture\sample", ok => Check(!ok));
Check(requests.Count == 0);
store.Apply(JsonNode.Parse("""
    {"@type":"updateChatPermissions","chat_id":100,"permissions":{
        "can_send_basic_messages":false,"can_send_videos":true,"can_send_documents":true}}
    """).AsObject());
Check(store.Snapshot().Chats.Single().Attachments is
    { Photos: false, Videos: true, Documents: true, Audio: false, Any: true });
store.SendText(100, "Blocked", 0, ok => Check(!ok));
TestAttachment("video", "inputMessageVideo", "inputVideo");
TestAttachment("video", "inputMessageVideo", "inputVideo", height: 0);
TestAttachment("document", "inputMessageDocument", "inputDocument");
Check(requests.Count == 0);
Apply("""{"@type":"updateChatPermissions","chat_id":100,"permissions":{"can_send_audios":true}}""");
TestAttachment("audio", "inputMessageAudio", "inputAudio");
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
CheckReactions();
CheckDelayedVoice();
CheckMessageActions();
CheckMemberCounts();
CheckLocalDates();
CheckLongHistory();
Console.WriteLine("History, sending, activity, contacts, search, markers, calls, drafts, media and archive passed.");

static void OpenFixture(ChatStore store, long id)
{
    var chat = JsonNode.Parse("""
        {"title":"Fixture","type":{"@type":"chatTypePrivate"},"unread_count":0,
         "positions":[{"list":{"@type":"chatListMain"},"order":"12345"}]}
        """);
    chat["id"] = id;
    store.Apply(new JsonObject { ["@type"] = "updateNewChat", ["chat"] = chat });
    store.SelectChat(id);
    Check(store.Snapshot().Chat == id);
}

static void CheckReactions()
{
    long ticket = 0;
    var store = new ChatStore(request =>
    {
        if ((string)request["@type"] == "getChatHistory") ticket = (long)request["@extra"];
    });
    store.Start();
    OpenFixture(store, 100);
    var message = Message(10);
    message["interaction_info"] = JsonNode.Parse("""
        {"reactions":{"reactions":[
          {"type":{"@type":"reactionTypeEmoji","emoji":"👍"},"total_count":3,"is_chosen":true},
          {"type":{"@type":"reactionTypeEmoji","emoji":"❤️"},"total_count":7},
          {"type":{"@type":"reactionTypeCustomEmoji","emoji":"👍"},"total_count":12},
          {"type":{"@type":"reactionTypePaid"},"total_count":4},
          {"type":{"@type":"unknown","emoji":"❤️"},"total_count":1}
        ]}}
        """);
    store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = message });
    var first = store.Snapshot().History.Single();
    Check(first.Reactions is [("👍", 3, true), ("❤️", 7, false)]);
    void Update(long chat, string summary) => store.Apply(new JsonObject
    {
        ["@type"] = "updateMessageInteractionInfo", ["chat_id"] = chat, ["message_id"] = 10L,
        ["interaction_info"] = new JsonObject { ["reactions"] = JsonNode.Parse(summary) }
    });
    const string changed = """
        {"reactions":[{"type":{"@type":"reactionTypeEmoji","emoji":"👍"},"total_count":2,"is_chosen":false}]}
        """;
    Update(200, changed);
    Check(!store.Dirty);
    Update(100, changed);
    Check(store.Dirty);
    var second = store.Snapshot().History;
    Check(second.Single().Reactions is [("👍", 2, false)]);
    Check(first.Reactions is [("👍", 3, true), ("❤️", 7, false)]);
    Update(100, changed);
    Check(!store.Dirty && ReferenceEquals(second, store.Snapshot().History));
    Update(100, """{"reactions":[]}""");
    Check(store.Snapshot().History.Single().Reactions.Length == 0);
    Update(100, changed);
    Update(100, """{"are_tags":true,"reactions":[{"type":{"@type":"reactionTypeEmoji","emoji":"👍"},"total_count":1}]}""");
    Check(store.Snapshot().History.Single().Reactions.Length == 0);
    store.Apply(JsonNode.Parse("""
        {"@type":"updateDeleteMessages","chat_id":100,"message_ids":[10],"is_permanent":true}
        """).AsObject());
    Update(100, changed);
    Check(store.Snapshot().History.Length == 0);

    void Page(params long[] ids)
    {
        var rows = new JsonArray();
        foreach (long id in ids)
        {
            var old = Message(id);
            old["interaction_info"] = message["interaction_info"].DeepClone();
            rows.Add(old);
        }
        store.Apply(new JsonObject { ["@type"] = "messages", ["@extra"] = ticket, ["messages"] = rows });
    }
    Page(10, 9);
    Check(store.Snapshot().History is [{ Id: 9 }]);
    void Early(long id, string summary) => store.Apply(new JsonObject
    {
        ["@type"] = "updateMessageInteractionInfo", ["chat_id"] = 100L, ["message_id"] = id,
        ["interaction_info"] = new JsonObject { ["reactions"] = JsonNode.Parse(summary) }
    });
    Early(8, changed);
    Early(7, changed);
    Early(7, """{"reactions":[]}""");
    Page(9, 8, 7);
    var loaded = store.Snapshot().History;
    Check(loaded.Single(m => m.Id == 8).Reactions is [("👍", 2, false)]);
    Check(loaded.Single(m => m.Id == 7).Reactions.Length == 0);
    Early(6, changed);
    OpenFixture(store, 200);
    OpenFixture(store, 100);
    Page(10, 6);
    Check(store.Snapshot().History.All(m => m.Reactions.Length == 2) && store.Snapshot().History.Length == 2);
}

static void CheckDelayedVoice()
{
    var sent = new List<JsonObject>();
    var store = new ChatStore(sent.Add);
    store.Start();
    OpenFixture(store, 100);
    long ticket = (long)sent.Single(r => (string)r["@type"] == "getChatHistory")["@extra"];
    JsonObject Voice(int file) => new()
    {
        ["@type"] = "messageVoiceNote",
        ["voice_note"] = new JsonObject { ["voice"] = new JsonObject { ["id"] = file }, ["duration"] = 2 }
    };
    void Hide(long id, long chat = 100) => store.Apply(new JsonObject
    {
        ["@type"] = "updateMessageEphemeralContent", ["chat_id"] = chat,
        ["message_id"] = id, ["ephemeral_content"] = new JsonObject()
    });
    void Replace(long id, int file) => store.Apply(new JsonObject
    {
        ["@type"] = "updateMessageContent", ["chat_id"] = 100L, ["message_id"] = id,
        ["new_content"] = Voice(file)
    });
    Hide(10);
    Replace(10, 31);
    Replace(9, 32);
    Replace(9, 33);
    Hide(8, 200);
    store.Apply(JsonNode.Parse("""
        {"@type":"updateMessageEdited","chat_id":100,"message_id":9,"edit_date":1000}
        """).AsObject());
    store.Apply(JsonNode.Parse("""
        {"@type":"updateMessageInteractionInfo","chat_id":100,"message_id":9,
         "interaction_info":{"reactions":{"reactions":[{"type":{"@type":"reactionTypeEmoji","emoji":"👍"},"total_count":2}]}}}
        """).AsObject());
    store.Apply(JsonNode.Parse("""
        {"@type":"updateDeleteMessages","chat_id":100,"message_ids":[7],"is_permanent":true}
        """).AsObject());
    Replace(7, 34);
    var rows = new JsonArray();
    foreach (long id in new long[] { 10, 9, 8, 7 })
    {
        var old = Message(id);
        old["content"] = Voice(17);
        rows.Add(old);
    }
    store.Apply(new JsonObject { ["@type"] = "messages", ["@extra"] = ticket, ["messages"] = rows });
    var history = store.Snapshot().History;
    Check(history.Length == 3 && history.Single(m => m.Id == 10) is { Playback: null, AllowsStill: false });
    var updated = history.Single(m => m.Id == 9);
    Check(updated is { Edited: true, Playback.File: 33, Reactions: [("👍", 2, false)] });
    Check(history.Single(m => m.Id == 8).Playback.File == 17);
    sent.Clear();
    store.DownloadPlayback(100, 9, updated.Playback, _ => { });
    Check((int)sent.Single()["file_id"] == 33);
}

static void CheckMessageActions()
{
    var queue = new Queue<JsonObject>();
    var store = new ChatStore(queue.Enqueue);
    store.Start();
    void Open(long chat)
    {
        OpenFixture(store, chat);
        queue.Clear();
        foreach (long id in new long[] { 10, 11 })
        {
            var message = Message(id);
            message["chat_id"] = chat;
            store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = message });
        }
        Check(store.Snapshot().Actions == null && queue.Count == 0);
    }
    long Select(long chat, long id)
    {
        store.SelectMessage(chat, id);
        Check(store.Snapshot().Actions == null && queue.Count == 1);
        var request = queue.Dequeue();
        Check((string)request["@type"] == "getMessageProperties" &&
            (long)request["chat_id"] == chat && (long)request["message_id"] == id);
        return (long)request["@extra"];
    }
    void Reply(long ticket, bool shared = false) => store.Apply(new JsonObject
    {
        ["@type"] = "messageProperties", ["@extra"] = ticket,
        ["can_be_copied"] = true, ["can_be_edited"] = false,
        ["can_be_deleted_only_for_self"] = !shared, ["can_be_deleted_for_all_users"] = shared
    });

    Open(100);
    store.SelectMessage(100, 999);
    Check(queue.Count == 0);
    long first = Select(100, 10);
    long other = Select(100, 11);
    long latest = Select(100, 10);
    Reply(first);
    Check(store.Snapshot().Actions == null);
    Reply(latest, true);
    Check(store.Dirty);
    var granted = store.Snapshot().Actions;
    Check(granted is { Chat: 100, Message: 10, CanCopy: true, CanEdit: false, CanSave: false,
        CanReply: false, CanDeleteForSelf: false, CanDeleteForAll: true } && granted.Generation == latest);
    Reply(other);
    Check(store.Snapshot().Actions == granted);
    long pending = Select(100, 10);
    Open(200);
    long current = Select(200, 10);
    Reply(pending, true);
    Check(store.Snapshot().Actions == null);
    Reply(current);
    Check(store.Snapshot().Actions is { Chat: 200, CanDeleteForSelf: true, CanDeleteForAll: false });
    store.SelectMessage(200, 0);
    Check(store.Dirty && store.Snapshot().Actions == null && queue.Count == 0);
    long failed = Select(200, 10);
    store.Apply(new JsonObject { ["@type"] = "error", ["@extra"] = failed });
    Reply(failed);
    Check(store.Snapshot().Actions == null);
    long deleted = Select(200, 10);
    store.Apply(JsonNode.Parse("""
        {"@type":"updateDeleteMessages","chat_id":200,"message_ids":[10],"is_permanent":true}
        """).AsObject());
    Reply(deleted);
    Check(store.Snapshot().Actions == null);
    long edited = Select(200, 11);
    Reply(edited);
    store.Apply(JsonNode.Parse("""
        {"@type":"updateMessageEdited","chat_id":200,"message_id":11,"edit_date":1000}
        """).AsObject());
    Check(store.Snapshot().Actions == null);

    void Protect(long chat, bool enabled) => store.Apply(new JsonObject
    {
        ["@type"] = "updateChatHasProtectedContent", ["chat_id"] = chat,
        ["has_protected_content"] = enabled
    });
    void Grant(long ticket, string protection = null)
    {
        var properties = new JsonObject
        {
            ["@type"] = "messageProperties", ["@extra"] = ticket,
            ["can_be_copied"] = true, ["can_be_saved"] = true, ["can_be_replied"] = true
        };
        if (protection != null) properties[protection] = true;
        store.Apply(properties);
    }
    long beforeProtection = Select(200, 11);
    Protect(200, true);
    Grant(beforeProtection);
    Check(store.Snapshot().Actions == null);
    Grant(Select(200, 11));
    Check(store.Snapshot().Actions is { CanCopy: false, CanSave: false, CanReply: true });
    Protect(200, false);
    Check(store.Snapshot().Actions == null);
    Grant(Select(200, 11));
    Protect(100, true);
    Check(store.Snapshot().Actions is { CanCopy: true, CanSave: true });
    foreach (string flag in new[] { "has_protected_content_by_current_user", "has_protected_content_by_other_user" })
    {
        Grant(Select(200, 11), flag);
        Check(store.Snapshot().Actions is { CanSave: false, CanReply: true });
    }
    var restricted = Message(12);
    restricted["chat_id"] = 200L;
    restricted["can_be_saved"] = false;
    store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = restricted });
    Grant(Select(200, 12));
    Check(store.Snapshot().Actions is { CanSave: false, CanReply: true });
    OpenFixture(store, 200);
    Check(store.Snapshot().Actions == null);
}

static void CheckMemberCounts()
{
    var timer = new TestClock();
    var sent = new List<JsonObject>();
    var store = new ChatStore(sent.Add, timer);
    void Apply(string json) => store.Apply(JsonNode.Parse(json).AsObject());
    string Status(long id) => store.Snapshot().Chats.Single(c => c.Id == id).Status;
    void Add(long id, string type)
    {
        var chat = JsonNode.Parse("""
            {"title":"Fixture","unread_count":0,"positions":[{"list":{"@type":"chatListMain"},"order":"1"}]}
            """);
        chat["id"] = id;
        chat["type"] = JsonNode.Parse(type);
        store.Apply(new JsonObject { ["@type"] = "updateNewChat", ["chat"] = chat });
    }
    store.Start();
    Apply("""{"@type":"updateBasicGroup","basic_group":{"id":7,"member_count":12}}""");
    Add(-1, """{"@type":"chatTypeBasicGroup","basic_group_id":7}""");
    Add(-2, """{"@type":"chatTypeSupergroup","supergroup_id":7,"is_channel":false}""");
    Add(-3, """{"@type":"chatTypeSupergroup","supergroup_id":8,"is_channel":true}""");
    Add(7, """{"@type":"chatTypePrivate","user_id":7}""");
    Check(Status(-1) == "12 участников" && Status(-2) == "");
    store.SelectChat(-2);
    var request = sent.Single(x => (string)x["@type"] == "getSupergroupFullInfo");
    Apply("""{"@type":"updateSupergroup","supergroup":{"id":7,"member_count":22}}""");
    Check(store.Dirty && Status(-2) == "22 участника");
    Apply("""{"@type":"updateChatAction","chat_id":-2,"sender_id":{"user_id":9},"action":{"@type":"chatActionTyping"}}""");
    Apply("""{"@type":"updateSupergroupFullInfo","supergroup_id":7,"supergroup_full_info":{"member_count":111}}""");
    Check(Status(-2) == "печатает…");
    timer.Advance(6);
    store.Tick();
    Check(store.Dirty && Status(-2) == "111 участников");
    store.SelectChat(-1);
    store.Apply(new JsonObject { ["@type"] = "supergroupFullInfo", ["@extra"] = request["@extra"].DeepClone(),
        ["member_count"] = 1 });
    Apply("""{"@type":"updateBasicGroup","basic_group":{"id":7,"member_count":101}}""");
    Apply("""{"@type":"updateSupergroupFullInfo","supergroup_id":8,"supergroup_full_info":{"member_count":55}}""");
    Check(Status(-1) == "101 участник" && Status(-2) == "111 участников");
    Check(Status(-3) == "" && Status(7) == "");
    Apply("""{"@type":"updateBasicGroup","basic_group":{"id":7,"member_count":0}}""");
    Check(Status(-1) == "");

    long Reopen()
    {
        store.SelectChat(-1);
        store.SelectChat(-2);
        return (long)sent.Last(x => (string)x["@type"] == "getSupergroupFullInfo")["@extra"];
    }
    void Full(long ticket, int count, double seconds) => store.Apply(new JsonObject
    {
        ["@type"] = "supergroupFullInfo", ["@extra"] = ticket,
        ["member_count"] = count, ["slow_mode_delay_expires_in"] = seconds
    });
    bool Slow() => store.Snapshot().Chats.Single(c => c.Id == -2).Slow;
    long older = Reopen();
    Apply("""{"@type":"updateSupergroupFullInfo","supergroup_id":7,"supergroup_full_info":{"slow_mode_delay_expires_in":8}}""");
    Full(older, 45, 0);
    Check(Slow() && Status(-2) == "45 участников");
    older = Reopen();
    Apply("""{"@type":"updateSupergroup","supergroup":{"id":7,"member_count":52}}""");
    Full(older, 46, 0);
    Check(!Slow() && Status(-2) == "52 участника");
    older = Reopen();
    long newer = Reopen();
    Full(newer, 61, 0);
    Full(older, 60, 30);
    Check(!Slow() && Status(-2) == "61 участник");
    older = Reopen();
    newer = Reopen();
    Full(older, 70, 20);
    Check(!Slow() && Status(-2) == "61 участник");
    Full(newer, 71, 2);
    Check(Slow() && Status(-2) == "71 участник");
    timer.Advance(3);
    store.Tick();
    Check(store.Dirty && !Slow());

    void UnknownSummary() =>
        Apply("""{"@type":"updateSupergroup","supergroup":{"id":7,"member_count":0,"is_channel":false}}""");
    UnknownSummary();
    Check(Status(-2) == "71 участник");
    Apply("""{"@type":"updateSupergroupFullInfo","supergroup_id":7,"supergroup_full_info":{"member_count":0}}""");
    Check(Status(-2) == "");
    long pending = Reopen();
    UnknownSummary();
    Check(Status(-2) == "");
    Full(pending, 82, 0);
    Check(Status(-2) == "82 участника");
    UnknownSummary();
    Check(Status(-2) == "82 участника");
}

static void CheckLocalDates()
{
    static TimeZoneInfo.TransitionTime Transition(int month) =>
        TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), month, 1);
    var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2026, 1, 1),
        new DateTime(2026, 12, 31), TimeSpan.FromHours(1), Transition(3), Transition(10));
    var zone = TimeZoneInfo.CreateCustomTimeZone("Fixture", TimeSpan.FromHours(-5),
        "Fixture", "Standard", "Summer", [rule]);
    foreach (var (month, offset, hours) in new[] { (1, -5, 24), (3, -5, 23), (10, -4, 25) })
    {
        var start = new DateTimeOffset(2026, month, 1, 0, 0, 0, TimeSpan.FromHours(offset));
        var timer = new TestClock(start.ToUniversalTime(), zone);
        var store = new ChatStore(_ => { }, timer);
        store.Start();
        store.Apply(JsonNode.Parse("""
            {"@type":"updateNewChat","chat":{"id":100,"type":{"@type":"chatTypePrivate","user_id":100},
             "title":"Time","unread_count":0,"positions":[{"list":{"@type":"chatListMain"},"order":"1"}]}}
            """).AsObject());
        store.SelectChat(100);
        store.ShowCalls(true);
        var message = Message(10);
        message["date"] = start.AddSeconds(-1).ToUnixTimeSeconds();
        message["content"] = new JsonObject { ["@type"] = "messageCall" };
        store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = message });
        var user = JsonNode.Parse("""{"@type":"updateUser","user":{"id":100,"status":{"@type":"userStatusOffline"}}}""");
        user["user"]["status"]["was_online"] = checked((int)start.ToUnixTimeSeconds());
        store.Apply(user.AsObject());
        timer.Advance(3600);
        var snapshot = store.Snapshot();
        Check(snapshot.History.Single().Time.EqualsExact(start.AddSeconds(-1)));
        Check(snapshot.Calls.Rows.Single().Time.EqualsExact(start.AddSeconds(-1)));
        Check(snapshot.Chats.Single().Status.Contains("сегодня"));
        timer.Advance((hours - 1) * 3600 - 1);
        store.Tick();
        Check(!store.Dirty);
        timer.Advance(1);
        store.Tick();
        Check(store.Dirty && store.Snapshot().Chats.Single().Status.Contains("вчера"));
    }
}

static void CheckLongHistory()
{
    var queue = new Queue<JsonObject>();
    var store = new ChatStore(queue.Enqueue);
    void Apply(string json) => store.Apply(JsonNode.Parse(json).AsObject());
    Apply("""{"@type":"updateNewChat","chat":{"id":-5,"type":{"@type":"chatTypeBasicGroup"},"permissions":{"can_send_photos":true},"title":"Group","unread_count":0,"positions":[{"list":{"@type":"chatListMain"},"order":"77"}]}}""");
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
    var photo = new OutgoingPhoto(9, 800, 600, 2048);
    store.SendAttachment(-5, "", 0, "photo", @"C:\fixture\pending.png", _ => { }, photo.Width, photo.Height, photo);
    var pending = Message(count + 1);
    pending["chat_id"] = -5L;
    pending["@extra"] = queue.Dequeue()["@extra"].DeepClone();
    pending["sending_state"] = new JsonObject { ["@type"] = "messageSendingStatePending" };
    pending["content"]["photo"] = JsonNode.Parse("""{"sizes":[{"width":800,"height":600,"photo":{"id":78}}]}""");
    store.Apply(pending);
    var initial = store.Snapshot();
    Check(initial.History.Length == count + 1 && initial.ActiveUpload is { Uploaded: 0 });
    start = GC.GetAllocatedBytesForCurrentThread();
    for (long n = 1; n <= 20; n++)
    {
        store.Apply(new JsonObject { ["@type"] = "updateFile", ["file"] = new JsonObject
            { ["id"] = 78, ["remote"] = new JsonObject { ["uploaded_size"] = n * 100 } } });
        var current = store.Snapshot();
        Check(ReferenceEquals(current.History, initial.History) && current.ActiveUpload.Uploaded == n * 100);
    }
    bytes = GC.GetAllocatedBytesForCurrentThread() - start;
    Console.WriteLine($"20 upload updates over {count + 1} messages: {bytes} allocated bytes.");
    Check(initial.ActiveUpload.Uploaded == 0 && initial.History[^1].Upload.Uploaded == 0);
    store.Older(-5, 1);
    var stale = queue.Dequeue();
    Check((string)stale["@type"] == "getChatHistory");
    Apply("""{"@type":"updateDeleteMessages","chat_id":-5,"message_ids":[2081],"is_permanent":true}""");
    Check(store.Snapshot().ActiveUpload == null);
    var afterDelete = store.Snapshot().History;
    pending.Remove("@extra");
    store.Apply(new JsonObject { ["@type"] = "messages", ["@extra"] = stale["@extra"].DeepClone(),
        ["messages"] = new JsonArray(pending.DeepClone()) });
    Check(ReferenceEquals(store.Snapshot().History, afterDelete) && afterDelete.Length == count);
    Apply("""{"@type":"updateUser","user":{"id":11,"first_name":"Updated"}}""");
    Check(store.Snapshot().History[0].Author == "Updated" && first[0].Author == "Original");
    var beforePhoto = store.Snapshot().History;
        Apply("""{"@type":"updateUser","user":{"id":11,"first_name":"Updated","profile_photo":{"small":{"id":777}}}}""");

    var withPhoto = store.Snapshot().History;
    Check(withPhoto[0].AuthorPhoto == 777);
    Check(withPhoto[^1].AuthorPhoto == 777);
    Check(beforePhoto[0].AuthorPhoto == 0);

    Apply("""{"@type":"updateUser","user":{"id":11,"first_name":"Updated"}}""");

    Check(store.Snapshot().History[0].AuthorPhoto == 0);
    Check(withPhoto[0].AuthorPhoto == 777);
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
    var completedFiles = new List<int>();
    media.FileCompleted = completedFiles.Add;
    foreach (var (id, complete) in new[] { (1, false), (0, true), (2, true) })
        media.Apply(new JsonObject { ["@type"] = "updateFile", ["file"] = new JsonObject
        {
            ["id"] = id, ["local"] = new JsonObject { ["is_downloading_completed"] = complete }
        } });
    Check(completedFiles is [2]);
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
    string Complete(long size, Action beforeCompletion = null, int file = 2)
    {
        string result = "pending";
        media.DownloadPhoto(file, path => result = path);
        Check(queue.Count == 1 && result == "pending");
        var request = queue.Dequeue();
        Check((string)request["@type"] == "downloadFile" &&
            (int)request["file_id"] == file && (long)request["limit"] == 4194304);
        beforeCompletion?.Invoke();
        media.Apply(new JsonObject { ["@type"] = "file", ["id"] = file, ["size"] = size,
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

        media.DownloadPlayback(100, 10, Playback(), path => result = path);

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
    Check(CompletePlayback(beforeCompletion: () => Preview()) == null);
    Check(CompletePlayback(beforeCompletion: () =>
        Open("chatTypePrivate", 200)) == null);
    Open("chatTypePrivate", 100);
    PlaybackInfo Voice(bool canSave = true, JsonNode waveform = null)
    {
        Preview(m =>
        {
            m["can_be_saved"] = canSave;
            m["content"] = JsonNode.Parse("""
                {"@type":"messageVoiceNote","voice_note":{"duration":2,"voice":{"id":17}}}
                """);
            m["content"]["voice_note"]["waveform"] = waveform;
        });
        return Playback();
    }
    void DenyPlayback(PlaybackInfo source)
    {
        string value = "pending";
        media.DownloadPlayback(100, 10, source, path => value = path);
        Check(value == null && queue.Count == 0);
    }
    string DownloadVoice(PlaybackInfo source, Action during = null)
    {
        string value = "pending";
        media.DownloadPlayback(100, 10, source, path => value = path);
        var request = queue.Dequeue();
        Check((int)request["file_id"] == 17 && value == "pending");
        during?.Invoke();
        media.Apply(new JsonObject { ["@type"] = "file", ["id"] = 17,
            ["@extra"] = request["@extra"].DeepClone(),
            ["local"] = new JsonObject { ["is_downloading_completed"] = true, ["path"] = "fixture.oga" } });
        return value;
    }
    DenyPlayback(Voice(false));
    var levels = Voice(waveform: "wcfzUx0=").Waveform;
    Check(levels.Maximum == 31 && levels.Samples is [1, 30, 17, 7, 31, 9, 21, 3]);
    var quiet = Voice(waveform: "AAA=").Waveform;
    Check(quiet.Maximum == 0 && quiet.Samples is [0, 0, 0]);
    Check(Voice(waveform: "4Q==").Waveform.Samples is [1]);
    Check(Voice(waveform: Convert.ToBase64String(new byte[1024])).Waveform.Samples.Length == 1638);
    foreach (var invalid in new JsonNode[] { null, "", "!!!", 5, Convert.ToBase64String(new byte[1025]) })
        Check(Voice(waveform: invalid) is { File: 17, Waveform: null });
    Check(levels.Samples is [1, 30, 17, 7, 31, 9, 21, 3] && queue.Count == 0);
    var voice = Voice();
    Check(DownloadVoice(voice) == "fixture.oga");
    Check(DownloadVoice(voice, () => Voice()) == null);
    DenyPlayback(voice);
    void Protect(bool enabled) => media.Apply(new JsonObject { ["@type"] = "updateChatHasProtectedContent",
        ["chat_id"] = 100L, ["has_protected_content"] = enabled });
    Check(DownloadVoice(Voice(), () => Protect(true)) == null);
    DenyPlayback(Playback());
    Protect(false);
    Check(DownloadVoice(Voice(), () => media.Apply(JsonNode.Parse("""
        {"@type":"updateDeleteMessages","chat_id":100,"message_ids":[10],"is_permanent":true}
        """).AsObject())) == null);
    Check(DownloadVoice(Voice(), () => Open("chatTypePrivate", 200)) == null);
    Open("chatTypeSecret", 300);
    Check(Preview() == null && Playback() == null && queue.Count == 0);

    StaticSticker Sticker(Action<JsonNode> change = null)
    {
        Check(Preview(m =>
        {
            m["content"] = JsonNode.Parse("""
                {"@type":"messageSticker","sticker":{"width":512,"height":256,
                 "format":{"@type":"stickerFormatWebp"},"thumbnail":{"file":{"id":71}},
                 "sticker":{"id":70,"size":128}}}
                """);
            change?.Invoke(m);
        }) == null);
        var row = media.Snapshot().History.Single();
        Check(row.Text == "Стикер" && row.Playback == null);
        return row.Sticker;
    }
    Check(Sticker() == null);
    Open("chatTypePrivate", 100);
    foreach (string format in new[] { "stickerFormatWebm", "stickerFormatTgs" })
        Check(Sticker(m => m["content"]["sticker"]["format"]["@type"] = format) == null);
    Check(Sticker(m => m["content"]["sticker"]["sticker"] = null) == null);
    Check(Sticker(m => m["content"]["sticker"]["height"] = 513) == null);
    Check(Sticker(m => m["content"]["sticker"]["sticker"]["expected_size"] = 524289L) == null);
    Check(Sticker(m => m["self_destruct_type"] = new JsonObject()) == null);
    var sticker = Sticker();
    Check(sticker is { File: 70, Width: 512, Height: 256 });
    Denied(70);
    Denied(71);
    string DownloadSticker(Action during = null, long size = 128)
    {
        string result = "pending";
        media.DownloadSticker(100, 10, sticker, path => result = path);
        var request = queue.Dequeue();
        Check((int)request["file_id"] == 70 && (long)request["limit"] == 524288);
        during?.Invoke();
        media.Apply(new JsonObject { ["@type"] = "file", ["id"] = 70, ["size"] = size,
            ["@extra"] = request["@extra"].DeepClone(),
            ["local"] = new JsonObject { ["is_downloading_completed"] = true, ["path"] = "fixture" } });
        return result;
    }
    Check(DownloadSticker() == "fixture");
    Check(DownloadSticker(size: 524289) == null);
    Check(DownloadSticker(() => Sticker()) == null);
    sticker = Sticker();
    Check(DownloadSticker(() => media.Apply(JsonNode.Parse("""
        {"@type":"updateMessageEphemeralContent","chat_id":100,"message_id":10,"ephemeral_content":{}}
        """).AsObject())) == null);
    Check(media.Snapshot().History.Single().Sticker == null);
    sticker = Sticker();
    Check(DownloadSticker(() => Open("chatTypePrivate", 200)) == null);

    void UserPhoto(long user, int file, bool contact = false) => media.Apply(new JsonObject
    {
        ["@type"] = "updateUser", ["user"] = new JsonObject
        {
            ["id"] = user, ["is_contact"] = contact,
            ["profile_photo"] = new JsonObject { ["small"] = new JsonObject { ["id"] = file } }
        }
    });
    void Incoming(long id)
    {
        var message = Message(id);
        message["chat_id"] = -5L;
        message["sender_id"] = new JsonObject { ["user_id"] = 11L };
        media.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = message });
    }
    void Denied(int file)
    {
        string result = "pending";
        media.DownloadPhoto(file, path => result = path);
        Check(result == null && queue.Count == 0);
    }

    Open("chatTypeBasicGroup", -5);
    UserPhoto(11, 777);
    UserPhoto(12, 888);
    Incoming(1);
    Check(media.Snapshot().History.Single().AuthorPhoto == 777);
    Denied(888);
    Check(Complete(2048, file: 777) == "fixture");
    Check(Complete(2048, () => UserPhoto(11, 778), 777) == null);
    Denied(777);
    Incoming(2);
    void Delete(long id) => media.Apply(new JsonObject
    {
        ["@type"] = "updateDeleteMessages", ["chat_id"] = -5L,
        ["message_ids"] = new JsonArray(id), ["is_permanent"] = true
    });
    Check(Complete(2048, () => Delete(1), 778) == "fixture");
    Check(Complete(2048, () => Delete(2), 778) == null);
    Denied(778);
    Incoming(3);
    Check(Complete(2048, () => Open("chatTypePrivate", 100), 778) == null);
    Denied(778);
    UserPhoto(12, 888, contact: true);
    Check(Complete(2048, file: 888) == "fixture");
    media.Apply(JsonNode.Parse("""{"@type":"updateOption","name":"my_id","value":{"value":"13"}}""").AsObject());
    UserPhoto(13, 999);
    Check(Complete(2048, file: 999) == "fixture");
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

sealed class TestClock(DateTimeOffset? start = null, TimeZoneInfo zone = null) : TimeProvider
{
    private DateTimeOffset now = start ?? DateTimeOffset.FromUnixTimeSeconds(1750000000);
    public override TimeZoneInfo LocalTimeZone => zone ?? base.LocalTimeZone;
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(int seconds) => now = now.AddSeconds(seconds);
    public void AdvanceMilliseconds(int milliseconds) => now = now.AddMilliseconds(milliseconds);
}

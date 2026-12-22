using System.Text.Json.Nodes;
using Loomgram.Telegram;

var requests = new Queue<JsonObject>();
var clock = new TestClock();
var store = new ChatStore(requests.Enqueue, clock);
store.Apply(JsonNode.Parse("""
    {"@type":"updateNewChat","chat":{"id":100,"type":{"@type":"chatTypePrivate","user_id":100},
     "permissions":{"can_send_basic_messages":true},"title":"Fixture","unread_count":1,
     "positions":[{"list":{"@type":"chatListMain"},"order":"12345"}]}}
    """).AsObject());
store.Start();
Take("loadChats");
store.SelectChat(100);
Take("openChat");
store.Apply(new JsonObject { ["@type"] = "updateNewMessage", ["message"] = Message(100) });
Page(0, 100, 100);
Page(100, 51, 100);
Page(51, 1, 51);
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
bool? result = null;
store.SendText(100, "Hello", 99, ok => result = ok);
var request = Take("sendMessage");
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
    {"@type":"updateChatPermissions","chat_id":100,"permissions":{"can_send_basic_messages":false}}
    """).AsObject());
store.SendText(100, "Blocked", 0, ok => Check(!ok));
Check(requests.Count == 0);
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
Console.WriteLine("History, reads, replies, sending, presence and group activities passed.");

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

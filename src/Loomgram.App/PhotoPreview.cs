#if DEBUG
using System;
using System.IO;
using System.Text.Json.Nodes;
using Loomgram.Telegram;

namespace Loomgram;

internal static class PhotoPreview
{
    internal static MainWindow Open()
    {
        var profile = new TelegramProfile(Path.Combine(AppContext.BaseDirectory, "fixtures"));
        var directory = Path.Combine(profile.Database, "profile_photos");
        var wallpaper = Path.Combine(profile.Files, "wallpapers", "fixture.png");
        ChatStore store = null;
        store = new ChatStore(request =>
        {
            if ((string)request["@type"] == "getChatHistory")
            {
                var response = JsonNode.Parse("""
                    {"@type":"messages","messages":[{"chat_id":123,"id":1,"date":1000000000,"is_outgoing":false,
                     "content":{"@type":"messagePhoto","photo":{"sizes":[{"photo":{"id":1235},"width":230,"height":230}]},
                     "caption":{"text":"Photo caption"}}}]}
                    """).AsObject();
                var rows = response["messages"].AsArray();
                for (int i = 2; i <= 8; i++)
                {
                    var message = rows[0].DeepClone();
                    message["id"] = (long)i;
                    rows.Insert(0, message);
                }
                response["@extra"] = (long)request["@extra"];
                store.Apply(response);
                return;
            }
            if ((string)request["@type"] != "downloadFile") return;
            int file = (int)request["file_id"];
            store.Apply(new JsonObject
            {
                ["@type"] = "file", ["@extra"] = (long)request["@extra"], ["id"] = file,
                ["local"] = new JsonObject
                {
                    ["is_downloading_completed"] = true, ["path"] = file == 1236 ? wallpaper : Path.Combine(
                        file == 1234 ? directory : Path.Combine(profile.Files, "photos"), "photo.jpg")
                }
            });
        });
        store.Start();
        var sample = JsonNode.Parse("""
            {"@type":"updateNewChat","chat":{"id":123,"title":"Photo preview","unread_count":0,
            "type":{"@type":"chatTypePrivate"},"permissions":{"can_send_basic_messages":true},
            "photo":{"small":{"id":1234}},"positions":[{"list":{"@type":"chatListMain"},"order":"1"}]}}
            """).AsObject();
        for (long i = 0; i < 20; i++)
        {
            sample["chat"]["id"] = 123 - i;
            if (i == 0 && File.Exists(wallpaper))
                sample["chat"]["background"] = JsonNode.Parse("""
                    {"dark_theme_dimming":45,"background":{"type":{"@type":"backgroundTypeWallpaper"},
                    "document":{"document":{"id":1236}}}}
                    """);
            else sample["chat"].AsObject().Remove("background");
            sample["chat"]["unread_count"] = i == 0 ? 1 : 0;
            sample["chat"]["last_read_inbox_message_id"] = i == 0 ? 7L : 0L;
            store.Apply(sample);
        }
        var window = new MainWindow(preview: new ChatPhotos(store.DownloadPhoto, profile, store.DownloadWallpaper));
        window.Display(store.Snapshot());
        store.SelectChat(123);
        window.PreviewHistory(store.Snapshot());
        return window;
    }
}
#endif

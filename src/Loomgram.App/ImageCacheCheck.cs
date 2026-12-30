#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Loom;
using Loomgram.Telegram;
using SkiaSharp;

namespace Loomgram;

internal sealed partial class ChatPhotos
{
    private int stillDecodeAttempts;

    internal static MainWindow CheckImageCache()
    {
        var window = new MainWindow(preview: new ChatPhotos((_, _) => { },
            new TelegramProfile(AppContext.BaseDirectory)));
        window.AppWindow.Move(new Windows.Graphics.PointInt32(-16000, -16000));
        window.AppWindow.Show(false);
        window.DispatcherQueue.TryEnqueue(async () =>
        {
            string root = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,
                Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                var profile = new TelegramProfile(root);
                var folder = Directory.CreateDirectory(Path.Combine(profile.Files, "thumbnails"));
                string path = Path.Combine(folder.FullName, "fixture.png");
                File.WriteAllBytes(path, new byte[32]);
                int requests = 0;
                Action<string> delayed = null;
                using var cache = new ChatPhotos((id, done) =>
                {
                    requests++;
                    if (id == 999) delayed = done;
                    else done(path);
                }, profile);
                var store = new ChatStore(_ => { }) { FileCompleted = cache.FileCompleted };
                bool Still(int id) => cache.TryImage(Encoding.UTF8.GetBytes($"still:{id}"), out _);
                Check(!Still(1));
                await Until(() => cache.failedStills.ContainsKey(1));
                for (int i = 0; i < 100; i++) Check(!Still(1));
                Check(requests == 1 && cache.stillDecodeAttempts == 1);
                void Complete() => store.Apply(JsonNode.Parse("""
                    {"@type":"updateFile","file":{"id":1,"local":{"is_downloading_completed":true}}}
                    """).AsObject());
                Complete();
                await Until(() => requests == 2 && cache.failedStills.ContainsKey(1));
                Check(cache.stillDecodeAttempts == 1);
                using var bitmap = new SKBitmap(8, 8);
                bitmap.Erase(SKColors.Blue);
                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                File.WriteAllBytes(path, data.ToArray());
                Complete();
                await Until(() => cache.previews.ContainsKey(1));
                Check(requests == 3 && cache.stillDecodeAttempts == 2 && Still(1));
                for (int id = 2; id <= 16; id++) Check(!Still(id));
                await Until(() => cache.loading.Count == 0);
                Check(Still(1) && !Still(17));
                await Until(() => cache.loading.Count == 0);
                Check(cache.previews.Count == 16 && Still(1) && !cache.previews.ContainsKey(2));
                var ready = new HashSet<long>();
                int notifications = 0;
                cache.AvatarsChanged = ids =>
                {
                    notifications++;
                    ReadReadyIds(ids, ready);
                };
                bool Avatar(int id) => cache.TryImage(Encoding.UTF8.GetBytes($"avatar:{id}"), out _);
                for (int id = 1; id <= 96; id++)
                {
                    Check(!Avatar(id));
                    await Until(() => ready.Contains(id));
                }
                Check(ready.Count == 96 && Avatar(1) && !Avatar(97));
                await Until(() => ready.Contains(97));
                Check(ready.Count == 96 && ready.Contains(1) && !ready.Contains(2));
                Check(cache.avatars.Count == 96 && !cache.avatars.ContainsKey(2));
                Check(cache.previews.Count == 16 && Still(1) && Still(17));
                File.WriteAllBytes(path, new byte[32]);
                for (int id = 18; id < 18 + FailureLimit + 1; id++) Check(!Still(id));
                await Until(() => cache.loading.Count == 0);
                Check(cache.failedStills.Count == FailureLimit && cache.previews.Count == 16);
                int before = requests;
                Check(!Avatar(999) && !Avatar(999) && requests == before + 1 && delayed != null);
                File.WriteAllBytes(path, data.ToArray());
                cache.Dispose();
                delayed(path);
                // LoadAvatar queues its completion synchronously when the cache is closed.
                var drained = new TaskCompletionSource();
                Check(window.DispatcherQueue.TryEnqueue(() => drained.SetResult()));
                await drained.Task;
                Check(notifications == 97 && cache.avatars.Count == 0 && !Avatar(999));
            }
            finally { Directory.Delete(root, true); }
            window.Close();
        });
        return window;
    }

    private static unsafe void ReadReadyIds(LoomArgument ids, HashSet<long> ready)
    {
        using var arena = new LoomArena();
        var value = ids.Write(arena);
        Check(value.Kind == LoomValueKind.Items && value.Items.Size <= 96);
        ready.Clear();
        for (nuint i = 0; i < value.Items.Size; i++)
            Check(ready.Add(value.Items.Data[i].ToInt64()));
    }

    private static void Check(bool success, [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
    {
        if (!success) throw new InvalidOperationException($"Media check failed in {caller}.");
    }

    private static async Task Until(Func<bool> ready)
    {
        long deadline = Environment.TickCount64 + 5000;
        while (!ready())
        {
            Check(Environment.TickCount64 < deadline);
            await Task.Delay(10);
        }
    }
}
#endif

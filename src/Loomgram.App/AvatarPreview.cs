#if DEBUG
using System;
using System.IO;
using Loomgram.Telegram;
using SkiaSharp;

namespace Loomgram;

internal sealed partial class MainWindow
{
    internal static MainWindow AvatarPreview(bool check = false, bool composer = false)
    {
        string root = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N"));
        var profile = new TelegramProfile(root);
        var folder = Directory.CreateDirectory(Path.Combine(profile.Files, "profile_photos"));
        string Photo(string name, SKColor color)
        {
            using var bitmap = new SKBitmap(96, 96);
            bitmap.Erase(color);
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            string path = Path.Combine(folder.FullName, name);
            File.WriteAllBytes(path, data.ToArray());
            return path;
        }
        string first = Photo("first.png", SKColors.Magenta);
        string second = Photo("second.png", SKColors.Cyan);
        Action<string> pending = null;
        bool released = false;
        var media = new ChatPhotos((id, done) =>
        {
            if (id == 1 && !released) pending += done;
            else done(id == 1 ? first : id == 2 ? second : null);
        }, profile);
        var window = new MainWindow(preview: media);
        if (check || composer)
        {
            window.AppWindow.Resize(new Windows.Graphics.SizeInt32(1024, 680));
            window.AppWindow.Move(new Windows.Graphics.PointInt32(-16000, -16000));
        }
        var now = new DateTimeOffset(DateTime.Today).AddHours(10);
        ChatSnapshot Snapshot(int photo)
        {
            var rows = new MessageRow[60];
            for (int i = 0; i < rows.Length; i++)
            {
                bool mine = i % 2 == 0;
                rows[i] = new MessageRow(i + 1, $"Сообщение {i + 1}", now.AddMinutes(i),
                    mine, mine ? 1 : 11, null, false, "", 0, mine ? "Вы" : "Анна",
                    AuthorPhoto: mine ? 0 : photo);
            }
            var group = new ChatRow(105, "Тестовая группа", 0, rows[^1], 0, true, true, 60,
                Group: true, Attachments: new(true, true, true, true));
            var contact = new ChatRow(111, "Анна", 0, null, photo, true, true, 0,
                UserId: 11, Status: "в сети");
            return new ChatSnapshot([new FolderRow(0, "Все чаты", 0)], 0, [group, contact],
                group.Id, rows, [], 0, "", [], new CallPage([], true, false, false), null, 0);
        }
        window.Closed += (_, _) =>
        {
            try { Directory.Delete(root, true); }
            catch (IOException) { }
        };
        if (composer)
        {
            window.CheckComposer(Snapshot, media);
            return window;
        }
        window.PreviewHistory(Snapshot(1));
        var timer = window.DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(check ? 1200 : 3000);
        timer.IsRepeating = true;
        int step = 0;
        timer.Tick += (_, _) =>
        {
            if (check && window.page.MenuVisible != (step is 1 or 2 or 3))
                throw new InvalidOperationException($"Unexpected menu visibility at step {step}.");
            switch (++step)
            {
                case 1: window.page.CheckMenuOpen(false); break;
                case 2:
                    if (check && pending == null) throw new InvalidOperationException("Missing avatar request.");
                    released = true;
                    pending?.Invoke(first);
                    pending = null;
                    break;
                case 3:
                    if (check && !media.TryImage("loaded:1"u8, out _))
                        throw new InvalidOperationException("First avatar unavailable.");
                    window.Display(Snapshot(2));
                    break;
                case 4:
                    if (check && !media.TryImage("loaded:2"u8, out _))
                        throw new InvalidOperationException("Replacement unavailable.");
                    if (!check) timer.Stop();
                    window.page.MenuKey("close");
                    break;
                case 5: timer.Stop(); window.Close(); break;
            }
        };
        window.Closed += (_, _) => timer.Stop();
        timer.Start();
        return window;
    }
}
#endif

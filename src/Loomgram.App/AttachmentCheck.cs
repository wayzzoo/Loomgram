#if DEBUG
using System;
using Loomgram.Telegram;
using Microsoft.UI.Xaml;

namespace Loomgram;

internal sealed partial class MainWindow
{
    internal static MainWindow CheckMenu()
    {
        var fixture = new ChatPhotos((_, _) => { }, new TelegramProfile(AppContext.BaseDirectory));
        var w = new MainWindow(preview: fixture);
        w.AppWindow.Move(new Windows.Graphics.PointInt32(-16000, -16000));
        w.AppWindow.Show(false);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        int step = 0;
        timer.Tick += (_, _) =>
        {
            if (w.page.MenuVisible != (step is 2 or 3 or 5 or 6))
                throw new InvalidOperationException($"Unexpected attachment menu visibility at step {step}.");
            switch (step++)
            {
                case 0:
                    var chat = new ChatRow(101, "Fixture", 0, null, 0, true, true, 0,
                        Attachments: new(true, true, true, true));
                    w.PreviewHistory(new ChatSnapshot([new FolderRow(0, "Test", 0)], 0, [chat],
                        101, [], [], 0, "", [], new CallPage([], true, false, false), null, 0));
                    break;
                case 1: w.page.CheckMenuOpen(false); break;
                case 2: w.page.MenuKey("up"); break;
                case 3: case 6: w.page.MenuKey("close"); break;
                case 4: w.page.CheckMenuOpen(true); break;
                case 5: w.page.MenuKey("down"); break;
                case 7: timer.Stop(); w.Close(); break;
            }
        };
        timer.Start();
        return w;
    }
}

internal sealed partial class ChatsView
{
    internal void CheckMenuOpen(bool compact)
    {
        Set("canAttach"u8, true);
        Set("detail"u8, true);
        if (!Bounds("attach"u8, out var button))
            throw new InvalidOperationException("Missing attachment button.");
        if (compact) Set("captionHeight"u8, (long)button.Y - 66);
        Set("attachmentMenuOpen"u8, true);
    }
}
#endif

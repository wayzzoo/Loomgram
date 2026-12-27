#if DEBUG
using System;
using Loomgram.Telegram;
using Microsoft.UI.Xaml;

namespace Loomgram;

internal sealed partial class MainWindow
{
    internal static MainWindow CheckSettingsTransitions()
    {
        // Nonzero photo IDs create native avatar elements in both scroll views.
        var photos = new ChatPhotos((_, _) => { }, new TelegramProfile(AppContext.BaseDirectory));
        var window = new MainWindow(preview: photos);
        window.AppWindow.Move(new Windows.Graphics.PointInt32(-16000, -16000));
        window.AppWindow.Show(false);
        var chats = new ChatRow[32];
        for (int i = 0; i < chats.Length; i++)
            chats[i] = new ChatRow(101 + i, "Chat", 0, null, i + 1, true, true, 0);
        var account = new UserRow(77, "Test", "User", "", 0, 0, "userTypeRegular", false, 33, "fixture");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        int step = 0;
        timer.Tick += (_, _) =>
        {
            if (step == 0)
            {
                window.PreviewHistory(new ChatSnapshot([new FolderRow(0, "All", 0)], 0, chats,
                    101, [], [], 0, "", [], new CallPage([], true, false, false), account, 0));
            }
            else
            {
                bool settings = step % 2 == 0;
                window.page.CheckSidebar(settings);
                if (step == 7)
                {
                    timer.Stop();
                    window.Close();
                    return;
                }
                window.page.Shortcut(settings ? "chats" : "settings");
            }
            step++;
        };
        timer.Start();
        return window;
    }
}

internal sealed partial class ChatsView
{
    internal void CheckSidebar(bool settings)
    {
        if (!Bounds(settings ? "settings-list"u8 : "chatList"u8, out _) ||
            (settings && !Bounds("info-avatar"u8, out _)))
            throw new InvalidOperationException("Missing sidebar content after a tab transition.");
    }
}
#endif

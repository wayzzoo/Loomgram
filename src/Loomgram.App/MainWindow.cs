using System;
using System.Runtime.InteropServices;
using Loom;
using Loomgram.Telegram;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;
using Windows.Storage.Pickers;

namespace Loomgram;

internal sealed partial class MainWindow : Window
{
    private readonly Grid root = new();
    private readonly LoomPresenter presenter = new();
    private readonly ChatsView page;
    private readonly LoginWorker worker;
    private bool maximized;
    private double backingScale;
    private bool pickingFile;
    private (long Height, long Right) captionInsets;
    private readonly Grid dragArea = new()
    {
        VerticalAlignment = VerticalAlignment.Top,
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent)
    };

    public MainWindow(LoginWorker worker = null, ILoomContents preview = null)
    {
        this.worker = worker;
        Title = "Loomgram";
        SetInitialBounds();
        Content = root;
        page = new ChatsView(ToggleTheme, PickFile, worker, worker == null ? preview :
            new ChatPhotos(worker.DownloadPhoto, new TelegramProfile(), worker.DownloadWallpaper, worker.DownloadPlayback));
        root.Children.Add(presenter.Element);
        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            ExtendsContentIntoTitleBar = true;
            root.Children.Add(dragArea);
            SetTitleBar(dragArea);
            root.SizeChanged += OnRootSizeChanged;
            root.Loaded += OnRootLoaded;
        }
        root.ActualThemeChanged += ApplyTheme;
        Closed += OnClosed;
        ApplyTheme(root, null);
        page.RegisterLibraries();
        if (worker != null) RegisterAttachmentInput();
        presenter.Open(page);
        AddShortcut(Windows.System.VirtualKey.F, "find");
        AddShortcut(Windows.System.VirtualKey.Number1, "contacts");
        AddShortcut(Windows.System.VirtualKey.Number2, "calls");
        AddShortcut(Windows.System.VirtualKey.Number3, "chats");
        AddShortcut(Windows.System.VirtualKey.Number4, "settings");
        AddShortcut(Windows.System.VirtualKey.End, "latest");
        foreach (var binding in ChatShortcuts.Defaults)
            AddShortcut(binding.Key, binding.Command, binding.Modifiers);
        root.PointerWheelChanged += (_, args) =>
        {
            if (!page.IsOpen || args.KeyModifiers != Windows.System.VirtualKeyModifiers.None) return;
            var point = args.GetCurrentPoint(root);
            if (point.PointerDeviceType != Microsoft.UI.Input.PointerDeviceType.Mouse ||
                point.Properties.IsHorizontalMouseWheel) return;
            int delta = point.Properties.MouseWheelDelta;
            if (delta != 0) page.Wheel(point.Position.X, point.Position.Y, delta);
        };
        Activated += (_, args) =>
        {
            if (page.IsOpen) page.Active(args.WindowActivationState != WindowActivationState.Deactivated);
        };
#if DEBUG && LOOMGRAM_RELOAD
        if (preview is not HistoryPreview)
            DevelopmentReload.Attach(this, page, "chats");
#endif
        page.SetTheme(root.ActualTheme == ElementTheme.Dark);
        UpdateCaptionLayout();
    }

    private void AddShortcut(Windows.System.VirtualKey key, string command,
        Windows.System.VirtualKeyModifiers modifiers = Windows.System.VirtualKeyModifiers.Control)
    {
        var shortcut = new Microsoft.UI.Xaml.Input.KeyboardAccelerator
        {
            Key = key, Modifiers = modifiers
        };
        shortcut.Invoked += (_, args) =>
        {
            if (!page.IsOpen) return;
            if (command == "latest" &&
                Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(root.XamlRoot) is TextBox or RichEditBox)
                return;
            page.Shortcut(command);
            args.Handled = true;
        };
        root.KeyboardAcceleratorPlacementMode = Microsoft.UI.Xaml.Input.KeyboardAcceleratorPlacementMode.Hidden;
        root.KeyboardAccelerators.Add(shortcut);
    }

    internal void Display(ChatSnapshot snapshot)
    {
        if (page.IsOpen) page.Display(snapshot);
    }

#if DEBUG
    internal void CheckHistory(long chat)
    {
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(2);
        int step = 0;
        timer.Tick += (_, _) =>
        {
            if (!page.IsOpen) { timer.Stop(); return; }
            page.CheckHistory(step++, chat);
            if (step == 4) timer.Stop();
        };
        timer.Start();
    }

    internal void PreviewHistory(ChatSnapshot snapshot)
    {
        if (worker == null) page.PreviewHistory(snapshot);
    }
#endif

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs args) => UpdateCaptionLayout();

    private void OnRootLoaded(object sender, RoutedEventArgs args)
    {
        root.Loaded -= OnRootLoaded;
        root.XamlRoot.Changed += OnXamlRootChanged;
        UpdateCaptionLayout();
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => UpdateCaptionLayout();

    private void UpdateCaptionLayout()
    {
        if (!ExtendsContentIntoTitleBar || !page.IsOpen)
            return;

        if (root.IsLoaded)
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            bool zoomed = IsZoomed(hwnd);
            if (maximized != zoomed)
            {
                maximized = zoomed;
                page.SetMaximized(zoomed);
            }
        }
        var bar = AppWindow.TitleBar;
        double scale = root.XamlRoot?.RasterizationScale ?? 1;
        if (backingScale != scale)
        {
            backingScale = scale;
            page.SetBackingScale(scale);
        }
        double height = bar.Height > 0 ? Math.Ceiling(bar.Height / scale) : 32;
        double right = bar.RightInset > 0 ? Math.Ceiling(bar.RightInset / scale) : 138;
        double left = root.ActualWidth >= 680 ? 324 : 0;
        dragArea.Height = height;
        dragArea.Margin = new Thickness(left, 0, right, 0);
        if (captionInsets != ((long)height, (long)right))
        {
            captionInsets = ((long)height, (long)right);
            page.SetCaptionInsets(captionInsets.Height, captionInsets.Right);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(nint window);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);

    private void ApplyWindowChrome(bool dark)
    {
        if (ExtendsContentIntoTitleBar)
        {
            var bar = AppWindow.TitleBar;
            bar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;
            bar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
            bar.ButtonForegroundColor = dark ? Microsoft.UI.Colors.White : Microsoft.UI.Colors.Black;
            bar.ButtonInactiveForegroundColor = dark
                ? Color.FromArgb(255, 164, 182, 199) : Color.FromArgb(255, 74, 91, 102);
        }
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            return;

        const int useImmersiveDarkMode = 20;
        const int cornerPreference = 33;
        const int round = 2;
        const int borderColor = 34;
        const int noBorder = -2;
        const int captionColor = 35;
        var window = WinRT.Interop.WindowNative.GetWindowHandle(this);
        DwmSetWindowAttribute(window, cornerPreference, round, sizeof(int));
        if (ExtendsContentIntoTitleBar)
            DwmSetWindowAttribute(window, borderColor, noBorder, sizeof(int));
        DwmSetWindowAttribute(window, useImmersiveDarkMode, dark ? 1 : 0, sizeof(int));
        if (!ExtendsContentIntoTitleBar)
            DwmSetWindowAttribute(window, captionColor, dark ? 0x362b20 : 0xffffff, sizeof(int));
    }

    private void SetInitialBounds()
    {
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest);
        if (area is null)
            return;

        var work = area.WorkArea;
        var dpi = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
        var scale = dpi == 0 ? 1.0 : dpi / 96.0;
        int width = Math.Min(work.Width, (int)Math.Round(1100 * scale));
        int height = Math.Min(work.Height, (int)Math.Round(750 * scale));
        AppWindow.MoveAndResize(new RectInt32(
            work.X + (work.Width - width) / 2,
            work.Y + (work.Height - height) / 2,
            width, height));
    }

    private async void PickFile(long chat)
    {
        if (pickingFile) return;
        pickingFile = true;
        try
        {
            var picker = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add("*");
            var file = await picker.PickSingleFileAsync();
            if (file != null && page.IsOpen)
                page.PickedFile(chat, file.Name);
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (page.IsOpen) page.FilePickerFailed();
        }
        finally { pickingFile = false; }
    }

    private void ToggleTheme()
    {
        root.RequestedTheme = root.ActualTheme == ElementTheme.Dark
            ? ElementTheme.Light : ElementTheme.Dark;
    }

    private void ApplyTheme(FrameworkElement sender, object args)
    {
        bool dark = root.ActualTheme == ElementTheme.Dark;
        ApplyWindowChrome(dark);
        root.Background = new SolidColorBrush(dark
            ? Color.FromArgb(255, 24, 31, 40)
            : Color.FromArgb(255, 255, 255, 255));
        presenter.Theme(dark,
            [new("text", dark ? 0xfff1f5f9u : 0xff19232du),
             new("grayIcon", dark ? 0xffa6b0bau : 0xff78848fu),
             new("accent", dark ? 0xff61b6f9u : 0xff087bc1u)],
            [new("body", "Open Sans, Segoe UI", 14),
             new("message", "Inter, Open Sans, Segoe UI", 12, 400),
             new("subtitle", "Open Sans, Segoe UI", 14, 600),
             new("title", "Open Sans, Segoe UI", 18, 600)]);
        if (page.IsOpen)
            page.SetTheme(dark);
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        worker?.Stop();
        if (ExtendsContentIntoTitleBar)
        {
            root.Loaded -= OnRootLoaded;
            if (root.XamlRoot is { } xamlRoot)
                xamlRoot.Changed -= OnXamlRootChanged;
            root.SizeChanged -= OnRootSizeChanged;
        }
        root.ActualThemeChanged -= ApplyTheme;
        root.Children.Remove(presenter.Element);
        presenter.Dispose();
    }
}

internal sealed partial class ChatsView(Action toggleTheme, Action<long> pickFile, LoginWorker worker, ILoomContents photos) : LoomView
{
#if DEBUG
    protected override LoomPage Page { get; } = LoomPage.Load(photos is HistoryPreview preview ? preview.PageName : "chats.loomp");
#else
    protected override LoomPage Page { get; } = LoomPage.Load("chats.loomp");
#endif
    protected override ILoomContents Contents { get; } = photos;
    private ChatSnapshot previous;
    private DateTime displayDate;
    private readonly ChatBindings.Measurements measurements = new();

    private readonly HistoryRowProvider historyRows = new();

    private static string LocalizeMenu(string key, long? count)
    {
        return key switch
        {
            "InputAttach.Popover.PhotoOrVideo" => "Фото или видео",
            "InputAttach.Popover.Photo" => "Фото",
            "InputAttach.Popover.Video" => "Видео",
            "InputAttach.Popover.File" => "Файл",
            "InputAttach.Popover.Picture" => "Сделать фото",
            "InputAttach.Audio" => "Музыка",
            "InputAttach.Popover.Music" => "Музыка",
            _ => key
        };
    }

    internal void RegisterLibraries()
    {
        LoomView.Localize = LocalizeMenu;
        Libraries = new LoomLibraries();
        Libraries.Implement("history.measure", measurements.Measure);
        Libraries.Implement("history.measureTranscript", measurements.MeasureTranscript);
        Libraries.Implement("history.measureComposer", measurements.MeasureComposer);
        Libraries.Implement("history.measureHeaderText", measurements.MeasureHeaderText);
        Libraries.Implement("history.measureMenuTitle", measurements.MeasureMenuTitle);
        Libraries.Implement("macMotion.ease", MacMotion.Ease);
        Libraries.Implement("macMotion.springRemaining", MacMotion.SpringRemaining);
        Libraries.Implement("app.rowData", historyRows.RowData);
    }

    protected override unsafe void OnOpened()
    {
        if (Contents is ChatPhotos media)
        {
            if (worker != null) worker.FileCompleted += media.FileCompleted;
            media.ImagesChanged = ids => { if (IsOpen) Set("readyStills"u8, ids.Write(Arena)); };
            media.AvatarsChanged = ids =>
            {
                if (IsOpen)
                    Set("readyAvatars"u8, ids.Write(Arena));
            };
            media.WallpaperChanged = value => { if (IsOpen) Set("chatWallpaper"u8, value.Write(Arena)); };
            media.PlaybackChanged = value =>
            {
                if (IsOpen)
                    Set("activePlayback"u8, value.Write(Arena));
            };
        }
        if (Contents != null) Send("connected"u8, null, 0);
        Set("messaging"u8, worker != null);
        Set("hasTextFields"u8, true);
        Set("canAttach"u8, Contents == null || worker != null);
    }

    protected override void OnClosing()
    {
        if (worker != null && Contents is ChatPhotos media) worker.FileCompleted -= media.FileCompleted;
        ReleaseAttachment();
        (Contents as IDisposable)?.Dispose();
    }

    public void Active(bool value)
    {
        Set("windowActive"u8, value);
        if (!value && worker != null) MenuKey("close");
    }

    public unsafe void Shortcut(string command)
    {
        LoomValue arg = LoomValue.From(Arena.String(command));
        Send("shortcut"u8, &arg, 1);
    }

    public unsafe void Wheel(double x, double y, int delta)
    {
        LoomValue* args = stackalloc LoomValue[3];
        args[0] = LoomValue.From(x);
        args[1] = LoomValue.From(y);
        args[2] = LoomValue.From((long)delta);
        Send("historyWheel"u8, args, 3);
    }

    private unsafe void Sent(long id, long ticket, bool success)
    {
        if (!IsOpen) return;
        LoomValue* args = stackalloc LoomValue[3];
        args[0] = LoomValue.From(id);
        args[1] = LoomValue.From(ticket);
        args[2] = LoomValue.From(success);
        Send("sent"u8, args, 3);
    }

    internal unsafe void Display(ChatSnapshot snapshot)
    {
        LoomValue* args = stackalloc LoomValue[4];
        var today = DateTime.Today;
        bool newDay = displayDate != today;
        displayDate = today;
        if (newDay || previous?.Folder != snapshot.Folder ||
            !previous.Folders.AsSpan().SequenceEqual(snapshot.Folders) ||
            !previous.Chats.AsSpan().SequenceEqual(snapshot.Chats))
        {
            args[0] = LoomArgument.List(Array.ConvertAll(snapshot.Folders, ChatBindings.Folder)).Write(Arena);
            args[1] = LoomValue.From((long)snapshot.Folder);
            args[2] = LoomArgument.List(Array.ConvertAll(snapshot.Chats, ChatBindings.Row)).Write(Arena);
            args[3] = LoomValue.From((long)Array.Find(snapshot.Folders, f => f.Id == 0).Unread);
            Send("directory"u8, args, 4);
        }
        if (previous?.Account != snapshot.Account)
        {
            args[0] = ChatBindings.Account(snapshot.Account).Write(Arena);
            Send("accountLoaded"u8, args, 1);
        }
        if (previous == null || !previous.Contacts.AsSpan().SequenceEqual(snapshot.Contacts))
        {
            args[0] = LoomArgument.List(Array.ConvertAll(snapshot.Contacts, ChatBindings.Contact)).Write(Arena);
            Send("contactsLoaded"u8, args, 1);
        }
        if (newDay || previous?.Calls.Ready != snapshot.Calls.Ready || previous.Calls.More != snapshot.Calls.More ||
            previous.Calls.Failed != snapshot.Calls.Failed ||
            !previous.Calls.Rows.AsSpan().SequenceEqual(snapshot.Calls.Rows))
        {
            args[0] = LoomArgument.List(Array.ConvertAll(snapshot.Calls.Rows, ChatBindings.Call)).Write(Arena);
            args[1] = LoomValue.From(snapshot.Calls.Ready);
            args[2] = LoomValue.From(snapshot.Calls.More);
            args[3] = LoomValue.From(snapshot.Calls.Failed);
            Send("callsLoaded"u8, args, 4);
        }
        if (snapshot.ResolvedContact != 0 && previous?.ContactTicket != snapshot.ContactTicket)
        {
            args[0] = LoomValue.From(snapshot.ResolvedContact);
            Send("contactReady"u8, args, 1);
        }
        if (previous?.Query != snapshot.Query || !previous.Matches.AsSpan().SequenceEqual(snapshot.Matches))
        {
            args[0] = LoomValue.From(Arena.String(snapshot.Query));
            args[1] = LoomArgument.List(Array.ConvertAll(snapshot.Matches, id => (LoomArgument)id)).Write(Arena);
            Send("searchResults"u8, args, 2);
        }
        var current = snapshot.Chat == 0 ? null : Array.Find(snapshot.Chats, c => c.Id == snapshot.Chat);
        if (Contents is ChatPhotos media)
        {
            media.SelectWallpaper(current);
            media.ReconcilePlayback(current, snapshot.History, previous?.History != snapshot.History);
        }
        if (snapshot.Chat != 0)
        {
            if (current != null)
            {
                var widths = ChatBindings.MeasureHeader(current);

                args[0] = LoomValue.From(current.Id);
                args[1] = LoomValue.From(widths.Title);
                args[2] = LoomValue.From(widths.Status);

                Send("headerMeasure"u8, args, 3);
            }
        }
        if (previous?.Chat != snapshot.Chat) measurements.Clear();
        if (previous?.ActiveUpload != snapshot.ActiveUpload)
        {
            var transfer = snapshot.ActiveUpload is { } upload
                ? LoomArgument.Record(("token", upload.Token), ("size", upload.Size), ("progress", upload.Progress))
                : LoomArgument.None;
            Set("activeUpload"u8, transfer.Write(Arena));
        }
        bool sameHistory = !newDay && previous?.Chat == snapshot.Chat &&
            (ReferenceEquals(previous.History, snapshot.History) || previous.History.AsSpan().SequenceEqual(snapshot.History));
        previous = snapshot;
        if (snapshot.Chat == 0 || sameHistory) return;
        args[0] = LoomValue.From(snapshot.Chat);
        args[1] = historyRows.Publish(snapshot.History, today).Write(Arena);
        Send("historyLoaded"u8, args, 2);
    }
    public void SetTheme(bool dark) => Set("themeAction"u8, dark ? "Light" : "Dark");
#if DEBUG
    internal unsafe void CheckHistory(int step, long chat)
    {
        if (Contents is not HistoryPreview) return;
        if (chat == 106)
            Send(step == 2 ? "previewSeek"u8 : "previewPlay"u8, null, 0);
        else if (chat == 104)
            Send(step < 2 ? "previewPause"u8 : "previewMediaSwitch"u8, null, 0);
        else if (step == 3)
            Send("previewReplyCheck"u8, null, 0);
        else
            Send(step == 0 ? "previewScroll"u8 : "previewSwitch"u8, null, 0);
    }

    internal void PreviewHistory(ChatSnapshot snapshot)
    {
        Set("selected"u8, snapshot.Chat);
        Set("messaging"u8, Contents is not HistoryPreview);
        if (Contents is HistoryPreview) Set("detail"u8, true);
        Display(snapshot);
    }
#endif
    public void SetMaximized(bool value) => Set("maximized"u8, value);
    public void SetBackingScale(double value) => Set("backingScale"u8, value);
    public void FilePickerFailed() => Set("fileError"u8, true);

    public unsafe void PickedFile(long chat, string name)
    {
        LoomValue* args = stackalloc LoomValue[2];
        args[0] = LoomValue.From(chat);
        args[1] = LoomValue.From(Arena.String(name));
        Send("pickedFile"u8, args, 2);
    }

    public void SetCaptionInsets(long height, long right)
    {
        Set("captionHeight"u8, height);
        Set("captionRight"u8, right);
    }

    protected override unsafe void OnEvent(in LoomEvent e)
    {
        if (worker != null && e.Kind == LoomEventKind.Named && AttachmentEvent(e)) return;
#if DEBUG
        if (Contents is HistoryPreview music && previous?.Chat == 106 && e.Kind == LoomEventKind.Named &&
            e.Name.Is("chatAudio"u8) && e.ArgumentCount == 2 && e.Arguments[1].ToText() is "open" or "seek")
        {
            music.Audio(e.Arguments[1].ToText(), (state, seconds) =>
            {
                if (!IsOpen || previous?.Chat != 106) return;
                LoomValue* args = stackalloc LoomValue[2];
                args[0] = LoomValue.From(Arena.String(state));
                args[1] = LoomValue.From(seconds);
                Send("previewPosition"u8, args, 2);
            });
            return;
        }
        if (Contents is HistoryPreview && e.Kind == LoomEventKind.Named &&
            e.Name.Is("previewReply"u8) && e.ArgumentCount == 2)
        {
            long source = e.Arguments[0].ToInt64(), target = e.Arguments[1].ToInt64();
            var chat = previous?.Chat;
            Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
            {
                if (!IsOpen || previous?.Chat != chat) return;
                LoomValue* args = stackalloc LoomValue[2];
                args[0] = LoomValue.From(source);
                args[1] = LoomValue.From(target);
                Send("previewJump"u8, args, 2);
            });
            return;
        }
        if (Contents is HistoryPreview media && e.Kind == LoomEventKind.Named &&
            e.Name.Is("chatAudio"u8) && e.ArgumentCount == 2 && e.Arguments[1].ToText() == "player")
        {
            media.ToggleRound();
            return;
        }
#endif
        if (Contents is ChatPhotos playback && e.Kind == LoomEventKind.Named && e.Name.Is("playVideo"u8) && e.ArgumentCount == 2)
        {
            long chatId = e.Arguments[0].ToInt64();
            long messageId = e.Arguments[1].ToInt64();

            if (previous == null || previous.Chat != chatId)
                return;

            var message = Array.Find(
                previous.History,
                row => row.Id == messageId
            );

            if (message?.Playback?.Kind is not
                (PlaybackKind.Video or PlaybackKind.Round))
                return;

            Microsoft.UI.Dispatching.DispatcherQueue
                .GetForCurrentThread()
                .TryEnqueue(() =>
                {
                    if (IsOpen && previous?.Chat == chatId)
                        playback.TogglePlayback(chatId, messageId, message.Playback);
                });

            return;
        }
        if (e.Kind == LoomEventKind.Named && e.Name.ToString() == "toggleTheme")
            toggleTheme();
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("sidebarTab"u8) && e.ArgumentCount == 1)
            worker?.SidebarTab(e.Arguments[0].ToText());
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("moreCalls"u8))
            worker?.MoreCalls();
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("openContact"u8) && e.ArgumentCount == 1)
            worker?.ResolveContact(e.Arguments[0].ToInt64());
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("searchChats"u8) && e.ArgumentCount == 1)
            worker?.Search(e.Arguments[0].ToText());
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("openHistory"u8) && e.ArgumentCount == 1)
        {
#if DEBUG
            if (Contents is HistoryPreview preview)
            {
                var snapshot = preview.Select(e.Arguments[0].ToInt64());
                Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()
                    .TryEnqueue(() => { if (IsOpen) Display(snapshot); });
                return;
            }
#endif
            previous = null;
            worker?.OpenChat(e.Arguments[0].ToInt64());
        }
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("openFolder"u8) && e.ArgumentCount == 1)
        {
            previous = null;
            worker?.OpenFolder((int)e.Arguments[0].ToInt64());
        }
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("moreChats"u8) && e.ArgumentCount == 1)
            worker?.NextPage((int)e.Arguments[0].ToInt64());
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("older"u8) && e.ArgumentCount == 2)
            worker?.Older(e.Arguments[0].ToInt64(), e.Arguments[1].ToInt64());
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("viewed"u8) && e.ArgumentCount == 2)
            worker?.Viewed(e.Arguments[0].ToInt64(), e.Arguments[1].ToInt64());
        else if (e.Kind == LoomEventKind.Named && e.Name.Is("sendText"u8) && e.ArgumentCount == 4)
        {
            var queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            long id = e.Arguments[0].ToInt64(), ticket = e.Arguments[3].ToInt64();
            if (worker == null)
            {
                queue.TryEnqueue(() => Sent(id, ticket, false));
                return;
            }
            worker.SendText(id, e.Arguments[1].ToText(), e.Arguments[2].ToInt64(),
                ok => queue.TryEnqueue(() => Sent(id, ticket, ok)));
        }
        else if (worker == null && e.Kind == LoomEventKind.Named && e.Name.ToString() == "pickFile" && e.ArgumentCount == 1)
            pickFile(e.Arguments[0].ToInt64());
    }
}

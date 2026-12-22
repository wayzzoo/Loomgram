using System;
using System.Runtime.InteropServices;
using Loom;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;

namespace Loomgram;

internal sealed partial class MainWindow : Window
{
    private readonly Grid root = new();
    private readonly LoomPresenter presenter = new();
    private readonly ChatsView page;
    private (long Height, long Right) captionInsets;
    private readonly Grid dragArea = new()
    {
        VerticalAlignment = VerticalAlignment.Top,
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent)
    };

    public MainWindow()
    {
        Title = "Loomgram";
        SetInitialBounds();
        Content = root;
        page = new ChatsView(ToggleTheme);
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
        presenter.Open(page);
        page.SetTheme(root.ActualTheme == ElementTheme.Dark);
        UpdateCaptionLayout();
    }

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

        var bar = AppWindow.TitleBar;
        double scale = root.XamlRoot?.RasterizationScale ?? 1;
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
        const int captionColor = 35;
        var window = WinRT.Interop.WindowNative.GetWindowHandle(this);
        DwmSetWindowAttribute(window, cornerPreference, round, sizeof(int));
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
             new("accent", dark ? 0xff61b6f9u : 0xff087bc1u)],
            [new("body", "Open Sans, Segoe UI", 14),
             new("subtitle", "Open Sans, Segoe UI", 14, 600),
             new("title", "Open Sans, Segoe UI", 18, 600)]);
        if (page.IsOpen)
            page.SetTheme(dark);
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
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

internal sealed class ChatsView(Action toggleTheme) : LoomView
{
    protected override LoomPage Page { get; } = LoomPage.Load("chats.loomp");

    private readonly GlassContents glass = new();
    protected override ILoomContents Contents => glass;

    protected override void OnOpened()
    {
        Set("hasTextFields"u8, true);
        Set("hasGlass"u8, glass.Initialize(Presenter.Element));
    }

    public void SetTheme(bool dark) => Set("themeAction"u8, dark ? "Light" : "Dark");

    public void SetCaptionInsets(long height, long right)
    {
        Set("captionHeight"u8, height);
        Set("captionRight"u8, right);
    }

    protected override void OnEvent(in LoomEvent e)
    {
        if (e.Kind == LoomEventKind.Named && e.Name.ToString() == "toggleTheme")
            toggleTheme();
    }
}

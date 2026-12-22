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

    public MainWindow()
    {
        Title = "Loomgram";
        SetInitialBounds();
        Content = root;
        page = new ChatsView(ToggleTheme);
        root.Children.Add(presenter.Element);
        root.ActualThemeChanged += ApplyTheme;
        Closed += OnClosed;
        ApplyTheme(root, null);
        presenter.Open(page);
        page.SetTheme(root.ActualTheme == ElementTheme.Dark);
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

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
        root.Background = new SolidColorBrush(dark
            ? Color.FromArgb(255, 24, 31, 40)
            : Color.FromArgb(255, 255, 255, 255));
        presenter.Theme(dark,
            [new("text", dark ? 0xfff1f5f9u : 0xff19232du),
             new("accent", dark ? 0xff61b6f9u : 0xff087bc1u)],
            [new("body", "Segoe UI", 14), new("title", "Segoe UI", 24, 600)]);
        if (page.IsOpen)
            page.SetTheme(dark);
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        root.ActualThemeChanged -= ApplyTheme;
        root.Children.Remove(presenter.Element);
        presenter.Dispose();
    }
}

internal sealed class ChatsView(Action toggleTheme) : LoomView
{
    protected override LoomPage Page { get; } = LoomPage.Load("chats.loomp");

    protected override void OnOpened() => Set("hasTextFields"u8, true);

    public void SetTheme(bool dark) => Set("themeAction"u8, dark ? "Light" : "Dark");

    protected override void OnEvent(in LoomEvent e)
    {
        if (e.Kind == LoomEventKind.Named && e.Name.ToString() == "toggleTheme")
            toggleTheme();
    }
}

using System;
using Loom;
using Loomgram.Telegram;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;

namespace Loomgram;

// Keep authentication separate from the fixture-backed chat document.
internal sealed partial class LoginWindow : Window
{
    private readonly LoomPresenter presenter = new();
    private readonly Grid root = new();
    private readonly LoginWorker worker;
    private readonly LoginView view;
    private MainWindow chats;
    private bool closed;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    public LoginWindow(string credentialFile)
    {
        Environment.ExitCode = 1;
        Title = "Loomgram";
        var dispatcher = DispatcherQueue;
        if (credentialFile != null)
            worker = new LoginWorker(credentialFile, state => dispatcher.TryEnqueue(() => Apply(state)),
                snapshot => dispatcher.TryEnqueue(() => chats?.Display(snapshot)));
        view = new LoginView(value => worker?.Submit(value), () => dispatcher.TryEnqueue(() => Finish(3)));
        Content = root;
        root.Children.Add(presenter.Element);
        root.ActualThemeChanged += Theme;
        Closed += OnClosed;
        Theme(root, null);
        presenter.Open(view);
#if DEBUG && LOOMGRAM_RELOAD
        if (worker == null) DevelopmentReload.Attach(this, view, "auth");
#endif
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest);
        if (area != null)
        {
            var work = area.WorkArea;
            uint dpi = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
            double scale = dpi == 0 ? 1 : dpi / 96.0;
            int width = Math.Min(work.Width, (int)Math.Ceiling(540 * scale));
            int height = Math.Min(work.Height, (int)Math.Ceiling(680 * scale));
            AppWindow.MoveAndResize(new RectInt32(work.X + (work.Width - width) / 2,
                work.Y + (work.Height - height) / 2, width, height));
        }
        if (worker != null) worker.Start();
        else Apply(new LoginState("displayToken", "preview"));
    }

    private void Theme(FrameworkElement sender, object args)
    {
        bool dark = root.ActualTheme == ElementTheme.Dark;
        root.Background = new SolidColorBrush(dark ? Color.FromArgb(255, 24, 31, 40) : Microsoft.UI.Colors.White);
        presenter.Theme(dark,
            [new("text", dark ? 0xfff1f5f9u : 0xff19232du),
             new("surface", dark ? 0xff203040u : 0xfff0f2f5u),
             new("secondary", dark ? 0xff9caec0u : 0xff707880u),
             new("accent", dark ? 0xff61b6f9u : 0xff087bc1u)],
            [new("body", "Open Sans, Segoe UI", 14)]);
    }

    private void Apply(LoginState state)
    {
        if (chats != null)
        {
            chats.Close();
            return;
        }
        if (closed) return;
        if (state.Stage == "ready")
        {
            chats = new MainWindow(worker);
            chats.Closed += (_, _) => chats = null;
            chats.Activate();
            Finish(0);
            return;
        }
        if (state.Stage is not ("displayToken" or "passwordEntry")) { Finish(2); return; }
        try { view.Apply(state); }
        catch (Exception) { Finish(3); }
    }

    private void Finish(int result)
    {
        if (closed) return;
        Environment.ExitCode = result;
        Close();
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        closed = true;
        if (chats == null) worker?.Stop();
        root.ActualThemeChanged -= Theme;
        root.Children.Remove(presenter.Element);
        presenter.Dispose();
    }
}

internal sealed class LoginView(Action<string> submit, Action failed) : LoomView
{
    private readonly AuthMedia media = new(failed);
    protected override LoomPage Page { get; } = LoomPage.Load("auth.loomp");
    protected override ILoomContents Contents => media;

    public void Apply(LoginState state)
    {
        media.SetToken(state.Token);
        Set("hint"u8, state.Hint ?? "");
        Set("error"u8, state.Error);
        Set("locked"u8, state.Locked);
        Set("stage"u8, state.Stage);
    }

    protected override unsafe void OnEvent(in LoomEvent e)
    {
        if (e.Kind == LoomEventKind.Named && e.Name.Is("submitPassword"u8) &&
            e.ArgumentCount == 1 && e.Arguments[0].ToText() is { Length: > 0 } value)
            submit(value);
    }
}

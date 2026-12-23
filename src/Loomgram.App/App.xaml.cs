using Microsoft.UI.Xaml;
using Loom;

namespace Loomgram;

public partial class App : Application
{
    private Window window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        LoomPages.UseFonts("Fonts/OpenSans.ttc", "Fonts/Inter.ttf");
        window = System.Environment.GetCommandLineArgs() switch
        {
#if DEBUG
            [_, "--history-preview"] => HistoryPreview.Open(),
            [_, "--history-check"] => HistoryPreview.Open(check: true),
            [_, "--media-preview"] => HistoryPreview.Open(media: true),
            [_, "--video-preview"] => HistoryPreview.Open(video: true),
            [_, "--video-check"] => HistoryPreview.Open(check: true, video: true),
            [_, "--photo-preview"] => PhotoPreview.Open(),
            [_, "--auth-preview"] => new LoginWindow(null),
#endif
            [_, "--login", var config] => new LoginWindow(System.IO.Path.GetFullPath(config)),
            _ => new MainWindow()
        };
        window.Activate();
    }
}

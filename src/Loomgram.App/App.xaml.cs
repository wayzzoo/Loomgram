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
#if DEBUG
        if (System.Environment.GetCommandLineArgs() is [_, "--message-menu-check"])
        {
            window = MessageMenuCheck.Run();
            return;
        }
        if (System.Environment.GetCommandLineArgs() is [_, "--message-presentation-check"])
        {
            window = MessageMenuCheck.Run(presentation: true);
            return;
        }
        if (System.Environment.GetCommandLineArgs() is [_, "--playback-check"])
        {
            window = ChatPhotos.CheckPlayback();
            return;
        }
        if (System.Environment.GetCommandLineArgs() is [_, "--image-cache-check"])
        {
            window = ChatPhotos.CheckImageCache();
            return;
        }
        if (System.Environment.GetCommandLineArgs() is [_, "--settings-check"])
        {
            window = MainWindow.CheckSettingsTransitions();
            return;
        }
        if (System.Environment.GetCommandLineArgs() is [_, "--attachment-check"])
        {
            window = MainWindow.CheckMenu();
            return;
        }
#endif
        window = System.Environment.GetCommandLineArgs() switch
        {
#if DEBUG
            [_, "--history-preview"] => HistoryPreview.Open(),
            [_, "--group-preview"] => HistoryPreview.Open(105),
            [_, "--avatar-preview"] => MainWindow.AvatarPreview(),
            [_, "--avatar-check"] => MainWindow.AvatarPreview(check: true),
            [_, "--composer-check"] => MainWindow.AvatarPreview(composer: true),
            [_, "--audio-preview"] => HistoryPreview.Open(106),
            [_, "--audio-check"] => HistoryPreview.Open(106, check: true),
            [_, "--album-preview"] => HistoryPreview.Open(107),
            [_, "--document-preview"] => HistoryPreview.Open(108),
            [_, "--history-check"] => HistoryPreview.Open(check: true),
            [_, "--media-preview"] => HistoryPreview.Open(103),
            [_, "--video-preview"] => HistoryPreview.Open(104),
            [_, "--video-check"] => HistoryPreview.Open(104, check: true),
            [_, "--photo-preview"] => PhotoPreview.Open(),
            [_, "--auth-preview"] => new LoginWindow(null),
#endif
            [_, "--login", var config] => new LoginWindow(System.IO.Path.GetFullPath(config)),
            _ => new MainWindow()
        };
        window.Activate();
    }
}

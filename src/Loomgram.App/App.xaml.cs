using Microsoft.UI.Xaml;
using Loom;

namespace Loomgram;

public partial class App : Application
{
    private MainWindow window;

    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        LoomPages.UseFonts("Fonts/OpenSans.ttc");
        window = new MainWindow();
        window.Activate();
    }
}

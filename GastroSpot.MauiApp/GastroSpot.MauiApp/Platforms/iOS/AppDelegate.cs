using Foundation;

namespace GastroSpot.MauiApp;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiHostingApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

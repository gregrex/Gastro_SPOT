using Android.App;
using Android.Runtime;

namespace GastroSpot.MauiApp;

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership)
    {
    }

    protected override MauiHostingApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

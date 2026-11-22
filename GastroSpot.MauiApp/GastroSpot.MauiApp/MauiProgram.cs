using Microsoft.Extensions.Logging;
using GastroSpot.MauiApp.Shared.Services;
using GastroSpot.MauiApp.Services;
using GastroSpot.Shared.Services;

namespace GastroSpot.MauiApp;

public static class MauiProgram
{
    public static MauiHostingApp CreateMauiApp()
    {
        var builder = MauiHostingApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Add device-specific services used by the GastroSpot.MauiApp.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();

        builder.Services.AddMauiBlazorWebView();

        var apiBaseUrl = "https://gastrospot.gbcom1.vps.ovh.net/"; // Root URL
#if DEBUG
        apiBaseUrl = "http://localhost:5103/";
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif
        builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
        
        // Register API services
        builder.Services.AddScoped<IRestaurantService, ApiRestaurantService>();
        builder.Services.AddScoped<IMenuItemService, ApiMenuItemService>();
        builder.Services.AddScoped<IOrderService, ApiOrderService>();

        return builder.Build();
    }
}

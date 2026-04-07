// Disambiguate MauiApp — the namespace GastroSpot.MauiApp shadows Microsoft.Maui.Hosting.MauiApp
// Using a different alias name avoids CS0118 "namespace used as a type"
global using MauiHostingApp = Microsoft.Maui.Hosting.MauiApp;

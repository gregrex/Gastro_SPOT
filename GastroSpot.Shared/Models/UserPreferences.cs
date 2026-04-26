namespace GastroSpot.Shared.Models;

public sealed class UserPreferences
{
    public const string DefaultAppName = "GASTRO-SPOT";
    public const string DefaultCurrency = "PLN";
    public const string DefaultTimeZone = "Europe/Warsaw";
    public const string DefaultLanguage = "pl";
    public const bool DefaultEmailNotifications = true;
    public const bool DefaultSmsNotifications = false;
    public const bool DefaultNewOrderAlert = true;
    public const bool DefaultDarkMode = true;
    public const int DefaultItemsPerPage = 15;
    public const string DefaultOrderTypeValue = "DineIn";

    public string AppName { get; set; } = DefaultAppName;
    public string Currency { get; set; } = DefaultCurrency;
    public string TimeZone { get; set; } = DefaultTimeZone;
    public string Language { get; set; } = DefaultLanguage;
    public bool EmailNotifications { get; set; } = DefaultEmailNotifications;
    public bool SmsNotifications { get; set; } = DefaultSmsNotifications;
    public bool NewOrderAlert { get; set; } = DefaultNewOrderAlert;
    public bool DarkMode { get; set; } = DefaultDarkMode;
    public int ItemsPerPage { get; set; } = DefaultItemsPerPage;
    public string DefaultOrderType { get; set; } = DefaultOrderTypeValue;

    public static UserPreferences CreateDefault() => new();
}

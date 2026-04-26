using Microsoft.AspNetCore.Identity;
using GastroSpot.Shared.Models;

namespace GastroSpot.Infrastructure.Data;

public class ApplicationUser : IdentityUser
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? DisplayName => string.IsNullOrWhiteSpace(FirstName) ? UserName : $"{FirstName} {LastName}".Trim();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; } = true;
    public string PreferredAppName { get; set; } = UserPreferences.DefaultAppName;
    public string PreferredCurrency { get; set; } = UserPreferences.DefaultCurrency;
    public string PreferredTimeZone { get; set; } = UserPreferences.DefaultTimeZone;
    public string PreferredLanguage { get; set; } = UserPreferences.DefaultLanguage;
    public bool EmailNotificationsEnabled { get; set; } = UserPreferences.DefaultEmailNotifications;
    public bool SmsNotificationsEnabled { get; set; } = UserPreferences.DefaultSmsNotifications;
    public bool NewOrderAlertEnabled { get; set; } = UserPreferences.DefaultNewOrderAlert;
    public bool DarkModeEnabled { get; set; } = UserPreferences.DefaultDarkMode;
    public int ItemsPerPage { get; set; } = UserPreferences.DefaultItemsPerPage;
    public string DefaultOrderType { get; set; } = UserPreferences.DefaultOrderTypeValue;
}

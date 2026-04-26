using GastroSpot.Infrastructure.Data;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

public sealed class EfUserPreferencesService(
    UserManager<ApplicationUser> userManager,
    ICurrentUserContext currentUserContext,
    ILogger<EfUserPreferencesService> logger) : IUserPreferencesService
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly ILogger<EfUserPreferencesService> _logger = logger;

    public async Task<UserPreferences> GetAsync()
    {
        var user = await GetCurrentApplicationUserAsync();
        return Map(user);
    }

    public async Task<UserPreferences> SaveAsync(UserPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        var user = await GetCurrentApplicationUserAsync();
        Apply(user, preferences);

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            _logger.LogWarning("Nie udało się zapisać ustawień użytkownika {UserId}: {Errors}", user.Id, errors);
            throw new InvalidOperationException("Nie udało się zapisać ustawień użytkownika.");
        }

        _logger.LogInformation("Zapisano ustawienia użytkownika {UserId}", user.Id);
        return Map(user);
    }

    public async Task<UserPreferences> ResetAsync()
    {
        var defaults = UserPreferences.CreateDefault();
        return await SaveAsync(defaults);
    }

    private async Task<ApplicationUser> GetCurrentApplicationUserAsync()
    {
        var currentUser = await _currentUserContext.GetCurrentUserAsync();
        if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
            throw new InvalidOperationException("Użytkownik musi być zalogowany, aby zarządzać ustawieniami.");

        var user = await _userManager.FindByIdAsync(currentUser.UserId);
        if (user is null)
            throw new InvalidOperationException("Nie znaleziono zalogowanego użytkownika.");

        return user;
    }

    private static UserPreferences Map(ApplicationUser user) =>
        new()
        {
            AppName = NormalizeText(user.PreferredAppName, UserPreferences.DefaultAppName, 100),
            Currency = NormalizeText(user.PreferredCurrency, UserPreferences.DefaultCurrency, 10),
            TimeZone = NormalizeText(user.PreferredTimeZone, UserPreferences.DefaultTimeZone, 100),
            Language = NormalizeText(user.PreferredLanguage, UserPreferences.DefaultLanguage, 10),
            EmailNotifications = user.EmailNotificationsEnabled,
            SmsNotifications = user.SmsNotificationsEnabled,
            NewOrderAlert = user.NewOrderAlertEnabled,
            DarkMode = user.DarkModeEnabled,
            ItemsPerPage = Math.Clamp(user.ItemsPerPage, 5, 100),
            DefaultOrderType = NormalizeText(user.DefaultOrderType, UserPreferences.DefaultOrderTypeValue, 50)
        };

    private static void Apply(ApplicationUser user, UserPreferences preferences)
    {
        user.PreferredAppName = NormalizeText(preferences.AppName, UserPreferences.DefaultAppName, 100);
        user.PreferredCurrency = NormalizeText(preferences.Currency, UserPreferences.DefaultCurrency, 10);
        user.PreferredTimeZone = NormalizeText(preferences.TimeZone, UserPreferences.DefaultTimeZone, 100);
        user.PreferredLanguage = NormalizeText(preferences.Language, UserPreferences.DefaultLanguage, 10);
        user.EmailNotificationsEnabled = preferences.EmailNotifications;
        user.SmsNotificationsEnabled = preferences.SmsNotifications;
        user.NewOrderAlertEnabled = preferences.NewOrderAlert;
        user.DarkModeEnabled = preferences.DarkMode;
        user.ItemsPerPage = Math.Clamp(preferences.ItemsPerPage, 5, 100);
        user.DefaultOrderType = NormalizeText(preferences.DefaultOrderType, UserPreferences.DefaultOrderTypeValue, 50);
    }

    private static string NormalizeText(string? value, string fallback, int maxLength)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }
}

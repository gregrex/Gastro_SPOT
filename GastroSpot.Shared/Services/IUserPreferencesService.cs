using GastroSpot.Shared.Models;

namespace GastroSpot.Shared.Services;

public interface IUserPreferencesService
{
    Task<UserPreferences> GetAsync();
    Task<UserPreferences> SaveAsync(UserPreferences preferences);
    Task<UserPreferences> ResetAsync();
}

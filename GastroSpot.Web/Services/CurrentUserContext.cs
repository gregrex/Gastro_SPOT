using System.Security.Claims;
using GastroSpot.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace GastroSpot.Web.Services;

public sealed class CurrentUserContext(AuthenticationStateProvider authenticationStateProvider) : ICurrentUserContext
{
    private readonly AuthenticationStateProvider _authenticationStateProvider = authenticationStateProvider;

    public async Task<CurrentUserInfo> GetCurrentUserAsync()
    {
        var authenticationState = await _authenticationStateProvider.GetAuthenticationStateAsync();
        var user = authenticationState.User;

        if (user.Identity?.IsAuthenticated != true)
            return CurrentUserInfo.Anonymous;

        var userId =
            user.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
            user.FindFirst("sub")?.Value;

        var roles = user.FindAll(ClaimTypes.Role)
            .Select(c => c.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new CurrentUserInfo(userId, true, roles);
    }
}

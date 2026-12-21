using System.Security.Claims;
using GastroSpot.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace GastroSpot.Web.Services;

public sealed class CurrentUserContext(
    AuthenticationStateProvider authenticationStateProvider,
    IHttpContextAccessor httpContextAccessor) : ICurrentUserContext
{
    private readonly AuthenticationStateProvider _authenticationStateProvider = authenticationStateProvider;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public async Task<CurrentUserInfo> GetCurrentUserAsync()
    {
        var user = await ResolvePrincipalAsync();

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

    private async Task<ClaimsPrincipal> ResolvePrincipalAsync()
    {
        try
        {
            var authenticationState = await _authenticationStateProvider.GetAuthenticationStateAsync();
            return authenticationState.User;
        }
        catch (InvalidOperationException)
        {
            // CYBER-20261217 (punkt 3): poza zakresem komponentu Razor (żądania minimalnego API
            // /app/api) AuthenticationStateProvider rzuca InvalidOperationException. W tej ścieżce
            // tożsamość pochodzi z HttpContext.User (cookie/Identity); brak tożsamości oznacza
            // użytkownika anonimowego, a warstwa serwisów egzekwuje domyślną odmowę.
            return _httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());
        }
    }
}
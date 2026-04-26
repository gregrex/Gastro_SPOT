using GastroSpot.Shared.Services;

namespace GastroSpot.Tests.Unit.Infrastructure;

internal sealed class TestCurrentUserContext : ICurrentUserContext
{
    private readonly bool _isAuthenticated;
    private readonly string _userId;
    private readonly string[] _roles;

    public TestCurrentUserContext(bool isAuthenticated = true, string userId = "test-user", params string[] roles)
    {
        _isAuthenticated = isAuthenticated;
        _userId = userId;
        _roles = roles.Length == 0 ? ["Admin"] : roles;
    }

    public Task<CurrentUserInfo> GetCurrentUserAsync() =>
        Task.FromResult(
            _isAuthenticated
                ? new CurrentUserInfo(_userId, true, _roles)
                : CurrentUserInfo.Anonymous);
}

namespace GastroSpot.Shared.Services;

public interface ICurrentUserContext
{
    Task<CurrentUserInfo> GetCurrentUserAsync();
}

public sealed record CurrentUserInfo(string? UserId, bool IsAuthenticated, IReadOnlyCollection<string> Roles)
{
    public static readonly CurrentUserInfo Anonymous = new(null, false, Array.Empty<string>());

    public bool IsInRole(string role) =>
        Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
}

namespace GastroSpot.Web.Security;

public static class ProductionHostPolicy
{
    public static void Validate(string? allowedHosts)
    {
        var hosts = allowedHosts?
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        if (hosts is null || hosts.Length == 0 || hosts.Any(host => host == "*"))
        {
            throw new InvalidOperationException(
                "Production requires an explicit AllowedHosts list without a wildcard.");
        }
    }
}

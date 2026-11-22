namespace GastroSpot.Shared.Services;

/// <summary>Exports the authenticated user's personal data in a portable JSON format.</summary>
public interface IUserDataExportService
{
    Task<string> ExportCurrentUserAsync(CancellationToken cancellationToken = default);
}

namespace GastroSpot.Shared.Models;

public enum LegalDocumentType
{
    Terms,
    Privacy,
    Cookies
}

/// <summary>
/// Immutable evidence that a user accepted a concrete published document version.
/// A new document version creates a new record; existing records are never updated.
/// </summary>
public sealed class DocumentAcceptanceRecord
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public LegalDocumentType DocumentType { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime AcceptedAtUtc { get; set; }
    public string? IpAddress { get; set; }
    public string Source { get; set; } = "registration";
}

namespace GastroSpot.Shared.Models;

/// <summary>Operational retention values; production values require controller approval.</summary>
public sealed class DataRetentionPolicy
{
    public bool AutomatedCleanupEnabled { get; set; }
    public int CompletedPrivacyRequestDays { get; set; } = 1095;
    public int PrivacyRequestEventDays { get; set; } = 1095;
    public int SecurityLogDays { get; set; } = 90;
    public int ConsentRecordDays { get; set; } = 1095;
    public int BackupDays { get; set; } = 35;
}

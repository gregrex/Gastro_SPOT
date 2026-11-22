namespace GastroSpot.Shared.Models;

public enum PrivacyRequestType
{
    Access,
    Rectification,
    Erasure,
    Restriction,
    Portability,
    Objection,
    ConsentWithdrawal,
    MarketingPreferences,
    AdvertisingPreferences,
    CmpPreferences
}

public enum PrivacyRequestStatus
{
    Submitted,
    IdentityVerificationRequired,
    InProgress,
    Completed,
    PartiallyCompleted,
    Rejected,
    Cancelled
}

public sealed class PrivacyRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? UserId { get; set; }
    public string RequesterEmail { get; set; } = string.Empty;
    public PrivacyRequestType Type { get; set; }
    public PrivacyRequestStatus Status { get; set; } = PrivacyRequestStatus.Submitted;
    public string? Details { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime DueAtUtc { get; set; } = DateTime.UtcNow.AddDays(30);
    public DateTime? CompletedAtUtc { get; set; }
    public List<PrivacyRequestEvent> Events { get; set; } = [];
}

public sealed class PrivacyRequestEvent
{
    public long Id { get; set; }
    public Guid PrivacyRequestId { get; set; }
    public PrivacyRequest? PrivacyRequest { get; set; }
    public PrivacyRequestStatus Status { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

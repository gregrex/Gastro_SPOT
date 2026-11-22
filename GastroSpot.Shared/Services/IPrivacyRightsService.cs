using GastroSpot.Shared.Models;

namespace GastroSpot.Shared.Services;

public interface IPrivacyRightsService
{
    Task<IReadOnlyList<PrivacyRequest>> GetCurrentUserRequestsAsync(CancellationToken cancellationToken = default);
    Task<PrivacyRequest> SubmitAsync(PrivacyRequestType type, string? details, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task AnonymizeCurrentUserRequestsAsync(CancellationToken cancellationToken = default);
}

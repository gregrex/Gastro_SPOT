using GastroSpot.Infrastructure.Data;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GastroSpot.Infrastructure.Services;

public sealed class EfPrivacyRightsService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ICurrentUserContext currentUserContext) : IPrivacyRightsService
{
    public async Task<IReadOnlyList<PrivacyRequest>> GetCurrentUserRequestsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync();
        return await db.PrivacyRequests.AsNoTracking()
            .Include(r => r.Events)
            .Where(r => r.UserId == user.Id)
            .OrderByDescending(r => r.SubmittedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<PrivacyRequest> SubmitAsync(PrivacyRequestType type, string? details, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync();
        var now = DateTime.UtcNow;
        var request = new PrivacyRequest
        {
            UserId = user.Id,
            RequesterEmail = user.Email ?? user.UserName ?? string.Empty,
            Type = type,
            Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim()[..Math.Min(details.Trim().Length, 4000)],
            SubmittedAtUtc = now,
            DueAtUtc = now.AddDays(30)
        };
        request.Events.Add(new PrivacyRequestEvent
        {
            Status = PrivacyRequestStatus.Submitted,
            Description = "Żądanie zarejestrowane przez zalogowanego użytkownika."
        });
        db.PrivacyRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
        return request;
    }

    public async Task CancelAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync();
        var request = await db.PrivacyRequests.FirstOrDefaultAsync(r => r.Id == requestId && r.UserId == user.Id, cancellationToken)
            ?? throw new InvalidOperationException("Nie znaleziono żądania.");
        if (request.Status is PrivacyRequestStatus.Completed or PrivacyRequestStatus.Rejected or PrivacyRequestStatus.Cancelled)
            return;

        request.Status = PrivacyRequestStatus.Cancelled;
        request.Events.Add(new PrivacyRequestEvent { Status = request.Status, Description = "Żądanie anulowane przez użytkownika." });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AnonymizeCurrentUserRequestsAsync(CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync();
        var requests = await db.PrivacyRequests.Where(r => r.UserId == user.Id).ToListAsync(cancellationToken);
        foreach (var request in requests)
        {
            request.UserId = null;
            request.RequesterEmail = "deleted-user@invalid";
            request.Details = null;
        }
        if (requests.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ApplicationUser> GetUserAsync()
    {
        var current = await currentUserContext.GetCurrentUserAsync();
        if (!current.IsAuthenticated || string.IsNullOrWhiteSpace(current.UserId))
            throw new InvalidOperationException("Użytkownik musi być zalogowany.");
        return await userManager.FindByIdAsync(current.UserId)
            ?? throw new InvalidOperationException("Nie znaleziono zalogowanego użytkownika.");
    }
}

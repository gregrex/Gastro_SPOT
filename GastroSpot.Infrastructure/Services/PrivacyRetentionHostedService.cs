using GastroSpot.Infrastructure.Data;
using GastroSpot.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GastroSpot.Infrastructure.Services;

public sealed class PrivacyRetentionHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<DataRetentionPolicy> options,
    ILogger<PrivacyRetentionHostedService> logger) : BackgroundService
{
    private readonly DataRetentionPolicy _policy = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_policy.AutomatedCleanupEnabled)
        {
            logger.LogInformation("Automatyczna retencja jest wyłączona do czasu zatwierdzenia polityki produkcyjnej.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await CleanupAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex) { logger.LogError(ex, "Automatyczne czyszczenie retencji nie powiodło się."); }
        }
    }

    public async Task<int> CleanupAsync(CancellationToken cancellationToken = default)
    {
        if (!_policy.AutomatedCleanupEnabled) return 0;
        var cutoff = DateTime.UtcNow.AddDays(-Math.Max(1, _policy.CompletedPrivacyRequestDays));
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var oldRequests = await db.PrivacyRequests
            .Where(r => r.CompletedAtUtc.HasValue && r.CompletedAtUtc.Value < cutoff)
            .ToListAsync(cancellationToken);
        var acceptanceCutoff = DateTime.UtcNow.AddDays(-Math.Max(1, _policy.ConsentRecordDays));
        var oldAcceptances = await db.DocumentAcceptanceRecords
            .Where(a => a.AcceptedAtUtc < acceptanceCutoff)
            .ToListAsync(cancellationToken);
        if (oldRequests.Count == 0 && oldAcceptances.Count == 0) return 0;
        db.PrivacyRequests.RemoveRange(oldRequests);
        db.DocumentAcceptanceRecords.RemoveRange(oldAcceptances);
        await db.SaveChangesAsync(cancellationToken);
        var removedCount = oldRequests.Count + oldAcceptances.Count;
        logger.LogInformation(
            "Automatyczna retencja usunęła {RequestCount} zakończonych żądań i {AcceptanceCount} zapisów akceptacji.",
            oldRequests.Count, oldAcceptances.Count);
        return removedCount;
    }
}

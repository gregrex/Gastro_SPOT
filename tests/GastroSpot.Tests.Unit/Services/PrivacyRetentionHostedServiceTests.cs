using FluentAssertions;
using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GastroSpot.Tests.Unit.Services;

public sealed class PrivacyRetentionHostedServiceTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    [Fact]
    public async Task CleanupAsync_RemovesExpiredRequestsAndDocumentAcceptances()
    {
        var old = DateTime.UtcNow.AddDays(-31);
        await using (var db = await _factory.CreateDbContextAsync())
        {
            db.Users.Add(new ApplicationUser
            {
                Id = "retention-user", UserName = "retention@example.com", Email = "retention@example.com",
                NormalizedUserName = "RETENTION@EXAMPLE.COM", NormalizedEmail = "RETENTION@EXAMPLE.COM",
                SecurityStamp = Guid.NewGuid().ToString("N"), ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
            db.PrivacyRequests.Add(new PrivacyRequest
            {
                UserId = "retention-user", RequesterEmail = "retention@example.com",
                Status = PrivacyRequestStatus.Completed, SubmittedAtUtc = old.AddDays(-1),
                DueAtUtc = old, CompletedAtUtc = old
            });
            db.DocumentAcceptanceRecords.Add(new DocumentAcceptanceRecord
            {
                UserId = "retention-user", DocumentType = LegalDocumentType.Terms,
                Version = "old", AcceptedAtUtc = old
            });
            await db.SaveChangesAsync();
        }

        using var provider = new ServiceCollection()
            .AddScoped<ApplicationDbContext>(_ => _factory.CreateDbContext())
            .BuildServiceProvider();
        var service = new PrivacyRetentionHostedService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new DataRetentionPolicy
            {
                AutomatedCleanupEnabled = true,
                CompletedPrivacyRequestDays = 30,
                ConsentRecordDays = 30
            }),
            NullLogger<PrivacyRetentionHostedService>.Instance);

        (await service.CleanupAsync()).Should().Be(2);

        await using var verifyDb = await _factory.CreateDbContextAsync();
        (await verifyDb.PrivacyRequests.CountAsync()).Should().Be(0);
        (await verifyDb.DocumentAcceptanceRecords.CountAsync()).Should().Be(0);
    }

    public void Dispose() => _factory.Dispose();
}

using FluentAssertions;
using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GastroSpot.Tests.Unit.Services;

public sealed class EfPrivacyRightsServiceTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    [Fact]
    public async Task SubmitAndCancel_RecordsStatusHistoryForCurrentUserOnly()
    {
        await SeedUserAsync("privacy-owner", "owner@example.com");
        var service = new EfPrivacyRightsService(_factory.CreateDbContext(), CreateUserManager(), new TestCurrentUserContext(userId: "privacy-owner"));

        var request = await service.SubmitAsync(PrivacyRequestType.Access, "Proszę o kopię danych.");
        request.Status.Should().Be(PrivacyRequestStatus.Submitted);
        request.DueAtUtc.Should().BeAfter(request.SubmittedAtUtc.AddDays(29));

        await service.CancelAsync(request.Id);
        var requests = await service.GetCurrentUserRequestsAsync();
        requests.Should().ContainSingle();
        requests[0].Status.Should().Be(PrivacyRequestStatus.Cancelled);
        requests[0].Events.Should().Contain(e => e.Status == PrivacyRequestStatus.Submitted);
        requests[0].Events.Should().Contain(e => e.Status == PrivacyRequestStatus.Cancelled);
    }

    public void Dispose() => _factory.Dispose();

    private async Task SeedUserAsync(string id, string email)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Users.Add(new ApplicationUser
        {
            Id = id, UserName = email, NormalizedUserName = email.ToUpperInvariant(), Email = email,
            NormalizedEmail = email.ToUpperInvariant(), SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        });
        await db.SaveChangesAsync();
    }

    private UserManager<ApplicationUser> CreateUserManager()
    {
        var store = new UserStore<ApplicationUser>(_factory.CreateDbContext());
        return new UserManager<ApplicationUser>(store, Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(),
            new List<IUserValidator<ApplicationUser>> { new UserValidator<ApplicationUser>() }, new List<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }
}

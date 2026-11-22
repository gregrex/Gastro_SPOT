using System.Text.Json;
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

public sealed class EfUserDataExportServiceTests : IDisposable
{
    private readonly TestDbContextFactory _factory = new();

    [Fact]
    public async Task ExportCurrentUserAsync_ContainsOnlyOwnedOperationalData()
    {
        await using (var db = await _factory.CreateDbContextAsync())
        {
            db.Users.AddRange(
                NewUser("owner"),
                NewUser("other"));
            db.Restaurants.AddRange(
                new Restaurant { Id = 101, Name = "Owned", Address = "A", City = "Poznań", CreatedByUserId = "owner" },
                new Restaurant { Id = 102, Name = "Other", Address = "B", City = "Poznań", CreatedByUserId = "other" });
            db.MenuItems.Add(new GastroSpot.Shared.Models.MenuItem { Id = 101, RestaurantId = 101, Name = "Owned dish", Price = 10, CreatedByUserId = "owner" });
            db.MenuItems.Add(new GastroSpot.Shared.Models.MenuItem { Id = 102, RestaurantId = 102, Name = "Other dish", Price = 20, CreatedByUserId = "other" });
            db.DocumentAcceptanceRecords.Add(new DocumentAcceptanceRecord
            {
                UserId = "owner", DocumentType = LegalDocumentType.Terms, Version = "2026-08-24",
                AcceptedAtUtc = DateTime.UtcNow
            });
            db.DocumentAcceptanceRecords.Add(new DocumentAcceptanceRecord
            {
                UserId = "other", DocumentType = LegalDocumentType.Terms, Version = "other",
                AcceptedAtUtc = DateTime.UtcNow
            });
            var privacyRequest = new PrivacyRequest
            {
                UserId = "owner", RequesterEmail = "owner@example.com",
                Type = PrivacyRequestType.Access, Status = PrivacyRequestStatus.Submitted,
                SubmittedAtUtc = DateTime.UtcNow, DueAtUtc = DateTime.UtcNow.AddDays(30)
            };
            privacyRequest.Events.Add(new PrivacyRequestEvent
            {
                Status = PrivacyRequestStatus.Submitted,
                Description = "Wniosek złożony."
            });
            db.PrivacyRequests.Add(privacyRequest);
            await db.SaveChangesAsync();
        }

        var service = new EfUserDataExportService(_factory.CreateDbContext(), CreateUserManager(), new TestCurrentUserContext(userId: "owner"));
        using var document = JsonDocument.Parse(await service.ExportCurrentUserAsync());
        var restaurants = document.RootElement.GetProperty("data").GetProperty("restaurants");
        var menuItems = document.RootElement.GetProperty("data").GetProperty("menuItems");
        var acceptances = document.RootElement.GetProperty("data").GetProperty("documentAcceptances");
        var privacyRequests = document.RootElement.GetProperty("data").GetProperty("privacyRequests");

        restaurants.EnumerateArray().Select(x => x.GetProperty("Id").GetInt32()).Should().Equal(101);
        menuItems.EnumerateArray().Select(x => x.GetProperty("Id").GetInt32()).Should().Equal(101);
        acceptances.EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("Version").GetString().Should().Be("2026-08-24");
        privacyRequests.EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("events").EnumerateArray().Should().ContainSingle();
    }

    public void Dispose() => _factory.Dispose();

    private static ApplicationUser NewUser(string id) => new()
    {
        Id = id, UserName = $"{id}@example.com", NormalizedUserName = $"{id}@EXAMPLE.COM",
        Email = $"{id}@example.com", NormalizedEmail = $"{id}@EXAMPLE.COM",
        SecurityStamp = Guid.NewGuid().ToString("N"), ConcurrencyStamp = Guid.NewGuid().ToString("N")
    };

    private UserManager<ApplicationUser> CreateUserManager()
    {
        var store = new UserStore<ApplicationUser>(_factory.CreateDbContext());
        return new UserManager<ApplicationUser>(store, Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(),
            new List<IUserValidator<ApplicationUser>> { new UserValidator<ApplicationUser>() }, new List<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }
}

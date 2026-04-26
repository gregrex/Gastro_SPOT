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

public class EfUserPreferencesServiceTests : IDisposable
{
    private readonly TestDbContextFactory _factory;

    public EfUserPreferencesServiceTests()
    {
        _factory = new TestDbContextFactory();
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task GetAsync_ForNewUser_ReturnsDefaultPreferences()
    {
        await SeedUserAsync("pref-user");
        var service = CreateService("pref-user");

        var preferences = await service.GetAsync();

        preferences.AppName.Should().Be(UserPreferences.DefaultAppName);
        preferences.Currency.Should().Be(UserPreferences.DefaultCurrency);
        preferences.DarkMode.Should().BeTrue();
        preferences.ItemsPerPage.Should().Be(UserPreferences.DefaultItemsPerPage);
    }

    [Fact]
    public async Task SaveAsync_PersistsNormalizedPreferences()
    {
        await SeedUserAsync("pref-user");
        var service = CreateService("pref-user");

        var saved = await service.SaveAsync(new UserPreferences
        {
            AppName = new string('A', 120),
            Currency = " EUR ",
            TimeZone = " UTC ",
            Language = " en ",
            EmailNotifications = false,
            SmsNotifications = true,
            NewOrderAlert = false,
            DarkMode = false,
            ItemsPerPage = 300,
            DefaultOrderType = " Delivery "
        });

        saved.AppName.Should().HaveLength(100);
        saved.Currency.Should().Be("EUR");
        saved.TimeZone.Should().Be("UTC");
        saved.Language.Should().Be("en");
        saved.EmailNotifications.Should().BeFalse();
        saved.SmsNotifications.Should().BeTrue();
        saved.NewOrderAlert.Should().BeFalse();
        saved.DarkMode.Should().BeFalse();
        saved.ItemsPerPage.Should().Be(100);
        saved.DefaultOrderType.Should().Be("Delivery");

        await using var db = await _factory.CreateDbContextAsync();
        var persisted = await db.Users.FindAsync("pref-user");
        persisted.Should().NotBeNull();
        persisted!.PreferredCurrency.Should().Be("EUR");
        persisted.DarkModeEnabled.Should().BeFalse();
        persisted.ItemsPerPage.Should().Be(100);
    }

    [Fact]
    public async Task ResetAsync_RestoresDefaults()
    {
        await SeedUserAsync("pref-user");
        var service = CreateService("pref-user");
        await service.SaveAsync(new UserPreferences { Currency = "USD", DarkMode = false, ItemsPerPage = 25 });

        var reset = await service.ResetAsync();

        reset.Currency.Should().Be(UserPreferences.DefaultCurrency);
        reset.DarkMode.Should().Be(UserPreferences.DefaultDarkMode);
        reset.ItemsPerPage.Should().Be(UserPreferences.DefaultItemsPerPage);
    }

    private EfUserPreferencesService CreateService(string userId)
    {
        var userManager = CreateUserManager();
        return new EfUserPreferencesService(
            userManager,
            new TestCurrentUserContext(userId: userId),
            NullLogger<EfUserPreferencesService>.Instance);
    }

    private async Task SeedUserAsync(string userId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Users.Add(new ApplicationUser
        {
            Id = userId,
            UserName = $"user-{userId}",
            NormalizedUserName = $"USER-{userId}".ToUpperInvariant(),
            Email = $"{userId}@example.com",
            NormalizedEmail = $"{userId}@example.com".ToUpperInvariant(),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        });
        await db.SaveChangesAsync();
    }

    private UserManager<ApplicationUser> CreateUserManager()
    {
        var context = _factory.CreateDbContext();
        var store = new UserStore<ApplicationUser>(context);

        return new UserManager<ApplicationUser>(
            store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            new List<IUserValidator<ApplicationUser>> { new UserValidator<ApplicationUser>() },
            new List<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }
}

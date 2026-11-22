using FluentAssertions;
using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Domain;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace GastroSpot.Tests.Integration;

public sealed class OrderWorkflowIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly IDbContextFactory<ApplicationDbContext> _factory;

    public OrderWorkflowIntegrationTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();

        _factory = new IntegrationDbContextFactory(options);
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task ShouldCreateDeliveryOrder_WhenAddressProvided()
    {
        var service = CreateService();

        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Integration Delivery",
            Type = OrderType.Delivery,
            DeliveryAddress = "ul. Testowa 10, Warszawa",
            Items = [new OrderItem { MenuItemId = 1, Quantity = 2, UnitPrice = 32m, TotalPrice = 64m }]
        };

        var created = await service.CreateAsync(order);

        created.Id.Should().BeGreaterThan(0);
        created.TotalAmount.Should().Be(64m);
        created.Type.Should().Be(OrderType.Delivery);
    }

    [Fact]
    public async Task ShouldRejectDeliveryOrder_WhenAddressMissing()
    {
        var service = CreateService();

        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Integration Missing Address",
            Type = OrderType.Delivery,
            Items = [new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }]
        };

        var act = async () => await service.CreateAsync(order);

        await act.Should().ThrowAsync<DomainValidationException>()
            .WithMessage("*adres dostawy jest wymagany*");
    }

    [Fact]
    public async Task ShouldRejectOrder_WhenMenuItemIsFromAnotherRestaurant()
    {
        var service = CreateService();

        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Cross Restaurant Integration",
            Type = OrderType.TakeAway,
            Items = [new OrderItem { MenuItemId = 4, Quantity = 1, UnitPrice = 1m, TotalPrice = 1m }]
        };

        var act = async () => await service.CreateAsync(order);

        await act.Should().ThrowAsync<DomainValidationException>()
            .WithMessage("*niedostępna dla restauracji #1*");
    }

    [Fact]
    public async Task ShouldRejectOrder_WhenMenuItemIsUnavailable()
    {
        await using (var db = await _factory.CreateDbContextAsync())
        {
            var menuItem = await db.MenuItems.FirstAsync(m => m.Id == 1);
            menuItem.IsAvailable = false;
            await db.SaveChangesAsync();
        }

        var service = CreateService();

        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Unavailable Integration",
            Type = OrderType.TakeAway,
            Items = [new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }]
        };

        var act = async () => await service.CreateAsync(order);

        await act.Should().ThrowAsync<DomainValidationException>()
            .WithMessage("*niedostępna dla restauracji #1*");
    }

    [Fact]
    public async Task ShouldRejectStatusUpdate_WhenTransitionIsInvalid()
    {
        var service = CreateService();

        var act = async () => await service.UpdateStatusAsync(1, OrderStatus.Ready);

        await act.Should().ThrowAsync<DomainValidationException>()
            .WithMessage("*Niedozwolona zmiana statusu*");
    }

    private EfOrderService CreateService() =>
        new(
            _factory,
            NullLogger<EfOrderService>.Instance,
            new IntegrationCurrentUserContext("integration-user", "Admin"));

    private sealed class IntegrationDbContextFactory(DbContextOptions<ApplicationDbContext> options)
        : IDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext() => new(options);

        public Task<ApplicationDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }

    private sealed class IntegrationCurrentUserContext(string userId, params string[] roles) : ICurrentUserContext
    {
        private readonly CurrentUserInfo _user = new(userId, true, roles);

        public Task<CurrentUserInfo> GetCurrentUserAsync() => Task.FromResult(_user);
    }
}

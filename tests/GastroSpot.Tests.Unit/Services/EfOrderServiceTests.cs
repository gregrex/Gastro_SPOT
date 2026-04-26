using FluentAssertions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace GastroSpot.Tests.Unit.Services;

public class EfOrderServiceTests : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly EfOrderService _service;

    public EfOrderServiceTests()
    {
        _factory = new TestDbContextFactory();
        _service = new EfOrderService(_factory, NullLogger<EfOrderService>.Instance, new TestCurrentUserContext());
    }

    public void Dispose() => _factory.Dispose();

    // ── GetAll ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ReturnsSeedOrders()
    {
        var result = await _service.GetAllAsync();
        result.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetAllAsync_IncludesRestaurantAndItemsNavigation()
    {
        var result = await _service.GetAllAsync();

        result.Should().AllSatisfy(o => o.Restaurant.Should().NotBeNull());
        result.Should().AllSatisfy(o => o.Items.Should().NotBeNull());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOrdersDescendingByDate()
    {
        var result = await _service.GetAllAsync();
        result.Should().BeInDescendingOrder(o => o.OrderDate);
    }

    // ── GetByRestaurantId ─────────────────────────────────────────────────────

    [Fact]
    public async Task GetByRestaurantIdAsync_ReturnsOnlyMatchingOrders()
    {
        var result = await _service.GetByRestaurantIdAsync(1);

        result.Should().NotBeEmpty();
        result.Should().AllSatisfy(o => o.RestaurantId.Should().Be(1));
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_WithNonExistentRestaurant_ReturnsEmpty()
    {
        var result = await _service.GetByRestaurantIdAsync(9999);
        result.Should().BeEmpty();
    }

    // ── GetById ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsOrderWithNavigations()
    {
        var result = await _service.GetByIdAsync(1);

        result.Should().NotBeNull();
        result!.CustomerName.Should().Be("Jan Kowalski");
        result.Restaurant.Should().NotBeNull();
        result.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        var result = await _service.GetByIdAsync(9999);
        result.Should().BeNull();
    }

    // ── Create ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_PersistsOrderAndSetsOrderDate()
    {
        var newOrder = new Order
        {
            RestaurantId = 1,
            CustomerName = "Test Customer",
            CustomerPhone = "+48 600 000 001",
            Status = OrderStatus.Pending,
            Type = OrderType.DineIn,
            TableNumber = 3,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 2, UnitPrice = 32m, TotalPrice = 64m }
            }
        };

        var created = await _service.CreateAsync(newOrder);

        created.Id.Should().BeGreaterThan(0);
        created.OrderDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        created.TotalAmount.Should().Be(64m); // recalculated server-side
        created.CreatedByUserId.Should().Be("test-user");

        (await _service.GetAllAsync()).Should().HaveCount(6);
    }

    [Fact]
    public async Task CreateAsync_WithNoItems_ThrowsInvalidOperationException()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Empty Order",
            Items = new List<OrderItem>()
        };

        var act = async () => await _service.CreateAsync(order);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*co najmniej jedną pozycję*");
    }

    [Fact]
    public async Task CreateAsync_RecalculatesTotalAmountServerSide()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Recalc Test",
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m },
                new() { MenuItemId = 2, Quantity = 2, UnitPrice = 28m, TotalPrice = 56m }
            },
            TotalAmount = 9999m // manipulated client value — should be overwritten
        };

        var created = await _service.CreateAsync(order);
        created.TotalAmount.Should().Be(88m); // 32 + 56
    }

    // ── UpdateStatus ──────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateStatusAsync_ChangesOrderStatus()
    {
        var updated = await _service.UpdateStatusAsync(1, OrderStatus.Preparing);

        updated.Status.Should().Be(OrderStatus.Preparing);
        updated.UpdatedByUserId.Should().Be("test-user");

        var reloaded = await _service.GetByIdAsync(1);
        reloaded!.Status.Should().Be(OrderStatus.Preparing);
    }

    [Fact]
    public async Task UpdateStatusAsync_WithNonExistentId_ThrowsKeyNotFoundException()
    {
        var act = async () => await _service.UpdateStatusAsync(9999, OrderStatus.Cancelled);
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*9999*");
    }

    // ── Update ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ChangesPersistedValues()
    {
        var order = await _service.GetByIdAsync(1);
        order!.CustomerName = "Updated Customer";
        order.TotalAmount = 99.99m;

        var updated = await _service.UpdateAsync(order);

        updated.CustomerName.Should().Be("Updated Customer");
        updated.TotalAmount.Should().Be(99.99m);
        updated.UpdatedByUserId.Should().Be("test-user");
    }

    // ── Delete ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_RemovesOrderFromDb()
    {
        await _service.DeleteAsync(1);

        var result = await _service.GetByIdAsync(1);
        result.Should().BeNull();

        (await _service.GetAllAsync()).Should().HaveCount(4);
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistentId_DoesNotThrow()
    {
        var act = async () => await _service.DeleteAsync(9999);
        await act.Should().NotThrowAsync();
    }

    // ── Search ────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("Kowalski", 1)]
    [InlineData("kowalski", 1)]    // case-insensitive
    [InlineData("Anna", 1)]
    [InlineData("notfound_xyz", 0)]
    public async Task SearchAsync_ReturnsMatchingOrders(string term, int expectedMin)
    {
        var result = await _service.SearchAsync(term);
        result.Should().HaveCountGreaterThanOrEqualTo(expectedMin);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyTerm_ReturnsAll()
    {
        var result = await _service.SearchAsync(string.Empty);
        result.Should().HaveCount(5);
    }


    // ── UpdateStatus terminal states ──────────────────────────────────────────

    [Theory]
    [InlineData(OrderStatus.Completed)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task UpdateStatusAsync_FromTerminalState_ThrowsInvalidOperationException(OrderStatus terminal)
    {
        // Arrange: utwórz świeże zamówienie, ustaw stan terminalny
        var fresh = await _service.CreateAsync(new Order
        {
            RestaurantId = 1,
            CustomerName = "Terminal Test",
            Status = OrderStatus.Pending,
            Items = [new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 10m, TotalPrice = 10m }]
        });
        await _service.UpdateStatusAsync(fresh.Id, terminal);

        // Act: próba zmiany stanu z terminalnego
        var act = async () => await _service.UpdateStatusAsync(fresh.Id, OrderStatus.Pending);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*terminalnym*");
    }

    [Fact]
    public async Task UpdateStatusAsync_CompletedToCompleted_ThrowsInvalidOperationException()
    {
        var fresh = await _service.CreateAsync(new Order
        {
            RestaurantId = 1,
            CustomerName = "Completed Test",
            Status = OrderStatus.Pending,
            Items = [new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 10m, TotalPrice = 10m }]
        });
        await _service.UpdateStatusAsync(fresh.Id, OrderStatus.Completed);

        var act = async () => await _service.UpdateStatusAsync(fresh.Id, OrderStatus.Completed);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task UpdateStatusAsync_BeforeTerminalState_Succeeds()
    {
        // Pending → Preparing → Ready → Completed jest dozwolone
        await _service.UpdateStatusAsync(4, OrderStatus.Preparing);
        await _service.UpdateStatusAsync(4, OrderStatus.Ready);
        var result = await _service.UpdateStatusAsync(4, OrderStatus.Completed);
        result.Status.Should().Be(OrderStatus.Completed);
    }
}

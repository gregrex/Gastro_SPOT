using FluentAssertions;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;

namespace GastroSpot.Tests.Unit.Services;

public class OrderServiceTests
{
    private readonly MockOrderService _service;

    public OrderServiceTests()
    {
        _service = new MockOrderService();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnFiveDefaultOrders()
    {
        var result = await _service.GetAllAsync();
        result.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnOrdersInDescendingDateOrder()
    {
        var result = await _service.GetAllAsync();
        result.Should().BeInDescendingOrder(o => o.OrderDate);
    }

    [Fact]
    public async Task GetPageAsync_ShouldApplyStatusFilterAndPageSize()
    {
        var result = await _service.GetPageAsync(1, 1, status: OrderStatus.Pending);

        result.Items.Should().ContainSingle();
        result.Items[0].Status.Should().Be(OrderStatus.Pending);
        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ShouldReturnOrder()
    {
        var result = await _service.GetByIdAsync(1);
        result.Should().NotBeNull();
        result!.CustomerName.Should().Be("Jan Kowalski");
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ShouldReturnNull()
    {
        var result = await _service.GetByIdAsync(9999);
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_ShouldReturnOnlyOrdersForThatRestaurant()
    {
        var result = await _service.GetByRestaurantIdAsync(1);
        result.Should().NotBeEmpty();
        result.Should().OnlyContain(o => o.RestaurantId == 1);
    }

    [Fact]
    public async Task GetByRestaurantIdAsync_ShouldReturnOrdersInDescendingDateOrder()
    {
        var result = await _service.GetByRestaurantIdAsync(1);
        result.Should().BeInDescendingOrder(o => o.OrderDate);
    }

    [Fact]
    public async Task CreateAsync_ShouldAddOrderWithGeneratedIdAndSetDate()
    {
        var newOrder = new Order
        {
            RestaurantId = 1,
            CustomerName = "Test Customer",
            Status = OrderStatus.Pending,
            Type = OrderType.DineIn,
            TableNumber = 10,
            Items = new List<OrderItem>
            {
                new OrderItem { MenuItemId = 1, Quantity = 2, UnitPrice = 35.00m, TotalPrice = 70.00m }
            }
        };
        var countBefore = (await _service.GetAllAsync()).Count;

        var created = await _service.CreateAsync(newOrder);

        created.Id.Should().BeGreaterThan(0);
        created.OrderDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        created.Items.Should().HaveCount(1);
        created.Items[0].Id.Should().BeGreaterThan(0);
        created.Items[0].OrderId.Should().Be(created.Id);
        (await _service.GetAllAsync()).Should().HaveCount(countBefore + 1);
    }

    [Fact]
    public async Task UpdateStatusAsync_ShouldChangeOrderStatus()
    {
        // Given - Order 4 is Pending
        var order = await _service.GetByIdAsync(4);
        order!.Status.Should().Be(OrderStatus.Pending);

        // When
        var updated = await _service.UpdateStatusAsync(4, OrderStatus.Confirmed);

        // Then
        updated.Status.Should().Be(OrderStatus.Confirmed);
        (await _service.GetByIdAsync(4))!.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public async Task UpdateStatusAsync_ToDelivered_ShouldSetDeliveryTime()
    {
        // Given - Order 1 is Preparing
        var updated = await _service.UpdateStatusAsync(1, OrderStatus.Delivered);

        updated.Status.Should().Be(OrderStatus.Delivered);
        updated.DeliveryTime.Should().NotBeNull();
        updated.DeliveryTime.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveOrder()
    {
        var countBefore = (await _service.GetAllAsync()).Count;
        await _service.DeleteAsync(1);
        (await _service.GetAllAsync()).Should().HaveCount(countBefore - 1);
        (await _service.GetByIdAsync(1)).Should().BeNull();
    }

    [Theory]
    [InlineData("Jan", 1)]
    [InlineData("Kowalski", 1)]
    [InlineData("jan.kowalski", 1)]  // Email match
    [InlineData("xyz_not_found", 0)]
    public async Task SearchAsync_ShouldReturnMatchingResults(string term, int expectedMin)
    {
        var result = await _service.SearchAsync(term);
        result.Should().HaveCountGreaterThanOrEqualTo(expectedMin);
    }

    [Fact]
    public async Task OrderItems_TotalPrice_ShouldMatchSumOfItems()
    {
        var order = await _service.GetByIdAsync(1);
        order.Should().NotBeNull();

        var calculatedTotal = order!.Items.Sum(i => i.TotalPrice);
        calculatedTotal.Should().Be(order.TotalAmount);
    }

    [Fact]
    public async Task CreateOrder_WithMultipleItems_ShouldAssignSequentialItemIds()
    {
        var newOrder = new Order
        {
            RestaurantId = 1,
            CustomerName = "Test",
            Items = new List<OrderItem>
            {
                new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 35m, TotalPrice = 35m },
                new OrderItem { MenuItemId = 2, Quantity = 2, UnitPrice = 18m, TotalPrice = 36m }
            }
        };

        var created = await _service.CreateAsync(newOrder);

        created.Items.Should().HaveCount(2);
        created.Items[0].Id.Should().NotBe(0);
        created.Items[1].Id.Should().NotBe(0);
        created.Items[1].Id.Should().BeGreaterThan(created.Items[0].Id);
    }

    [Fact]
    public async Task RestaurantOrders_ShouldNotIncludeOrdersFromOtherRestaurants()
    {
        var restaurant1Orders = await _service.GetByRestaurantIdAsync(1);
        var restaurant2Orders = await _service.GetByRestaurantIdAsync(2);

        restaurant1Orders.Should().NotIntersectWith(restaurant2Orders,
            because: "orders belong to a single restaurant");
    }
}

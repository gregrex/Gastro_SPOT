using FluentAssertions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace GastroSpot.Tests.Unit.Security;

/// <summary>
/// Testy bezpieczeństwa logiki serwisowej:
/// ochrona przed IDOR, walidacja biznesowa, manipulacja danymi.
/// </summary>
public class ServiceSecurityTests : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly EfOrderService _orderService;
    private readonly EfRestaurantService _restaurantService;
    private readonly EfMenuItemService _menuItemService;

    public ServiceSecurityTests()
    {
        _factory = new TestDbContextFactory();
        var currentUser = new TestCurrentUserContext();
        _orderService = new EfOrderService(_factory, NullLogger<EfOrderService>.Instance, currentUser);
        _restaurantService = new EfRestaurantService(_factory, NullLogger<EfRestaurantService>.Instance, currentUser);
        _menuItemService = new EfMenuItemService(_factory, NullLogger<EfMenuItemService>.Instance, currentUser);
    }

    public void Dispose() => _factory.Dispose();

    private EfRestaurantService CreateRestaurantService(string userId, params string[] roles) =>
        new(_factory, NullLogger<EfRestaurantService>.Instance, new TestCurrentUserContext(true, userId, roles));

    private EfMenuItemService CreateMenuItemService(string userId, params string[] roles) =>
        new(_factory, NullLogger<EfMenuItemService>.Instance, new TestCurrentUserContext(true, userId, roles));

    private EfOrderService CreateOrderService(string userId, params string[] roles) =>
        new(_factory, NullLogger<EfOrderService>.Instance, new TestCurrentUserContext(true, userId, roles));

    // ── Server-side TotalAmount recalculation (anti-manipulation) ─────────────

    [Fact]
    public async Task CreateOrder_IgnoresClientTotalAmount_RecalculatesServerSide()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Attack Test",
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }
            },
            TotalAmount = 0.01m  // attacker tried to set price to 1 grosz
        };

        var created = await _orderService.CreateAsync(order);

        created.TotalAmount.Should().Be(32m, "serwer powinien ignorować TotalAmount od klienta");
    }

    [Fact]
    public async Task CreateOrder_WithNegativeTotalAmountFromClient_StillRecalculatesCorrectly()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Negative Test",
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 2, Quantity = 3, UnitPrice = 28m, TotalPrice = 84m }
            },
            TotalAmount = -9999m  // ujemna kwota od klienta
        };

        var created = await _orderService.CreateAsync(order);

        created.TotalAmount.Should().Be(84m);
    }

    // ── Empty items guard ──────────────────────────────────────────────────────

    [Fact]
    public async Task CreateOrder_WithEmptyItems_ThrowsInvalidOperationException()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Empty Items",
            Items = new List<OrderItem>()
        };

        var act = async () => await _orderService.CreateAsync(order);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task CreateOrder_WithNullItems_ThrowsException()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Null Items",
            Items = null!
        };

        var act = async () => await _orderService.CreateAsync(order);
        await act.Should().ThrowAsync<Exception>();
    }

    // ── Non-existent resource access ──────────────────────────────────────────

    [Fact]
    public async Task GetOrderById_WithNonExistentId_ReturnsNullNotException()
    {
        // Musi zwracać null, nie 500 (nie wyciekać stack trace)
        var result = await _orderService.GetByIdAsync(int.MaxValue);
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetRestaurantById_WithNonExistentId_ReturnsNull()
    {
        var result = await _restaurantService.GetByIdAsync(int.MaxValue);
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetMenuItemById_WithNonExistentId_ReturnsNull()
    {
        var result = await _menuItemService.GetByIdAsync(int.MaxValue);
        result.Should().BeNull();
    }

    // ── UpdateStatus with bad ID ───────────────────────────────────────────────

    [Fact]
    public async Task UpdateStatus_WithNonExistentOrder_ThrowsKeyNotFoundException()
    {
        // Musi rzucić wyjątek — nie tworzyć zamówienia
        var act = async () => await _orderService.UpdateStatusAsync(int.MaxValue, OrderStatus.Completed);
        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    // ── Delete non-existent ────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteOrder_WithNonExistentId_DoesNotThrowAndDoesNotDeleteOthers()
    {
        var countBefore = (await _orderService.GetAllAsync()).Count;

        var act = async () => await _orderService.DeleteAsync(int.MaxValue);
        await act.Should().NotThrowAsync();

        var countAfter = (await _orderService.GetAllAsync()).Count;
        countAfter.Should().Be(countBefore, "usunięcie nieistniejącego ID nie powinno zmienić liczby zamówień");
    }

    // ── Search injection-like inputs ───────────────────────────────────────────

    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("1; DROP TABLE Orders--")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("../../etc/passwd")]
    [InlineData("\"onmouseover=\"alert(1)")]
    public async Task SearchOrders_WithInjectionPayloads_ReturnsEmptyNotException(string payload)
    {
        // EF Core używa parametryzacji — żaden payload nie powinien rzucić wyjątku
        var act = async () => await _orderService.SearchAsync(payload);
        await act.Should().NotThrowAsync("EF Core parametryzuje zapytania i jest odporny na SQL injection");

        var result = await _orderService.SearchAsync(payload);
        result.Should().BeEmpty("brak pasujących danych dla injection payload");
    }

    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("1; DROP TABLE Restaurants--")]
    [InlineData("<script>alert(1)</script>")]
    public async Task SearchMenuItems_WithInjectionPayloads_ReturnsEmptyNotException(string payload)
    {
        var act = async () => await _menuItemService.SearchAsync(1, payload);
        await act.Should().NotThrowAsync();

        var result = await _menuItemService.SearchAsync(1, payload);
        result.Should().BeEmpty();
    }

    // ── Cross-restaurant data isolation ───────────────────────────────────────

    [Fact]
    public async Task GetOrdersByRestaurant_OnlyReturnsOrdersForRequestedRestaurant()
    {
        var orders = await _orderService.GetByRestaurantIdAsync(1);

        orders.Should().AllSatisfy(o =>
            o.RestaurantId.Should().Be(1, "nie powinno zwracać zamówień z innych restauracji")
        );
    }

    [Fact]
    public async Task GetMenuItemsByRestaurant_OnlyReturnsItemsForRequestedRestaurant()
    {
        var items = await _menuItemService.GetByRestaurantIdAsync(1);

        items.Should().AllSatisfy(i =>
            i.RestaurantId.Should().Be(1, "nie powinno zwracać pozycji menu z innych restauracji")
        );
    }

    [Fact]
    public async Task RestaurantService_GetAll_WhenAnonymous_ThrowsUnauthorizedAccessException()
    {
        var anonymousService = new EfRestaurantService(
            _factory,
            NullLogger<EfRestaurantService>.Instance,
            new TestCurrentUserContext(false));

        var act = async () => await anonymousService.GetAllAsync();

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task RestaurantService_GetAll_WhenManager_ReturnsOnlyOwnedRestaurants()
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Restaurants.Single(r => r.Id == 1).ManagerUserId = "manager-1";
        db.Restaurants.Single(r => r.Id == 2).ManagerUserId = "other-manager";
        db.Restaurants.Single(r => r.Id == 3).ManagerUserId = "other-manager";
        await db.SaveChangesAsync();

        var managerService = CreateRestaurantService("manager-1", Roles.Manager);

        var restaurants = await managerService.GetAllAsync();

        restaurants.Should().HaveCount(1);
        restaurants.Single().Id.Should().Be(1);
    }

    [Fact]
    public async Task MenuItemService_Create_WhenManagerTargetsForeignRestaurant_ThrowsUnauthorizedAccessException()
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Restaurants.Single(r => r.Id == 1).ManagerUserId = "manager-1";
        db.Restaurants.Single(r => r.Id == 2).ManagerUserId = "other-manager";
        await db.SaveChangesAsync();

        var managerService = CreateMenuItemService("manager-1", Roles.Manager);

        var act = async () => await managerService.CreateAsync(new MenuItem
        {
            RestaurantId = 2,
            Name = "Unauthorized Item",
            Price = 10m,
            Category = MenuCategory.Main
        });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task OrderService_GetAll_WhenManager_ReturnsOnlyManagedRestaurantOrders()
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Restaurants.Single(r => r.Id == 1).ManagerUserId = "manager-1";
        db.Restaurants.Single(r => r.Id == 2).ManagerUserId = "other-manager";
        db.Restaurants.Single(r => r.Id == 3).ManagerUserId = "other-manager";
        await db.SaveChangesAsync();

        var managerService = CreateOrderService("manager-1", Roles.Manager);

        var orders = await managerService.GetAllAsync();

        orders.Should().NotBeEmpty();
        orders.Should().OnlyContain(o => o.RestaurantId == 1);
    }

    [Fact]
    public async Task OrderService_GetAll_WhenStaff_ReturnsOnlyOwnOrders()
    {
        var staffService = CreateOrderService("staff-1", Roles.Staff);

        await staffService.CreateAsync(new Order
        {
            RestaurantId = 1,
            CustomerName = "Staff Order",
            Type = OrderType.TakeAway,
            Items =
            [
                new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }
            ]
        });

        var orders = await staffService.GetAllAsync();

        orders.Should().HaveCount(1);
        orders.Single().CreatedByUserId.Should().Be("staff-1");
    }

    [Fact]
    public async Task OrderService_UpdateStatus_WhenStaffTargetsForeignOrder_ThrowsUnauthorizedAccessException()
    {
        var staffService = CreateOrderService("staff-1", Roles.Staff);

        var act = async () => await staffService.UpdateStatusAsync(1, OrderStatus.Preparing);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    // ── XSS payloads in stored data ───────────────────────────────────────────

    [Theory]
    [InlineData("<script>alert('xss')</script>")]
    [InlineData("javascript:alert(1)")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("'\"><svg/onload=alert(1)>")]
    public async Task CreateOrder_WithXssPayloadsInCustomerName_StoresLiterallyWithoutExecution(string xssPayload)
    {
        // EF Core zapisuje dane jako literal string — bez wykonania.
        // Blazor renderuje je przez Razor encoding (@value) — nie jako surowy HTML.
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = xssPayload,
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }
            }
        };

        var created = await _orderService.CreateAsync(order);

        // Dane muszą być przechowywane dokładnie tak jak zostały podane
        // (encoding jest odpowiedzialnością warstwy prezentacji)
        created.CustomerName.Should().Be(xssPayload);
        created.Id.Should().BeGreaterThan(0);
    }

    // ── Boundary / extreme value attacks ─────────────────────────────────────

    [Fact]
    public async Task CreateOrder_WithMaxLengthCustomerName_DoesNotThrow()
    {
        var maxName = new string('A', 100);
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = maxName,
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }
            }
        };

        var created = await _orderService.CreateAsync(order);
        created.CustomerName.Should().HaveLength(100);
    }

    [Fact]
    public async Task UpdateStatus_FromTerminalState_ThrowsInvalidOperation()
    {
        // Tworzenie zamówienia w stanie Completed (terminal)
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Terminal State Test",
            Status = OrderStatus.Completed,
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }
            }
        };
        var created = await _orderService.CreateAsync(order);

        // Próba zmiany statusu z Completed (status terminalny) powinna być zablokowana
        var act = async () => await _orderService.UpdateStatusAsync(created.Id, OrderStatus.Pending);
        await act.Should().ThrowAsync<InvalidOperationException>(
            "nie można cofnąć zamówienia z terminalnego stanu Completed");
    }

    [Fact]
    public async Task UpdateStatus_FromCancelledState_ThrowsInvalidOperation()
    {
        var order = new Order
        {
            RestaurantId = 1,
            CustomerName = "Cancelled State Test",
            Status = OrderStatus.Cancelled,
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m }
            }
        };
        var created = await _orderService.CreateAsync(order);

        var act = async () => await _orderService.UpdateStatusAsync(created.Id, OrderStatus.Pending);
        await act.Should().ThrowAsync<InvalidOperationException>(
            "nie można zmienić statusu anulowanego zamówienia");
    }

    // ── MenuItem cross-restaurant contamination ───────────────────────────────

    [Fact]
    public async Task SearchMenuItems_ForRestaurant2_DoesNotReturnRestaurant1Items()
    {
        var restaurant1Items = await _menuItemService.GetByRestaurantIdAsync(1);
        var restaurant2Items = await _menuItemService.GetByRestaurantIdAsync(2);

        var r1Ids = restaurant1Items.Select(i => i.Id).ToHashSet();
        restaurant2Items.Should().NotContain(i => r1Ids.Contains(i.Id),
            "pozycje menu restauracji 2 nie powinny zawierać elementów z restauracji 1");
    }
}

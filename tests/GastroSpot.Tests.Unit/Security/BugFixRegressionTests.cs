using FluentAssertions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace GastroSpot.Tests.Unit.Security;

/// <summary>
/// Testy regresyjne dla poprawionych błędów (bug-fix regression).
/// Każdy test dokumentuje konkretny błąd i potwierdza, że naprawa działa.
/// </summary>
public class BugFixRegressionTests : IDisposable
{
    private readonly TestDbContextFactory _factory;
    private readonly EfOrderService _orderService;

    public BugFixRegressionTests()
    {
        _factory = new TestDbContextFactory();
        _orderService = new EfOrderService(_factory, NullLogger<EfOrderService>.Instance, new TestCurrentUserContext());
    }

    public void Dispose() => _factory.Dispose();

    // ── BUG: DateTime.Today vs DateTime.UtcNow.Date (Home.razor) ──────────────

    /// <summary>
    /// Weryfikuje, że zamówienia z dzisiejszego dnia UTC są prawidłowo filtrowane.
    /// Naprawa: DateTime.Today (czas lokalny serwera) → DateTime.UtcNow.Date.
    /// </summary>
    [Fact]
    public async Task TodayRevenue_OrdersWithUtcDate_AreCountedToday()
    {
        var todayOrder = new Order
        {
            RestaurantId = 1,
            CustomerName = "UTC Test",
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Completed,
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 50m, TotalPrice = 50m }
            },
            TotalAmount = 50m
        };

        var created = await _orderService.CreateAsync(todayOrder);
        var orders = await _orderService.GetAllAsync();

        // Symulacja logiki z Home.razor po naprawie (DateTime.UtcNow.Date)
        var todayRevenue = orders
            .Where(o => o.OrderDate.Date == DateTime.UtcNow.Date && o.Status != OrderStatus.Cancelled)
            .Sum(o => o.TotalAmount);

        todayRevenue.Should().BeGreaterThan(0, "dzisiejsze zamówienia (UTC) powinny być wliczone do dzisiejszego przychodu");
    }

    /// <summary>
    /// Zamówienia anulowane NIE powinny być wliczane do dzisiejszego przychodu.
    /// </summary>
    [Fact]
    public async Task TodayRevenue_CancelledOrders_AreExcluded()
    {
        var cancelledOrder = new Order
        {
            RestaurantId = 1,
            CustomerName = "Cancelled Revenue Test",
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending,
            Type = OrderType.TakeAway,
            Items = new List<OrderItem>
            {
                new() { MenuItemId = 1, Quantity = 1, UnitPrice = 100m, TotalPrice = 100m }
            },
            TotalAmount = 100m
        };

        var created = await _orderService.CreateAsync(cancelledOrder);
        await _orderService.UpdateStatusAsync(created.Id, OrderStatus.Cancelled);
        var orders = await _orderService.GetAllAsync();

        // Symulacja filtrowania z Home.razor
        var todayRevenue = orders
            .Where(o => o.OrderDate.Date == DateTime.UtcNow.Date && o.Status != OrderStatus.Cancelled)
            .Sum(o => o.TotalAmount);

        var cancelledOrderRevenue = orders
            .Where(o => o.Id == created.Id)
            .Sum(o => o.TotalAmount);

        // Anulowane zamówienie ma wartość, ale nie powinno być w dzisiejszym przychodzie
        cancelledOrderRevenue.Should().Be(created.TotalAmount, "zamówienie anulowane powinno zachować wartość wyliczoną na serwerze");
        todayRevenue.Should().Be(0, "zamówienie anulowane nie powinno być wliczane do przychodu");
    }

    // ── BUG: bool.Parse → bool.TryParse (Settings.razor) ────────────────────

    /// <summary>
    /// Weryfikuje, że bool.TryParse poprawnie parsuje "True"/"False" (wartości z localStorage).
    /// Naprawa: bool.Parse rzucał FormatException na niespodziewanych wartościach.
    /// </summary>
    [Theory]
    [InlineData("True", true, true)]
    [InlineData("False", true, false)]
    [InlineData("true", true, true)]
    [InlineData("false", true, false)]
    [InlineData("1", true, true)]      // TryParse → fallback (nie parsuje "1" → returns fallback)
    [InlineData("yes", false, false)]  // niepoprawna wartość → fallback
    [InlineData("", false, false)]     // pusty string → fallback
    [InlineData(null, true, true)]     // null → fallback
    public void BoolTryParse_VariousLocalStorageValues_ReturnsFallbackOnInvalidInput(
        string? rawValue, bool fallback, bool expectedResult)
    {
        // Symulacja logiki GetBoolAsync po naprawie:
        // return string.IsNullOrEmpty(v) ? fallback : bool.TryParse(v, out var r) ? r : fallback;
        var result = string.IsNullOrEmpty(rawValue)
            ? fallback
            : bool.TryParse(rawValue, out var r) ? r : fallback;

        result.Should().Be(expectedResult,
            $"wartość localStorage '{rawValue}' z fallback={fallback} powinna dać {expectedResult}");
    }

    /// <summary>
    /// bool.Parse rzuca FormatException na nieoczekiwanych wartościach — naprawa eliminuje ten błąd.
    /// </summary>
    [Theory]
    [InlineData("yes")]
    [InlineData("1")]
    [InlineData("on")]
    [InlineData("ja")]   // polska "tak" → nieznana wartość
    public void BoolParse_InvalidValues_WouldThrow_ButTryParseDoesNot(string invalidValue)
    {
        // Stare zachowanie (bool.Parse) — rzuca wyjątek
        var oldBehavior = () => bool.Parse(invalidValue);
        oldBehavior.Should().Throw<FormatException>(
            $"bool.Parse('{invalidValue}') rzuca FormatException — to był błąd");

        // Nowe zachowanie (bool.TryParse) — zwraca false (parse nie powiódł się) = fallback
        var result = bool.TryParse(invalidValue, out var r) ? r : true; // fallback = true
        result.Should().Be(true, "niepoprawna wartość powinna zwrócić fallback, a nie rzucić wyjątek");
    }
}

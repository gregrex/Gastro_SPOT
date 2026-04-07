using FluentAssertions;
using GastroSpot.Shared.Models;

namespace GastroSpot.Tests.Unit.Models;

/// <summary>
/// Testy scentralizowanych helperów wyświetlania etykiet/kolorów statusów i typów.
/// </summary>
public class OrderHelpersTests
{
    [Theory]
    [InlineData(OrderStatus.Pending,   "Oczekujące")]
    [InlineData(OrderStatus.Confirmed, "Potwierdzone")]
    [InlineData(OrderStatus.Preparing, "W przygotowaniu")]
    [InlineData(OrderStatus.Ready,     "Gotowe")]
    [InlineData(OrderStatus.Delivered, "Dostarczone")]
    [InlineData(OrderStatus.Completed, "Zakończone")]
    [InlineData(OrderStatus.Cancelled, "Anulowane")]
    public void GetStatusLabel_ReturnsPolishLabel(OrderStatus status, string expected)
        => OrderHelpers.GetStatusLabel(status).Should().Be(expected);

    [Theory]
    [InlineData(OrderStatus.Pending,   "warning")]
    [InlineData(OrderStatus.Confirmed, "info")]
    [InlineData(OrderStatus.Preparing, "primary")]
    [InlineData(OrderStatus.Ready,     "success")]
    [InlineData(OrderStatus.Delivered, "success")]
    [InlineData(OrderStatus.Completed, "secondary")]
    [InlineData(OrderStatus.Cancelled, "danger")]
    public void GetStatusColor_ReturnsBootstrapColor(OrderStatus status, string expected)
        => OrderHelpers.GetStatusColor(status).Should().Be(expected);

    [Theory]
    [InlineData(OrderType.DineIn,   "Na miejscu")]
    [InlineData(OrderType.TakeAway, "Na wynos")]
    [InlineData(OrderType.Delivery, "Dostawa")]
    public void GetTypeLabel_ReturnsPolishLabel(OrderType type, string expected)
        => OrderHelpers.GetTypeLabel(type).Should().Be(expected);

    [Theory]
    [InlineData(RestaurantStatus.Active,           "Aktywna")]
    [InlineData(RestaurantStatus.Inactive,         "Nieaktywna")]
    [InlineData(RestaurantStatus.Closed,           "Zamknięta")]
    [InlineData(RestaurantStatus.UnderMaintenance, "W remoncie")]
    public void GetRestaurantStatusLabel_ReturnsPolishLabel(RestaurantStatus status, string expected)
        => OrderHelpers.GetRestaurantStatusLabel(status).Should().Be(expected);

    [Theory]
    [InlineData(RestaurantStatus.Active,           "success")]
    [InlineData(RestaurantStatus.Inactive,         "secondary")]
    [InlineData(RestaurantStatus.Closed,           "danger")]
    [InlineData(RestaurantStatus.UnderMaintenance, "warning")]
    public void GetRestaurantStatusColor_ReturnsBootstrapColor(RestaurantStatus status, string expected)
        => OrderHelpers.GetRestaurantStatusColor(status).Should().Be(expected);

    [Theory]
    [InlineData(MenuCategory.Starter,  "Przystawki")]
    [InlineData(MenuCategory.Main,     "Dania główne")]
    [InlineData(MenuCategory.Dessert,  "Desery")]
    [InlineData(MenuCategory.Beverage, "Napoje")]
    [InlineData(MenuCategory.Side,     "Dodatki")]
    [InlineData(MenuCategory.Special,  "Specjały")]
    public void GetMenuCategoryLabel_ReturnsPolishLabel(MenuCategory category, string expected)
        => OrderHelpers.GetMenuCategoryLabel(category).Should().Be(expected);
}

using FluentAssertions;
using GastroSpot.Shared.Models;

namespace GastroSpot.Tests.Unit.Models;

/// <summary>
/// Testy logiki biznesowej statusów zamówień i etykiet.
/// Pokrywa maszynę stanów GetAllowedNextStatuses (odzwierciedlenie z Orders/Details.razor)
/// oraz poprawność polskich etykiet statusów i typów.
/// </summary>
public class OrderStatusLogicTests
{
    // === Maszyna stanów (odzwierciedlenie z Orders/Details.razor) ===

    private static List<OrderStatus> GetAllowedNextStatuses(OrderStatus current) => current switch
    {
        OrderStatus.Pending    => [OrderStatus.Confirmed, OrderStatus.Cancelled],
        OrderStatus.Confirmed  => [OrderStatus.Preparing, OrderStatus.Cancelled],
        OrderStatus.Preparing  => [OrderStatus.Ready],
        OrderStatus.Ready      => [OrderStatus.Delivered],
        OrderStatus.Delivered  => [OrderStatus.Completed],
        _                      => []
    };

    // === Testy maszyny stanów ===

    [Fact]
    public void GetAllowedNextStatuses_Pending_ReturnsConfirmedAndCancelled()
    {
        var result = GetAllowedNextStatuses(OrderStatus.Pending);
        result.Should().BeEquivalentTo([OrderStatus.Confirmed, OrderStatus.Cancelled]);
    }

    [Fact]
    public void GetAllowedNextStatuses_Confirmed_ReturnsPreparingAndCancelled()
    {
        var result = GetAllowedNextStatuses(OrderStatus.Confirmed);
        result.Should().BeEquivalentTo([OrderStatus.Preparing, OrderStatus.Cancelled]);
    }

    [Fact]
    public void GetAllowedNextStatuses_Preparing_ReturnsReady()
    {
        var result = GetAllowedNextStatuses(OrderStatus.Preparing);
        result.Should().ContainSingle().Which.Should().Be(OrderStatus.Ready);
    }

    [Fact]
    public void GetAllowedNextStatuses_Ready_ReturnsDelivered()
    {
        var result = GetAllowedNextStatuses(OrderStatus.Ready);
        result.Should().ContainSingle().Which.Should().Be(OrderStatus.Delivered);
    }

    [Fact]
    public void GetAllowedNextStatuses_Delivered_ReturnsCompleted()
    {
        var result = GetAllowedNextStatuses(OrderStatus.Delivered);
        result.Should().ContainSingle().Which.Should().Be(OrderStatus.Completed);
    }

    [Theory]
    [InlineData(OrderStatus.Completed)]
    [InlineData(OrderStatus.Cancelled)]
    public void GetAllowedNextStatuses_TerminalStatus_ReturnsEmpty(OrderStatus terminal)
    {
        var result = GetAllowedNextStatuses(terminal);
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetAllowedNextStatuses_DoesNotAllowSkippingStates()
    {
        // Z Pending nie można przejść bezpośrednio do Ready
        GetAllowedNextStatuses(OrderStatus.Pending).Should().NotContain(OrderStatus.Ready);
        // Z Confirmed nie można przejść bezpośrednio do Completed
        GetAllowedNextStatuses(OrderStatus.Confirmed).Should().NotContain(OrderStatus.Completed);
    }

    // === Testy etykiet statusów (polskie) ===

    private static string GetStatusLabel(OrderStatus s) => s switch
    {
        OrderStatus.Pending    => "Oczekujące",
        OrderStatus.Confirmed  => "Potwierdzone",
        OrderStatus.Preparing  => "W przygotowaniu",
        OrderStatus.Ready      => "Gotowe",
        OrderStatus.Delivered  => "Dostarczone",
        OrderStatus.Completed  => "Zakończone",
        OrderStatus.Cancelled  => "Anulowane",
        _ => s.ToString()
    };

    [Theory]
    [InlineData(OrderStatus.Pending,   "Oczekujące")]
    [InlineData(OrderStatus.Confirmed, "Potwierdzone")]
    [InlineData(OrderStatus.Preparing, "W przygotowaniu")]
    [InlineData(OrderStatus.Ready,     "Gotowe")]
    [InlineData(OrderStatus.Delivered, "Dostarczone")]
    [InlineData(OrderStatus.Completed, "Zakończone")]
    [InlineData(OrderStatus.Cancelled, "Anulowane")]
    public void GetStatusLabel_ReturnsPolishLabel(OrderStatus status, string expected)
    {
        GetStatusLabel(status).Should().Be(expected);
    }

    [Fact]
    public void GetStatusLabel_AllEnumValues_HavePolishTranslation()
    {
        // Wszystkie zdefiniowane statusy muszą mieć polską etykietę (nie fallback .ToString())
        foreach (var status in Enum.GetValues<OrderStatus>())
        {
            var label = GetStatusLabel(status);
            label.Should().NotBe(status.ToString(),
                because: $"Status {status} powinien mieć polską etykietę, a nie fallback");
        }
    }

    // === Testy etykiet typów zamówień ===

    private static string GetTypeLabel(OrderType t) => t switch
    {
        OrderType.DineIn   => "Na miejscu",
        OrderType.TakeAway => "Na wynos",
        OrderType.Delivery => "Dostawa",
        _ => t.ToString()
    };

    [Theory]
    [InlineData(OrderType.DineIn,   "Na miejscu")]
    [InlineData(OrderType.TakeAway, "Na wynos")]
    [InlineData(OrderType.Delivery, "Dostawa")]
    public void GetTypeLabel_ReturnsPolishLabel(OrderType type, string expected)
    {
        GetTypeLabel(type).Should().Be(expected);
    }

    [Fact]
    public void GetTypeLabel_AllEnumValues_HavePolishTranslation()
    {
        foreach (var type in Enum.GetValues<OrderType>())
        {
            var label = GetTypeLabel(type);
            label.Should().NotBe(type.ToString(),
                because: $"Typ {type} powinien mieć polską etykietę, a nie fallback");
        }
    }

    // === Testy poprawności modelu Order ===

    [Fact]
    public void Order_DefaultStatus_IsPending()
    {
        var order = new Order();
        order.Status.Should().Be(OrderStatus.Pending);
    }

    [Fact]
    public void Order_DefaultType_IsDineIn()
    {
        var order = new Order();
        order.Type.Should().Be(OrderType.DineIn);
    }

    [Fact]
    public void Order_TotalAmount_DefaultIsZero()
    {
        var order = new Order();
        order.TotalAmount.Should().Be(0);
    }
}

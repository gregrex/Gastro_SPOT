using GastroSpot.Shared.Models;

namespace GastroSpot.Shared.Domain;

public static class OrderBusinessRules
{
    private static readonly Dictionary<OrderStatus, HashSet<OrderStatus>> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Preparing, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.Ready],
        [OrderStatus.Ready] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [OrderStatus.Completed],
        [OrderStatus.Completed] = [],
        [OrderStatus.Cancelled] = []
    };

    public static void ValidateOrderTypeConsistency(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        switch (order.Type)
        {
            case OrderType.DineIn when order.TableNumber <= 0:
                throw new DomainValidationException(
                    "ORDER_DINEIN_TABLE_REQUIRED",
                    "Dla zamówienia na miejscu numer stolika musi być większy od zera.");

            case OrderType.DineIn when !string.IsNullOrWhiteSpace(order.DeliveryAddress):
                throw new DomainValidationException(
                    "ORDER_DINEIN_DELIVERY_ADDRESS_FORBIDDEN",
                    "Adres dostawy jest niedozwolony dla zamówienia na miejscu.");

            case OrderType.TakeAway when order.TableNumber > 0:
                throw new DomainValidationException(
                    "ORDER_TAKEAWAY_TABLE_FORBIDDEN",
                    "Numer stolika jest niedozwolony dla zamówienia na wynos.");

            case OrderType.TakeAway when !string.IsNullOrWhiteSpace(order.DeliveryAddress):
                throw new DomainValidationException(
                    "ORDER_TAKEAWAY_DELIVERY_ADDRESS_FORBIDDEN",
                    "Adres dostawy jest niedozwolony dla zamówienia na wynos.");

            case OrderType.Delivery when string.IsNullOrWhiteSpace(order.DeliveryAddress):
                throw new DomainValidationException(
                    "ORDER_DELIVERY_ADDRESS_REQUIRED",
                    "Dla zamówienia z dostawą adres dostawy jest wymagany.");

            case OrderType.Delivery when order.TableNumber > 0:
                throw new DomainValidationException(
                    "ORDER_DELIVERY_TABLE_FORBIDDEN",
                    "Numer stolika jest niedozwolony dla zamówienia z dostawą.");
        }
    }

    public static void ValidateItemsForCreate(IReadOnlyCollection<OrderItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (items.Count == 0)
        {
            throw new DomainValidationException(
                "ORDER_ITEMS_REQUIRED",
                "Zamówienie musi zawierać co najmniej jedną pozycję.");
        }

        foreach (var item in items)
        {
            if (item.Quantity <= 0)
            {
                throw new DomainValidationException(
                    "ORDER_ITEM_INVALID_QUANTITY",
                    $"Pozycja menu #{item.MenuItemId} ma niepoprawną ilość.");
            }

            if (item.UnitPrice < 0m)
            {
                throw new DomainValidationException(
                    "ORDER_ITEM_NEGATIVE_UNIT_PRICE",
                    $"Pozycja menu #{item.MenuItemId} ma ujemną cenę jednostkową.");
            }
        }
    }

    public static decimal CalculateTotalAmount(IReadOnlyCollection<OrderItem> items) =>
        items.Sum(item => item.UnitPrice * item.Quantity);

    public static void EnsureValidStatusTransition(OrderStatus currentStatus, OrderStatus newStatus)
    {
        if (currentStatus == newStatus)
        {
            throw new DomainValidationException(
                "ORDER_STATUS_NOOP",
                "Nowy status musi różnić się od bieżącego statusu.");
        }

        if (!AllowedTransitions.TryGetValue(currentStatus, out var allowed) || !allowed.Contains(newStatus))
        {
            throw new DomainValidationException(
                "ORDER_STATUS_INVALID_TRANSITION",
                $"Niedozwolona zmiana statusu: {currentStatus} -> {newStatus}.");
        }
    }
}

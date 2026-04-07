namespace GastroSpot.Shared.Models;

/// <summary>
/// Scentralizowane metody pomocnicze do wyświetlania etykiet i kolorów statusów/typów zamówień.
/// Eliminuje duplikację identycznych switch-expressions rozsiane po wielu widokach Blazor.
/// </summary>
public static class OrderHelpers
{
    public static string GetStatusLabel(OrderStatus s) => s switch
    {
        OrderStatus.Pending    => "Oczekujące",
        OrderStatus.Confirmed  => "Potwierdzone",
        OrderStatus.Preparing  => "W przygotowaniu",
        OrderStatus.Ready      => "Gotowe",
        OrderStatus.Delivered  => "Dostarczone",
        OrderStatus.Completed  => "Zakończone",
        OrderStatus.Cancelled  => "Anulowane",
        _                      => s.ToString()
    };

    public static string GetStatusColor(OrderStatus s) => s switch
    {
        OrderStatus.Pending    => "warning",
        OrderStatus.Confirmed  => "info",
        OrderStatus.Preparing  => "primary",
        OrderStatus.Ready      => "success",
        OrderStatus.Delivered  => "success",
        OrderStatus.Completed  => "secondary",
        OrderStatus.Cancelled  => "danger",
        _                      => "secondary"
    };

    public static string GetTypeLabel(OrderType t) => t switch
    {
        OrderType.DineIn   => "Na miejscu",
        OrderType.TakeAway => "Na wynos",
        OrderType.Delivery => "Dostawa",
        _                  => t.ToString()
    };

    public static string GetRestaurantStatusLabel(RestaurantStatus s) => s switch
    {
        RestaurantStatus.Active           => "Aktywna",
        RestaurantStatus.Inactive         => "Nieaktywna",
        RestaurantStatus.UnderMaintenance => "W remoncie",
        RestaurantStatus.Closed           => "Zamknięta",
        _                                 => s.ToString()
    };

    public static string GetRestaurantStatusColor(RestaurantStatus s) => s switch
    {
        RestaurantStatus.Active           => "success",
        RestaurantStatus.Inactive         => "secondary",
        RestaurantStatus.Closed           => "danger",
        _                                 => "warning"
    };

    public static string GetMenuCategoryLabel(MenuCategory c) => c switch
    {
        MenuCategory.Starter   => "Przystawki",
        MenuCategory.Main      => "Dania główne",
        MenuCategory.Dessert   => "Desery",
        MenuCategory.Beverage  => "Napoje",
        MenuCategory.Side      => "Dodatki",
        MenuCategory.Special   => "Specjały",
        _                      => c.ToString()
    };
}

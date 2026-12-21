using System.ComponentModel.DataAnnotations;

namespace GastroSpot.Shared.Models;

public class Order
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Restauracja jest wymagana")]
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz poprawną restaurację")]
    public int RestaurantId { get; set; }

    [Required(ErrorMessage = "Imię i nazwisko klienta jest wymagane")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Imię i nazwisko musi mieć od 2 do 100 znaków")]
    public string CustomerName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Nieprawidłowy numer telefonu")]
    [StringLength(30, ErrorMessage = "Numer telefonu nie może przekraczać 30 znaków")]
    public string? CustomerPhone { get; set; }

    [EmailAddress(ErrorMessage = "Nieprawidłowy adres e-mail")]
    [StringLength(200, ErrorMessage = "Adres e-mail nie może przekraczać 200 znaków")]
    public string? CustomerEmail { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public OrderType Type { get; set; } = OrderType.DineIn;

    public decimal TotalAmount { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public string? CreatedByUserId { get; set; }

    public DateTime? DeliveryTime { get; set; }

    public string? UpdatedByUserId { get; set; }

    [StringLength(1000, ErrorMessage = "Instrukcje specjalne nie mogą przekraczać 1000 znaków")]
    public string? SpecialInstructions { get; set; }

    [Range(0, 999, ErrorMessage = "Numer stolika musi być między 0 a 999")]
    public int TableNumber { get; set; }

    [StringLength(500, ErrorMessage = "Adres dostawy nie może przekraczać 500 znaków")]
    public string? DeliveryAddress { get; set; }

    [StringLength(64, ErrorMessage = "ClientRequestId nie może przekraczać 64 znaków")]
    public string? ClientRequestId { get; set; }

    // Navigation
    public Restaurant? Restaurant { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int MenuItemId { get; set; }

    [Range(1, 999, ErrorMessage = "Ilość musi być między 1 a 999")]
    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }

    [StringLength(500, ErrorMessage = "Notatka nie może przekraczać 500 znaków")]
    public string? Notes { get; set; }

    // Navigation
    public Order? Order { get; set; }
    public MenuItem? MenuItem { get; set; }
}

public enum OrderStatus
{
    Pending,
    Confirmed,
    Preparing,
    Ready,
    Delivered,
    Completed,
    Cancelled
}

public enum OrderType
{
    DineIn,
    TakeAway,
    Delivery
}

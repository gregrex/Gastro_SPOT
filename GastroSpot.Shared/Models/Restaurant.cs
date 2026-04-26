using System.ComponentModel.DataAnnotations;

namespace GastroSpot.Shared.Models;

public class Restaurant
{
    public int Id { get; set; }
    
    [Required(ErrorMessage = "Nazwa jest wymagana")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nazwa musi mieć od 2 do 100 znaków")]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(500, ErrorMessage = "Opis nie może przekraczać 500 znaków")]
    public string? Description { get; set; }
    
    [Required(ErrorMessage = "Adres jest wymagany")]
    [StringLength(200, ErrorMessage = "Adres nie może przekraczać 200 znaków")]
    public string Address { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Miasto jest wymagane")]
    [StringLength(50, ErrorMessage = "Miasto nie może przekraczać 50 znaków")]
    public string City { get; set; } = string.Empty;
    
    [RegularExpression(@"^\d{2}-\d{3}$", ErrorMessage = "Kod pocztowy musi być w formacie XX-XXX")]
    [StringLength(20, ErrorMessage = "Kod pocztowy nie może przekraczać 20 znaków")]
    public string? PostalCode { get; set; }
    
    [Phone(ErrorMessage = "Nieprawidłowy numer telefonu")]
    public string? Phone { get; set; }
    
    [EmailAddress(ErrorMessage = "Nieprawidłowy adres e-mail")]
    public string? Email { get; set; }
    
    [Url(ErrorMessage = "Nieprawidłowy adres URL strony")]
    public string? Website { get; set; }
    
    public RestaurantStatus Status { get; set; } = RestaurantStatus.Active;
    
    [Range(0, 9999, ErrorMessage = "Pojemność musi być między 0 a 9999")]
    public int Capacity { get; set; }
    
    public decimal AverageRating { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? CreatedByUserId { get; set; }

    public string? ManagerUserId { get; set; }
    
    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedByUserId { get; set; }
    
    [Url(ErrorMessage = "Nieprawidłowy adres URL zdjęcia")]
    [StringLength(2048, ErrorMessage = "Adres URL zdjęcia nie może przekraczać 2048 znaków")]
    public string? ImageUrl { get; set; }
    
    // Navigation
    public List<MenuItem> MenuItems { get; set; } = new();
}

public enum RestaurantStatus
{
    Active,
    Inactive,
    UnderMaintenance,
    Closed
}

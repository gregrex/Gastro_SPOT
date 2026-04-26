using System.ComponentModel.DataAnnotations;

namespace GastroSpot.Shared.Models;

public class MenuItem
{
    public int Id { get; set; }
    
    public int RestaurantId { get; set; }
    
    [Required(ErrorMessage = "Nazwa jest wymagana")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nazwa musi mieć od 2 do 100 znaków")]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(500, ErrorMessage = "Opis nie może przekraczać 500 znaków")]
    public string? Description { get; set; }
    
    [Required(ErrorMessage = "Cena jest wymagana")]
    [Range(0.01, 10000, ErrorMessage = "Cena musi być między 0,01 a 10000")]
    public decimal Price { get; set; }
    
    public MenuCategory Category { get; set; } = MenuCategory.Main;
    
    public bool IsAvailable { get; set; } = true;
    
    public bool IsVegetarian { get; set; }
    
    public bool IsVegan { get; set; }
    
    public bool IsGlutenFree { get; set; }
    
    [Range(0, 999, ErrorMessage = "Czas przygotowania musi być między 0 a 999 minut")]
    public int PreparationTime { get; set; } // in minutes
    
    [Url(ErrorMessage = "Nieprawidłowy adres URL zdjęcia")]
    [StringLength(2048, ErrorMessage = "Adres URL zdjęcia nie może przekraczać 2048 znaków")]
    public string? ImageUrl { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? CreatedByUserId { get; set; }
    
    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedByUserId { get; set; }
    
    // Navigation
    public Restaurant? Restaurant { get; set; }
}

public enum MenuCategory
{
    Starter,
    Main,
    Dessert,
    Beverage,
    Side,
    Special
}

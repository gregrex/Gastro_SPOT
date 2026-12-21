using GastroSpot.Shared.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GastroSpot.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<PrivacyRequest> PrivacyRequests => Set<PrivacyRequest>();
    public DbSet<PrivacyRequestEvent> PrivacyRequestEvents => Set<PrivacyRequestEvent>();
    public DbSet<DocumentAcceptanceRecord> DocumentAcceptanceRecords => Set<DocumentAcceptanceRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.PreferredAppName).IsRequired().HasMaxLength(100);
            e.Property(u => u.PreferredCurrency).IsRequired().HasMaxLength(10);
            e.Property(u => u.PreferredTimeZone).IsRequired().HasMaxLength(100);
            e.Property(u => u.PreferredLanguage).IsRequired().HasMaxLength(10);
            e.Property(u => u.ItemsPerPage).HasDefaultValue(UserPreferences.DefaultItemsPerPage);
            e.Property(u => u.DefaultOrderType).IsRequired().HasMaxLength(50);
        });

        builder.Entity<Restaurant>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Name).IsRequired().HasMaxLength(100);
            e.Property(r => r.Address).IsRequired().HasMaxLength(200);
            e.Property(r => r.City).IsRequired().HasMaxLength(50);
            e.Property(r => r.PostalCode).HasMaxLength(20);
            e.Property(r => r.Phone).HasMaxLength(30);
            e.Property(r => r.Email).HasMaxLength(200);
            e.Property(r => r.Website).HasMaxLength(500);
            e.Property(r => r.CreatedByUserId).HasMaxLength(450);
            e.Property(r => r.ManagerUserId).HasMaxLength(450);
            e.Property(r => r.UpdatedByUserId).HasMaxLength(450);
            e.Property(r => r.AverageRating).HasPrecision(3, 2);
            e.HasMany(r => r.MenuItems).WithOne(m => m.Restaurant).HasForeignKey(m => m.RestaurantId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MenuItem>(e =>
        {
            e.HasKey(m => m.Id);
            e.Property(m => m.Name).IsRequired().HasMaxLength(100);
            e.Property(m => m.Description).HasMaxLength(500);
            e.Property(m => m.CreatedByUserId).HasMaxLength(450);
            e.Property(m => m.UpdatedByUserId).HasMaxLength(450);
            e.Property(m => m.Price).HasPrecision(10, 2);
        });

        builder.Entity<Order>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.CustomerName).IsRequired().HasMaxLength(100);
            e.Property(o => o.CustomerPhone).HasMaxLength(30);
            e.Property(o => o.CustomerEmail).HasMaxLength(200);
            e.Property(o => o.CreatedByUserId).HasMaxLength(450);
            e.Property(o => o.UpdatedByUserId).HasMaxLength(450);
            e.Property(o => o.TotalAmount).HasPrecision(12, 2);
            e.Property(o => o.DeliveryAddress).HasMaxLength(500);
            e.Property(o => o.SpecialInstructions).HasMaxLength(1000);
            e.Property(o => o.ClientRequestId).HasMaxLength(64);
            e.HasIndex(o => o.ClientRequestId).IsUnique().HasFilter("\"ClientRequestId\" IS NOT NULL");
            e.HasOne(o => o.Restaurant).WithMany().HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(o => o.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<OrderItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.UnitPrice).HasPrecision(10, 2);
            e.Property(i => i.TotalPrice).HasPrecision(10, 2);
            e.Property(i => i.Notes).HasMaxLength(500);
            e.HasOne(i => i.MenuItem).WithMany().HasForeignKey(i => i.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PrivacyRequest>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.UserId).HasMaxLength(450);
            e.Property(r => r.RequesterEmail).IsRequired().HasMaxLength(320);
            e.Property(r => r.Details).HasMaxLength(4000);
            e.HasIndex(r => new { r.UserId, r.SubmittedAtUtc });
            e.HasMany(r => r.Events).WithOne(h => h.PrivacyRequest).HasForeignKey(h => h.PrivacyRequestId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PrivacyRequestEvent>(e =>
        {
            e.HasKey(h => h.Id);
            e.Property(h => h.Description).IsRequired().HasMaxLength(1000);
        });

        builder.Entity<DocumentAcceptanceRecord>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.UserId).IsRequired().HasMaxLength(450);
            e.Property(a => a.Version).IsRequired().HasMaxLength(100);
            e.Property(a => a.IpAddress).HasMaxLength(64);
            e.Property(a => a.Source).IsRequired().HasMaxLength(50);
            e.HasIndex(a => new { a.UserId, a.DocumentType, a.Version });
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        SeedData(builder);
    }

    private static void SeedData(ModelBuilder builder)
    {
        var now = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var orderDate1 = new DateTime(2024, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        var orderDate2 = new DateTime(2024, 1, 15, 14, 0, 0, DateTimeKind.Utc);
        var orderDate3 = new DateTime(2024, 1, 16, 10, 0, 0, DateTimeKind.Utc);
        var orderDate4 = new DateTime(2024, 1, 16, 18, 0, 0, DateTimeKind.Utc);
        var orderDate5 = new DateTime(2024, 1, 17, 11, 0, 0, DateTimeKind.Utc);

        builder.Entity<Restaurant>().HasData(
            new Restaurant { Id = 1, Name = "La Bella Italia", Description = "Authentic Italian cuisine in the heart of Warsaw", Address = "ul. Nowy Świat 15", City = "Warsaw", PostalCode = "00-029", Phone = "+48 22 123 45 67", Email = "info@labellaitalia.pl", Status = RestaurantStatus.Active, Capacity = 60, AverageRating = 4.5m, CreatedAt = now },
            new Restaurant { Id = 2, Name = "Sushi Master", Description = "Premium Japanese sushi and fusion dishes", Address = "ul. Floriańska 22", City = "Kraków", PostalCode = "31-021", Phone = "+48 12 987 65 43", Email = "hello@sushimaster.pl", Status = RestaurantStatus.Active, Capacity = 40, AverageRating = 4.8m, CreatedAt = now },
            new Restaurant { Id = 3, Name = "The Green Garden", Description = "Farm-to-table vegetarian and vegan restaurant", Address = "ul. Długi Targ 10", City = "Gdańsk", PostalCode = "80-828", Phone = "+48 58 555 66 77", Email = "contact@thegreengarden.pl", Status = RestaurantStatus.Active, Capacity = 50, AverageRating = 4.6m, CreatedAt = now }
        );

        builder.Entity<MenuItem>().HasData(
            new MenuItem { Id = 1, RestaurantId = 1, Name = "Spaghetti Carbonara", Description = "Classic Roman pasta", Price = 32.00m, Category = MenuCategory.Main, IsAvailable = true, PreparationTime = 15, CreatedAt = now },
            new MenuItem { Id = 2, RestaurantId = 1, Name = "Margherita Pizza", Description = "Tomato, mozzarella, basil", Price = 28.00m, Category = MenuCategory.Main, IsAvailable = true, IsVegetarian = true, PreparationTime = 20, CreatedAt = now },
            new MenuItem { Id = 3, RestaurantId = 1, Name = "Tiramisu", Description = "Classic Italian dessert", Price = 18.00m, Category = MenuCategory.Dessert, IsAvailable = true, IsVegetarian = true, PreparationTime = 5, CreatedAt = now },
            new MenuItem { Id = 4, RestaurantId = 2, Name = "Salmon Nigiri (8 pcs)", Description = "Fresh Atlantic salmon", Price = 42.00m, Category = MenuCategory.Main, IsAvailable = true, IsGlutenFree = true, PreparationTime = 10, CreatedAt = now },
            new MenuItem { Id = 5, RestaurantId = 2, Name = "Dragon Roll", Description = "Shrimp tempura, avocado", Price = 38.00m, Category = MenuCategory.Main, IsAvailable = true, PreparationTime = 12, CreatedAt = now },
            new MenuItem { Id = 6, RestaurantId = 3, Name = "Buddha Bowl", Description = "Quinoa, roasted veggies, tahini", Price = 34.00m, Category = MenuCategory.Main, IsAvailable = true, IsVegetarian = true, IsVegan = true, IsGlutenFree = true, PreparationTime = 10, CreatedAt = now },
            new MenuItem { Id = 7, RestaurantId = 3, Name = "Avocado Toast", Description = "Sourdough, avocado, poached egg", Price = 22.00m, Category = MenuCategory.Starter, IsAvailable = true, IsVegetarian = true, PreparationTime = 8, CreatedAt = now }
        );

        builder.Entity<Order>().HasData(
            new Order { Id = 1, RestaurantId = 1, CustomerName = "Jan Kowalski", CustomerPhone = "+48 600 100 200", CustomerEmail = "jan.kowalski@example.pl", Status = OrderStatus.Pending, Type = OrderType.DineIn, TotalAmount = 88.00m, OrderDate = orderDate1, TableNumber = 5 },
            new Order { Id = 2, RestaurantId = 2, CustomerName = "Anna Nowak", CustomerPhone = "+48 601 200 300", CustomerEmail = "anna.nowak@example.pl", Status = OrderStatus.Completed, Type = OrderType.TakeAway, TotalAmount = 80.00m, OrderDate = orderDate2 },
            new Order { Id = 3, RestaurantId = 3, CustomerName = "Piotr Wiśniewski", CustomerPhone = "+48 602 300 400", CustomerEmail = "piotr.wisniewski@example.pl", Status = OrderStatus.Preparing, Type = OrderType.DineIn, TotalAmount = 56.00m, OrderDate = orderDate3, TableNumber = 2 },
            new Order { Id = 4, RestaurantId = 1, CustomerName = "Maria Kowalczyk", CustomerEmail = "m.kowalczyk@example.pl", Status = OrderStatus.Ready, Type = OrderType.Delivery, TotalAmount = 64.00m, OrderDate = orderDate4, DeliveryAddress = "ul. Marszałkowska 10, Warsaw" },
            new Order { Id = 5, RestaurantId = 2, CustomerName = "Tomasz Dąbrowski", CustomerEmail = "t.dabrowski@example.pl", Status = OrderStatus.Delivered, Type = OrderType.TakeAway, TotalAmount = 84.00m, OrderDate = orderDate5 }
        );

        builder.Entity<OrderItem>().HasData(
            new OrderItem { Id = 1, OrderId = 1, MenuItemId = 2, Quantity = 2, UnitPrice = 28.00m, TotalPrice = 56.00m },
            new OrderItem { Id = 2, OrderId = 1, MenuItemId = 1, Quantity = 1, UnitPrice = 32.00m, TotalPrice = 32.00m },
            new OrderItem { Id = 3, OrderId = 2, MenuItemId = 4, Quantity = 1, UnitPrice = 42.00m, TotalPrice = 42.00m },
            new OrderItem { Id = 4, OrderId = 2, MenuItemId = 5, Quantity = 1, UnitPrice = 38.00m, TotalPrice = 38.00m },
            new OrderItem { Id = 5, OrderId = 3, MenuItemId = 6, Quantity = 1, UnitPrice = 34.00m, TotalPrice = 34.00m },
            new OrderItem { Id = 6, OrderId = 3, MenuItemId = 7, Quantity = 1, UnitPrice = 22.00m, TotalPrice = 22.00m },
            new OrderItem { Id = 7, OrderId = 4, MenuItemId = 3, Quantity = 2, UnitPrice = 18.00m, TotalPrice = 36.00m },
            new OrderItem { Id = 8, OrderId = 4, MenuItemId = 2, Quantity = 1, UnitPrice = 28.00m, TotalPrice = 28.00m },
            new OrderItem { Id = 9, OrderId = 5, MenuItemId = 4, Quantity = 2, UnitPrice = 42.00m, TotalPrice = 84.00m }
        );
    }
}

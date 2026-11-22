using GastroSpot.Shared.Models;

namespace GastroSpot.Shared.Services;

public interface IMenuItemService
{
    Task<List<MenuItem>> GetAllAsync();
    Task<PagedResult<MenuItem>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, string? searchTerm = null);
    Task<List<MenuItem>> GetByRestaurantIdAsync(int restaurantId);
    Task<MenuItem?> GetByIdAsync(int id);
    Task<MenuItem> CreateAsync(MenuItem menuItem);
    Task<MenuItem> UpdateAsync(MenuItem menuItem);
    Task DeleteAsync(int id);
    Task<List<MenuItem>> SearchAsync(int restaurantId, string searchTerm);
}

public class MockMenuItemService : IMenuItemService
{
    private readonly List<MenuItem> _menuItems;
    private int _nextId = 10;

    public MockMenuItemService()
    {
        _menuItems = new List<MenuItem>
        {
            // La Bella Italia (RestaurantId = 1)
            new MenuItem
            {
                Id = 1,
                RestaurantId = 1,
                Name = "Margherita Pizza",
                Description = "Classic tomato, mozzarella, and basil",
                Price = 35.00m,
                Category = MenuCategory.Main,
                IsAvailable = true,
                IsVegetarian = true,
                PreparationTime = 15,
                ImageUrl = "https://via.placeholder.com/300x200?text=Margherita"
            },
            new MenuItem
            {
                Id = 2,
                RestaurantId = 1,
                Name = "Tiramisu",
                Description = "Italian coffee-flavored dessert",
                Price = 18.00m,
                Category = MenuCategory.Dessert,
                IsAvailable = true,
                IsVegetarian = true,
                PreparationTime = 5
            },
            new MenuItem
            {
                Id = 3,
                RestaurantId = 1,
                Name = "Bruschetta",
                Description = "Grilled bread with tomatoes and basil",
                Price = 22.00m,
                Category = MenuCategory.Starter,
                IsAvailable = true,
                IsVegetarian = true,
                IsVegan = true,
                PreparationTime = 10
            },
            // Sushi Master (RestaurantId = 2)
            new MenuItem
            {
                Id = 4,
                RestaurantId = 2,
                Name = "California Roll",
                Description = "Crab, avocado, cucumber",
                Price = 42.00m,
                Category = MenuCategory.Main,
                IsAvailable = true,
                PreparationTime = 20
            },
            new MenuItem
            {
                Id = 5,
                RestaurantId = 2,
                Name = "Miso Soup",
                Description = "Traditional Japanese soup",
                Price = 12.00m,
                Category = MenuCategory.Starter,
                IsAvailable = true,
                IsVegetarian = true,
                PreparationTime = 5
            },
            // The Green Garden (RestaurantId = 3)
            new MenuItem
            {
                Id = 6,
                RestaurantId = 3,
                Name = "Buddha Bowl",
                Description = "Quinoa, vegetables, tahini dressing",
                Price = 38.00m,
                Category = MenuCategory.Main,
                IsAvailable = true,
                IsVegetarian = true,
                IsVegan = true,
                PreparationTime = 12
            },
            new MenuItem
            {
                Id = 7,
                RestaurantId = 3,
                Name = "Green Smoothie",
                Description = "Spinach, banana, almond milk",
                Price = 15.00m,
                Category = MenuCategory.Beverage,
                IsAvailable = true,
                IsVegetarian = true,
                IsVegan = true,
                PreparationTime = 5
            }
        };
    }

    public Task<List<MenuItem>> GetAllAsync()
    {
        return Task.FromResult(_menuItems.OrderBy(m => m.RestaurantId).ThenBy(m => m.Name).ToList());
    }

    public Task<PagedResult<MenuItem>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, string? searchTerm = null)
    {
        (pageNumber, pageSize) = PagedResult<MenuItem>.Normalize(pageNumber, pageSize);
        var query = _menuItems.AsEnumerable();
        if (restaurantId.HasValue)
            query = query.Where(m => m.RestaurantId == restaurantId.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(m => m.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (m.Description?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false));

        var ordered = query.OrderBy(m => m.RestaurantId).ThenBy(m => m.Category).ThenBy(m => m.Name).ToList();
        return Task.FromResult(new PagedResult<MenuItem>(
            ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            ordered.Count, pageNumber, pageSize));
    }

    public Task<List<MenuItem>> GetByRestaurantIdAsync(int restaurantId)
    {
        var items = _menuItems
            .Where(m => m.RestaurantId == restaurantId)
            .OrderBy(m => m.Category)
            .ThenBy(m => m.Name)
            .ToList();
        return Task.FromResult(items);
    }

    public Task<MenuItem?> GetByIdAsync(int id)
    {
        var item = _menuItems.FirstOrDefault(m => m.Id == id);
        return Task.FromResult(item);
    }

    public Task<MenuItem> CreateAsync(MenuItem menuItem)
    {
        menuItem.Id = _nextId++;
        menuItem.CreatedAt = DateTime.UtcNow;
        _menuItems.Add(menuItem);
        return Task.FromResult(menuItem);
    }

    public Task<MenuItem> UpdateAsync(MenuItem menuItem)
    {
        var existing = _menuItems.FirstOrDefault(m => m.Id == menuItem.Id);
        if (existing != null)
        {
            var index = _menuItems.IndexOf(existing);
            menuItem.UpdatedAt = DateTime.UtcNow;
            _menuItems[index] = menuItem;
        }
        return Task.FromResult(menuItem);
    }

    public Task DeleteAsync(int id)
    {
        var item = _menuItems.FirstOrDefault(m => m.Id == id);
        if (item != null)
        {
            _menuItems.Remove(item);
        }
        return Task.CompletedTask;
    }

    public Task<List<MenuItem>> SearchAsync(int restaurantId, string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return GetByRestaurantIdAsync(restaurantId);

        var results = _menuItems
            .Where(m => m.RestaurantId == restaurantId &&
                       (m.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                        (m.Description?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false)))
            .ToList();

        return Task.FromResult(results);
    }
}

using GastroSpot.Shared.Models;

namespace GastroSpot.Shared.Services;

public interface IRestaurantService
{
    Task<List<Restaurant>> GetAllAsync();
    Task<PagedResult<Restaurant>> GetPageAsync(int pageNumber, int pageSize, string? searchTerm = null);
    Task<Restaurant?> GetByIdAsync(int id);
    Task<Restaurant> CreateAsync(Restaurant restaurant);
    Task<Restaurant> UpdateAsync(Restaurant restaurant);
    Task DeleteAsync(int id);
    Task<List<Restaurant>> SearchAsync(string searchTerm);
}

public class MockRestaurantService : IRestaurantService
{
    private readonly List<Restaurant> _restaurants;
    private int _nextId = 4;

    public MockRestaurantService()
    {
        _restaurants = new List<Restaurant>
        {
            new Restaurant
            {
                Id = 1,
                Name = "La Bella Italia",
                Description = "Authentic Italian cuisine with a modern twist",
                Address = "123 Main Street",
                City = "Warsaw",
                PostalCode = "00-001",
                Phone = "+48 22 123 4567",
                Email = "contact@labella.pl",
                Website = "https://labella.pl",
                Status = RestaurantStatus.Active,
                Capacity = 80,
                AverageRating = 4.5m,
                ImageUrl = "https://via.placeholder.com/400x300?text=La+Bella+Italia",
                CreatedAt = DateTime.UtcNow.AddMonths(-6)
            },
            new Restaurant
            {
                Id = 2,
                Name = "Sushi Master",
                Description = "Premium Japanese sushi and sashimi",
                Address = "456 Oak Avenue",
                City = "Krakow",
                PostalCode = "30-001",
                Phone = "+48 12 345 6789",
                Email = "info@sushimaster.pl",
                Status = RestaurantStatus.Active,
                Capacity = 60,
                AverageRating = 4.8m,
                ImageUrl = "https://via.placeholder.com/400x300?text=Sushi+Master",
                CreatedAt = DateTime.UtcNow.AddMonths(-3)
            },
            new Restaurant
            {
                Id = 3,
                Name = "The Green Garden",
                Description = "Fresh vegetarian and vegan options",
                Address = "789 Park Lane",
                City = "Gdansk",
                PostalCode = "80-001",
                Phone = "+48 58 987 6543",
                Email = "hello@greengarden.pl",
                Website = "https://greengarden.pl",
                Status = RestaurantStatus.Active,
                Capacity = 40,
                AverageRating = 4.3m,
                ImageUrl = "https://via.placeholder.com/400x300?text=Green+Garden",
                CreatedAt = DateTime.UtcNow.AddMonths(-1)
            }
        };
    }

    public Task<List<Restaurant>> GetAllAsync()
    {
        return Task.FromResult(_restaurants.OrderBy(r => r.Name).ToList());
    }

    public Task<PagedResult<Restaurant>> GetPageAsync(int pageNumber, int pageSize, string? searchTerm = null)
    {
        (pageNumber, pageSize) = PagedResult<Restaurant>.Normalize(pageNumber, pageSize);
        var query = _restaurants.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(r => r.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                r.City.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (r.Description?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var ordered = query.OrderBy(r => r.Name).ToList();
        return Task.FromResult(new PagedResult<Restaurant>(
            ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            ordered.Count, pageNumber, pageSize));
    }

    public Task<Restaurant?> GetByIdAsync(int id)
    {
        var restaurant = _restaurants.FirstOrDefault(r => r.Id == id);
        return Task.FromResult(restaurant);
    }

    public Task<Restaurant> CreateAsync(Restaurant restaurant)
    {
        restaurant.Id = _nextId++;
        restaurant.CreatedAt = DateTime.UtcNow;
        _restaurants.Add(restaurant);
        return Task.FromResult(restaurant);
    }

    public Task<Restaurant> UpdateAsync(Restaurant restaurant)
    {
        var existing = _restaurants.FirstOrDefault(r => r.Id == restaurant.Id);
        if (existing != null)
        {
            var index = _restaurants.IndexOf(existing);
            restaurant.UpdatedAt = DateTime.UtcNow;
            _restaurants[index] = restaurant;
        }
        return Task.FromResult(restaurant);
    }

    public Task DeleteAsync(int id)
    {
        var restaurant = _restaurants.FirstOrDefault(r => r.Id == id);
        if (restaurant != null)
        {
            _restaurants.Remove(restaurant);
        }
        return Task.CompletedTask;
    }

    public Task<List<Restaurant>> SearchAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return GetAllAsync();

        var results = _restaurants
            .Where(r => r.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                       r.City.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                       (r.Description?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

        return Task.FromResult(results);
    }
}

using GastroSpot.Infrastructure.Data;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

public class EfRestaurantService : IRestaurantService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly ILogger<EfRestaurantService> _logger;

    public EfRestaurantService(IDbContextFactory<ApplicationDbContext> factory, ILogger<EfRestaurantService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<List<Restaurant>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Restaurants.OrderBy(r => r.Name).ToListAsync();
    }

    public async Task<Restaurant?> GetByIdAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Restaurants.Include(r => r.MenuItems).FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Restaurant> CreateAsync(Restaurant restaurant)
    {
        await using var db = await _factory.CreateDbContextAsync();
        restaurant.CreatedAt = DateTime.UtcNow;
        db.Restaurants.Add(restaurant);
        await db.SaveChangesAsync();
        _logger.LogInformation("Dodano restaurację: '{Name}' (Id={Id})", restaurant.Name, restaurant.Id);
        return restaurant;
    }

    public async Task<Restaurant> UpdateAsync(Restaurant restaurant)
    {
        await using var db = await _factory.CreateDbContextAsync();
        restaurant.UpdatedAt = DateTime.UtcNow;
        db.Restaurants.Update(restaurant);
        await db.SaveChangesAsync();
        _logger.LogInformation("Zaktualizowano restaurację: '{Name}' (Id={Id})", restaurant.Name, restaurant.Id);
        return restaurant;
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.Restaurants.FindAsync(id);
        if (entity != null)
        {
            db.Restaurants.Remove(entity);
            await db.SaveChangesAsync();
            _logger.LogInformation("Usunięto restaurację: '{Name}' (Id={Id})", entity.Name, id);
        }
    }

    public async Task<List<Restaurant>> SearchAsync(string searchTerm)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var q = searchTerm.ToLower();
        return await db.Restaurants
            .Where(r => r.Name.ToLower().Contains(q) || r.City.ToLower().Contains(q) || (r.Description != null && r.Description.ToLower().Contains(q)))
            .OrderBy(r => r.Name)
            .ToListAsync();
    }
}

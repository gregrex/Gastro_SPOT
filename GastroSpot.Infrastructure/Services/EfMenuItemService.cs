using GastroSpot.Infrastructure.Data;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

public class EfMenuItemService : IMenuItemService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly ILogger<EfMenuItemService> _logger;

    public EfMenuItemService(IDbContextFactory<ApplicationDbContext> factory, ILogger<EfMenuItemService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<List<MenuItem>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.MenuItems.Include(m => m.Restaurant).OrderBy(m => m.Name).ToListAsync();
    }

    public async Task<List<MenuItem>> GetByRestaurantIdAsync(int restaurantId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.MenuItems.Where(m => m.RestaurantId == restaurantId).OrderBy(m => m.Category).ThenBy(m => m.Name).ToListAsync();
    }

    public async Task<MenuItem?> GetByIdAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.MenuItems.Include(m => m.Restaurant).FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<MenuItem> CreateAsync(MenuItem menuItem)
    {
        await using var db = await _factory.CreateDbContextAsync();
        menuItem.CreatedAt = DateTime.UtcNow;
        db.MenuItems.Add(menuItem);
        await db.SaveChangesAsync();
        _logger.LogInformation("Dodano pozycję menu: '{Name}' (Id={Id}, RestaurantId={RestaurantId})",
            menuItem.Name, menuItem.Id, menuItem.RestaurantId);
        return menuItem;
    }

    public async Task<MenuItem> UpdateAsync(MenuItem menuItem)
    {
        await using var db = await _factory.CreateDbContextAsync();
        menuItem.UpdatedAt = DateTime.UtcNow;
        db.MenuItems.Update(menuItem);
        await db.SaveChangesAsync();
        _logger.LogInformation("Zaktualizowano pozycję menu: '{Name}' (Id={Id})", menuItem.Name, menuItem.Id);
        return menuItem;
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.MenuItems.FindAsync(id);
        if (entity != null)
        {
            db.MenuItems.Remove(entity);
            await db.SaveChangesAsync();
            _logger.LogInformation("Usunięto pozycję menu: '{Name}' (Id={Id})", entity.Name, id);
        }
    }

    public async Task<List<MenuItem>> SearchAsync(int restaurantId, string searchTerm)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var q = searchTerm.ToLower();
        return await db.MenuItems
            .Where(m => m.RestaurantId == restaurantId &&
                (m.Name.ToLower().Contains(q) || (m.Description != null && m.Description.ToLower().Contains(q))))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }
}

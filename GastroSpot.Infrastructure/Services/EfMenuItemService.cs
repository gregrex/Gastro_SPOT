using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

public class EfMenuItemService : IMenuItemService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly ILogger<EfMenuItemService> _logger;
    private readonly ICurrentUserContext _currentUserContext;

    public EfMenuItemService(
        IDbContextFactory<ApplicationDbContext> factory,
        ILogger<EfMenuItemService> logger,
        ICurrentUserContext currentUserContext)
    {
        _factory = factory;
        _logger = logger;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<MenuItem>> GetAllAsync()
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "MenuItem", "ReadAll");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyMenuItemReadScope(
                db.MenuItems.Include(m => m.Restaurant),
                currentUser)
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    public async Task<PagedResult<MenuItem>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, string? searchTerm = null)
    {
        (pageNumber, pageSize) = PagedResult<MenuItem>.Normalize(pageNumber, pageSize);
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "MenuItem", "ReadPage");
        await using var db = await _factory.CreateDbContextAsync();
        var query = ServiceAuthorizationHelper.ApplyMenuItemReadScope(
            db.MenuItems.Include(m => m.Restaurant), currentUser);
        if (restaurantId.HasValue)
            query = query.Where(m => m.RestaurantId == restaurantId.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term) ||
                (m.Description != null && m.Description.ToLower().Contains(term)));
        }

        var total = await query.CountAsync();
        var items = await query.OrderBy(m => m.RestaurantId).ThenBy(m => m.Category).ThenBy(m => m.Name)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<MenuItem>(items, total, pageNumber, pageSize);
    }

    public async Task<List<MenuItem>> GetByRestaurantIdAsync(int restaurantId)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "MenuItem", "ReadByRestaurant");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyMenuItemReadScope(
                db.MenuItems.Include(m => m.Restaurant),
                currentUser)
            .Where(m => m.RestaurantId == restaurantId)
            .OrderBy(m => m.Category)
            .ThenBy(m => m.Name)
            .ToListAsync();
    }

    public async Task<MenuItem?> GetByIdAsync(int id)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "MenuItem", "ReadById");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyMenuItemReadScope(
                db.MenuItems.Include(m => m.Restaurant),
                currentUser)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<MenuItem> CreateAsync(MenuItem menuItem)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "MenuItem", "Create", Roles.Admin, Roles.Manager);
        await using var db = await _factory.CreateDbContextAsync();
        await ServiceAuthorizationHelper.EnsureManagerOwnsRestaurantAsync(
            db,
            currentUser,
            _logger,
            menuItem.RestaurantId,
            "MenuItem",
            "Create");
        menuItem.CreatedAt = DateTime.UtcNow;
        menuItem.CreatedByUserId = currentUser.UserId;
        db.MenuItems.Add(menuItem);
        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT MenuItemCreated Id={MenuItemId} RestaurantId={RestaurantId} Name={MenuItemName} Category={Category} Price={Price}",
            menuItem.Id,
            menuItem.RestaurantId,
            menuItem.Name,
            menuItem.Category,
            menuItem.Price);
        return menuItem;
    }

    public async Task<MenuItem> UpdateAsync(MenuItem menuItem)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "MenuItem", "Update", Roles.Admin, Roles.Manager);
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.MenuItems.FirstOrDefaultAsync(m => m.Id == menuItem.Id);
        if (existing is null)
            throw new KeyNotFoundException($"Pozycja menu #{menuItem.Id} nie istnieje");

        await ServiceAuthorizationHelper.EnsureManagerOwnsRestaurantAsync(
            db,
            currentUser,
            _logger,
            existing.RestaurantId,
            "MenuItem",
            "Update");

        existing.Name = menuItem.Name;
        existing.Description = menuItem.Description;
        existing.Price = menuItem.Price;
        existing.Category = menuItem.Category;
        existing.IsAvailable = menuItem.IsAvailable;
        existing.IsVegetarian = menuItem.IsVegetarian;
        existing.IsVegan = menuItem.IsVegan;
        existing.IsGlutenFree = menuItem.IsGlutenFree;
        existing.PreparationTime = menuItem.PreparationTime;
        existing.ImageUrl = menuItem.ImageUrl;
        existing.UpdatedAt = DateTime.UtcNow;
        existing.UpdatedByUserId = currentUser.UserId;

        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT MenuItemUpdated Id={MenuItemId} RestaurantId={RestaurantId} Name={MenuItemName} Category={Category} Price={Price}",
            existing.Id,
            existing.RestaurantId,
            existing.Name,
            existing.Category,
            existing.Price);
        return existing;
    }

    public async Task DeleteAsync(int id)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "MenuItem", "Delete", Roles.Admin, Roles.Manager);
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.MenuItems.FindAsync(id);
        if (entity is null)
        {
            _logger.LogWarning("AUDIT MenuItemDeleteSkipped Id={MenuItemId} Reason=NotFound", id);
            return;
        }

        await ServiceAuthorizationHelper.EnsureManagerOwnsRestaurantAsync(
            db,
            currentUser,
            _logger,
            entity.RestaurantId,
            "MenuItem",
            "Delete");

        db.MenuItems.Remove(entity);
        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT MenuItemDeleted Id={MenuItemId} RestaurantId={RestaurantId} Name={MenuItemName}",
            id,
            entity.RestaurantId,
            entity.Name);
    }

    public async Task<List<MenuItem>> SearchAsync(int restaurantId, string searchTerm)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "MenuItem", "Search");
        await using var db = await _factory.CreateDbContextAsync();
        var q = searchTerm.ToLower();
        return await ServiceAuthorizationHelper.ApplyMenuItemReadScope(
                db.MenuItems.Include(m => m.Restaurant),
                currentUser)
            .Where(m => m.RestaurantId == restaurantId &&
                (m.Name.ToLower().Contains(q) || (m.Description != null && m.Description.ToLower().Contains(q))))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }
}

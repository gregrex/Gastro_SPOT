using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

public class EfRestaurantService : IRestaurantService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly ILogger<EfRestaurantService> _logger;
    private readonly ICurrentUserContext _currentUserContext;

    public EfRestaurantService(
        IDbContextFactory<ApplicationDbContext> factory,
        ILogger<EfRestaurantService> logger,
        ICurrentUserContext currentUserContext)
    {
        _factory = factory;
        _logger = logger;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<Restaurant>> GetAllAsync()
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Restaurant", "ReadAll");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyRestaurantReadScope(db.Restaurants, currentUser)
            .OrderBy(r => r.Name)
            .ToListAsync();
    }

    public async Task<PagedResult<Restaurant>> GetPageAsync(int pageNumber, int pageSize, string? searchTerm = null)
    {
        (pageNumber, pageSize) = PagedResult<Restaurant>.Normalize(pageNumber, pageSize);
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Restaurant", "ReadPage");
        await using var db = await _factory.CreateDbContextAsync();
        var query = ServiceAuthorizationHelper.ApplyRestaurantReadScope(db.Restaurants, currentUser);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(term) || r.City.ToLower().Contains(term) ||
                (r.Description != null && r.Description.ToLower().Contains(term)));
        }

        var total = await query.CountAsync();
        var items = await query.OrderBy(r => r.Name)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Restaurant>(items, total, pageNumber, pageSize);
    }

    public async Task<Restaurant?> GetByIdAsync(int id)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Restaurant", "ReadById");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyRestaurantReadScope(
                db.Restaurants.Include(r => r.MenuItems),
                currentUser)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Restaurant> CreateAsync(Restaurant restaurant)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "Restaurant", "Create", Roles.Admin, Roles.Manager);
        await using var db = await _factory.CreateDbContextAsync();
        restaurant.CreatedAt = DateTime.UtcNow;
        restaurant.CreatedByUserId = currentUser.UserId;
        if (ServiceAuthorizationHelper.IsManager(currentUser))
            restaurant.ManagerUserId = currentUser.UserId;
        db.Restaurants.Add(restaurant);
        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT RestaurantCreated Id={RestaurantId} Name={RestaurantName} City={City} Status={Status}",
            restaurant.Id,
            restaurant.Name,
            restaurant.City,
            restaurant.Status);
        return restaurant;
    }

    public async Task<Restaurant> UpdateAsync(Restaurant restaurant)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "Restaurant", "Update", Roles.Admin, Roles.Manager);
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.Restaurants.FirstOrDefaultAsync(r => r.Id == restaurant.Id);
        if (existing is null)
            throw new KeyNotFoundException($"Restauracja #{restaurant.Id} nie istnieje");

        await ServiceAuthorizationHelper.EnsureManagerOwnsRestaurantAsync(
            db,
            currentUser,
            _logger,
            restaurant.Id,
            "Restaurant",
            "Update");

        existing.Name = restaurant.Name;
        existing.Description = restaurant.Description;
        existing.Address = restaurant.Address;
        existing.City = restaurant.City;
        existing.PostalCode = restaurant.PostalCode;
        existing.Phone = restaurant.Phone;
        existing.Email = restaurant.Email;
        existing.Website = restaurant.Website;
        existing.Status = restaurant.Status;
        existing.Capacity = restaurant.Capacity;
        existing.AverageRating = restaurant.AverageRating;
        existing.ImageUrl = restaurant.ImageUrl;
        existing.UpdatedAt = DateTime.UtcNow;
        existing.UpdatedByUserId = currentUser.UserId;

        if (ServiceAuthorizationHelper.IsManager(currentUser) && string.IsNullOrWhiteSpace(existing.ManagerUserId))
            existing.ManagerUserId = currentUser.UserId;

        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT RestaurantUpdated Id={RestaurantId} Name={RestaurantName} City={City} Status={Status}",
            existing.Id,
            existing.Name,
            existing.City,
            existing.Status);
        return existing;
    }

    public async Task DeleteAsync(int id)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "Restaurant", "Delete", Roles.Admin, Roles.Manager);
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.Restaurants.FindAsync(id);
        if (entity is null)
        {
            _logger.LogWarning("AUDIT RestaurantDeleteSkipped Id={RestaurantId} Reason=NotFound", id);
            return;
        }

        await ServiceAuthorizationHelper.EnsureManagerOwnsRestaurantAsync(
            db,
            currentUser,
            _logger,
            id,
            "Restaurant",
            "Delete");

        db.Restaurants.Remove(entity);
        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT RestaurantDeleted Id={RestaurantId} Name={RestaurantName}",
            id,
            entity.Name);
    }

    public async Task<List<Restaurant>> SearchAsync(string searchTerm)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Restaurant", "Search");
        await using var db = await _factory.CreateDbContextAsync();
        var q = searchTerm.ToLower();
        return await ServiceAuthorizationHelper.ApplyRestaurantReadScope(db.Restaurants, currentUser)
            .Where(r => r.Name.ToLower().Contains(q) || r.City.ToLower().Contains(q) || (r.Description != null && r.Description.ToLower().Contains(q)))
            .OrderBy(r => r.Name)
            .ToListAsync();
    }
}

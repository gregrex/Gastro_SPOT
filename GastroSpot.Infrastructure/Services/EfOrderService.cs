using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Shared.Domain;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

public class EfOrderService : IOrderService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly ILogger<EfOrderService> _logger;
    private readonly ICurrentUserContext _currentUserContext;

    public EfOrderService(
        IDbContextFactory<ApplicationDbContext> factory,
        ILogger<EfOrderService> logger,
        ICurrentUserContext currentUserContext)
    {
        _factory = factory;
        _logger = logger;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<Order>> GetAllAsync()
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Order", "ReadAll");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyOrderReadScope(
                db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem),
                currentUser)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task<PagedResult<Order>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, OrderStatus? status = null, string? searchTerm = null)
    {
        (pageNumber, pageSize) = PagedResult<Order>.Normalize(pageNumber, pageSize);
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Order", "ReadPage");
        await using var db = await _factory.CreateDbContextAsync();
        var query = ServiceAuthorizationHelper.ApplyOrderReadScope(
            db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem), currentUser);
        if (restaurantId.HasValue)
            query = query.Where(o => o.RestaurantId == restaurantId.Value);
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(o => o.Id.ToString().Contains(term) || o.CustomerName.ToLower().Contains(term) ||
                (o.CustomerPhone != null && o.CustomerPhone.Contains(term)) ||
                (o.CustomerEmail != null && o.CustomerEmail.ToLower().Contains(term)) ||
                (o.DeliveryAddress != null && o.DeliveryAddress.ToLower().Contains(term)));
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(o => o.OrderDate)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Order>(items, total, pageNumber, pageSize);
    }

    public async Task<List<Order>> GetByRestaurantIdAsync(int restaurantId)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Order", "ReadByRestaurant");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyOrderReadScope(
                db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem),
                currentUser)
            .Where(o => o.RestaurantId == restaurantId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Order", "ReadById");
        await using var db = await _factory.CreateDbContextAsync();
        return await ServiceAuthorizationHelper.ApplyOrderReadScope(
                db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem),
                currentUser)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<Order> CreateAsync(Order order)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "Order", "Create", Roles.Admin, Roles.Manager, Roles.Staff);
        OrderBusinessRules.ValidateItemsForCreate(order.Items);
        OrderBusinessRules.ValidateOrderTypeConsistency(order);
        order.OrderDate = DateTime.UtcNow;
        order.CreatedByUserId = currentUser.UserId;

        await using var db = await _factory.CreateDbContextAsync();
        if (ServiceAuthorizationHelper.IsManager(currentUser))
        {
            await ServiceAuthorizationHelper.EnsureManagerOwnsRestaurantAsync(
                db,
                currentUser,
                _logger,
                order.RestaurantId,
                "Order",
                "Create");
        }

        var allowedMenuItems = await db.MenuItems
            .Where(m => m.RestaurantId == order.RestaurantId && m.IsAvailable)
            .ToDictionaryAsync(m => m.Id);

        foreach (var item in order.Items)
        {
            if (!allowedMenuItems.TryGetValue(item.MenuItemId, out var menuItem))
            {
                throw new DomainValidationException(
                    "ORDER_ITEM_NOT_AVAILABLE_FOR_RESTAURANT",
                    $"Pozycja menu #{item.MenuItemId} jest niedostępna dla restauracji #{order.RestaurantId}.");
            }

            // Business rule: cena pozycji zawsze pochodzi z cennika restauracji, nie z payloadu klienta.
            item.UnitPrice = menuItem.Price;
            item.TotalPrice = item.UnitPrice * item.Quantity;
        }

        order.TotalAmount = OrderBusinessRules.CalculateTotalAmount(order.Items);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT OrderCreated Id={OrderId} RestaurantId={RestaurantId} ItemCount={ItemCount} TotalAmount={TotalAmount} Status={Status}",
            order.Id,
            order.RestaurantId,
            order.Items.Count,
            order.TotalAmount,
            order.Status);
        return order;
    }

    public async Task<Order> UpdateAsync(Order order)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "Order", "Update", Roles.Admin, Roles.Manager, Roles.Staff);
        OrderBusinessRules.ValidateOrderTypeConsistency(order);
        await using var db = await _factory.CreateDbContextAsync();
        var existing = await db.Orders.FirstOrDefaultAsync(o => o.Id == order.Id);
        if (existing is null)
            throw new KeyNotFoundException($"Zamówienie #{order.Id} nie istnieje");

        await ServiceAuthorizationHelper.EnsureCanMutateOrderAsync(db, currentUser, _logger, existing, "Update");

        existing.CustomerName = order.CustomerName;
        existing.CustomerPhone = order.CustomerPhone;
        existing.CustomerEmail = order.CustomerEmail;
        existing.Status = order.Status;
        existing.Type = order.Type;
        // Pułapka: nie ufaj TotalAmount z formularza; źródłem prawdy są rekordy pozycji zapisane w bazie.
        existing.TotalAmount = await db.OrderItems
            .Where(i => i.OrderId == existing.Id)
            .SumAsync(i => i.UnitPrice * i.Quantity);
        existing.DeliveryTime = order.DeliveryTime;
        existing.SpecialInstructions = order.SpecialInstructions;
        existing.TableNumber = order.TableNumber;
        existing.DeliveryAddress = order.DeliveryAddress;
        existing.UpdatedByUserId = currentUser.UserId;

        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT OrderUpdated Id={OrderId} RestaurantId={RestaurantId} TotalAmount={TotalAmount} Status={Status}",
            existing.Id,
            existing.RestaurantId,
            existing.TotalAmount,
            existing.Status);
        return existing;
    }

    public async Task<Order> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "Order", "UpdateStatus", Roles.Admin, Roles.Manager, Roles.Staff);
        await using var db = await _factory.CreateDbContextAsync();
        var order = await db.Orders.FindAsync(orderId);
        if (order is null)
        {
            _logger.LogWarning(
                "AUDIT OrderStatusChangeRejected Id={OrderId} RequestedStatus={RequestedStatus} Reason=NotFound",
                orderId,
                newStatus);
            throw new KeyNotFoundException($"Zamówienie #{orderId} nie istnieje");
        }

        await ServiceAuthorizationHelper.EnsureCanMutateOrderAsync(db, currentUser, _logger, order, "UpdateStatus");

        OrderBusinessRules.EnsureValidStatusTransition(order.Status, newStatus);

        var oldStatus = order.Status;
        order.Status = newStatus;
        order.UpdatedByUserId = currentUser.UserId;
        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT OrderStatusChanged Id={OrderId} OldStatus={OldStatus} NewStatus={NewStatus}",
            orderId,
            oldStatus,
            newStatus);
        return order;
    }

    public async Task DeleteAsync(int id)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAnyRoleAsync(
            _currentUserContext, _logger, "Order", "Delete", Roles.Admin, Roles.Manager);
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.Orders.FindAsync(id);
        if (entity is null)
        {
            _logger.LogWarning("AUDIT OrderDeleteSkipped Id={OrderId} Reason=NotFound", id);
            return;
        }

        await ServiceAuthorizationHelper.EnsureCanMutateOrderAsync(db, currentUser, _logger, entity, "Delete");

        db.Orders.Remove(entity);
        await db.SaveChangesAsync();
        _logger.LogInformation(
            "AUDIT OrderDeleted Id={OrderId} RestaurantId={RestaurantId} Status={Status} TotalAmount={TotalAmount}",
            id,
            entity.RestaurantId,
            entity.Status,
            entity.TotalAmount);
    }

    public async Task<List<Order>> SearchAsync(string searchTerm)
    {
        var currentUser = await ServiceAuthorizationHelper.RequireAuthenticatedAsync(_currentUserContext, _logger, "Order", "Search");
        await using var db = await _factory.CreateDbContextAsync();
        var q = searchTerm.ToLower();
        return await ServiceAuthorizationHelper.ApplyOrderReadScope(
                db.Orders.Include(o => o.Restaurant),
                currentUser)
            .Where(o => o.CustomerName.ToLower().Contains(q) ||
                (o.CustomerEmail != null && o.CustomerEmail.ToLower().Contains(q)) ||
                (o.Restaurant != null && o.Restaurant.Name.ToLower().Contains(q)))
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }
}

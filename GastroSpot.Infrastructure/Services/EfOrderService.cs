using GastroSpot.Infrastructure.Data;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GastroSpot.Infrastructure.Services;

public class EfOrderService : IOrderService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    private readonly ILogger<EfOrderService> _logger;

    public EfOrderService(IDbContextFactory<ApplicationDbContext> factory, ILogger<EfOrderService> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task<List<Order>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem)
            .OrderByDescending(o => o.OrderDate).ToListAsync();
    }

    public async Task<List<Order>> GetByRestaurantIdAsync(int restaurantId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem)
            .Where(o => o.RestaurantId == restaurantId)
            .OrderByDescending(o => o.OrderDate).ToListAsync();
    }

    public async Task<Order?> GetByIdAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Orders.Include(o => o.Restaurant).Include(o => o.Items).ThenInclude(i => i.MenuItem)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<Order> CreateAsync(Order order)
    {
        if (order.Items.Count == 0)
            throw new InvalidOperationException("Zamówienie musi zawierać co najmniej jedną pozycję.");

        // Przelicz TotalAmount po stronie serwera — nie ufaj danym z formularza
        order.TotalAmount = order.Items.Sum(i => i.TotalPrice);
        order.OrderDate = DateTime.UtcNow;

        await using var db = await _factory.CreateDbContextAsync();
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        _logger.LogInformation("Utworzono zamówienie #{OrderId} dla restauracji {RestaurantId}, kwota: {Amount:C2}",
            order.Id, order.RestaurantId, order.TotalAmount);
        return order;
    }

    public async Task<Order> UpdateAsync(Order order)
    {
        await using var db = await _factory.CreateDbContextAsync();
        db.Orders.Update(order);
        await db.SaveChangesAsync();
        _logger.LogInformation("Zaktualizowano zamówienie #{OrderId}", order.Id);
        return order;
    }

    public async Task<Order> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var order = await db.Orders.FindAsync(orderId)
            ?? throw new KeyNotFoundException($"Zamówienie #{orderId} nie istnieje");

        // Blokada zmiany statusu z terminalnych stanów (Completed, Cancelled)
        if (order.Status is OrderStatus.Completed or OrderStatus.Cancelled)
            throw new InvalidOperationException(
                $"Nie można zmienić statusu zamówienia #{orderId} — jest w stanie terminalnym ({order.Status}).");

        var oldStatus = order.Status;
        order.Status = newStatus;
        await db.SaveChangesAsync();
        _logger.LogInformation("Zmieniono status zamówienia #{OrderId}: {OldStatus} → {NewStatus}",
            orderId, oldStatus, newStatus);
        return order;
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.Orders.FindAsync(id);
        if (entity != null)
        {
            db.Orders.Remove(entity);
            await db.SaveChangesAsync();
            _logger.LogInformation("Usunięto zamówienie #{OrderId}", id);
        }
    }

    public async Task<List<Order>> SearchAsync(string searchTerm)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var q = searchTerm.ToLower();
        return await db.Orders
            .Include(o => o.Restaurant)
            .Where(o => o.CustomerName.ToLower().Contains(q) ||
                (o.CustomerEmail != null && o.CustomerEmail.ToLower().Contains(q)) ||
                (o.Restaurant != null && o.Restaurant.Name.ToLower().Contains(q)))
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }
}

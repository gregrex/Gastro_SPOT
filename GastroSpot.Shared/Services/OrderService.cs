using GastroSpot.Shared.Models;

namespace GastroSpot.Shared.Services;

public interface IOrderService
{
    Task<List<Order>> GetAllAsync();
    Task<PagedResult<Order>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, OrderStatus? status = null, string? searchTerm = null);
    Task<List<Order>> GetByRestaurantIdAsync(int restaurantId);
    Task<Order?> GetByIdAsync(int id);
    Task<Order> CreateAsync(Order order);
    Task<Order> UpdateAsync(Order order);
    Task<Order> UpdateStatusAsync(int orderId, OrderStatus newStatus);
    Task DeleteAsync(int id);
    Task<List<Order>> SearchAsync(string searchTerm);
}

public class MockOrderService : IOrderService
{
    private readonly List<Order> _orders;
    private int _nextId = 10;
    private int _nextItemId = 20;

    public MockOrderService()
    {
        _orders = new List<Order>
        {
            new Order
            {
                Id = 1,
                RestaurantId = 1,
                CustomerName = "Jan Kowalski",
                CustomerPhone = "+48 500 123 456",
                CustomerEmail = "jan.kowalski@example.com",
                Status = OrderStatus.Preparing,
                Type = OrderType.DineIn,
                TableNumber = 5,
                OrderDate = DateTime.UtcNow.AddHours(-1),
                TotalAmount = 92.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { Id = 1, MenuItemId = 1, Quantity = 2, UnitPrice = 35.00m, TotalPrice = 70.00m },
                    new OrderItem { Id = 2, MenuItemId = 3, Quantity = 1, UnitPrice = 22.00m, TotalPrice = 22.00m }
                }
            },
            new Order
            {
                Id = 2,
                RestaurantId = 1,
                CustomerName = "Anna Nowak",
                CustomerPhone = "+48 600 789 012",
                Status = OrderStatus.Ready,
                Type = OrderType.TakeAway,
                OrderDate = DateTime.UtcNow.AddMinutes(-30),
                TotalAmount = 35.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { Id = 3, MenuItemId = 1, Quantity = 1, UnitPrice = 35.00m, TotalPrice = 35.00m }
                }
            },
            new Order
            {
                Id = 3,
                RestaurantId = 2,
                CustomerName = "Piotr Wiśniewski",
                CustomerEmail = "piotr.w@example.com",
                Status = OrderStatus.Delivered,
                Type = OrderType.Delivery,
                DeliveryAddress = "ul. Marszałkowska 10, Warszawa",
                OrderDate = DateTime.UtcNow.AddHours(-2),
                DeliveryTime = DateTime.UtcNow.AddHours(-1.5),
                TotalAmount = 54.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { Id = 4, MenuItemId = 4, Quantity = 1, UnitPrice = 42.00m, TotalPrice = 42.00m },
                    new OrderItem { Id = 5, MenuItemId = 5, Quantity = 1, UnitPrice = 12.00m, TotalPrice = 12.00m }
                }
            },
            new Order
            {
                Id = 4,
                RestaurantId = 3,
                CustomerName = "Maria Kamińska",
                CustomerPhone = "+48 700 345 678",
                Status = OrderStatus.Pending,
                Type = OrderType.DineIn,
                TableNumber = 12,
                OrderDate = DateTime.UtcNow.AddMinutes(-10),
                TotalAmount = 53.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { Id = 6, MenuItemId = 6, Quantity = 1, UnitPrice = 38.00m, TotalPrice = 38.00m },
                    new OrderItem { Id = 7, MenuItemId = 7, Quantity = 1, UnitPrice = 15.00m, TotalPrice = 15.00m }
                }
            },
            new Order
            {
                Id = 5,
                RestaurantId = 1,
                CustomerName = "Tomasz Lewandowski",
                Status = OrderStatus.Completed,
                Type = OrderType.DineIn,
                TableNumber = 8,
                OrderDate = DateTime.UtcNow.AddHours(-3),
                TotalAmount = 71.00m,
                Items = new List<OrderItem>
                {
                    new OrderItem { Id = 8, MenuItemId = 1, Quantity = 1, UnitPrice = 35.00m, TotalPrice = 35.00m },
                    new OrderItem { Id = 9, MenuItemId = 2, Quantity = 2, UnitPrice = 18.00m, TotalPrice = 36.00m }
                }
            }
        };
    }

    public Task<List<Order>> GetAllAsync()
    {
        return Task.FromResult(_orders.OrderByDescending(o => o.OrderDate).ToList());
    }

    public Task<PagedResult<Order>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, OrderStatus? status = null, string? searchTerm = null)
    {
        (pageNumber, pageSize) = PagedResult<Order>.Normalize(pageNumber, pageSize);
        var query = _orders.AsEnumerable();
        if (restaurantId.HasValue)
            query = query.Where(o => o.RestaurantId == restaurantId.Value);
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(o => o.Id.ToString().Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                o.CustomerName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                (o.CustomerPhone?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (o.CustomerEmail?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (o.DeliveryAddress?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false));

        var ordered = query.OrderByDescending(o => o.OrderDate).ToList();
        return Task.FromResult(new PagedResult<Order>(
            ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            ordered.Count, pageNumber, pageSize));
    }

    public Task<List<Order>> GetByRestaurantIdAsync(int restaurantId)
    {
        var orders = _orders
            .Where(o => o.RestaurantId == restaurantId)
            .OrderByDescending(o => o.OrderDate)
            .ToList();
        return Task.FromResult(orders);
    }

    public Task<Order?> GetByIdAsync(int id)
    {
        var order = _orders.FirstOrDefault(o => o.Id == id);
        return Task.FromResult(order);
    }

    public Task<Order> CreateAsync(Order order)
    {
        order.Id = _nextId++;
        order.OrderDate = DateTime.UtcNow;
        
        foreach (var item in order.Items)
        {
            item.Id = _nextItemId++;
            item.OrderId = order.Id;
        }
        
        _orders.Add(order);
        return Task.FromResult(order);
    }

    public Task<Order> UpdateAsync(Order order)
    {
        var existing = _orders.FirstOrDefault(o => o.Id == order.Id);
        if (existing != null)
        {
            var index = _orders.IndexOf(existing);
            _orders[index] = order;
        }
        return Task.FromResult(order);
    }

    public Task<Order> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = _orders.FirstOrDefault(o => o.Id == orderId);
        if (order != null)
        {
            order.Status = newStatus;
            
            if (newStatus == OrderStatus.Delivered)
            {
                order.DeliveryTime = DateTime.UtcNow;
            }
        }
        return Task.FromResult(order!);
    }

    public Task DeleteAsync(int id)
    {
        var order = _orders.FirstOrDefault(o => o.Id == id);
        if (order != null)
        {
            _orders.Remove(order);
        }
        return Task.CompletedTask;
    }

    public Task<List<Order>> SearchAsync(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return GetAllAsync();

        var results = _orders
            .Where(o => o.CustomerName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                       (o.CustomerPhone?.Contains(searchTerm) ?? false) ||
                       (o.CustomerEmail?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ?? false))
            .OrderByDescending(o => o.OrderDate)
            .ToList();

        return Task.FromResult(results);
    }
}

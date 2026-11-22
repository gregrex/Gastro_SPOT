using System.Net.Http.Json;
using GastroSpot.Shared.Models;

namespace GastroSpot.Shared.Services;

public class ApiRestaurantService : IRestaurantService
{
    private readonly HttpClient _http;
    public ApiRestaurantService(HttpClient http) => _http = http;

    public async Task<List<Restaurant>> GetAllAsync() => 
        await _http.GetFromJsonAsync<List<Restaurant>>("api/restaurants") ?? new();

    public async Task<PagedResult<Restaurant>> GetPageAsync(int pageNumber, int pageSize, string? searchTerm = null) =>
        await _http.GetFromJsonAsync<PagedResult<Restaurant>>($"api/restaurants/page?pageNumber={pageNumber}&pageSize={pageSize}&searchTerm={Uri.EscapeDataString(searchTerm ?? string.Empty)}")
        ?? new PagedResult<Restaurant>(Array.Empty<Restaurant>(), 0, pageNumber, pageSize);

    public async Task<Restaurant?> GetByIdAsync(int id) => 
        await _http.GetFromJsonAsync<Restaurant>($"api/restaurants/{id}");

    public async Task<Restaurant> CreateAsync(Restaurant restaurant)
    {
        var response = await _http.PostAsJsonAsync("api/restaurants", restaurant);
        return await response.Content.ReadFromJsonAsync<Restaurant>() ?? restaurant;
    }

    public async Task<Restaurant> UpdateAsync(Restaurant restaurant)
    {
        var response = await _http.PutAsJsonAsync($"api/restaurants/{restaurant.Id}", restaurant);
        return await response.Content.ReadFromJsonAsync<Restaurant>() ?? restaurant;
    }

    public async Task DeleteAsync(int id) => await _http.DeleteAsync($"api/restaurants/{id}");

    public async Task<List<Restaurant>> SearchAsync(string searchTerm) => 
        await _http.GetFromJsonAsync<List<Restaurant>>($"api/restaurants/search?term={searchTerm}") ?? new();
}

public class ApiMenuItemService : IMenuItemService
{
    private readonly HttpClient _http;
    public ApiMenuItemService(HttpClient http) => _http = http;

    public async Task<List<MenuItem>> GetAllAsync() => 
        await _http.GetFromJsonAsync<List<MenuItem>>("api/menu") ?? new();

    public async Task<PagedResult<MenuItem>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, string? searchTerm = null) =>
        await _http.GetFromJsonAsync<PagedResult<MenuItem>>($"api/menu/page?pageNumber={pageNumber}&pageSize={pageSize}&restaurantId={restaurantId?.ToString() ?? string.Empty}&searchTerm={Uri.EscapeDataString(searchTerm ?? string.Empty)}")
        ?? new PagedResult<MenuItem>(Array.Empty<MenuItem>(), 0, pageNumber, pageSize);

    public async Task<List<MenuItem>> GetByRestaurantIdAsync(int restaurantId) => 
        await _http.GetFromJsonAsync<List<MenuItem>>($"api/menu/restaurant/{restaurantId}") ?? new();

    public async Task<MenuItem?> GetByIdAsync(int id) => 
        await _http.GetFromJsonAsync<MenuItem>($"api/menu/{id}");

    public async Task<MenuItem> CreateAsync(MenuItem menuItem)
    {
        var response = await _http.PostAsJsonAsync("api/menu", menuItem);
        return await response.Content.ReadFromJsonAsync<MenuItem>() ?? menuItem;
    }

    public async Task<MenuItem> UpdateAsync(MenuItem menuItem)
    {
        var response = await _http.PutAsJsonAsync($"api/menu/{menuItem.Id}", menuItem);
        return await response.Content.ReadFromJsonAsync<MenuItem>() ?? menuItem;
    }

    public async Task DeleteAsync(int id) => await _http.DeleteAsync($"api/menu/{id}");

    public async Task<List<MenuItem>> SearchAsync(int restaurantId, string searchTerm) => 
        await _http.GetFromJsonAsync<List<MenuItem>>($"api/menu/restaurant/{restaurantId}/search?term={searchTerm}") ?? new();
}

public class ApiOrderService : IOrderService
{
    private readonly HttpClient _http;
    public ApiOrderService(HttpClient http) => _http = http;

    public async Task<List<Order>> GetAllAsync() => 
        await _http.GetFromJsonAsync<List<Order>>("api/orders") ?? new();

    public async Task<PagedResult<Order>> GetPageAsync(int pageNumber, int pageSize, int? restaurantId = null, OrderStatus? status = null, string? searchTerm = null) =>
        await _http.GetFromJsonAsync<PagedResult<Order>>($"api/orders/page?pageNumber={pageNumber}&pageSize={pageSize}&restaurantId={restaurantId?.ToString() ?? string.Empty}&status={status?.ToString() ?? string.Empty}&searchTerm={Uri.EscapeDataString(searchTerm ?? string.Empty)}")
        ?? new PagedResult<Order>(Array.Empty<Order>(), 0, pageNumber, pageSize);

    public async Task<List<Order>> GetByRestaurantIdAsync(int restaurantId) => 
        await _http.GetFromJsonAsync<List<Order>>($"api/orders/restaurant/{restaurantId}") ?? new();

    public async Task<Order?> GetByIdAsync(int id) => 
        await _http.GetFromJsonAsync<Order>($"api/orders/{id}");

    public async Task<Order> CreateAsync(Order order)
    {
        var response = await _http.PostAsJsonAsync("api/orders", order);
        return await response.Content.ReadFromJsonAsync<Order>() ?? order;
    }

    public async Task<Order> UpdateAsync(Order order)
    {
        var response = await _http.PutAsJsonAsync($"api/orders/{order.Id}", order);
        return await response.Content.ReadFromJsonAsync<Order>() ?? order;
    }

    public async Task<Order> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var response = await _http.PutAsJsonAsync($"api/orders/{orderId}/status", newStatus);
        return await response.Content.ReadFromJsonAsync<Order>() ?? new();
    }

    public async Task DeleteAsync(int id) => await _http.DeleteAsync($"api/orders/{id}");

    public async Task<List<Order>> SearchAsync(string searchTerm) => 
        await _http.GetFromJsonAsync<List<Order>>($"api/orders/search?term={searchTerm}") ?? new();
}

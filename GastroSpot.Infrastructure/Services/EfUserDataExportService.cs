using System.Text.Json;
using System.Text.Json.Serialization;
using GastroSpot.Infrastructure.Data;
using GastroSpot.Shared.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GastroSpot.Infrastructure.Services;

public sealed class EfUserDataExportService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ICurrentUserContext currentUserContext) : IUserDataExportService
{
    public async Task<string> ExportCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var current = await currentUserContext.GetCurrentUserAsync();
        if (!current.IsAuthenticated || string.IsNullOrWhiteSpace(current.UserId))
            throw new InvalidOperationException("Użytkownik musi być zalogowany, aby pobrać swoje dane.");

        var user = await userManager.FindByIdAsync(current.UserId)
            ?? throw new InvalidOperationException("Nie znaleziono zalogowanego użytkownika.");

        var restaurants = await db.Restaurants.AsNoTracking()
            .Where(r => r.CreatedByUserId == user.Id || r.ManagerUserId == user.Id)
            .Select(r => new { r.Id, r.Name, r.Description, r.Address, r.City, r.PostalCode, r.Phone, r.Email, r.Website, r.Status, r.Capacity, r.AverageRating, r.CreatedAt, r.CreatedByUserId, r.ManagerUserId })
            .ToListAsync(cancellationToken);
        var restaurantIds = restaurants.Select(r => r.Id).ToArray();

        var menuItems = await db.MenuItems.AsNoTracking()
            .Where(m => m.CreatedByUserId == user.Id || restaurantIds.Contains(m.RestaurantId))
            .Select(m => new { m.Id, m.RestaurantId, m.Name, m.Description, m.Price, m.Category, m.IsAvailable, m.IsVegetarian, m.IsVegan, m.IsGlutenFree, m.PreparationTime, m.CreatedAt, m.CreatedByUserId })
            .ToListAsync(cancellationToken);
        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.CreatedByUserId == user.Id || restaurantIds.Contains(o.RestaurantId))
            .Select(o => new { o.Id, o.RestaurantId, o.CustomerName, o.CustomerPhone, o.CustomerEmail, o.Status, o.Type, o.TotalAmount, o.OrderDate, o.CreatedByUserId, o.DeliveryTime, o.SpecialInstructions, o.TableNumber, o.DeliveryAddress })
            .ToListAsync(cancellationToken);
        var orderIds = orders.Select(o => o.Id).ToArray();
        var orderItems = await db.OrderItems.AsNoTracking()
            .Where(i => orderIds.Contains(i.OrderId))
            .Select(i => new { i.Id, i.OrderId, i.MenuItemId, i.Quantity, i.UnitPrice, i.TotalPrice, i.Notes })
            .ToListAsync(cancellationToken);
        var privacyRequests = await db.PrivacyRequests.AsNoTracking()
            .Where(r => r.UserId == user.Id)
            .Select(r => new
            {
                r.Id, r.Type, r.Status, r.Details, r.SubmittedAtUtc, r.DueAtUtc, r.CompletedAtUtc,
                events = r.Events.OrderBy(e => e.OccurredAtUtc)
                    .Select(e => new { e.Status, e.Description, e.OccurredAtUtc })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
        var documentAcceptances = await db.DocumentAcceptanceRecords.AsNoTracking()
            .Where(a => a.UserId == user.Id)
            .OrderBy(a => a.AcceptedAtUtc)
            .Select(a => new { a.DocumentType, a.Version, a.AcceptedAtUtc, a.Source })
            .ToListAsync(cancellationToken);

        var payload = new
        {
            exportVersion = "1.0",
            exportedAtUtc = DateTime.UtcNow,
            account = new
            {
                user.Id, user.UserName, user.Email, user.PhoneNumber, user.FirstName, user.LastName,
                user.CreatedAt, user.LastLoginAt, user.IsActive,
                preferences = new { user.PreferredAppName, user.PreferredCurrency, user.PreferredTimeZone, user.PreferredLanguage, user.EmailNotificationsEnabled, user.SmsNotificationsEnabled, user.NewOrderAlertEnabled, user.DarkModeEnabled, user.ItemsPerPage, user.DefaultOrderType }
            },
            data = new { restaurants, menuItems, orders, orderItems, privacyRequests, documentAcceptances },
            note = "Eksport obejmuje dane konta oraz rekordy utworzone lub zarządzane przez to konto. Dane przechowywane wyłącznie na podstawie obowiązku prawnego mogą pozostać w systemie zgodnie z polityką retencji."
        };

        return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull });
    }
}

using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

// NADZOR30 2026-12-17: kontrola ponowienia idempotentnego i sekwencji statusow
// na izolowanym PostgreSQL ze stosu e2e (docker, 127.0.0.1:55433). Dane fikcyjne.
const string Conn = "Host=127.0.0.1;Port=55433;Database=gastrospot;Username=gastrospot;Password=gastrospot_secret";
const string Key = "e2e-nadzor30-retry-001";
const string Customer = "Łucja Ćwikła — ponowienie E2E";

var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(Conn).Options;
var factory = new SimpleFactory(options);
var service = new EfOrderService(factory, NullLogger<EfOrderService>.Instance, new AdminUser());

var failures = 0;
void Check(bool cond, string name)
{
    Console.WriteLine((cond ? "PASS: " : "FAIL: ") + name);
    if (!cond) failures++;
}

await using var probe = await factory.CreateDbContextAsync();
var menuItem = await probe.MenuItems.Where(m => m.IsAvailable).OrderBy(m => m.Id).FirstAsync();

var first = await service.CreateAsync(NewOrder(menuItem.RestaurantId, menuItem.Id));
var second = await service.CreateAsync(NewOrder(menuItem.RestaurantId, menuItem.Id));
Check(second.Id == first.Id, $"ponowienie zwraca to samo zamówienie (first={first.Id}, second={second.Id})");

await using var db2 = await factory.CreateDbContextAsync();
var count = await db2.Orders.CountAsync(o => o.ClientRequestId == Key);
Check(count == 1, $"brak duplikatu w bazie (count={count})");

await service.UpdateStatusAsync(first.Id, OrderStatus.Confirmed);
await service.UpdateStatusAsync(first.Id, OrderStatus.Preparing);
await service.UpdateStatusAsync(first.Id, OrderStatus.Ready);

// Symulacja restartu usługi: świeży kontekst na tej samej bazie.
await using var db3 = await factory.CreateDbContextAsync();
var reloaded = await db3.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == first.Id);
Check(reloaded?.Status == OrderStatus.Ready, $"sekwencja do Gotowe odczytana po odtworzeniu kontekstu (status={reloaded?.Status})");
Check(reloaded?.CustomerName == Customer, "polskie znaki przetrwały zapis i odczyt na PostgreSQL");

Console.WriteLine($"RESULT: {(failures == 0 ? "ALL-PASS" : "FAILURES=" + failures)} orderId={first.Id}");
return failures == 0 ? 0 : 1;

static Order NewOrder(int restaurantId, int menuItemId) => new()
{
    RestaurantId = restaurantId,
    CustomerName = Customer,
    Type = OrderType.DineIn,
    ClientRequestId = Key,
    TableNumber = 7,
    Items = { new OrderItem { MenuItemId = menuItemId, Quantity = 1 } }
};

sealed class SimpleFactory(DbContextOptions<ApplicationDbContext> options) : IDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext() => new(options);
    public Task<ApplicationDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());
}

sealed class AdminUser : ICurrentUserContext
{
    public Task<CurrentUserInfo> GetCurrentUserAsync()
        => Task.FromResult(new CurrentUserInfo("e2e-admin", true, [Roles.Admin]));
}

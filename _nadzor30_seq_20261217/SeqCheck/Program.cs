using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

// NADZOR30 / Q-NADZOR30-20261217-IDENTITY-SEQ (2026-12-17): kontrola sekwencji tożsamości
// na izolowanym PostgreSQL ze stosu gastro-seq-1217 (127.0.0.1:55447). Dane fikcyjne.
// Tryby: fail-demo (pierwsze zamówienie runtime), pass-verify (dwa zamówienia + spójność),
//        seqdump (odczyt sekwencji i max(Id) z bazy).
const string Conn = "Host=127.0.0.1;Port=55447;Database=gastrospot;Username=gastrospot;Password=gastrospot_secret";
var mode = args.Length > 0 ? args[0] : "fail-demo";
const string Customer = "Kontrola Seq1217 — Ćwikła żółć";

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
var seedStats = await probe.Orders.CountAsync();
Console.WriteLine($"INFO: tryb={mode}, zamowienia_w Bazie_po_startie={seedStats}");

switch (mode)
{
    case "fail-demo":
        {
            try
            {
                var order = await service.CreateAsync(NewOrder(menuItem.RestaurantId, menuItem.Id, "seq1217-fail-001"));
                Console.WriteLine($"UNEXPECTED-SUCCESS: utworzono zamowienie Id={order.Id} (oczekiwano kolizji przed naprawa)");
                return 3;
            }
            catch (DbUpdateException ex)
            {
                var inner = ex.InnerException?.Message ?? ex.Message;
                Console.WriteLine("DB-UPDATE-EXCEPTION: " + inner);
                if (inner.Contains("23505") && inner.Contains("PK_Orders"))
                {
                    Console.WriteLine("KONTROLA-FAIL-OCZEKIWANA: 23505/PK_Orders przy pierwszym zamowieniu runtime (sekwencja nieznsynchronizowana).");
                    return 2;
                }
                return 1;
            }
        }

    case "pass-verify":
        {
            var first = await service.CreateAsync(NewOrder(menuItem.RestaurantId, menuItem.Id, "seq1217-pass-001"));
            var second = await service.CreateAsync(NewOrder(menuItem.RestaurantId, menuItem.Id, "seq1217-pass-002"));
            Check(first.Id > seedStats, $"pierwsze zamowienie runtime bez kolizji PK (Id={first.Id}, seed={seedStats})");
            Check(second.Id == first.Id + 1, $"drugie zamowienie runtime bez kolizji PK (Id={second.Id})");

            await using var db2 = await factory.CreateDbContextAsync();
            var count1 = await db2.Orders.CountAsync(o => o.ClientRequestId == "seq1217-pass-001");
            var count2 = await db2.Orders.CountAsync(o => o.ClientRequestId == "seq1217-pass-002");
            Check(count1 == 1 && count2 == 1, $"brak duplikatow (count1={count1}, count2={count2})");
            break;
        }

    case "seqdump":
        break;
}

// Spójność sekwencji: last_value == max(Id) dla każdej sekwencji tożsamościowej w public.
await using var db = await factory.CreateDbContextAsync();
var conn = db.Database.GetDbConnection();
await conn.OpenAsync();
await using var cmd = conn.CreateCommand();
cmd.CommandText = """
    SELECT t.relname AS table_name, s.relname AS sequence_name, a.attname AS column_name
    FROM pg_class s
    JOIN pg_depend d ON d.objid = s.oid AND d.deptype IN ('a', 'i')
    JOIN pg_class t ON t.oid = d.refobjid
    JOIN pg_namespace n ON n.oid = t.relnamespace AND n.nspname = 'public'
    JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = d.refobjsubid
    WHERE s.relkind = 'S'
    ORDER BY t.relname;
    """;
var pairs = new List<(string Table, string Seq, string Col)>();
await using (var reader = await cmd.ExecuteReaderAsync())
{
    while (await reader.ReadAsync())
        pairs.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
}

Console.WriteLine("TABELA | SEKWENCJA | LAST_VALUE | MAX_ID | SPOJNE");
foreach (var (table, seq, col) in pairs)
{
    long lastValue = -1, maxId = -1;
    await using var cmd3 = conn.CreateCommand();
    cmd3.CommandText = "SELECT last_value FROM pg_sequences WHERE schemaname='public' AND sequencename=" + QuotedStr(seq) + ";";
    object lv3 = await cmd3.ExecuteScalarAsync(); lastValue = lv3 is DBNull or null ? -1 : Convert.ToInt64(lv3);
    await using var cmd4 = conn.CreateCommand();
    cmd4.CommandText = "SELECT COALESCE(MAX(" + Quoted(col) + "), 0) FROM " + Quoted(table) + ";";
    object lv4 = await cmd4.ExecuteScalarAsync(); maxId = lv4 is DBNull or null ? 0 : Convert.ToInt64(lv4);
    var ok = lastValue == maxId || (lastValue == -1 && maxId == 0);
    Console.WriteLine($"{table} | {seq} | {(lastValue == -1 ? "NULL" : lastValue.ToString())} | {maxId} | {(ok ? "TAK" : "NIE")}");
    if (mode == "pass-verify" && !ok) failures++;
}

Console.WriteLine($"RESULT: {(failures == 0 ? "ALL-PASS" : "FAILURES=" + failures)}");
return mode == "fail-demo" ? 0 : (failures == 0 ? 0 : 1);

static string Quoted(string ident) => "\"" + ident.Replace("\"", "\"\"") + "\"";

static string QuotedStr(string lit) => "'" + lit.Replace("'", "''") + "'";

static Order NewOrder(int restaurantId, int menuItemId, string key) => new()
{
    RestaurantId = restaurantId,
    CustomerName = Customer,
    Type = OrderType.DineIn,
    ClientRequestId = key,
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
        => Task.FromResult(new CurrentUserInfo("seq1217-admin", true, [Roles.Admin]));
}

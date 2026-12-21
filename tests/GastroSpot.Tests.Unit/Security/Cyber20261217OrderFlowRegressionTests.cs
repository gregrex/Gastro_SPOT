using FluentAssertions;
using GastroSpot.Infrastructure.Data;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Infrastructure.Services;
using GastroSpot.Shared.Domain;
using GastroSpot.Shared.Models;
using GastroSpot.Tests.Unit.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace GastroSpot.Tests.Unit.Security;

/// <summary>
/// CYBER-20261217 / NADZOR30 (2026-12-16) — testy regresji przepływu zamówień:
/// sekwencja statusów, trwałość po restarcie usługi, ponowienie z kluczem idempotencji
/// oraz kanary schematu EF (ClientRequestId) — odwrócone po naprawie 2026-12-17 (migracja 20260824133000).
/// Dane fikcyjne, w pełni izolowane: plikowa baza SQLite w katalogu tymczasowym.
/// Bez kontaktu z produkcją, siecią i wspólnymi środowiskami.
/// </summary>
public sealed class Cyber20261217OrderFlowRegressionTests : IDisposable
{
    private readonly string _tempDir;

    public Cyber20261217OrderFlowRegressionTests()
    {
        _tempDir = Path.Combine(
            Path.GetTempPath(),
            "gastrospot-cyber-20261217",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        catch (IOException)
        {
            // Katalog tymczasowy może zniknąć między testami; ignorujemy sprzątanie.
        }
    }

    private string NewDbPath(string name) => Path.Combine(_tempDir, name + ".db");

    private sealed class FileDbContextFactory(string dbPath) : IDbContextFactory<ApplicationDbContext>
    {
        private readonly DbContextOptions<ApplicationDbContext> _options =
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

        public ApplicationDbContext CreateDbContext() => new(_options);

        public Task<ApplicationDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(CreateDbContext());
    }

    private static EfOrderService CreateAdminService(IDbContextFactory<ApplicationDbContext> factory) =>
        new(factory, NullLogger<EfOrderService>.Instance,
            new TestCurrentUserContext(true, "cyber-admin-1", Roles.Admin));


    [Fact]
    public async Task StatusSequence_NewToCompleted_PersistsAfterServiceRestart_WithPolishCharacters()
    {
        var dbPath = NewDbPath("flow");
        var factoryBefore = new FileDbContextFactory(dbPath);
        using (var ctx = factoryBefore.CreateDbContext())
        {
            ctx.Database.EnsureCreated();
        }

        var serviceBefore = CreateAdminService(factoryBefore);
        const string customerName = "Łucja Ćwikła — żółć gęślą jaźń";
        const string instructions = "Zupa bez glutenu, łącznie ze śliwką — ósmy Ćwiczeń PORTLET";

        var created = await serviceBefore.CreateAsync(new Order
        {
            RestaurantId = 1,
            CustomerName = customerName,
            Type = OrderType.TakeAway,
            SpecialInstructions = instructions,
            Items = { new OrderItem { MenuItemId = 1, Quantity = 2, UnitPrice = 32m, TotalPrice = 64m } }
        });
        created.Id.Should().BeGreaterThan(0);

        // NADZOR30: sekwencja nowo → przyjęte → w realizacji → gotowe → realizacja.
        await serviceBefore.UpdateStatusAsync(created.Id, OrderStatus.Confirmed);
        await serviceBefore.UpdateStatusAsync(created.Id, OrderStatus.Preparing);
        await serviceBefore.UpdateStatusAsync(created.Id, OrderStatus.Ready);
        await serviceBefore.UpdateStatusAsync(created.Id, OrderStatus.Delivered);
        var completed = await serviceBefore.UpdateStatusAsync(created.Id, OrderStatus.Completed);
        completed.Status.Should().Be(OrderStatus.Completed);

        // Stan końcowy jest niezmienialny.
        Func<Task> actFromTerminal = () => serviceBefore.UpdateStatusAsync(created.Id, OrderStatus.Confirmed);
        await actFromTerminal.Should().ThrowAsync<DomainValidationException>();

        // Symulacja restartu usługi: nowa fabryka i serwis na tej samej bazie plikowej.
        var factoryAfter = new FileDbContextFactory(dbPath);
        var serviceAfter = CreateAdminService(factoryAfter);
        var reloaded = await serviceAfter.GetByIdAsync(created.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Status.Should().Be(OrderStatus.Completed, "sekwencja statusów musi być zapisana i odczytana po restarcie");
        reloaded.CustomerName.Should().Be(customerName, "polskie znaki muszą przetrwać zapis i odczyt (UTF-8)");
        reloaded.SpecialInstructions.Should().Be(instructions);
        reloaded.TotalAmount.Should().Be(64m);
    }

    [Fact]
    public async Task RetryWithSameClientRequestId_ReturnsExistingOrder_WithoutException()
    {
        var dbPath = NewDbPath("retry");
        var factory = new FileDbContextFactory(dbPath);
        using (var ctx = factory.CreateDbContext())
        {
            ctx.Database.EnsureCreated();
        }

        var service = CreateAdminService(factory);
        const string idempotencyKey = "cyber-20261217-retry-key-001";

        var first = await service.CreateAsync(NewRetryOrder(idempotencyKey));
        first.Id.Should().BeGreaterThan(0);

        Order? retryResult = null;
        Exception? retryError = null;
        try
        {
            retryResult = await service.CreateAsync(NewRetryOrder(idempotencyKey));
        }
        catch (Exception ex)
        {
            retryError = ex;
        }

        // NADZOR30 — inwariant: ponowienie z tym samym kluczem nigdy nie tworzy duplikatu.
        await using (var db = await factory.CreateDbContextAsync())
        {
            var count = await db.Orders.CountAsync(o => o.ClientRequestId == idempotencyKey);
            count.Should().Be(1, "ponowienie z kluczem idempotencji nie może tworzyć drugiego zamówienia");
        }

        // Kanar odwrócony po naprawie (decyzja kierownika A=1/B=1, 2026-12-17):
        // ponowienie zwraca istniejące zamówienie zamiast kończyć się wyjątkiem.
        retryError.Should().BeNull("ponowienie z kluczem idempotencji nie może kończyć się wyjątkiem");
        retryResult.Should().NotBeNull();
        retryResult!.Id.Should().Be(first.Id, "ponowienie musi zwrócić to samo zamówienie");
    }

    private static Order NewRetryOrder(string idempotencyKey) => new()
    {
        RestaurantId = 1,
        CustomerName = "Test Idempotencji",
        Type = OrderType.TakeAway,
        ClientRequestId = idempotencyKey,
        Items = { new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m } }
    };

    [Fact]
    public async Task SchemaMigration_CreatesClientRequestIdColumnWithUniqueIndex()
    {
        var dbPath = NewDbPath("migrate");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        await using var db = new ApplicationDbContext(options);

        // Dokładna ścieżka produkcyjna dla SQLite: ServiceCollectionExtensions.InitializeDatabaseAsync.
        await db.Database.MigrateAsync("20260824133000_AddClientRequestIdToOrders");

        var columns = await GetOrdersTableColumnsAsync(db);

        // Kanar odwrócony po naprawie (decyzja kierownika A=1, 2026-12-17):
        // migracja 20260824133000 tworzy kolumnę ClientRequestId z unikalnym indeksem.
        columns.Should().Contain(
            "ClientRequestId",
            "migracja AddClientRequestIdToOrders musi dodać kolumnę do schematu Orders");

        var indexUnique = await GetClientRequestIdIndexIsUniqueAsync(db);
        indexUnique.Should().BeTrue("indeks ClientRequestId musi być unikalny (z filtrem IS NOT NULL)");
    }

    [Fact]
    public async Task OrderCreate_AgainstMigratedDb_Succeeds_WithClientRequestId()
    {
        var dbPath = NewDbPath("migrate-insert");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        await using (var db = new ApplicationDbContext(options))
        {
            await db.Database.MigrateAsync("20260824133000_AddClientRequestIdToOrders");
        }

        var factory = new FileDbContextFactory(dbPath);
        var service = CreateAdminService(factory);

        // Kanar odwrócony po naprawie: na zmigrowanej bazie kolumna istnieje,
        // więc tworzenie zamówienia z ClientRequestId kończy się sukcesem.
        var created = await service.CreateAsync(new Order
        {
            RestaurantId = 1,
            CustomerName = "Kanar Odwrócony",
            Type = OrderType.TakeAway,
            ClientRequestId = "drift-canary-1",
            Items = { new OrderItem { MenuItemId = 1, Quantity = 1, UnitPrice = 32m, TotalPrice = 32m } }
        });

        created.Id.Should().BeGreaterThan(0);
        created.ClientRequestId.Should().Be("drift-canary-1");
    }

    private static async Task<bool> GetClientRequestIdIndexIsUniqueAsync(ApplicationDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA index_list(Orders);";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            // Kolumny PRAGMA index_list: seq, name, unique, origin, partial
            var name = reader.GetString(1);
            if (name.Contains("ClientRequestId", StringComparison.OrdinalIgnoreCase))
                return reader.GetInt32(2) == 1;
        }

        return false;
    }

    private static async Task<List<string>> GetOrdersTableColumnsAsync(ApplicationDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(Orders);";
        var columns = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(1));
        }

        return columns;
    }
}
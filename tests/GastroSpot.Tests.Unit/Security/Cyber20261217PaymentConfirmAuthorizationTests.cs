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
/// CYBER-20261217, punkt 3 (2026-12-18) — role obsługi i potwierdzanie płatności.
///
/// Kontrole negatywne: nieuprawniona rola nie może potwierdzić płatności (zmiana statusu
/// zamówienia na Confirmed): gość (anonim), użytkownik po cofnięciu roli, obca obsługa
/// wobec cudzego zamówienia, Manager innego lokalu. Każde odrzucenie musi
/// zostawić status w bazie danych bez zmian (domyślna odmowa egzekwowana po stronie serwera).
///
/// Kontrole pozytywne (legalne operacje, które muszą działać):
///   - rola Staff prowadzi własne zamówienie sekwencją Oczekuje → Potwierdzone →
///     W przygotowaniu → Gotowe i odczytuje stan po restarcie usługi, z polskimi znakami;
///   - Manager właściciel lokalu potwierdza płatność własnego zamówienia;
///   - Staff aktualizuje pola zamówienia bez zmiany statusu.
///
/// Kontrola defektu wykrytego w aktualnej wersji (czerwona przed poprawką, zielona po):
///   EfOrderService.UpdateAsync nie może stanowić kanału obeścia reguł przejść statusu
///   (OrderBusinessRules.EnsureValidStatusTransition), w tym skoku ponad "Potwierdzone"
///   ani rewersji ze stanu terminalnego.
///
/// Dane fikcyjne, izolowana plikowa baza SQLite w %TEMP% (OnModelCreating uruchamia SeedData).
/// Bez produkcji, sieci, wspólnych środowisk i prawdziwych kont.
/// </summary>
public sealed class Cyber20261217PaymentConfirmAuthorizationTests : IDisposable
{
    private readonly string _tempDir;

    public Cyber20261217PaymentConfirmAuthorizationTests()
    {
        _tempDir = Path.Combine(
            Path.GetTempPath(),
            "gastrospot-cyber-20261217-p3",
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

    private static EfOrderService CreateService(
        IDbContextFactory<ApplicationDbContext> factory,
        string userId,
        params string[] roles) =>
        new(factory, NullLogger<EfOrderService>.Instance, new TestCurrentUserContext(true, userId, roles));

    private static Order NewOrder(string customerName, string specialInstructions = "") => new()
    {
        RestaurantId = 1,
        CustomerName = customerName,
        Type = OrderType.TakeAway,
        SpecialInstructions = specialInstructions,
        Items = { new OrderItem { MenuItemId = 1, Quantity = 2, UnitPrice = 32m, TotalPrice = 64m } }
    };

    private async Task<OrderStatus> ReadStatusAsync(IDbContextFactory<ApplicationDbContext> factory, int orderId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Orders.Where(o => o.Id == orderId).Select(o => o.Status).SingleAsync();
    }

    private async Task<FileDbContextFactory> CreateIsolatedDbAsync(string name)
    {
        var factory = new FileDbContextFactory(NewDbPath(name));
        using (var ctx = factory.CreateDbContext())
        {
            ctx.Database.EnsureCreated();
        }

        return factory;
    }

    // ── Kontrola negatywna 1: gość (rola anonimowa) ─────────────────────────────

    [Fact]
    public async Task ConfirmPayment_AnonymousGuest_IsRejected_AndStatusUnchangedInDatabase()
    {
        var factory = await CreateIsolatedDbAsync("confirm-anon");
        var admin = CreateService(factory, "cyber-admin-p3", Roles.Admin);
        var order = await admin.CreateAsync(NewOrder("Jan Testowy"));

        var anonymous = new EfOrderService(
            factory, NullLogger<EfOrderService>.Instance, new TestCurrentUserContext(false));

        var act = async () => await anonymous.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        await act.Should().ThrowAsync<UnauthorizedAccessException>(
            "gość nie może potwierdzić płatności — domyślna odmowa po stronie serwera");

        (await ReadStatusAsync(factory, order.Id))
            .Should().Be(OrderStatus.Pending, "odrzucone potwierdzenie nie może zmienić statusu w bazie");
    }

    // ── Kontrola negatywna 2: użytkownik po cofnięciu roli ──────────────────────

    [Fact]
    public async Task ConfirmPayment_UserAfterRoleRevocation_IsRejected_AndStatusUnchangedInDatabase()
    {
        var factory = await CreateIsolatedDbAsync("confirm-revoked");
        var admin = CreateService(factory, "cyber-admin-p3", Roles.Admin);
        var order = await admin.CreateAsync(NewOrder("Anna Pominana"));

        // Symulacja cofnięcia roli: uwierzytelniony użytkownik, który nie posiada żadnej
        // z ról Admin/Manager/Staff (claim roli nie istnieje po cofnięciu uprawnienia).
        var revoked = CreateService(factory, "user-po-cofnieciu", "RoleOdebrana");

        var act = async () => await revoked.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        await act.Should().ThrowAsync<UnauthorizedAccessException>(
            "użytkownik po cofnięciu roli nie może potwierdzić płatności");

        (await ReadStatusAsync(factory, order.Id))
            .Should().Be(OrderStatus.Pending, "odrzucone potwierdzenie nie może zmienić statusu w bazie");
    }

    // ── Kontrola negatywna 3: obca obsługa (Staff) wobec cudzego zamówienia ────

    [Fact]
    public async Task ConfirmPayment_OtherStaffMember_IsRejected_AndStatusUnchangedInDatabase()
    {
        var factory = await CreateIsolatedDbAsync("confirm-staff-b");
        var staffA = CreateService(factory, "obsluga-a", Roles.Staff);
        var order = await staffA.CreateAsync(NewOrder("Zamówienie Obsługi A"));

        var staffB = CreateService(factory, "obsluga-b", Roles.Staff);

        var act = async () => await staffB.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        await act.Should().ThrowAsync<UnauthorizedAccessException>(
            "członek obsługi nie może potwierdzić płatności cudzego zamówienia");

        (await ReadStatusAsync(factory, order.Id))
            .Should().Be(OrderStatus.Pending, "odrzucone potwierdzenie nie może zmienić statusu w bazie");
    }

    // ── Kontrola negatywna 4: Manager innego lokalu (+ operacja legalna) ───────

    [Fact]
    public async Task ConfirmPayment_ForeignRestaurantManager_IsRejected_AndStatusUnchangedInDatabase()
    {
        var factory = await CreateIsolatedDbAsync("confirm-manager-foreign");

        // Lokal 1 przypisany do managera-1 (dowolny właściciel — ustawiony w bazie).
        await using (var db = await factory.CreateDbContextAsync())
        {
            var restaurant = await db.Restaurants.SingleAsync(r => r.Id == 1);
            restaurant.ManagerUserId = "manager-1";
            await db.SaveChangesAsync();
        }

        var staffA = CreateService(factory, "obsluga-a", Roles.Staff);
        var order = await staffA.CreateAsync(NewOrder("Zamówienie Lokalu 1"));

        var foreignManager = CreateService(factory, "manager-2", Roles.Manager);
        var rejectAct = async () => await foreignManager.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        await rejectAct.Should().ThrowAsync<UnauthorizedAccessException>(
            "Manager innego lokalu nie może potwierdzić płatności zamówienia obcego lokalu");

        (await ReadStatusAsync(factory, order.Id))
            .Should().Be(OrderStatus.Pending, "odrzucone potwierdzenie nie może zmienić statusu w bazie");

        // Operacja legalna, która musi działać: Manager właściciel lokalu potwierdza płatność.
        var ownerManager = CreateService(factory, "manager-1", Roles.Manager);
        var confirmed = await ownerManager.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        confirmed.Status.Should().Be(OrderStatus.Confirmed,
            "Manager właściciel lokalu legalnie potwierdza płatność");
    }

    // ── Kontrola defektu: omijanie reguł statusu przez UpdateAsync ─────────────
    // Czerwona przed poprawką (UpdateAsync zapisuje Status bez EnsureValidStatusTransition),
    // zielona po poprawce (ta sama reguła przejść co w UpdateStatusAsync).

    [Fact]
    public async Task ConfirmPayment_StatusJumpViaUpdateAsync_IsRejected_ByBusinessRule()
    {
        var factory = await CreateIsolatedDbAsync("confirm-bypass");
        var staffA = CreateService(factory, "obsluga-a", Roles.Staff);
        var order = await staffA.CreateAsync(NewOrder("Zamówienie Do Skoku"));

        // Próbujący (legalnie uprawniony do edycji własnego zamówienia) nadpisuje status
        // z Pominięciem etapu "Potwierdzone" i "W przygotowaniu" od razu na Gotowe.
        var manipulated = await staffA.GetByIdAsync(order.Id);
        manipulated!.Status = OrderStatus.Ready;
        manipulated.CustomerName = "Zamówienie Po Skoku";

        var act = async () => await staffA.UpdateAsync(manipulated);

        await act.Should().ThrowAsync<DomainValidationException>(
            "UpdateAsync nie może omijać reguł przejść statusu (ORDER_STATUS_INVALID_TRANSITION)");

        (await ReadStatusAsync(factory, order.Id))
            .Should().Be(OrderStatus.Pending, "nieudokumentowany skok statusu nie może zapisać się w bazie");
    }

    // ── Kontrola pozytywna: sekwencja Staff + restart usługi + polskie znaki ───

    [Fact]
    public async Task StaffSequence_OwnOrder_PendingToReady_PersistsAfterRestart_PolishCharacters()
    {
        var dbPath = NewDbPath("staff-sequence");
        var factoryBefore = new FileDbContextFactory(dbPath);
        using (var ctx = factoryBefore.CreateDbContext())
        {
            ctx.Database.EnsureCreated();
        }

        var staff = CreateService(factoryBefore, "obsluga-a", Roles.Staff);
        const string customerName = "Łucja Ćwikła — żółć gęślą jaźń";
        const string instructions = "Zupa bez glutenu, łącznie ze śliwką — ósmy Ćwiczeń PORTLET";

        var created = await staff.CreateAsync(NewOrder(customerName, instructions));
        created.Id.Should().BeGreaterThan(0);
        created.TotalAmount.Should().Be(64m, "cena pochodzi z cennika restauracji (2 × 32,00)");

        // Sekwencja rola obsługi: Oczekuje → Potwierdzone → W przygotowaniu → Gotowe.
        await staff.UpdateStatusAsync(created.Id, OrderStatus.Confirmed);
        await staff.UpdateStatusAsync(created.Id, OrderStatus.Preparing);
        var ready = await staff.UpdateStatusAsync(created.Id, OrderStatus.Ready);
        ready.Status.Should().Be(OrderStatus.Ready);

        // Symulacja restartu usługi: nowa fabryka i serwis na tej samej bazie plikowej.
        var factoryAfter = new FileDbContextFactory(dbPath);
        var staffAfter = CreateService(factoryAfter, "obsluga-a", Roles.Staff);
        var reloaded = await staffAfter.GetByIdAsync(created.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Status.Should().Be(OrderStatus.Ready,
            "sekwencja statusów musi być zapisana i odczytana po restarcie usługi");
        reloaded.CustomerName.Should().Be(customerName,
            "polskie znaki muszą przetrwać zapis i odczyt (UTF-8)");
        reloaded.SpecialInstructions.Should().Be(instructions);
        reloaded.TotalAmount.Should().Be(64m);
    }

    // ── Ochrona operacji legalnej: edycja pól bez zmiany statusu ───────────────

    [Fact]
    public async Task UpdateAsync_WithoutStatusChange_StillWorks_ForOrderOwnerStaff()
    {
        var factory = await CreateIsolatedDbAsync("update-without-status");
        var staffA = CreateService(factory, "obsluga-a", Roles.Staff);
        var order = await staffA.CreateAsync(NewOrder("Zamówienie Do Edycji"));

        var editable = await staffA.GetByIdAsync(order.Id);
        editable!.CustomerName = "Zmiana Danych Klienta";
        editable.SpecialInstructions = "Bez papryi — alias „żółć” z myślnikiem";

        var updated = await staffA.UpdateAsync(editable);

        updated.CustomerName.Should().Be("Zmiana Danych Klienta",
            "edycja pól zamówienia bez zmiany statusu musi nadal działać");
        (await ReadStatusAsync(factory, order.Id)).Should().Be(OrderStatus.Pending);
    }
}

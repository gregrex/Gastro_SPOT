using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

/// <summary>
/// Testy pełnego przepływu biznesowego — od nawigacji do zmiany statusu zamówienia.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BusinessFlowTests : GastroSpotTestBase
{
    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [TestCase("Na miejscu")]
    [TestCase("Na wynos")]
    [TestCase("Dostawa")]
    public async Task BusinessFlow_CreateOrderAndAdvanceStatus_ShouldPersistAfterReload(string orderType)
    {
        var customer = $"Odbiór E2E {Guid.NewGuid():N}";
        await NavigateToAsync("/orders/new");
        await Page.Locator("#restaurant").ClickAsync();
        await Page.Locator(".rz-dropdown-item").Filter(new() { HasText = "La Bella Italia" }).ClickAsync();
        await Page.GetByPlaceholder("Jan Kowalski").FillAsync(customer);
        await Page.Locator("#table-number input").FillAsync("7");
        if (orderType != "Na miejscu")
        {
            await Page.Locator("#order-type").ClickAsync();
            await Page.Locator(".rz-dropdown-item").Filter(new() { HasText = orderType }).ClickAsync();
            await Expect(Page.Locator("#table-number")).ToHaveCountAsync(0);
        }
        if (orderType == "Dostawa")
            await Page.Locator("#delivery-address").FillAsync("Testowa 7, Warszawa");
        await Page.Locator(".rz-dropdown").Filter(new() { HasText = "Wybierz pozycję" }).ClickAsync();
        await Page.Locator(".rz-dropdown-item").Filter(new() { HasText = "Margherita Pizza" }).ClickAsync();
        await Page.Locator("button").Filter(new() { HasText = "Dodaj" }).ClickAsync();
        await Expect(Page.Locator("table tbody")).ToContainTextAsync("Margherita Pizza");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Utwórz zamówienie" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/orders$"));
        var row = Page.Locator(".rz-data-grid tbody tr").Filter(new() { HasText = customer });
        await Expect(row).ToBeVisibleAsync();
        await row.ClickAsync();
        await Expect(Page.Locator("h1")).ToContainTextAsync("Zamówienie #");
        await Expect(Page.Locator("body")).ToContainTextAsync(customer);
        await Page.Locator("button").Filter(new() { HasText = "Zmień status" }).ClickAsync();
        await Page.Locator("button").Filter(new() { HasText = "Zapisz" }).ClickAsync();
        await Expect(Page.Locator(".gs-status-badge")).ToContainTextAsync("Potwierdzone");
        await Page.ReloadAsync();
        await Expect(Page.Locator(".gs-status-badge")).ToContainTextAsync("Potwierdzone");
        await Expect(Page.Locator("body")).ToContainTextAsync(customer);
        await Expect(Page.Locator("table tbody")).ToContainTextAsync("Margherita Pizza");
    }

    // ── Smoke E2E: pełny przepływ dashboard → zamówienie → szczegóły ─

    [Test]
    [Category("Smoke")]
    public async Task BusinessFlow_DashboardToOrderDetails_ShouldWork()
    {
        // 1. Dashboard ładuje się
        await NavigateToAsync("/");
        await Expect(Page).ToHaveTitleAsync("Dashboard - GASTRO-SPOT");

        // 2. Przejdź do zamówień przez przycisk na dashboardzie
        await NavigateToAsync("/orders");
        await Expect(Page).ToHaveTitleAsync("Zamówienia - GASTRO-SPOT");

        // 3. Poczekaj na załadowanie siatki danych
        await Page.WaitForFunctionAsync(
            "() => { const rows = document.querySelectorAll('.rz-data-grid tbody tr'); return rows && rows.length > 0; }",
            new PageWaitForFunctionOptions { Timeout = 45000 });

        // 4. Kliknij w pierwszy wiersz i przejdź do szczegółów
        var firstRow = Page.Locator(".rz-data-grid tbody tr").First;
        await firstRow.ClickAsync();

        // 5. Powinien otworzyć się widok szczegółów zamówienia
        await Page.WaitForFunctionAsync(
            "() => window.location.pathname.includes('/orders/')",
            null,
            new PageWaitForFunctionOptions { Timeout = 30000 });
        Page.Url.Should().Contain("/orders/");

        // 6. Sprawdź że strona szczegółów jest załadowana
        var header = Page.Locator(".gs-page-header h1");
        await Expect(header).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await Expect(header).ToContainTextAsync("Zamówienie #");
    }

    [Test]
    public async Task BusinessFlow_RestaurantToMenu_ShouldNavigate()
    {
        // 1. Lista restauracji
        await NavigateToAsync("/restaurants");

        await Page.WaitForFunctionAsync(
            "() => { const g = document.querySelector('.rz-data-grid'); return g && g.innerText.includes('La Bella Italia'); }",
            new PageWaitForFunctionOptions { Timeout = 45000 });

        // 2. Kliknij w pierwszą restaurację
        var firstRow = Page.Locator(".rz-data-grid tbody tr").First;
        await firstRow.ClickAsync();

        await Page.WaitForFunctionAsync(
            "() => window.location.pathname.includes('/restaurants/')",
            null,
            new PageWaitForFunctionOptions { Timeout = 30000 });

        // 3. Przejdź do menu restauracji
        var menuBtn = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Menu" }).First;
        await Expect(menuBtn).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await menuBtn.ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(".*/restaurants/\\d+/menu"),
            new PageAssertionsToHaveURLOptions { Timeout = 10000 });

        // 4. Menu jest załadowane
        await Page.WaitForFunctionAsync(
            "() => { const g = document.querySelector('.rz-data-grid'); return g && g.innerText.length > 50; }",
            new PageWaitForFunctionOptions { Timeout = 30000 });
    }

    [Test]
    public async Task BusinessFlow_NewOrderForm_ShouldLoadRestaurants()
    {
        // 1. Przejdź do tworzenia zamówienia
        await NavigateToAsync("/orders/new");
        await Expect(Page).ToHaveTitleAsync("Nowe zamówienie - GASTRO-SPOT");

        // 2. Formularz powinien być załadowany z dropdownem restauracji
        await Expect(Page.Locator("text=Dane klienta")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });

        var restaurantDropdown = Page.Locator(".rz-dropdown").First;
        await Expect(restaurantDropdown).ToBeVisibleAsync();
    }

    [Test]
    public async Task BusinessFlow_OrderDetails_ShouldShowAllSections()
    {
        // Zamówienie #1 jest zawsze w seed data
        await NavigateToAsync("/orders/1");

        // Sprawdź sekcje szczegółów zamówienia
        await Expect(Page.Locator("text=Podsumowanie zamówienia")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await Expect(Page.Locator("text=Klient")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=Pozycje zamówienia")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=Historia statusów")).ToBeVisibleAsync();
    }

    [Test]
    public async Task BusinessFlow_Reports_ShouldLoadAndDisplayData()
    {
        await NavigateToAsync("/reports");
        await Expect(Page).ToHaveTitleAsync("Raporty & Analityka - GASTRO-SPOT");

        // Poczekaj na załadowanie danych
        await Page.WaitForFunctionAsync(
            "() => { const el = document.querySelector('.rz-card, .rz-data-grid, h2'); return el && el.innerText.length > 0; }",
            new PageWaitForFunctionOptions { Timeout = 30000 });

        // Strona raportów powinna zawierać co najmniej jeden widget z danymi
        var cards = Page.Locator(".rz-card");
        var count = await cards.CountAsync();
        count.Should().BeGreaterThan(0);
    }

    [Test]
    public async Task BusinessFlow_GlobalMenu_ShouldRequireAuthAndLoad()
    {
        // Wyloguj i sprawdź, że /menu wymaga autoryzacji
        await LogoutAsync();
        await Page.GotoAsync($"{BaseUrl}/menu");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        Page.Url.Should().Contain("/login");

        // Zaloguj i sprawdź, że /menu ładuje się
        await LoginAsAdminAsync();
        await NavigateToAsync("/menu");
        await Expect(Page).ToHaveTitleAsync("Menu - GASTRO-SPOT");

        // Poczekaj na załadowanie pozycji
        await Expect(Page.Locator("text=Zarządzaj menu").First).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 30000 });
    }
}


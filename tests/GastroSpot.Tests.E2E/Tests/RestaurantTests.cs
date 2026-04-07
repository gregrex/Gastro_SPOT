using Microsoft.Data.Sqlite;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class RestaurantTests : GastroSpotTestBase
{
    private static readonly string DbPath =
        Path.Combine(Path.GetTempPath(), "gastrospot-dev.db");

    /// <summary>Removes any restaurants created by E2E tests to keep DB clean across runs.</summary>
    [OneTimeTearDown]
    public static async Task CleanupTestRestaurantsAsync()
    {
        if (!File.Exists(DbPath)) return;
        await using var conn = new SqliteConnection($"Data Source={DbPath}");
        await conn.OpenAsync();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Restaurants WHERE Name LIKE 'Test E2E%'";
        await cmd.ExecuteNonQueryAsync();
    }

    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [Test]
    [Category("Smoke")]
    public async Task RestaurantList_ShouldLoad_WithTitle()
    {
        await NavigateToAsync("/restaurants");

        await Expect(Page).ToHaveTitleAsync("Restauracje - GASTRO-SPOT");
    }

    [Test]
    public async Task RestaurantList_ShouldDisplayDefaultRestaurants()
    {
        await NavigateToAsync("/restaurants");

        // RadzenDataGrid renders rows after its OnAfterRenderAsync fires
        // Poll innerText since row CSS class varies across Radzen versions
        await Page.WaitForFunctionAsync(
            "() => { const g = document.querySelector('.rz-data-grid'); return g && g.innerText.includes('La Bella Italia'); }",
            new PageWaitForFunctionOptions { Timeout = 45000 });

        // Verify all mock restaurants are visible
        await Expect(Page.Locator("text=La Bella Italia")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=Sushi Master")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=The Green Garden")).ToBeVisibleAsync();
    }

    [Test]
    public async Task RestaurantList_SearchBar_ShouldFilter()
    {
        await NavigateToAsync("/restaurants");

        // Wait for data to fully load first (innerText check is more reliable than CSS row selector)
        await Page.WaitForFunctionAsync(
            "() => { const g = document.querySelector('.rz-data-grid'); return g && g.innerText.includes('La Bella Italia'); }",
            new PageWaitForFunctionOptions { Timeout = 45000 });

        var searchBox = Page.Locator("input[placeholder*='Szukaj restauracji']");
        await Expect(searchBox).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 5000 });

        await searchBox.FillAsync("Sushi");
        // Give Blazor time to process the ValueChanged event and re-render
        await Page.WaitForTimeoutAsync(2000);

        // Should show Sushi Master (filter applied)
        await Expect(Page.Locator("text=Sushi Master"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task RestaurantList_AddButton_ShouldNavigateToCreateForm()
    {
        await NavigateToAsync("/restaurants");

        var addButton = Page.Locator("button").Filter(new LocatorFilterOptions
        {
            HasText = "Dodaj restaurację"
        }).First;
        await Expect(addButton).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await addButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(".*/restaurants/new"),
            new PageAssertionsToHaveURLOptions { Timeout = 15000 });
        // Check h1 heading instead of browser tab title (more reliable with Blazor SPA navigation)
        await Expect(Page.Locator("h1")).ToContainTextAsync("Nowa restauracja",
            new LocatorAssertionsToContainTextOptions { Timeout = 20000 });
    }

    [Test]
    public async Task RestaurantForm_Create_ShouldRenderFormFields()
    {
        await NavigateToAsync("/restaurants/new");

        // Page header — appears in pre-rendered HTML
        await Expect(Page.Locator("h1")).ToContainTextAsync("Nowa restauracja",
            new LocatorAssertionsToContainTextOptions { Timeout = 20000 });

        // Required fields: first visible text input (skip hidden __RequestVerificationToken)
        var nameInput = Page.Locator("input:not([type='hidden'])").First;
        await Expect(nameInput).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });

        // Submit button — find by type since RadzenButton with ChildContent doesn't render Text attribute
        var saveBtn = Page.Locator("button[type='submit']").First;
        await Expect(saveBtn).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task RestaurantForm_Create_ShouldCreateAndRedirect()
    {
        await NavigateToAsync("/restaurants/new");

        await Expect(Page.Locator("h1")).ToContainTextAsync("Nowa restauracja",
            new LocatorAssertionsToContainTextOptions { Timeout = 20000 });

        // Extra wait for all components to fully hydrate after circuit connect
        await Page.WaitForTimeoutAsync(2000);

        // Use PressSequentially (real keyboard events) so Blazor's @oninput handlers fire
        // FillAsync only sets DOM value — Blazor's ValueChanged propagation requires input events
        var nameInput = Page.GetByPlaceholder("Wpisz nazwę restauracji\u2026");
        await nameInput.ClickAsync();
        await nameInput.PressSequentiallyAsync("Test E2E Restaurant",
            new LocatorPressSequentiallyOptions { Delay = 50 });
        await nameInput.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(500);

        var addressInput = Page.GetByPlaceholder("Ulica i numer\u2026");
        await addressInput.ClickAsync();
        await addressInput.PressSequentiallyAsync("Test Street 123",
            new LocatorPressSequentiallyOptions { Delay = 50 });
        await addressInput.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(500);

        var cityInput = Page.GetByPlaceholder("Nazwa miasta\u2026");
        await cityInput.ClickAsync();
        await cityInput.PressSequentiallyAsync("Warsaw",
            new LocatorPressSequentiallyOptions { Delay = 50 });
        await cityInput.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(1500);

        // Submit using JS requestSubmit() — fires a trusted 'submit' event that Blazor's EditForm intercepts
        await Page.EvaluateAsync("() => document.querySelector('form').requestSubmit()");

        // Should redirect to restaurant list after successful creation
        await Expect(Page).ToHaveURLAsync(new Regex(".*/restaurants$"),
            new PageAssertionsToHaveURLOptions { Timeout = 20000 });
    }

    [Test]
    public async Task RestaurantDetails_ShouldLoad_WithCorrectData()
    {
        await NavigateToAsync("/restaurants/1");

        // The detail page should have restaurant name as title
        var header = Page.Locator(".gs-page-header h1");
        await Expect(header).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await Expect(header).ToContainTextAsync("La Bella Italia");
    }

    [Test]
    public async Task RestaurantDetails_ShouldHaveEditButton()
    {
        await NavigateToAsync("/restaurants/1");

        var editButton = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Edytuj" }).First;
        await Expect(editButton).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task RestaurantDetails_ShouldHaveMenuNavigationButton()
    {
        await NavigateToAsync("/restaurants/1");

        var menuButton = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Menu" }).First;
        await Expect(menuButton).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });

        await menuButton.ClickAsync();
        // ToHaveURLAsync uses polling — works with Blazor SPA (history.pushState, no navigation event)
        await Expect(Page).ToHaveURLAsync(new Regex(".*/restaurants/1/menu"),
            new PageAssertionsToHaveURLOptions { Timeout = 10000 });
    }

    [Test]
    public async Task RestaurantDetails_DeleteButton_ShouldBeVisible()
    {
        await NavigateToAsync("/restaurants/1");

        var deleteButton = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Usuń" }).First;
        await Expect(deleteButton).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task RestaurantDetails_ShouldShowRestaurantDetails()
    {
        await NavigateToAsync("/restaurants/1");

        // Should show restaurant detail sections (PL labels)
        await Expect(Page.Locator("text=Szczegóły")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await Expect(Page.Locator("h2").Filter(new LocatorFilterOptions { HasText = "Menu" }).First)
            .ToBeVisibleAsync();
    }
}

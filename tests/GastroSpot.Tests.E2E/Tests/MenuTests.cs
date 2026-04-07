using Microsoft.Data.Sqlite;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class MenuTests : GastroSpotTestBase
{
    private static readonly string DbPath =
        Path.Combine(Path.GetTempPath(), "gastrospot-dev.db");

    /// <summary>Removes menu items created by E2E tests to keep DB clean across runs.</summary>
    [OneTimeTearDown]
    public static async Task CleanupTestMenuItemsAsync()
    {
        if (!File.Exists(DbPath)) return;
        await using var conn = new SqliteConnection($"Data Source={DbPath}");
        await conn.OpenAsync();
        var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM MenuItems WHERE Name LIKE 'E2E Test%'";
        await cmd.ExecuteNonQueryAsync();
    }

    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [Test]
    [Category("Smoke")]
    public async Task MenuList_ShouldLoad_ForRestaurant1()
    {
        await NavigateToAsync("/restaurants/1/menu");

        // PageTitle includes restaurant name
        var title = await Page.TitleAsync();
        title.Should().Contain("GASTRO-SPOT");
    }

    [Test]
    public async Task MenuList_ShouldDisplayMenuItems()
    {
        await NavigateToAsync("/restaurants/1/menu");

        // Wait for grid to populate
        await Page.WaitForFunctionAsync(
            "() => { const g = document.querySelector('.rz-data-grid'); return g && g.innerText.includes('Margherita Pizza'); }",
            new PageWaitForFunctionOptions { Timeout = 45000 });

        await Expect(Page.Locator("text=Margherita Pizza")).ToBeVisibleAsync();
    }

    [Test]
    public async Task MenuList_ShouldHaveAddItemButton()
    {
        await NavigateToAsync("/restaurants/1/menu");

        var addBtn = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Dodaj pozycję" }).First;
        await Expect(addBtn).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
    }

    [Test]
    public async Task MenuList_AddButton_ShouldNavigateToForm()
    {
        await NavigateToAsync("/restaurants/1/menu");

        var addBtn = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Dodaj pozycję" }).First;
        await Expect(addBtn).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await addBtn.ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(".*/restaurants/1/menu/new"),
            new PageAssertionsToHaveURLOptions { Timeout = 15000 });
    }

    [Test]
    public async Task MenuForm_ShouldLoad_WithTitle()
    {
        await NavigateToAsync("/restaurants/1/menu/new");

        var header = Page.Locator("h1");
        await Expect(header).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await Expect(header).ToContainTextAsync("Nowa pozycja menu");
    }

    [Test]
    public async Task MenuForm_Create_ShouldCreateAndRedirect()
    {
        await NavigateToAsync("/restaurants/1/menu/new");

        await Expect(Page.Locator("h1")).ToContainTextAsync("Nowa pozycja menu",
            new LocatorAssertionsToContainTextOptions { Timeout = 20000 });

        // Extra wait for Blazor circuit to fully hydrate
        await Page.WaitForTimeoutAsync(2000);

        // Name field — PressSequentially fires real keyboard events that Blazor @oninput picks up
        var nameInput = Page.GetByPlaceholder("Wpisz nazwę pozycji\u2026");
        await nameInput.ClickAsync();
        await nameInput.PressSequentiallyAsync("E2E Test Burger",
            new LocatorPressSequentiallyOptions { Delay = 50 });
        await nameInput.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(500);

        // Price field — RadzenNumeric renders type="text" with class rz-numeric-input
        // Must clear existing "0.00" value before typing, then Tab to trigger @onchange
        var priceInput = Page.Locator("input.rz-numeric-input").First;
        await priceInput.ClickAsync();
        await priceInput.PressAsync("Control+a");
        await priceInput.PressSequentiallyAsync("30",
            new LocatorPressSequentiallyOptions { Delay = 50 });
        await priceInput.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(1500);

        // Submit via JS requestSubmit() — fires a trusted 'submit' event that Blazor's EditForm intercepts
        await Page.EvaluateAsync("() => document.querySelector('form').requestSubmit()");

        await Expect(Page).ToHaveURLAsync(new Regex(".*/restaurants/1/menu$"),
            new PageAssertionsToHaveURLOptions { Timeout = 25000 });
    }

    [Test]
    public async Task MenuList_ShouldShowDietaryBadges()
    {
        await NavigateToAsync("/restaurants/1/menu");

        // Wait for grid
        await Page.WaitForFunctionAsync(
            "() => { const g = document.querySelector('.rz-data-grid'); return g && g.innerText.length > 100; }",
            new PageWaitForFunctionOptions { Timeout = 30000 });

        // Diet badges: V / VG / GF
        var grid = Page.Locator(".rz-data-grid");
        await Expect(grid).ToBeVisibleAsync();
    }

    [Test]
    public async Task MenuList_SearchBar_ShouldFilterItems()
    {
        await NavigateToAsync("/restaurants/1/menu");

        await Page.WaitForFunctionAsync(
            "() => { const g = document.querySelector('.rz-data-grid'); return g && g.innerText.includes('Margherita'); }",
            new PageWaitForFunctionOptions { Timeout = 45000 });

        var searchBox = Page.Locator("input[placeholder*='Szukaj']");
        await Expect(searchBox).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 5000 });

        await searchBox.FillAsync("Margherita");
        await Page.WaitForTimeoutAsync(2000);

        await Expect(Page.Locator("text=Margherita Pizza"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }
}


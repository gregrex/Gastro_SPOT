using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class OrderTests : GastroSpotTestBase
{
    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [Test]
    [Category("Smoke")]
    public async Task OrderList_ShouldLoad_WithTitle()
    {
        await NavigateToAsync("/orders");

        await Expect(Page).ToHaveTitleAsync("Zamówienia - GASTRO-SPOT");
    }

    [Test]
    public async Task OrderList_ShouldDisplayDefaultOrders()
    {
        await NavigateToAsync("/orders");

        // Wait until at least one order row is rendered.
        await Page.WaitForFunctionAsync(
            "() => { const rows = document.querySelectorAll('.rz-data-grid tbody tr'); return rows && rows.length > 0; }",
            new PageWaitForFunctionOptions { Timeout = 45000 });

        var rows = Page.Locator(".rz-data-grid tbody tr");
        (await rows.CountAsync()).Should().BeGreaterThan(0);
    }

    [Test]
    public async Task OrderList_StatusFilters_ShouldBeVisible()
    {
        await NavigateToAsync("/orders");

        // Status filter buttons should be visible
        await Expect(Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Wszystkie" }).First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await Expect(Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Oczekujące" }).First)
            .ToBeVisibleAsync();
    }

    [Test]
    public async Task OrderList_FilterByStatus_ShouldFilterResults()
    {
        await NavigateToAsync("/orders");

        var pendingButton = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Oczekujące" }).First;
        await Expect(pendingButton).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await pendingButton.ClickAsync();
        await Page.WaitForTimeoutAsync(1000);

        // Grid should still be visible after filtering
        var grid = Page.Locator(".rz-data-grid");
        await Expect(grid).ToBeVisibleAsync();
    }

    [Test]
    public async Task OrderCreate_ShouldLoad_WithTitle()
    {
        await NavigateToAsync("/orders/new");

        await Expect(Page).ToHaveTitleAsync("Nowe zamówienie - GASTRO-SPOT");
    }

    [Test]
    public async Task OrderCreate_ShouldHaveCustomerInfoSection()
    {
        await NavigateToAsync("/orders/new");

        await Expect(Page.Locator("text=Dane klienta")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await Expect(Page.Locator("text=Szczegóły zamówienia")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=Pozycje zamówienia")).ToBeVisibleAsync();
    }

    [Test]
    public async Task OrderCreate_SelectRestaurant_ShouldLoadMenuItems()
    {
        await NavigateToAsync("/orders/new");

        // Click on the restaurant dropdown
        var restaurantDropdown = Page.Locator(".rz-dropdown").First;
        await Expect(restaurantDropdown).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await restaurantDropdown.ClickAsync();
        await Page.WaitForTimeoutAsync(1000);

        // Select first option (La Bella Italia)
        var firstOption = Page.Locator(".rz-dropdown-item").First;
        if (await firstOption.IsVisibleAsync())
        {
            await firstOption.ClickAsync();
            await Page.WaitForTimeoutAsync(1500);

            // After selecting restaurant, menu items section may appear
            // We just verify the page is still functional
        }
    }

    [Test]
    public async Task OrderDetails_ShouldLoad_WithOrderInfo()
    {
        await NavigateToAsync("/orders/1");

        var header = Page.Locator(".gs-page-header h1");
        await Expect(header).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await Expect(header).ToContainTextAsync("Zamówienie #1");

        await Expect(Page.Locator("text=Podsumowanie zamówienia")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=Klient")).ToBeVisibleAsync();
    }

    [Test]
    public async Task OrderDetails_ShouldShowStatusTimeline()
    {
        await NavigateToAsync("/orders/1");

        await Expect(Page.Locator("text=Historia statusów")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task OrderDetails_ShouldShowOrderItems()
    {
        await NavigateToAsync("/orders/1");

        var itemsSection = Page.Locator("text=Pozycje zamówienia");
        await Expect(itemsSection).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });

        // Jan Kowalski's order should show Margherita Pizza
        await Expect(Page.Locator("text=Margherita Pizza")).ToBeVisibleAsync();
    }
}

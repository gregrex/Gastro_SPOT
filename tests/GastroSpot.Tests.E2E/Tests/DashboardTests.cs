using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class DashboardTests : GastroSpotTestBase
{
    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [Test]
    [Category("Smoke")]
    public async Task Dashboard_ShouldLoad_WithCorrectTitle()
    {
        await NavigateToAsync("/");

        await Expect(Page).ToHaveTitleAsync("Dashboard - GASTRO-SPOT");
    }

    [Test]
    [Category("Smoke")]
    public async Task Dashboard_ShouldDisplayNavigationSidebar()
    {
        await NavigateToAsync("/");

        // Sidebar navigation should be visible
        var panelMenu = Page.Locator(".rz-panel-menu");
        await Expect(panelMenu).ToBeVisibleAsync();
    }

    [Test]
    [Category("Smoke")]
    public async Task Dashboard_ShouldDisplayTopbar()
    {
        await NavigateToAsync("/");

        var topbar = Page.Locator(".gs-topbar");
        await Expect(topbar).ToBeVisibleAsync();

        var logo = Page.Locator(".gs-logo");
        await Expect(logo).ToContainTextAsync("GASTRO-SPOT");
    }

    [Test]
    public async Task Dashboard_ShouldDisplayStatisticsCards()
    {
        await NavigateToAsync("/");

        // Wait for loading to complete — first rz-card must be visible
        var firstCard = Page.Locator(".rz-card").First;
        await Expect(firstCard).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 20000 });

        var cards = Page.Locator(".rz-card");
        var count = await cards.CountAsync();
        count.Should().BeGreaterThan(0, "dashboard should display metric cards");
    }

    [Test]
    public async Task Dashboard_QuickActions_ShouldNavigateToRestaurants()
    {
        await NavigateToAsync("/");

        // Button is inside @if(!isLoading) block — wait for data to load first
        var addRestaurantBtn = Page.Locator("button").Filter(new LocatorFilterOptions
        {
            HasText = "Dodaj restaurację"
        }).First;
        await Expect(addRestaurantBtn).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 30000 });

        await addRestaurantBtn.ClickAsync();
        // Use polling assertion for Blazor SPA navigation (no Load event fires)
        await Expect(Page).ToHaveURLAsync(new Regex(".*/restaurants/new"),
            new PageAssertionsToHaveURLOptions { Timeout = 15000 });
    }

    [Test]
    public async Task Dashboard_ShouldDisplayRecentOrders()
    {
        await NavigateToAsync("/");

        // Recent orders grid renders after data loading completes
        var ordersTable = Page.Locator(".rz-data-grid").First;
        await Expect(ordersTable).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 30000 });
    }
}

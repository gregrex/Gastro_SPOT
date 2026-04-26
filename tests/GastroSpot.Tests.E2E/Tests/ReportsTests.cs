using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public class ReportsTests : GastroSpotTestBase
{
    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [Test]
    [Category("Smoke")]
    public async Task Reports_ShouldLoad_WithTitle()
    {
        await NavigateToAsync("/reports");

        await Expect(Page).ToHaveTitleAsync("Raporty & Analityka - GASTRO-SPOT");
    }

    [Test]
    public async Task Reports_ShouldDisplaySummaryCards()
    {
        await NavigateToAsync("/reports");

        // Wait for data to load
        await Page.WaitForSelectorAsync(".rz-card", new PageWaitForSelectorOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 10000
        });

        await Expect(Page.Locator("text=Łącznie zamówień")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=Łączny przychód")).ToBeVisibleAsync();
        await Expect(Page.Locator("text=Śr. wartość zamówienia")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Reports_ShouldDisplayOrderStatusDistribution()
    {
        await NavigateToAsync("/reports");

        await Expect(Page.Locator("text=Statusy zamówień"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task Reports_ShouldDisplayRestaurantPerformance()
    {
        await NavigateToAsync("/reports");

        await Expect(Page.Locator("text=Wydajność restauracji"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });

        // Restaurant names should appear in performance table (avoid strict-mode collisions)
        var restaurantCell = Page.Locator(".rz-data-grid td").Filter(new LocatorFilterOptions { HasText = "La Bella Italia" }).First;
        await Expect(restaurantCell).ToBeVisibleAsync();
    }
}

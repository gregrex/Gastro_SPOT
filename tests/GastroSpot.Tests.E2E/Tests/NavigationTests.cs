using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[NonParallelizable]
public class NavigationTests : GastroSpotTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task Navigation_AllMainRoutes_ShouldLoadWithoutErrors()
    {
        await LoginAsAdminAsync();

        // Authenticated routes — require login
        var authenticatedRoutes = new[]
        {
            ("/", "Dashboard - GASTRO-SPOT"),
            ("/restaurants", "Restauracje - GASTRO-SPOT"),
            ("/orders", "Zamówienia - GASTRO-SPOT"),
            ("/reports", "Raporty & Analityka - GASTRO-SPOT"),
        };

        foreach (var (path, expectedTitle) in authenticatedRoutes)
        {
            await NavigateToAsync(path);
            await Expect(Page).ToHaveTitleAsync(expectedTitle,
                new PageAssertionsToHaveTitleOptions { Timeout = 10000 });
        }
    }

    [Test]
    public async Task Navigation_Settings_RequiresAuth_ThenLoads()
    {
        // Accessing /settings without login should redirect to /login
        await NavigateToAsync("/settings");
        await Expect(Page).ToHaveTitleAsync("Logowanie – GASTRO-SPOT",
            new PageAssertionsToHaveTitleOptions { Timeout = 10000 });

        // After login, /settings should be accessible
        await LoginAsAdminAsync();
        await NavigateToAsync("/settings");
        await Expect(Page).ToHaveTitleAsync("Ustawienia - GASTRO-SPOT",
            new PageAssertionsToHaveTitleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task Navigation_404Route_ShouldShow404Page()
    {
        await LoginAsAdminAsync();
        await NavigateToAsync("/this-page-does-not-exist-xyz");

        await Expect(Page).ToHaveTitleAsync("Nie znaleziono strony - GASTRO-SPOT",
            new PageAssertionsToHaveTitleOptions { Timeout = 10000 });
        await Expect(Page.Locator("h1").Filter(new LocatorFilterOptions { HasText = "404" }))
            .ToBeVisibleAsync();
    }

    [Test]
    public async Task Navigation_SidebarLinks_ShouldNavigate()
    {
        await LoginAsAdminAsync();
        await NavigateToAsync("/");

        // Find sidebar navigation items
        var navItems = Page.Locator(".rz-panel-menu a");
        var count = await navItems.CountAsync();
        count.Should().BeGreaterThan(0, "sidebar should have navigation items");
    }

    [Test]
    public async Task Navigation_HealthCheck_ShouldReturn200()
    {
        var response = await Page.GotoAsync($"{BaseUrl}/health");
        response.Should().NotBeNull();
        response!.Status.Should().Be(200);

        var body = await response.TextAsync();
        body.Should().Contain("Healthy");
    }

    [Test]
    [Category("Legal")]
    public async Task Navigation_PublicLegalPages_ShouldBeAccessibleWithoutLogin()
    {
        var routes = new[]
        {
            "/privacy",
            "/terms",
            "/cookies",
            "/kontakt",
            "/reklamacje",
            "/informacja-o-dostepnosci"
        };

        foreach (var route in routes)
        {
            var response = await Page.GotoAsync($"{BaseUrl}{route}");
            response.Should().NotBeNull();
            response!.Status.Should().Be(200, $"public legal route {route} should be reachable");
            Page.Url.Should().NotContain("/login", $"public legal route {route} must not require authentication");
            await Expect(Page.Locator("link[rel='canonical']")).ToHaveAttributeAsync(
                "href", new System.Text.RegularExpressions.Regex(
                    $"^{System.Text.RegularExpressions.Regex.Escape(new Uri(BaseUrl).GetLeftPart(UriPartial.Scheme))}"));
        }
    }

    [Test]
    public async Task Navigation_Breadcrumbs_ShouldBeVisible_OnRestaurantsPage()
    {
        await LoginAsAdminAsync();
        await NavigateToAsync("/restaurants");

        // Breadcrumbs should show Home > Restaurants
        var breadcrumb = Page.Locator(".rz-breadcrumb");
        await Expect(breadcrumb).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
    }

    [Test]
    public async Task Navigation_BackNavigation_ShouldWork()
    {
        await LoginAsAdminAsync();
        await NavigateToAsync("/");
        await NavigateToAsync("/restaurants");

        await Page.GoBackAsync();
        // Wait for page title to change after back navigation
        await Expect(Page).ToHaveTitleAsync("Dashboard - GASTRO-SPOT",
            new PageAssertionsToHaveTitleOptions { Timeout = 15000 });
    }
}

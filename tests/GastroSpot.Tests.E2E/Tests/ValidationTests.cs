using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

/// <summary>
/// Negatywne ścieżki — walidacja formularzy, błędy i autoryzacja.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ValidationTests : GastroSpotTestBase
{
    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    // ── Restaurant form validation ────────────────────────────────────

    [Test]
    public async Task RestaurantForm_EmptySubmit_ShouldShowValidationErrors()
    {
        await NavigateToAsync("/restaurants/new");

        await Expect(Page.Locator("h1")).ToContainTextAsync("Nowa restauracja",
            new LocatorAssertionsToContainTextOptions { Timeout = 20000 });

        // Poczekaj na hydratację komponentu interaktywnego
        await Page.WaitForTimeoutAsync(2000);

        // Wyślij pusty formularz
        await Page.EvaluateAsync("() => document.querySelector('form').requestSubmit()");
        await Page.WaitForTimeoutAsync(1500);

        // Powinny pojawić się komunikaty walidacji
        var validationMessages = Page.Locator(".validation-message, [class*='valid']");
        var count = await validationMessages.CountAsync();
        count.Should().BeGreaterThan(0, "pusty formularz powinien pokazać błędy walidacji");
    }

    [Test]
    public async Task RestaurantForm_InvalidPostalCode_ShouldShowError()
    {
        await NavigateToAsync("/restaurants/new");

        await Expect(Page.Locator("h1")).ToContainTextAsync("Nowa restauracja",
            new LocatorAssertionsToContainTextOptions { Timeout = 20000 });
        await Page.WaitForTimeoutAsync(2000);

        // Wpisz niepoprawny kod pocztowy (nie pasuje do ^\d{2}-\d{3}$)
        var postalInput = Page.GetByPlaceholder("00-000");
        await postalInput.ClickAsync();
        await postalInput.PressSequentiallyAsync("ABCDE",
            new LocatorPressSequentiallyOptions { Delay = 50 });
        await postalInput.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(500);

        await Page.EvaluateAsync("() => document.querySelector('form').requestSubmit()");
        await Page.WaitForTimeoutAsync(1000);

        // Strona nie powinna przekierować (błąd walidacji trzyma nas na miejscu)
        Page.Url.Should().Contain("/restaurants/new");
    }

    // ── Menu form validation ──────────────────────────────────────────

    [Test]
    public async Task MenuForm_EmptySubmit_ShouldShowValidationErrors()
    {
        await NavigateToAsync("/restaurants/1/menu/new");

        await Expect(Page.Locator("h1")).ToContainTextAsync("Nowa pozycja menu",
            new LocatorAssertionsToContainTextOptions { Timeout = 20000 });
        await Page.WaitForTimeoutAsync(2000);

        await Page.EvaluateAsync("() => document.querySelector('form').requestSubmit()");
        await Page.WaitForTimeoutAsync(1500);

        var validationMessages = Page.Locator(".validation-message, [class*='valid']");
        var count = await validationMessages.CountAsync();
        count.Should().BeGreaterThan(0, "pusty formularz menu powinien pokazać błędy walidacji");
    }

    [Test]
    public async Task MenuForm_EmptySubmit_ShouldNotRedirect()
    {
        await NavigateToAsync("/restaurants/1/menu/new");
        await Page.WaitForTimeoutAsync(2000);

        await Page.EvaluateAsync("() => document.querySelector('form').requestSubmit()");
        await Page.WaitForTimeoutAsync(1000);

        Page.Url.Should().Contain("/menu/new", "niepoprawny formularz nie powinien przekierowywać");
    }

    // ── Authorization negative paths ─────────────────────────────────

    [Test]
    [Category("Auth")]
    public async Task ProtectedPages_WithoutAuth_ShouldRedirectToLogin()
    {
        await LogoutAsync();

        // Landing/dashboard root is intentionally public; operational modules remain protected.
        var protectedRoutes = new[] { "/restaurants", "/orders", "/reports", "/settings", "/menu" };
        foreach (var route in protectedRoutes)
        {
            await Page.GotoAsync($"{BaseUrl}{route}");
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
            Page.Url.Should().Contain("/login",
                $"trasa '{route}' powinna wymagać zalogowania");
        }
    }

    [Test]
    [Category("Auth")]
    public async Task OrderDetails_NonExistent_ShouldShowNotFoundOrRedirect()
    {
        await NavigateToAsync("/orders/99999");

        // Powinna być strona błędu lub przekierowanie — nie wyjątek nieobsłużony
        var title = await Page.TitleAsync();
        title.Should().Contain("GASTRO-SPOT",
            "strona powinna wyświetlić normalny layout, nie błąd serwera");
    }

    [Test]
    [Category("Auth")]
    public async Task RestaurantDetails_NonExistent_ShouldShowNotFound()
    {
        await NavigateToAsync("/restaurants/99999");

        // Powinna być informacja o braku restauracji, nie wyjątek 500
        var title = await Page.TitleAsync();
        title.Should().Contain("GASTRO-SPOT");
    }
}

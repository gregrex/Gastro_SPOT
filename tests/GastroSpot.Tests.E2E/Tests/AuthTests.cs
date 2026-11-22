using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[NonParallelizable]
public class AuthTests : GastroSpotTestBase
{
    [Test]
    [Category("Auth")]
    public async Task Login_ValidCredentials_ShouldSucceed()
    {
        await Page.GotoAsync($"{BaseUrl}/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        await Page.FillAsync("input[autocomplete='email']", AdminEmail);
        await Page.FillAsync("input[type='password']", AdminPassword);
        await Page.ClickAsync("button[type='submit']");

        await Page.WaitForFunctionAsync(
            "() => !window.location.pathname.endsWith('/login')",
            null,
            new PageWaitForFunctionOptions { Timeout = 30000 });
        Page.Url.Should().NotContain("/login");
    }

    [Test]
    [Category("Auth")]
    public async Task Login_InvalidCredentials_ShouldShowError()
    {
        await Page.GotoAsync($"{BaseUrl}/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        await Page.FillAsync("input[autocomplete='email']", "wrong@example.com");
        await Page.FillAsync("input[type='password']", "wrongpassword");
        await Page.ClickAsync("button[type='submit']");

        // Page should stay on login and show error
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        Page.Url.Should().Contain("/login");

        var errorText = Page.Locator(".gs-auth-alert-error");
        await Expect(errorText).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 5000 });
    }

    [Test]
    [Category("Auth")]
    public async Task Login_EmptyFields_ShouldShowValidationErrors()
    {
        await Page.GotoAsync($"{BaseUrl}/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        await Page.ClickAsync("button[type='submit']");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        // Validation messages should appear
        var validationMessages = Page.Locator(".gs-validation-message");
        var count = await validationMessages.CountAsync();
        count.Should().BeGreaterThan(0, "validation messages should appear for empty fields");
    }

    [Test]
    [Category("Auth")]
    public async Task Logout_WhenLoggedIn_ShouldRedirectToLogin()
    {
        await LoginAsAdminAsync();

        // Navigate to logout
        await LogoutAsync();

        Page.Url.Should().Contain("/login");
    }

    [Test]
    [Category("Auth")]
    public async Task Settings_WithoutAuth_ShouldRedirectToLogin()
    {
        // Ensure logged out
        await LogoutAsync();

        await Page.GotoAsync($"{BaseUrl}/settings");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        Page.Url.Should().Contain("/login",
            "unauthenticated access to /settings should redirect to login");
    }

    [Test]
    [Category("Auth")]
    public async Task LoginPage_ShouldDisplayLoginForm()
    {
        await Page.GotoAsync($"{BaseUrl}/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        await Expect(Page.Locator("input[autocomplete='email']")).ToBeVisibleAsync();
        await Expect(Page.Locator("input[type='password']")).ToBeVisibleAsync();
        await Expect(Page.Locator("button[type='submit']")).ToBeVisibleAsync();
    }

    [Test]
    [Category("Auth")]
    public async Task Menu_WithoutAuth_ShouldRedirectToLogin()
    {
        await LogoutAsync();

        await Page.GotoAsync($"{BaseUrl}/menu");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        Page.Url.Should().Contain("/login",
            "unauthenticated access to /menu should redirect to login");
    }

    [Test]
    [Category("Auth")]
    public async Task RegisterPage_ShouldDisplayRegisterForm()
    {
        await Page.GotoAsync($"{BaseUrl}/register");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        var registrationDisabled = Page.GetByRole(AriaRole.Heading, new() { Name = "Rejestracja wyłączona" });
        if (await registrationDisabled.IsVisibleAsync())
        {
            await Expect(registrationDisabled).ToBeVisibleAsync();
            await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Powrót do logowania" })).ToBeVisibleAsync();
            return;
        }

        await Expect(Page.Locator("input[autocomplete='email']")).ToBeVisibleAsync();
        await Expect(Page.Locator("input[autocomplete='new-password']")).ToBeVisibleAsync();
        await Expect(Page.Locator("input[type='checkbox']")).ToHaveCountAsync(2);
        await Expect(Page.Locator("button[type='submit']")).ToBeVisibleAsync();
    }
}

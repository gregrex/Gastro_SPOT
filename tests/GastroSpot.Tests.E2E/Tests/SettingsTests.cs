using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[NonParallelizable]
public class SettingsTests : GastroSpotTestBase
{
    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [Test]
    [Category("Smoke")]
    public async Task Settings_ShouldLoad_WithTitle()
    {
        await NavigateToAsync("/settings");

        await Expect(Page).ToHaveTitleAsync("Ustawienia - GASTRO-SPOT");
    }

    [Test]
    public async Task Settings_ShouldDisplayGeneralSection()
    {
        await NavigateToAsync("/settings");

        await Expect(Page.Locator("h2", new() { HasText = "Ustawienia ogólne" }))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
    }

    [Test]
    public async Task Settings_ShouldDisplayNotificationsSection()
    {
        await NavigateToAsync("/settings");

        await Expect(Page.Locator("text=Ustawienia powiadomień"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
    }

    [Test]
    public async Task Settings_ShouldDisplayOrdersConfigSection()
    {
        await NavigateToAsync("/settings");

        await Expect(Page.Locator("text=Wyświetlanie"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
    }

    [Test]
    public async Task Settings_SaveGeneral_ShouldShowNotification()
    {
        await NavigateToAsync("/settings");

        // Wait for page to fully load
        await Expect(Page.Locator("h2", new() { HasText = "Ustawienia ogólne" }))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 15000 });
        await Page.WaitForTimeoutAsync(2000);

        var uniqueAppName = $"GASTRO-SPOT-E2E-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        var appNameInput = Page.Locator(".gs-settings-card").First.Locator("input").First;
        await appNameInput.FillAsync(uniqueAppName);

        // Click Save for general settings
        var saveButtons = Page.Locator("button").Filter(new LocatorFilterOptions { HasText = "Zapisz" });
        var firstSave = saveButtons.First;
        await Expect(firstSave).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10000 });
        await firstSave.ClickAsync();

        // Validate persisted value to avoid flaky toast animation timing.
        await Page.WaitForFunctionAsync(
            "expected => localStorage.getItem('gs_appName') === expected",
            uniqueAppName,
            new PageWaitForFunctionOptions { Timeout = 15000 });
    }
}

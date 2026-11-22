using Microsoft.Playwright;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[NonParallelizable]
public sealed class PrivacyCenterTests : GastroSpotTestBase
{
    [SetUp]
    public async Task SetUp() => await LoginAsAdminAsync();

    [Test]
    [Category("Privacy")]
    public async Task UserCanSubmitAndCancelPrivacyRequest()
    {
        await NavigateToAsync("/centrum-prywatnosci");
        await Expect(Page.Locator("h1", new() { HasText = "Centrum prywatności" })).ToBeVisibleAsync();

        await Page.Locator("#privacy-request-type").SelectOptionAsync("Access");
        await Page.Locator("#privacy-request-details").FillAsync("E2E request");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Zarejestruj żądanie" }).ClickAsync();

        var row = Page.Locator("tbody tr").Filter(new LocatorFilterOptions { HasText = "Dostęp do danych" }).First;
        await Expect(row).ToContainTextAsync("Złożone");
        await row.GetByRole(AriaRole.Button, new() { Name = "Anuluj" }).ClickAsync();
        await Expect(row).ToContainTextAsync("Anulowane");
    }
}

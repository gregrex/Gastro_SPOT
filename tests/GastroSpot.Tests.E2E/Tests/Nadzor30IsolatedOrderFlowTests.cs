using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

/// <summary>
/// NADZOR30 (2026-12-17): e2e przepływu zamówień na izolowanym stosie Docker
/// (własny project name, wolne porty 127.0.0.1, bez caddy i bez wspólnych środowisk).
/// Uruchamiane wyłącznie z GASTROSPOT_E2E_ISOLATED=1; marker zamówienia przekazywany
/// przez GASTROSPOT_E2E_MARKER łączy test tworzenia z testem trwałości po restarcie usługi.
/// </summary>
[TestFixture]
[NonParallelizable]
public class Nadzor30IsolatedOrderFlowTests : GastroSpotTestBase
{
    [SetUp]
    public async Task GateAndLoginAsync()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("GASTROSPOT_E2E_ISOLATED"), "1", StringComparison.Ordinal))
            Assert.Ignore("Testy NADZOR30 wymagają izolowanego stosu Docker (GASTROSPOT_E2E_ISOLATED=1).");
        await LoginAsAdminAsync();
    }

    private static string Marker() =>
        Environment.GetEnvironmentVariable("GASTROSPOT_E2E_MARKER")
        ?? throw new InvalidOperationException("GASTROSPOT_E2E_MARKER musi być ustawiony (identyfikator przebiegu).");

    [Test]
    public async Task Nadzor30_CreateOrder_PolishChars_NoDuplicates_SequenceToReady_Screenshot()
    {
        var marker = Marker();
        var customer = $"Łucja Ćwikła E2E {marker}";

        await NavigateToAsync("/orders/new");
        await Page.Locator("#restaurant").ClickAsync();
        await Page.Locator(".rz-dropdown-item").Filter(new() { HasText = "La Bella Italia" }).ClickAsync();
        await Page.GetByPlaceholder("Jan Kowalski").FillAsync(customer);
        await Page.Locator("#table-number input").FillAsync("7");
        await Page.Locator(".rz-dropdown").Filter(new() { HasText = "Wybierz pozycję" }).ClickAsync();
        await Page.Locator(".rz-dropdown-item").Filter(new() { HasText = "Margherita Pizza" }).ClickAsync();
        await Page.Locator("button").Filter(new() { HasText = "Dodaj" }).ClickAsync();
        await Expect(Page.Locator("table tbody")).ToContainTextAsync("Margherita Pizza");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Utwórz zamówienie" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/orders$"));

        // Brak duplikatów w kolejce: dokładnie jeden wiersz z markerem.
        var rows = Page.Locator(".rz-data-grid tbody tr").Filter(new() { HasText = marker });
        await Expect(rows).ToHaveCountAsync(1, new() { Timeout = 20000 });

        await rows.First.ClickAsync();
        await Expect(Page.Locator("h1")).ToContainTextAsync("Zamówienie #");

        // Sekwencja: Oczekuje → Potwierdzone → W przygotowaniu → Gotowe.
        await AdvanceStatusAsync("Potwierdzone");
        await AdvanceStatusAsync("W przygotowaniu");
        await AdvanceStatusAsync("Gotowe");
        await Expect(Page.Locator(".gs-status-badge")).ToContainTextAsync("Gotowe");

        // Kontrola polskich znaków w widoku.
        await Expect(Page.Locator("body")).ToContainTextAsync(customer);

        // Zrzut ekranu jako dowód (bez 3D — zwykła przeglądarka headless).
        var shotDir = Environment.GetEnvironmentVariable("GASTROSPOT_ARTIFACTS")
            ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "e2e");
        Directory.CreateDirectory(shotDir);
        var shot = Path.GetFullPath(Path.Combine(shotDir, $"nadzor30-order-{marker}.png"));
        await Page.ScreenshotAsync(new() { Path = shot, FullPage = true });
        TestContext.Progress.WriteLine($"DOWÓD ZRZUTU: {shot}");
    }

    [Test]
    public async Task Nadzor30_OrderSequence_PersistsAfterServiceRestart()
    {
        var marker = Marker();
        var customer = $"Łucja Ćwikła E2E {marker}";

        await NavigateToAsync("/orders");
        var rows = Page.Locator(".rz-data-grid tbody tr").Filter(new() { HasText = marker });
        await Expect(rows).ToHaveCountAsync(1, new() { Timeout = 45000 });

        await rows.First.ClickAsync();
        await Expect(Page.Locator("h1")).ToContainTextAsync("Zamówienie #");
        await Expect(Page.Locator(".gs-status-badge")).ToContainTextAsync("Gotowe");
        await Expect(Page.Locator("body")).ToContainTextAsync(customer);

        // Dowód: karta szczegółów z polskim imieniem i statusem Gotowe.
        await Page.WaitForTimeoutAsync(2000);
        var shotDirDetails = Environment.GetEnvironmentVariable("GASTROSPOT_ARTIFACTS")
            ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "e2e");
        Directory.CreateDirectory(shotDirDetails);
        var shotDetails = Path.GetFullPath(Path.Combine(shotDirDetails, $"nadzor30-szczegoly-{marker}.png"));
        await Page.ScreenshotAsync(new() { Path = shotDetails, FullPage = true });
        TestContext.Progress.WriteLine($"DOWÓD ZRZUTU: {shotDetails}");

        // Dowód: lista zamówień z polskimi znakami i statusem Gotowe (czytelny widok po restarcie).
        await NavigateToAsync("/orders");
        var search = Page.Locator(".gs-search-input");
        await search.FillAsync(marker);
        await search.PressAsync("Enter");
        await Page.WaitForTimeoutAsync(2500);
        var listRows = Page.Locator(".rz-data-grid tbody tr").Filter(new() { HasText = marker });
        await Expect(listRows).ToHaveCountAsync(1, new() { Timeout = 45000 });
        await Expect(listRows.First).ToContainTextAsync("Gotowe");
        await Page.SetViewportSizeAsync(1920, 1080);
        await Page.EvaluateAsync(
            "() => { document.querySelectorAll('*').forEach(el => { if (el.scrollWidth > el.clientWidth + 4 && el.closest('.rz-data-grid')) el.scrollLeft = 0; }); }");
        await Page.WaitForTimeoutAsync(1500);
        var shotDir = Environment.GetEnvironmentVariable("GASTROSPOT_ARTIFACTS")
            ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "e2e");
        Directory.CreateDirectory(shotDir);
        var shot = Path.GetFullPath(Path.Combine(shotDir, $"nadzor30-lista-{marker}.png"));
        await Page.ScreenshotAsync(new() { Path = shot, FullPage = true });
        TestContext.Progress.WriteLine($"DOWÓD ZRZUTU: {shot}");
    }

    private async Task AdvanceStatusAsync(string expectedBadge)
    {
        await Page.Locator("button").Filter(new() { HasText = "Zmień status" }).ClickAsync();
        await Page.Locator("button").Filter(new() { HasText = "Zapisz" }).ClickAsync();
        await Expect(Page.Locator(".gs-status-badge"))
            .ToContainTextAsync(expectedBadge, new() { Timeout = 20000 });
    }
}

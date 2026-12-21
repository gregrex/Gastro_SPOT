using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

/// <summary>
/// CYBER-20261217, punkt 3 (2026-12-18): e2e potwierdzania płatności rolą obsługi
/// na izolowanym stosie Docker (własny project name, wolne porty 127.0.0.1,
/// bez caddy i bez wspólnych środowisk). Uruchamiane wyłącznie z GASTROSPOT_E2E_ISOLATED=1;
/// marker przebiegu przekazywany przez GASTROSPOT_E2E_MARKER łączy test sekwencji
/// z testem trwałości po restarcie usługi. Dane fikcyjne, bez 3D (zwykła przeglądarka headless).
/// </summary>
[TestFixture]
[NonParallelizable]
public class Cyber20261217PaymentConfirmE2E : GastroSpotTestBase
{
    private static readonly string StaffEmail =
        Environment.GetEnvironmentVariable("GASTROSPOT_E2E_STAFF_EMAIL")
        ?? "staff@gastrospot.local";

    private static readonly string StaffPassword =
        Environment.GetEnvironmentVariable("GASTROSPOT_E2E_STAFF_PASSWORD")
        ?? "Staff@1234";

    [SetUp]
    public async Task GateAndLoginAsync()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("GASTROSPOT_E2E_ISOLATED"), "1", StringComparison.Ordinal))
            Assert.Ignore("Testy Cyber3 wymagają izolowanego stosu Docker (GASTROSPOT_E2E_ISOLATED=1).");

        await LoginAsStaffAsync();
    }

    private static string Marker() =>
        Environment.GetEnvironmentVariable("GASTROSPOT_E2E_MARKER")
        ?? throw new InvalidOperationException("GASTROSPOT_E2E_MARKER musi być ustawiony (identyfikator przebiegu).");

    /// <summary>Logowanie jako rola obsługi (Staff) przez stronę /login — analogicznie do LoginAsAdminAsync.</summary>
    private async Task LoginAsStaffAsync()
    {
        await Page.GotoAsync($"{BaseUrl}/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        if (!Page.Url.Contains("/login")) return;

        await Page.FillAsync("input[name='Input.Email'], input[autocomplete='email']", StaffEmail);
        await Page.FillAsync("input[name='Input.Password'], input[type='password']", StaffPassword);
        await Page.ClickAsync("button[type='submit']");

        try
        {
            await Page.WaitForFunctionAsync(
                "() => !window.location.pathname.endsWith('/login')",
                null,
                new PageWaitForFunctionOptions { Timeout = 5000 });
        }
        catch (TimeoutException)
        {
            await Page.GotoAsync($"{BaseUrl}/");
            await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
            if (Page.Url.Contains("/login", StringComparison.OrdinalIgnoreCase))
                throw new TimeoutException($"LoginAsStaffAsync failed. URL={Page.Url}");
        }

        await WaitForBlazorAsync();
    }

    private async Task AdvanceStatusAsync(string expectedBadge)
    {
        await Page.Locator("button").Filter(new() { HasText = "Zmień status" }).ClickAsync();
        await Page.Locator("button").Filter(new() { HasText = "Zapisz" }).ClickAsync();
        await Expect(Page.Locator(".gs-status-badge"))
            .ToContainTextAsync(expectedBadge, new() { Timeout = 20000 });
    }

    /// <summary>
    /// Kontrola pozytywna: rola obsługi tworzy zamówienie (polskie znaki) i prowadzi je
    /// sekwencją Oczekuje → Potwierdzone → W przygotowaniu → Gotowe (potwierdzanie płatności
    /// i realizacji własnego zamówienia). Zrzut jako dowód (bez 3D).
    /// </summary>
    [Test]
    public async Task Cyber3_StaffCreatesOrder_ConfirmSequenceToReady_PolishChars_Screenshot()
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
        await Expect(Page.Locator(".rz-data-grid tbody tr").First).ToContainTextAsync(marker, new() { Timeout = 20000 });

        var rows = Page.Locator(".rz-data-grid tbody tr").Filter(new() { HasText = marker });
        await Expect(rows).ToHaveCountAsync(1, new() { Timeout = 20000 });

        await rows.First.ClickAsync();
        await Expect(Page.Locator("h1")).ToContainTextAsync("Zamówienie #");

        // Sekwencja potwierdzania płatności i realizacji: Oczekuje → Potwierdzone → W przygotowaniu → Gotowe.
        await AdvanceStatusAsync("Potwierdzone");
        await AdvanceStatusAsync("W przygotowaniu");
        await AdvanceStatusAsync("Gotowe");
        await Expect(Page.Locator(".gs-status-badge")).ToContainTextAsync("Gotowe");

        // Kontrola polskich znaków w widoku.
        await Expect(Page.Locator("body")).ToContainTextAsync(customer);

        var shotDir = Environment.GetEnvironmentVariable("GASTROSPOT_ARTIFACTS")
            ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "e2e");
        Directory.CreateDirectory(shotDir);
        var shot = Path.GetFullPath(Path.Combine(shotDir, $"cyber3-order-{marker}.png"));
        await Page.ScreenshotAsync(new() { Path = shot, FullPage = true });
        TestContext.Progress.WriteLine($"DOWÓD ZRZUTU: {shot}");
    }

    /// <summary>
    /// Kontrola negatywna po stronie transportu: gość (brak sesji) próbuje potwierdzić płatność
    /// przez API (PUT /app/api/orders/1/status?status=Confirmed) — spodziewana odmowa 403
    /// oraz odczyt listy zamówień bez uwierzytelnienia — również 403 (domyślna odmowa).
    /// Brak zmiany statusu w bazie weryfikowany osobno na poziomie bazy (psql) (dowód w logach tury).
    /// </summary>
    [Test]
    public async Task Cyber3_AnonymousApi_ConfirmPayment_IsRejected403()
    {
        using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        var statusUrl = $"{BaseUrl}/api/orders/1/status?status=Confirmed";
        var putResponse = await http.PutAsync(statusUrl, content: null);
        TestContext.Progress.WriteLine($"PUT {statusUrl} -> {(int)putResponse.StatusCode} {putResponse.StatusCode}");
        putResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Forbidden,
            "gość nie może potwierdzić płatności przez API — oczekiwane 403");

        var listResponse = await http.GetAsync($"{BaseUrl}/api/orders");
        TestContext.Progress.WriteLine($"GET {BaseUrl}/api/orders -> {(int)listResponse.StatusCode} {listResponse.StatusCode}");
        listResponse.StatusCode.Should().Be(System.Net.HttpStatusCode.Forbidden,
            "odczyt listy zamówień bez uwierzytelnienia — oczekiwane 403 (domyślna odmowa)");
    }

    /// <summary>
    /// Trwałość po restarcie usługi: stan Gotowe zamówienia obsługi (marker) odczytywany
    /// po restarcie kontenera web, z polskimi znakami. Uruchamiać po `docker restart` stosu.
    /// </summary>
    [Test]
    public async Task Cyber3_OrderSequence_PersistsAfterServiceRestart()
    {
        var marker = Marker();
        var customer = $"Łucja Ćwikła E2E {marker}";

        await NavigateToAsync("/orders");
        var rows = Page.Locator(".rz-data-grid tbody tr").Filter(new() { HasText = marker });
        await Expect(rows).ToHaveCountAsync(1, new() { Timeout = 45000 });

        // Otwarcie szczegółów: klik w wiersz wymaga gotowego obwodu Blazor Server — po restarcie
        // usługi pierwszy klik bywa tracony, dlatego pętla ponawia klik i bramkuje widok szczegółów (h1).
        for (var attempt = 1; ; attempt++)
        {
            await rows.First.ClickAsync();
            try
            {
                await Expect(Page.Locator("h1")).ToContainTextAsync("Zamówienie #", new() { Timeout = 5000 });
                break;
            }
            catch (PlaywrightException) when (attempt < 4)
            {
                await Page.WaitForTimeoutAsync(1500);
            }
        }

        await Expect(Page.Locator(".gs-status-badge")).ToContainTextAsync("Gotowe", new() { Timeout = 20000 });
        await Expect(Page.Locator("body")).ToContainTextAsync(customer);

        var shotDir = Environment.GetEnvironmentVariable("GASTROSPOT_ARTIFACTS")
            ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "e2e");
        Directory.CreateDirectory(shotDir);
        var shot = Path.GetFullPath(Path.Combine(shotDir, $"cyber3-order-po-restarcie-{marker}.png"));
        await Page.ScreenshotAsync(new() { Path = shot, FullPage = true });
        TestContext.Progress.WriteLine($"DOWÓD ZRZUTU (po restarcie): {shot}");
    }
}

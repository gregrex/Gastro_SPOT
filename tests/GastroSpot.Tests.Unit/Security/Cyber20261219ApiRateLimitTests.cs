using System.Net;
using System.Text;
using FluentAssertions;
using GastroSpot.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;

namespace GastroSpot.Tests.Unit.Security;

/// <summary>
/// NADZOR30 2026-12-19 (luka po punkcie 8 CYBER-20261217): /api nie miało limitu żądań,
/// a polityki "login"/"register" w AddRateLimiter były martwe (nikt ich nie stosował —
/// [EnableRateLimiting]/RequireRateLimiting nie istniało w kodzie).
///
/// Test kontrolny negatywny: 61. żądanie na chronionym endpoincie /api (GET /api/orders,
/// anonim → 403 wg semantyki pkt 3) musi zwrócić 429 z Retry-After i polską treścią;
/// pierwsze 60 żądań przechodzi (status spoza 429: 2xx/401/403 zależnie od autoryzacji).
/// Przed poprawką produktu 61. żądanie zwracało normalny status (brak limitu na /api) = fail.
///
/// Drugi test: powrót do normalnej pracy po realnym wygaśnięciu okna stałego limitera.
///
/// Konfiguracja przez RateLimiting:Api:PermitLimit / RateLimiting:Api:WindowSeconds —
/// wartości podaje provider zmiennych środowiskowych (RateLimiting__Api__*), dokładnie
/// tak jak GASTROSPOT_SQLITE_PATH w istniejącym harnessie; produkt czyta je z
/// standardowego strumienia konfiguracji. Okno skrócone/predłużone tylko po to, by test
/// był deterministyczny i szybki — odstępstwo zgodne z Cyber20261219RateLimitPolicyTests.
///
/// Ten harness i Cyber20261219RateLimitPipelineTests współdzielą zmienne środowiskowe,
/// więc obie klasy należą do jednej kolekcji xUnit ("RateLimitHarness") i wykonują się
/// sekwencyjnie — bez wyścigu o GASTROSPOT_SQLITE_PATH przy równoległych klasach.
/// Środowisko "Staging", TestServer w procesie (bez portów), izolowany plik SQLite w %TEMP%,
/// dane fikcyjne, bez ruchu obciążeniowego, bez Gita i produkcji.
/// </summary>
[Collection("RateLimitHarness")]
public sealed class Cyber20261219ApiRateLimitTests
{
    private sealed class ApiRateLimitFactory : WebApplicationFactory<CurrentUserContext>
    {
        private readonly string _permitLimit;
        private readonly string _windowSeconds;

        public string DbPath { get; } = Path.Combine(
            Path.GetTempPath(),
            "gastrospot-cyber8api-" + Guid.NewGuid().ToString("N") + ".db");

        public ApiRateLimitFactory(string permitLimit, string windowSeconds)
        {
            _permitLimit = permitLimit;
            _windowSeconds = windowSeconds;

            // Sprzątanie po poprzednich przebiegach tego harnessu (własny prefiks w %TEMP%).
            foreach (var stale in Directory.EnumerateFiles(
                         Path.GetTempPath(), "gastrospot-cyber8api-*.db"))
            {
                try
                {
                    if (!string.Equals(stale, DbPath, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(stale);
                    }
                }
                catch (IOException)
                {
                    // Best-effort: zablokowany plik z poprzedniego przebiegu zniknie później.
                }
            }

            Environment.SetEnvironmentVariable("GASTROSPOT_SQLITE_PATH", DbPath);

            // Limity polityki "api" przez provider zmiennych środowiskowych (hierarchia "__"):
            // CreateBuilder czyta je do standardowego strumienia konfiguracji produktu.
            Environment.SetEnvironmentVariable("RateLimiting__Api__PermitLimit", _permitLimit);
            Environment.SetEnvironmentVariable("RateLimiting__Api__WindowSeconds", _windowSeconds);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Staging");
            builder.UseContentRoot(FindWebProjectRoot());
        }

        private static string FindWebProjectRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, "GastroSpot.Web", "GastroSpot.Web.csproj");
                if (File.Exists(candidate))
                {
                    return Path.Combine(dir.FullName, "GastroSpot.Web");
                }

                dir = dir.Parent;
            }

            throw new InvalidOperationException("Nie znaleziono katalogu GastroSpot.Web (content root).");
        }
    }

    private static HttpClient CreateClient(WebApplicationFactory<CurrentUserContext> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            // Scheme https pomija UseHttpsRedirection w TestServer (bez TLS).
            BaseAddress = new Uri("https://localhost"),
        });

    private static void TryDeleteDb(string dbPath)
    {
        for (var attempt = 0; attempt < 10 && File.Exists(dbPath); attempt++)
        {
            try
            {
                File.Delete(dbPath);
            }
            catch (IOException)
            {
                // Ignoruj i ponów — sprzątanie best-effort; plik i tak mieszka w %TEMP%.
            }

            if (File.Exists(dbPath))
            {
                Thread.Sleep(200);
            }
        }
    }

    [Fact]
    public async Task ProtectedApiEndpoint_SixtyFirstRequestsPass_SixtyFirstRejected429WithRetryAfterAndPolishBody()
    {
        using var factory = new ApiRateLimitFactory(permitLimit: "60", windowSeconds: "600");
        try
        {
            var client = CreateClient(factory);
            var observedStatuses = new SortedSet<int>();

            for (var requestNumber = 1; requestNumber <= 60; requestNumber++)
            {
                var allowed = await client.GetAsync("/api/orders");
                ((int)allowed.StatusCode).Should()
                    .NotBe(429, $"żądanie #{requestNumber} mieści się w limicie 60/10 min i musi przejść przez politykę \"api\"");
                observedStatuses.Add((int)allowed.StatusCode);
            }

            // Chroniony endpoint dla anonima: 403 (semantyka pkt 3 CYBER-20261217);
            // akceptujemy też 2xx/401 — istotne, że to status "normalny", nie 429.
            observedStatuses.Should().NotBeEmpty();

            var blocked = await client.GetAsync("/api/orders");
            blocked.StatusCode.Should().Be((HttpStatusCode)429,
                "61. żądanie w oknie musi zostać odrzucone przez realnie stosowaną politykę \"api\"");
            blocked.Headers.TryGetValues("Retry-After", out var retryAfter)
                .Should().BeTrue("odpowiedź 429 niesie nagłówek Retry-After");
            retryAfter!.Single().Should().Be("600", "Retry-After odpowiada oknu polityki z konfiguracji testu");
            var body = Encoding.UTF8.GetString(await blocked.Content.ReadAsByteArrayAsync());
            body.Should().Contain("Zbyt wiele żądań", "treść odrzucenia jest po polsku");
        }
        finally
        {
            factory.Dispose();
            Environment.SetEnvironmentVariable("GASTROSPOT_SQLITE_PATH", null);
            Environment.SetEnvironmentVariable("RateLimiting__Api__PermitLimit", null);
            Environment.SetEnvironmentVariable("RateLimiting__Api__WindowSeconds", null);
            TryDeleteDb(factory.DbPath);
        }
    }

    [Fact]
    public async Task ApiLimit_RecoversAfterWindowExpiry()
    {
        using var factory = new ApiRateLimitFactory(permitLimit: "2", windowSeconds: "2");
        try
        {
            var client = CreateClient(factory);

            var first = await client.GetAsync("/api/orders");
            ((int)first.StatusCode).Should().NotBe(429, "1. żądanie w oknie 2 s przechodzi");
            var second = await client.GetAsync("/api/orders");
            ((int)second.StatusCode).Should().NotBe(429, "2. żądanie wyczerpuje limit 2/2 s");

            var blocked = await client.GetAsync("/api/orders");
            blocked.StatusCode.Should().Be((HttpStatusCode)429,
                "3. żądanie w oknie 2/2 s musi zostać odrzucone");

            // Realne wygaśnięcie okna stałego (FixedWindowRateLimiter) — bez stosu zegara testowego.
            await Task.Delay(TimeSpan.FromSeconds(3));

            var recovered = await client.GetAsync("/api/orders");
            ((int)recovered.StatusCode).Should()
                .NotBe(429, "po wygaśnięciu okna limiter wraca do normalnej pracy");
        }
        finally
        {
            factory.Dispose();
            Environment.SetEnvironmentVariable("GASTROSPOT_SQLITE_PATH", null);
            Environment.SetEnvironmentVariable("RateLimiting__Api__PermitLimit", null);
            Environment.SetEnvironmentVariable("RateLimiting__Api__WindowSeconds", null);
            TryDeleteDb(factory.DbPath);
        }
    }
}

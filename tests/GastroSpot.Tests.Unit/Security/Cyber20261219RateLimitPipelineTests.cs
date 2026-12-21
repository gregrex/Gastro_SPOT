using System.Net;
using System.Text;
using FluentAssertions;
using GastroSpot.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace GastroSpot.Tests.Unit.Security;

/// <summary>
/// CYBER-20261217, punkt 8 (2026-12-19) — odporność na DoS: test potoku realnego middleware
/// limitu prób z GastroSpot.Web/Program.cs (ręczny throttler Blazor SSR POST /login i /register
/// oparty o IMemoryCache; ASP.NET Core RateLimiter z RejectionStatusCode=429).
///
/// Środowisko "Staging": ręczny middleware WŁĄCZONY (wyłączony tylko w "Testing"), a limity
/// na poziomach produkcyjnych (login 10/1 min, register 5/5 min). Baza: izolowany plik SQLite
/// w %TEMP% (GASTROSPOT_SQLITE_PATH), dane fikcyjne; każda testowa fakta dostaje własny host
/// i sprząta bazę po Dispose. TestServer w procesie — bez portów sieciowych.
/// Bez ruchu obciążeniowego (pojedyncze żądania sekwencyjne), bez produkcji, sieci, Gita
/// i zmian produktu.
///
/// Asercje:
///   - 6. POST /register w oknie → 429 + nagłówek Retry-After: 300 + polska treść,
///   - symulacja wygaśnięcia okna (ewikcja klucza licznika z IMemoryCache — dokładnie to
///     robi AbsoluteExpiration) → kolejne żądanie przechodzi (powrót do normalnej pracy),
///   - 11. POST /login w oknie → 429 + Retry-After: 60,
///   - inna tożsamość (e-mail) z tego samego IP nie jest blokowana (omijanie pułapki NAT).
/// </summary>
[Collection("RateLimitHarness")]
public sealed class Cyber20261219RateLimitPipelineTests
{
    private sealed class RateLimitFactory : WebApplicationFactory<CurrentUserContext>
    {
        public string DbPath { get; } = Path.Combine(
            Path.GetTempPath(),
            "gastrospot-cyber8-" + Guid.NewGuid().ToString("N") + ".db");

        public RateLimitFactory()
        {
            // Sprzątanie po poprzednich przebiegach tego harnessu (własny prefiks w %TEMP%):
            // pliki bazy bywają zablokowane tuż po Dispose hosta, więc usunięcie bywa
            // odroczone — stąd domykanie starych plików przy starcie następnego przebiegu.
            foreach (var stale in Directory.EnumerateFiles(
                         Path.GetTempPath(), "gastrospot-cyber8-*.db"))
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

            // Infrastruktura odczyta tę zmienną przy budowaniu hosta (fallback SQLite).
            Environment.SetEnvironmentVariable("GASTROSPOT_SQLITE_PATH", DbPath);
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

    private static Task<HttpResponseMessage> PostEmptyAsync(HttpClient client, string path) =>
        client.PostAsync(path, new FormUrlEncodedContent(Array.Empty<KeyValuePair<string, string>>()));

    private static Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string email) =>
        client.PostAsync("/login", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("Input.Email", email),
        }));

    private static void TryDeleteDb(string dbPath)
    {
        // Plik bazy bywa jeszcze zablokowany tuż po Dispose hosta — krótkie ponowienia.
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
    public async Task RegisterLimit_SixthPostRejected429_WithRetryAfter_AndRecoversAfterWindowEviction()
    {
        using var factory = new RateLimitFactory();
        try
        {
            var client = CreateClient(factory);

            for (var attempt = 1; attempt <= 5; attempt++)
            {
                var allowed = await PostEmptyAsync(client, "/register");
                ((int)allowed.StatusCode).Should()
                    .NotBe(429, $"próba #{attempt} mieści się w limicie 5/5 min i musi przejść przez limiter");
            }

            var blocked = await PostEmptyAsync(client, "/register");
            blocked.StatusCode.Should().Be((HttpStatusCode)429, "6. próba w oknie 5 min musi zostać odrzucona");
            blocked.Headers.TryGetValues("Retry-After", out var retryAfter).Should().BeTrue("odpowiedź 429 niesie Retry-After");
            retryAfter!.Single().Should().Be("300");
            var body = Encoding.UTF8.GetString(await blocked.Content.ReadAsByteArrayAsync());
            body.Should().Contain("Zbyt wiele prób", "treść odrzucenia jest po polsku");

            // Symulacja wygaśnięcia okna: dokładnie to robi AbsoluteExpiration licznika —
            // usunięcie klucza rl_{path}_{ip}_{identity} z IMemoryCache (ta sama instancja
            // singletonu co w middleware).
            var cache = factory.Services.GetRequiredService<IMemoryCache>();
            foreach (var ip in new[] { "unknown", "127.0.0.1", "::1" })
            {
                cache.Remove($"rl_/register_{ip}_anonymous");
            }

            var recovered = await PostEmptyAsync(client, "/register");
            ((int)recovered.StatusCode).Should()
                .NotBe(429, "po wygaśnięciu okna limiter wraca do normalnej pracy");
        }
        finally
        {
            factory.Dispose();
            Environment.SetEnvironmentVariable("GASTROSPOT_SQLITE_PATH", null);
            TryDeleteDb(factory.DbPath);
        }
    }

    [Fact]
    public async Task LoginLimit_EleventhPostRejected429_RetryAfter60_AndOtherIdentityNotBlocked()
    {
        using var factory = new RateLimitFactory();
        try
        {
            var client = CreateClient(factory);

            for (var attempt = 1; attempt <= 10; attempt++)
            {
                var allowed = await PostLoginAsync(client, "grzybek@test.pl");
                ((int)allowed.StatusCode).Should()
                    .NotBe(429, $"próba #{attempt} mieści się w limicie 10/1 min i musi przejść przez limiter");
            }

            var blocked = await PostLoginAsync(client, "grzybek@test.pl");
            blocked.StatusCode.Should().Be((HttpStatusCode)429, "11. próba dla tej samej tożsamości w oknie 1 min musi zostać odrzucona");
            blocked.Headers.TryGetValues("Retry-After", out var retryAfter).Should().BeTrue();
            retryAfter!.Single().Should().Be("60");

            // Inna tożsamość (e-mail) z tego samego adresu IP nie jest blokowana —
            // klucz limitu to IP+email, co ogranicza fałszywe blokady sieci NAT.
            var otherIdentity = await PostLoginAsync(client, "bzet@test.pl");
            ((int)otherIdentity.StatusCode).Should()
                .NotBe(429, "inna tożsamość e-mail z tego samego IP nie dziedziczy blokady (omijanie pułapki NAT)");
        }
        finally
        {
            factory.Dispose();
            Environment.SetEnvironmentVariable("GASTROSPOT_SQLITE_PATH", null);
            TryDeleteDb(factory.DbPath);
        }
    }
}




using System.Threading.RateLimiting;
using FluentAssertions;
using GastroSpot.Shared.Models;
using GastroSpot.Shared.Services;

namespace GastroSpot.Tests.Unit.Security;

/// <summary>
/// CYBER-20261217, punkt 8 (2026-12-19) — odporność na DoS: semantyka limitów aplikacji.
///
/// Lustrzane odbicie konfiguracji z GastroSpot.Web/Program.cs (AddRateLimiter: okna stałe
/// "login" 10/1 min i "register" 5/5 min, QueueLimit=0, OldestFirst) na realnym typie
/// FixedWindowRateLimiter z krótkim oknem czasu rzeczywistego (300–500 ms), bez ruchu
/// obciążeniowego — pojedyncze sekwencyjne ustalenia:
///   - po wyczerpaniu limitu kolejne żądanie jest odrzucane (semantyka 429 w pipeline),
///   - QueueLimit=0 oznacza odrzucenie natychmiastowe, bez kolejki,
///   - po upływie okna limiter wraca do normalnej pracy.
///
/// Odstępstwo od planu ("zegar testowy"): publiczny konstruktor FixedWindowRateLimiter
/// nie przyjmuje TimeProvider (przeciążenie z TimeProvider jest wewnętrzne), a middleware
/// produktu używa DateTimeOffset.UtcNow bez injekcji — pełna testowalność zegarowa wymagałaby
/// zmiany produktu (zgłoszone w raporcie jako sugestia, nie wprowadzono w tej turze).
///
/// Dodatkowo: limit stron PagedResult.Normalize (clamp 1..200) — realny kod produktu,
/// ochrona kosztu operacji przy dużych pageSize.
///
/// Dane fikcyjne. Bez produkcji, sieci, Gita i zmian produktu (tylko testy).
/// </summary>
public sealed class Cyber20261219RateLimitPolicyTests
{
    private static FixedWindowRateLimiter CreateFixedWindowLimiter(int permitLimit, TimeSpan window) =>
        new(
            new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
            });

    [Fact]
    public async Task LoginPolicyShape_RejectsOverflow_Immediately_AndRecoversAfterWindow()
    {
        using var limiter = CreateFixedWindowLimiter(permitLimit: 10, window: TimeSpan.FromMilliseconds(300));

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            using var lease = await limiter.AcquireAsync(permitCount: 1);
            lease.IsAcquired.Should().BeTrue($"próba #{attempt} mieści się w limicie 10/okno");
        }

        using (var overflow = await limiter.AcquireAsync(permitCount: 1))
        {
            overflow.IsAcquired.Should().BeFalse("przekroczenie limitu w oknie musi zostać odrzucone natychmiast (QueueLimit=0, semantyka 429)");
        }

        await Task.Delay(TimeSpan.FromMilliseconds(350));

        using (var afterWindow = await limiter.AcquireAsync(permitCount: 1))
        {
            afterWindow.IsAcquired.Should().BeTrue("po upływie okna limiter wraca do normalnej pracy");
        }
    }

    [Fact]
    public async Task RegisterPolicyShape_RejectsOverflow_Immediately_AndRecoversAfterWindow()
    {
        using var limiter = CreateFixedWindowLimiter(permitLimit: 5, window: TimeSpan.FromMilliseconds(500));

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var lease = await limiter.AcquireAsync(permitCount: 1);
            lease.IsAcquired.Should().BeTrue($"próba #{attempt} mieści się w limicie 5/okno");
        }

        using (var overflow = await limiter.AcquireAsync(permitCount: 1))
        {
            overflow.IsAcquired.Should().BeFalse("przekroczenie limitu w oknie musi zostać odrzucone natychmiast (QueueLimit=0, semantyka 429)");
        }

        await Task.Delay(TimeSpan.FromMilliseconds(550));

        using (var afterWindow = await limiter.AcquireAsync(permitCount: 1))
        {
            afterWindow.IsAcquired.Should().BeTrue("po upływie okna limiter wraca do normalnej pracy");
        }
    }

    [Fact]
    public void PagedResult_Normalize_ClampsPageSize_1_To_200_AndPageNumber_Min1()
    {
        var (page0, size0) = PagedResult<Order>.Normalize(pageNumber: 0, pageSize: 0);
        page0.Should().Be(1);
        size0.Should().Be(1);

        var (pageNeg, sizeHuge) = PagedResult<Order>.Normalize(pageNumber: -5, pageSize: 100_000);
        pageNeg.Should().Be(1);
        sizeHuge.Should().Be(200, "limit stron ogranicza koszt operacji (maks. 200 na stronę)");

        var (pageOk, sizeOk) = PagedResult<Order>.Normalize(pageNumber: 3, pageSize: 50);
        pageOk.Should().Be(3);
        sizeOk.Should().Be(50);
    }
}

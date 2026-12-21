using System.Reflection;
using System.Globalization;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Web.Components;
using GastroSpot.Web.Components.Account;
using GastroSpot.Web.Services;
using GastroSpot.Web.Security;
using GastroSpot.Shared.Services;
using GastroSpot.Shared.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Localization;
using Radzen;
using Serilog;
using Serilog.Events;
using System.Text.Json;
using System.Threading.RateLimiting;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/gastrospot-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// The public app is mounted behind Caddy. The web container receives HTTP,
// while Caddy terminates TLS and forwards the original scheme/host. The
// container is bound only to the private host port and is reachable publicly
// through that trusted reverse proxy, so forwarded headers are accepted here
// before URL generation and HTTPS redirection run.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                               ForwardedHeaders.XForwardedProto |
                               ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var isNonProduction = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing");
var loginPermitLimit = isNonProduction ? 200 : 10;
var registerPermitLimit = isNonProduction ? 50 : 5;

// Kestrel — NADZOR30 2026-12-20 (pozostałość punktu 8 CYBER-20261217: brak zaostrzeń warstwy serwera HTTP):
// włączenie limitu rozmiaru ciała żądania, czasu nagłówków żądania i limitu jednoczesnych połączeń.
// Wartości domyślne zakładają małą aplikację za reverse proxy (Caddy); konfiguracja przez:
//   KestrelLimits:MaxRequestBodySizeBytes (domyślnie 1 MiB),
//   KestrelLimits:HeadersTimeoutSeconds (domyślnie 30),
//   KestrelLimits:KeepAliveTimeoutSeconds (domyślnie 120),
//   KestrelLimits:MaxConcurrentConnections (domyślnie 100; 0 wyłącza limit).
// TestServer (WebApplicationFactory) opcji Kestrel ignoruje — verification wymaga realnego procesu Kestrel.
// NADZOR30 2026-12-20T20:20 — Strażnik jednoczesnych żądań (bieżący krok GOAL):
//   KestrelLimits:MaxConcurrentConnections — limit aplikacyjny; powyżej 503 (0 wyłącza strażnika),
//   KestrelLimits:MaxConcurrentConnectionsHeadroom — rezerwa backstopu transportowego Kestrel (domyślnie 10).
var kestrelLimitsSection = builder.Configuration.GetSection("KestrelLimits");
var maxRequestBodySizeBytes = kestrelLimitsSection.GetValue<long?>("MaxRequestBodySizeBytes") ?? 1_048_576;
var headersTimeoutSeconds = kestrelLimitsSection.GetValue<int?>("HeadersTimeoutSeconds") ?? 30;
var keepAliveTimeoutSeconds = kestrelLimitsSection.GetValue<int?>("KeepAliveTimeoutSeconds") ?? 120;
var maxConcurrentConnections = kestrelLimitsSection.GetValue<int?>("MaxConcurrentConnections") ?? 100;
// NADZOR30 2026-12-20T20:20: rezerwa backstopu transportowego nad limitem aplikacyjnym —
// Strażnik 503 musi móc odpowiedzieć, zanim warstwa transportowa odetnie połączenie.
var connectionGuardHeadroom = kestrelLimitsSection.GetValue<int?>("MaxConcurrentConnectionsHeadroom") ?? 10;
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.Limits.MaxRequestBodySize = maxRequestBodySizeBytes;
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(headersTimeoutSeconds);
    kestrel.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(keepAliveTimeoutSeconds);
    if (maxConcurrentConnections > 0)
    {
        // Backstop transportowy z rezerwą nad limitem aplikacyjnym Strażnika. Kontrola negatywna
        // tury 2026-12-20T20:20 wykazała, że sam limit Kestrel nie zwrócił 503 ani nie odął
        // 101. połączenia przy 100 otwartych holderach — jawną egzekucję 503 pełni Strażnik niżej.
        kestrel.Limits.MaxConcurrentConnections = maxConcurrentConnections + Math.Max(0, connectionGuardHeadroom);
    }
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddCircuitOptions(options =>
    {
        // Short retention for disconnected circuits to prevent server memory accumulation
        // (especially important during automated testing with many sequential browser sessions)
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromSeconds(10);
    });

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

// Add Radzen services
builder.Services.AddRadzenComponents();

// Add health checks
builder.Services.AddHealthChecks();

// Memory cache used for path-based rate limiting in Blazor SSR middleware
builder.Services.AddMemoryCache();

// Rate limiting — polityka "api" dla endpointów /api, realnie stosowana przez
// RequireRateLimiting na grupie /api (patrz mapowanie apiGroup niżej).
//
// NADZOR30 2026-12-19 (luka po punkcie 8 CYBER-20261217): poprzednio zdefiniowano tutaj
// polityki "login"/"register", których nie stosował żaden endpoint ([EnableRateLimiting]
// nie istniało w kodzie — martwa konfiguracja). Zastąpiono je polityką "api" obejmującą
// całą grupę /api. Ochrona brute-force stron SSR /login i /register pozostaje bez zmian
// w ręcznym middleware niżej (Blazor SSR nie obsługuje metadanych limitu), z zachowaniem
// dotychczasowych limitów (loginPermitLimit/registerPermitLimit) i polskiego komunikatu.
//
// Domyślnie produkcyjnie 60 żądań na minutę na klienta (domyślna partycja = adres IP
// połączenia); poza produkcją limit jest luźny, aby testy nie wchodziły w ochronę
// runtime'u. Wartości można przesunąć konfiguracją:
//   RateLimiting:Api:PermitLimit / RateLimiting:Api:WindowSeconds.
var apiRateLimitSection = builder.Configuration.GetSection("RateLimiting:Api");
var apiPermitLimit = apiRateLimitSection.GetValue<int?>("PermitLimit") ?? (isNonProduction ? 100_000 : 60);
var apiWindowSeconds = apiRateLimitSection.GetValue<int?>("WindowSeconds") ?? (isNonProduction ? 3_600 : 60);

// NADZOR30 2026-12-20T20:20: jawna rejestracja TimeProvider (produkcja: TimeProvider.System).
// Polityka "api" resolvuje zegar z DI, więc testy mogą zastąpić singleton FakeTimeProvider
// (ConfigureTestServices) i powtarzalnie sprawdzać okno 429 bez realnych opóźnień.
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddRateLimiter(options =>
{
    // NADZOR30 2026-12-20T20:20: TimeProvider z DI w limiterze okna (P2 tury 2026-12-19:
    // dotąd domyślny TimeProvider.System — odstępstwo od zegara testowego udokumentowane).
    // Zachowane parametry polityki: partycja = IP klienta, okno stałe, kolejka 0.
    options.AddPolicy("api", httpContext =>
        // Wbudowany FixedWindowRateLimiter w .NET 10 nie przyjmuje zewnętrznego TimeProvider
        // (brak przeciążenia GetFixedWindowLimiter z zegarem — zweryfikowane refleksyjnie na
        // Microsoft.Extensions 10.0.16), więc polityka używa równoważnego lokalnego limitera
        // okna stałego z TimeProvider z DI (klasa niżej w tym pliku): partycja = IP klienta,
        // kolejka 0, leniwe resetowanie okna, semantyka odrzucenia bez zmian (429 + Retry-After).
        RateLimitPartition.Get<string>(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new TimeProviderFixedWindowRateLimiter(
                httpContext.RequestServices.GetRequiredService<TimeProvider>(),
                apiPermitLimit,
                TimeSpan.FromSeconds(apiWindowSeconds))));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        // Pełna długość okna (tak samo jak w ręcznym middleware SSR niżej) — bezpieczne
        // oszacowanie czasu, po którym klient może ponowić żądanie.
        response.Headers["Retry-After"] = apiWindowSeconds.ToString();
        response.ContentType = "text/plain; charset=utf-8";
        await response.WriteAsync("Zbyt wiele żądań do API. Spróbuj ponownie za chwilę.", cancellationToken);
    };
});

// Add Infrastructure (EF Core + Identity + application services)
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<LegalComplianceSettings>(
    builder.Configuration.GetSection("LegalCompliance"));
builder.Services.Configure<DataRetentionPolicy>(
    builder.Configuration.GetSection("DataRetention"));

if (builder.Environment.IsProduction())
{
    ProductionHostPolicy.Validate(builder.Configuration["AllowedHosts"]);

    var legalSettings = builder.Configuration
        .GetSection("LegalCompliance")
        .Get<LegalComplianceSettings>() ?? new LegalComplianceSettings();
    var blockers = legalSettings.GetProductionBlockers();
    if (blockers.Count > 0)
    {
        throw new InvalidOperationException(
            $"BŁĄD ZGODNOŚCI: brak wymaganych danych LegalCompliance: {string.Join(", ", blockers)}");
    }
}

// Authorization is declared explicitly on each routed page. This keeps public
// legal/landing/404 pages reachable while protecting every operational module.
builder.Services.AddAuthorization();

// Add Blazor auth cascading state + Identity state revalidation
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

var app = builder.Build();

app.UseForwardedHeaders();
app.UsePathBase("/app");
// Match endpoints after removing the deployment prefix, including SSR form POSTs.
app.UseRouting();

// Initialize database (migrations + seed) on startup
try
{
    await app.Services.InitializeDatabaseAsync();
}
catch (InvalidOperationException ex) when (ex.Message.Contains("BŁĄD BEZPIECZEŃSTWA"))
{
    // Błąd konfiguracji bezpieczeństwa — nie wolno kontynuować (np. domyślne hasło admin w produkcji)
    Log.Fatal(ex, "Krytyczny błąd konfiguracji bezpieczeństwa. Aplikacja nie może uruchomić się.");
    await Log.CloseAndFlushAsync();
    Environment.Exit(1);
}
catch (Exception ex)
{
    if (isNonProduction)
    {
        Log.Error(ex, "Database initialization failed. Continuing in non-production environment.");
    }
    else
    {
        Log.Fatal(ex, "Database initialization failed in non-development environment. Application startup aborted.");
        await Log.CloseAndFlushAsync();
        Environment.Exit(1);
    }
}

// Configure the HTTP request pipeline.
var supportedCultures = new[] { new CultureInfo("pl-PL"), new CultureInfo("en-GB"), new CultureInfo("pl"), new CultureInfo("en") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("pl-PL"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Kestrel — NADZOR30 2026-12-20: deterministyczna semantyka 413 (Request Entity Too Large) dla ciał
// żądania ponad limit KestrelLimits:MaxRequestBodySizeBytes, gdy klient zadeklaruje Content-Length.
// Kestrel odcina ciało bez zadeklarowanej długości (chunked) własnym wyjątkiem (status 400) i zamknie
// połączenie — ochrona przed przeciążeniem działa także dla chunked (odnotowane w raporcie tury).
if (maxRequestBodySizeBytes > 0)
{
    app.Use(async (context, next) =>
    {
        if (context.Request.ContentLength > maxRequestBodySizeBytes)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync("Żądanie przekracza dozwolony rozmiar.", context.RequestAborted);
            return;
        }

        await next();
    });
}

// Nagłówki bezpieczeństwa HTTP (ochrona przed clickjacking, MIME sniffing, XSS, leaking referrer)
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

    // CSP stosowany we wszystkich środowiskach. Blazor SignalR wymaga connect-src 'self' + ws:/wss:.
    // 'unsafe-inline' i 'unsafe-eval' są wymagane przez Blazor Server (wbudowane skrypty i hot-reload).
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' 'unsafe-eval'; " +
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com; " +
        "img-src 'self' data:; " +
        "connect-src 'self' ws: wss:;";

    await next();
});
// Kestrel — NADZOR30 2026-12-20T20:20 (bieżący krok GOAL: pomiar jednoczesnych połączeń):
// Strażnik jednoczesnych żądań na poziomie aplikacji. Powyżej
// KestrelLimits:MaxConcurrentConnections (domyślnie 100; 0 wyłącza strażnika) kolejne
// żądanie otrzymuje 503 Service Unavailable z polską treścią i Retry-After.
// Semantyka: limit liczy jednoczesne żądania w obrocie (w tym długotrwałe połączenia
// WebSocket obwodów Blazor); bezczynne połączenia keep-alive ogranicza backstop
// transportowy Kestrel (limit + rezerwa). Uzasadnienie: kontrola negatywna tury
// wykazała, że sam limit Kestrel nie zwraca 503 przy przekroczeniu (101. połączenie
// z 100 otwartymi holderami otrzymało 200) — jawna egzekucja wymagana w aplikacji.
if (maxConcurrentConnections > 0)
{
    var activeRequests = 0;
    app.Use(async (context, next) =>
    {
        var current = Interlocked.Increment(ref activeRequests);
        if (current > maxConcurrentConnections)
        {
            Interlocked.Decrement(ref activeRequests);
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.Headers["Retry-After"] = "5";
            context.Response.ContentType = "text/plain; charset=utf-8";
            await context.Response.WriteAsync("Serwer jest przeciążony. Spróbuj ponownie później.", context.RequestAborted);
            return;
        }

        try
        {
            await next();
        }
        finally
        {
            Interlocked.Decrement(ref activeRequests);
        }
    });
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// The local E2E harness intentionally serves HTTP on a single ephemeral port.
// In production TLS is terminated by Caddy and forwarded headers preserve the
// original HTTPS scheme, so the redirect remains active there.
if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

// Ręczna ochrona rate-limit dla Blazor SSR stron /login i /register (POST).
// Blazor SSR nie obsługuje [EnableRateLimiting] na poziomie komponentów, więc
// implementujemy throttling przez MemoryCache + middleware.
//
// Środowisko "Testing" wyłącza ten limiter wyłącznie na potrzeby automatycznych testów E2E,
// aby pełna sekwencja logowań nie wpadała w ochronę brute-force zaprojektowaną dla runtime'u.
app.Use(async (context, next) =>
{
    if (app.Environment.IsEnvironment("Testing"))
    {
        await next();
        return;
    }

    var path = context.Request.Path.Value?.ToLowerInvariant();
    var isPost = context.Request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase);
    if (isPost && (path == "/register" || path == "/login"))
    {
        var cache = context.RequestServices.GetRequiredService<IMemoryCache>();
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var (limit, windowMinutes) = path == "/register"
            ? (registerPermitLimit, 5)
            : (loginPermitLimit, 1);
        var identityPart = "anonymous";
        if (path == "/login" && context.Request.HasFormContentType)
        {
            // Business/security trap: limiter per sam IP powoduje blokowanie całej sieci NAT.
            // Używamy stabilnego klucza IP+email dla loginu, żeby ograniczyć fałszywe blokady użytkowników.
            context.Request.EnableBuffering();
            var form = await context.Request.ReadFormAsync();
            context.Request.Body.Position = 0;
            var email = form["Input.Email"].ToString().Trim().ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(email))
            {
                identityPart = email;
            }
        }
        var key = $"rl_{path}_{ip}_{identityPart}";
        var attempts = cache.GetOrCreate(key, e =>
        {
            e.AbsoluteExpiration = DateTimeOffset.UtcNow.AddMinutes(windowMinutes);
            return 0;
        });
        if (attempts >= limit)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = (windowMinutes * 60).ToString();
            await context.Response.WriteAsync("Zbyt wiele prób. Spróbuj ponownie za chwilę.");
            return;
        }
        cache.Set(key, attempts + 1, DateTimeOffset.UtcNow.AddMinutes(windowMinutes));
    }
    await next();
});

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Health check endpoints for production monitoring. Keep both paths because
// reverse proxies and external monitors commonly standardize on /api/health.
var healthCheckOptions = new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            timestamp = DateTime.UtcNow,
            version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown",
            entries = report.Entries.ToDictionary(
                e => e.Key,
                e => new { status = e.Value.Status.ToString(), description = e.Value.Description })
        });
        await context.Response.WriteAsync(result);
    }
};
app.MapHealthChecks("/health", healthCheckOptions).AllowAnonymous();
app.MapHealthChecks("/api/health", healthCheckOptions).AllowAnonymous();

// API Endpoints for Mobile Application
var apiGroup = app.MapGroup("/api").AllowAnonymous()
    // NADZOR30 2026-12-19: realne objęcie endpointów /api limitami żądań polityką "api"
    // (dotąd AddRateLimiter był martwy, a /api nie miało żadnego limitu).
    .RequireRateLimiting("api")
    // CYBER-20261217 (punkt 3): odmowy autoryzacji na endpointach /api zwracają semantykę HTTP
    // (403/404) zamiast nieobsługiwanego wyjątku (500). Reguły pozostają w warstwie serwisów.
    .AddEndpointFilter<ApiAuthorizationResultFilter>();

apiGroup.MapGet("/restaurants", async (IRestaurantService service) => await service.GetAllAsync());
apiGroup.MapGet("/restaurants/page", async (int pageNumber, int pageSize, string? searchTerm, IRestaurantService service) =>
    await service.GetPageAsync(pageNumber, pageSize, searchTerm));
apiGroup.MapGet("/restaurants/{id}", async (int id, IRestaurantService service) => await service.GetByIdAsync(id));

apiGroup.MapGet("/menu", async (IMenuItemService service) => await service.GetAllAsync());
apiGroup.MapGet("/menu/page", async (int pageNumber, int pageSize, int? restaurantId, string? searchTerm, IMenuItemService service) =>
    await service.GetPageAsync(pageNumber, pageSize, restaurantId, searchTerm));
apiGroup.MapGet("/menu/restaurant/{restaurantId}", async (int restaurantId, IMenuItemService service) => await service.GetByRestaurantIdAsync(restaurantId));

apiGroup.MapGet("/orders", async (IOrderService service) => await service.GetAllAsync());
apiGroup.MapGet("/orders/page", async (int pageNumber, int pageSize, int? restaurantId, OrderStatus? status, string? searchTerm, IOrderService service) =>
    await service.GetPageAsync(pageNumber, pageSize, restaurantId, status, searchTerm));
apiGroup.MapGet("/orders/{id}", async (int id, IOrderService service) => await service.GetByIdAsync(id));
apiGroup.MapPost("/orders", async (GastroSpot.Shared.Models.Order order, IOrderService service) => await service.CreateAsync(order));
apiGroup.MapPut("/orders/{id}/status", async (int id, GastroSpot.Shared.Models.OrderStatus status, IOrderService service) => await service.UpdateStatusAsync(id, status));

app.Run();


/// <summary>
/// CYBER-20261217 (punkt 3): mapuje odmowy autoryzacji i braku zasobu w minimalnym API (/api)
/// na semantykę HTTP (403/404). Nie zmienia reguł autoryzacji — są egzekwowane w warstwie
/// serwisów (ServiceAuthorizationHelper, domyślna odmowa); filtr tylko kształtuje odpowiedź.
/// </summary>
internal sealed class ApiAuthorizationResultFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (UnauthorizedAccessException)
        {
            // Jawna treść odpowiedzi oznacza rozpoczęcie odpowiedzi (HasStarted), dzięki czemu
            // StatusCodePagesWithReExecute nie ponownie wykonuje trasy /not-found dla metod innych
            // niż GET — ponowne wykonanie dla PUT dawałoby 405 zamiast poprawnego 403.
            return Results.Text("Brak uprawnień do żądanej operacji.", "text/plain; charset=utf-8",
                System.Text.Encoding.UTF8, StatusCodes.Status403Forbidden);
        }
        catch (KeyNotFoundException)
        {
            return Results.Text("Nie znaleziono zasobu.", "text/plain; charset=utf-8",
                System.Text.Encoding.UTF8, StatusCodes.Status404NotFound);
        }
    }
}

/// <summary>
/// NADZOR30 2026-12-20T20:20 — lokalny limiter okna stałego z TimeProvider z DI (polityka "api").
/// Wbudowany FixedWindowRateLimiter w .NET 10 nie przyjmuje zewnętrznego zegara (brak
/// przeciążenia GetFixedWindowLimiter z TimeProvider — zweryfikowane refleksyjnie na 10.0.16),
/// więc okno implementuje tej plik z równoważną semantyką: leniwe resetowanie okna, bez kolejki,
/// instancja na partycję (IP klienta). TimeProvider z DI pozwala testom zastąpić zegar
/// FakeTimeProvider i powtarzalnie weryfikować okno 429 bez realnych opóźnień.
/// </summary>
internal sealed class TimeProviderFixedWindowRateLimiter : RateLimiter
{
    private readonly object _gate = new();
    private readonly TimeProvider _timeProvider;
    private readonly int _permitLimit;
    private readonly TimeSpan _window;
    private DateTimeOffset _windowStartUtc;
    private int _usedPermits;
    private long _totalSuccessfulLeases;
    private long _totalFailedLeases;

    public TimeProviderFixedWindowRateLimiter(TimeProvider timeProvider, int permitLimit, TimeSpan window)
    {
        _timeProvider = timeProvider;
        _permitLimit = permitLimit;
        _window = window;
        _windowStartUtc = timeProvider.GetUtcNow();
    }

    // Neutralne dla tego limitera: brak sprzątania idle — okno resetuje się leniwie
    // przy pierwszym żądaniu po upływie okna.
    public override TimeSpan? IdleDuration { get; set; }

    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        lock (_gate)
        {
            var now = _timeProvider.GetUtcNow();
            if (now - _windowStartUtc >= _window)
            {
                _windowStartUtc = now;
                _usedPermits = 0;
            }

            if (permitCount <= _permitLimit - _usedPermits)
            {
                _usedPermits += permitCount;
                _totalSuccessfulLeases++;
                return new FixedWindowLease(acquired: true);
            }

            _totalFailedLeases++;
            return new FixedWindowLease(acquired: false);
        }
    }

    protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
        => new(AttemptAcquireCore(permitCount));

    public override RateLimiterStatistics GetStatistics()
    {
        lock (_gate)
        {
            return new RateLimiterStatistics
            {
                CurrentAvailablePermits = Math.Max(0, _permitLimit - _usedPermits),
                CurrentQueuedCount = 0,
                TotalFailedLeases = _totalFailedLeases,
                TotalSuccessfulLeases = _totalSuccessfulLeases,
            };
        }
    }

    private sealed class FixedWindowLease : RateLimitLease
    {
        private readonly bool _acquired;

        public FixedWindowLease(bool acquired) => _acquired = acquired;

        public override bool IsAcquired => _acquired;

        public override IEnumerable<string> MetadataNames => Array.Empty<string>();

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
    }
}

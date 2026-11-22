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

// Rate limiting — ochrona przed brute-force (szczególnie endpoint /login i /register)
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("login", limiterOptions =>
    {
        limiterOptions.PermitLimit = loginPermitLimit;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("register", limiterOptions =>
    {
        limiterOptions.PermitLimit = registerPermitLimit;
        limiterOptions.Window = TimeSpan.FromMinutes(5);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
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
var apiGroup = app.MapGroup("/api").AllowAnonymous();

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


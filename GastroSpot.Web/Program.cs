using System.Reflection;
using GastroSpot.Infrastructure.Extensions;
using GastroSpot.Web.Components;
using GastroSpot.Web.Components.Account;
using GastroSpot.Web.Services;
using GastroSpot.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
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

// Ensure static web assets (dev manifest) are loaded regardless of ASPNETCORE_ENVIRONMENT vs DOTNET_ENVIRONMENT mismatch.
// Safe: UseStaticWebAssets is a no-op when the development manifest doesn't exist (i.e. in published deployments).
builder.WebHost.UseStaticWebAssets();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddCircuitOptions(options =>
    {
        // Short retention for disconnected circuits to prevent server memory accumulation
        // (especially important during automated testing with many sequential browser sessions)
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromSeconds(10);
    });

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
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("register", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromMinutes(5);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// Add Infrastructure (EF Core + Identity + application services)
builder.Services.AddInfrastructure(builder.Configuration);

// Require authenticated user by default while still honoring [AllowAnonymous] on pages like /login and /register.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = options.DefaultPolicy;
});

// Add Blazor auth cascading state + Identity state revalidation
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

var app = builder.Build();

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
    Log.Error(ex, "Database initialization failed. Continuing without database...");
}

// Configure the HTTP request pipeline.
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
app.UseHttpsRedirection();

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
        var (limit, windowMinutes) = path == "/register" ? (5, 5) : (10, 1);
        var key = $"rl_{path}_{ip}";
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

// Health check endpoint for production monitoring
app.MapHealthChecks("/health", new HealthCheckOptions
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
}).AllowAnonymous();

app.Run();

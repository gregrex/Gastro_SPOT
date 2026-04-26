using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace GastroSpot.Tests.E2E;

/// <summary>
/// Base class for all E2E tests. Configures Playwright with video recording and trace-on-failure.
/// BaseUrl: from GASTROSPOT_BASE_URL env var, fallback to http://localhost:5103
/// Artifacts: from GASTROSPOT_ARTIFACTS env var, fallback to ../../../../artifacts/e2e relative to test bin
/// </summary>
public abstract class GastroSpotTestBase : PageTest
{
    protected static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("GASTROSPOT_BASE_URL")
        ?? "http://localhost:5103";

    private static readonly string ArtifactsDir = ResolveArtifactsDir();

    private static string ResolveArtifactsDir()
    {
        var fromEnv = Environment.GetEnvironmentVariable("GASTROSPOT_ARTIFACTS");
        if (!string.IsNullOrWhiteSpace(fromEnv))
            return fromEnv;

        // Resolve from test binary location: tests/GastroSpot.Tests.E2E/bin/Debug/net10.0 → repo root
        var binDir = AppContext.BaseDirectory;
        var repoRoot = Path.GetFullPath(Path.Combine(binDir, "..", "..", "..", "..", ".."));
        return Path.Combine(repoRoot, "artifacts", "e2e");
    }

    public override BrowserNewContextOptions ContextOptions()
    {
        Directory.CreateDirectory(ArtifactsDir);
        return new BrowserNewContextOptions
        {
            RecordVideoDir = Path.Combine(ArtifactsDir, "videos"),
            RecordVideoSize = new RecordVideoSize { Width = 1280, Height = 720 },
            ViewportSize = new ViewportSize { Width = 1280, Height = 720 },
            Locale = "pl-PL"
        };
    }

    [SetUp]
    public async Task StartTracingAsync()
    {
        await Context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = true,
            Snapshots   = true,
            Sources     = false
        });
    }

    [TearDown]
    public async Task StopTracingAsync()
    {
        var testName = TestContext.CurrentContext.Test.MethodName ?? "unknown";
        var status   = TestContext.CurrentContext.Result.Outcome.Status;

        if (status == NUnit.Framework.Interfaces.TestStatus.Failed)
        {
            var traceDir = Path.Combine(ArtifactsDir, "traces");
            Directory.CreateDirectory(traceDir);
            var tracePath = Path.Combine(traceDir, $"{testName}-{DateTime.UtcNow:yyyyMMddHHmmss}.zip");
            await Context.Tracing.StopAsync(new TracingStopOptions { Path = tracePath });
        }
        else
        {
            await Context.Tracing.StopAsync();
        }
    }

    /// <summary>
    /// Wait for Blazor Interactive Server circuit to connect and hydrate.
    /// Waits for #blazor-circuit-ready element injected by MainLayout.OnAfterRender(firstRender:true).
    /// This element appears only after the circuit is connected and EventCallbacks are registered.
    /// </summary>
    protected async Task WaitForBlazorAsync()
    {
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        try
        {
            // MainLayout renders #blazor-circuit-ready only after first interactive render.
            // Using display:none so it's in DOM but invisible — WaitForSelectorAsync detects hidden elements.
            await Page.WaitForSelectorAsync("#blazor-circuit-ready",
                new PageWaitForSelectorOptions { State = WaitForSelectorState.Attached, Timeout = 30000 });
        }
        catch
        {
            // Fallback: give extra time for slow environments
            await Page.WaitForTimeoutAsync(3000);
        }
        // Allow one extra render cycle
        await Page.WaitForTimeoutAsync(200);
    }

    protected const string AdminEmail = "admin@gastrospot.local";
    protected const string AdminPassword = "Admin@1234";

    /// <summary>
    /// Logs in as the admin user via the /login SSR page.
    /// Idempotent — does nothing if already authenticated.
    /// </summary>
    protected async Task LoginAsAdminAsync()
    {
        await Page.GotoAsync($"{BaseUrl}/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        // Already logged in?
        if (!Page.Url.Contains("/login")) return;

        await Page.FillAsync("input[type='email'], input#email", AdminEmail);
        await Page.FillAsync("input[type='password'], input#password", AdminPassword);
        await Page.ClickAsync("button[type='submit']");
        await Page.WaitForFunctionAsync(
            "() => window.location.pathname !== '/login'",
            null,
            new PageWaitForFunctionOptions { Timeout = 30000 });
        await WaitForBlazorAsync();
    }

    /// <summary>
    /// Logs out the current user.
    /// </summary>
    protected async Task LogoutAsync()
    {
        await Page.GotoAsync($"{BaseUrl}/logout");
        await Page.WaitForFunctionAsync(
            "() => window.location.pathname === '/login'",
            null,
            new PageWaitForFunctionOptions { Timeout = 30000 });
    }

    protected async Task NavigateToAsync(string path)
    {
        await Page.GotoAsync($"{BaseUrl}{path}");
        await WaitForBlazorAsync();
    }
}

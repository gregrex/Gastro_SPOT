<#
.SYNOPSIS
    Sprawdza czy działająca aplikacja GASTRO-SPOT jest zdrowa.
    Testuje health endpoint, główną stronę i kluczowe trasy.

.PARAMETER BaseUrl
    Bazowy URL aplikacji (domyślnie: http://localhost:5103 dla lokalnego,
    lub http://localhost:8080 dla Docker).

.PARAMETER Docker
    Użyj domyślnego URL Dockera: http://localhost:8080

.EXAMPLE
    .\tools\verify-running.ps1
    .\tools\verify-running.ps1 -Docker
    .\tools\verify-running.ps1 -BaseUrl "http://localhost:7000"
#>
param(
    [string]$BaseUrl = "",
    [switch]$Docker
)

if ($Docker -and -not $BaseUrl) { $BaseUrl = "http://localhost:8080" }
if (-not $BaseUrl) { $BaseUrl = "http://localhost:5103" }

$ok = $true

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Pass($label)     { Write-Host "  ✅ $label" -ForegroundColor Green }
function Fail($label)     { Write-Host "  ❌ $label" -ForegroundColor Red; $script:ok = $false }

Write-Host "`n🔎  GASTRO-SPOT — Verify Running ($BaseUrl)" -ForegroundColor Cyan

# ── Health endpoint ───────────────────────────────────────────────────────
Write-Step "Health check"
try {
    $r = Invoke-WebRequest "$BaseUrl/health" -UseBasicParsing -TimeoutSec 10 -EA Stop
    if ($r.StatusCode -eq 200) {
        $json = $r.Content | ConvertFrom-Json -EA SilentlyContinue
        $status = if ($json) { $json.status } else { "OK" }
        Pass "GET /health → $($r.StatusCode) ($status)"
    } else {
        Fail "GET /health → $($r.StatusCode)"
    }
} catch {
    Fail "GET /health → FAILED: $_"
}

# ── Key routes ────────────────────────────────────────────────────────────
Write-Step "Key pages"
$routes = @("/", "/login", "/restaurants", "/orders", "/reports")
foreach ($route in $routes) {
    try {
        $r = Invoke-WebRequest "$BaseUrl$route" -UseBasicParsing -TimeoutSec 10 -EA Stop -MaximumRedirection 5
        Pass "GET $route → $($r.StatusCode)"
    } catch {
        Fail "GET $route → FAILED: $_"
    }
}

# ── Summary ───────────────────────────────────────────────────────────────
Write-Host ""
if ($ok) {
    Write-Host "✅  App is running and responding correctly!" -ForegroundColor Green
    Write-Host "   🌐 Open: $BaseUrl" -ForegroundColor White
    Write-Host "   🔑 Login: admin@gastrospot.local / Admin@1234" -ForegroundColor White
    exit 0
} else {
    Write-Host "❌  Some checks failed — see above." -ForegroundColor Red
    Write-Host "   Check logs:" -ForegroundColor Yellow
    Write-Host "   • Local: see terminal running dotnet run" -ForegroundColor DarkGray
    Write-Host "   • Docker: docker compose logs web" -ForegroundColor DarkGray
    exit 1
}

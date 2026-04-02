<#
.SYNOPSIS
    Weryfikacja Docker: build + up + smoke test + down.
    Wymaga działającego Dockera Desktop.

.PARAMETER KeepUp
    Po weryfikacji nie zatrzymuje kontenerów.

.EXAMPLE
    .\tools\docker-verify.ps1
    .\tools\docker-verify.ps1 -KeepUp
#>
param(
    [switch]$KeepUp
)

$ErrorActionPreference = "Stop"
$root    = Split-Path $PSScriptRoot -Parent
$envFile = Join-Path $root ".env"

function Write-Step($msg)  { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)    { Write-Host "    OK: $msg" -ForegroundColor Green }
function Write-Fail($msg)  { Write-Host "    FAIL: $msg" -ForegroundColor Red; exit 1 }

# ── Sprawdź Docker ───────────────────────────────────────────────────
Write-Step "Checking Docker"
try {
    $dockerVersion = docker version --format "{{.Server.Version}}" 2>&1
    if ($LASTEXITCODE -ne 0) { throw "Docker not running" }
    Write-Ok "Docker version: $dockerVersion"
} catch {
    Write-Fail "Docker is not available or not running. Install Docker Desktop."
}

# ── Kopiuj .env.example → .env (jeśli brak) ──────────────────────────
if (-not (Test-Path $envFile)) {
    Write-Step "Creating .env from .env.example"
    Copy-Item "$root\.env.example" $envFile
    Write-Ok ".env created"
} else {
    Write-Ok ".env already exists"
}

# Wyznacz port aplikacji
$webPort = 8080
if (Test-Path $envFile) {
    $portLine = Get-Content $envFile | Where-Object { $_ -match "^WEB_PORT\s*=" }
    if ($portLine) { $webPort = ($portLine -split "=")[1].Trim() }
}
$appUrl = "http://localhost:$webPort"

try {
    # ── Build ────────────────────────────────────────────────────────
    Write-Step "docker compose build"
    docker compose -f "$root\docker-compose.yml" build --no-cache 2>&1 | ForEach-Object { Write-Host "  $_" }
    if ($LASTEXITCODE -ne 0) { Write-Fail "docker compose build FAILED" }
    Write-Ok "Build succeeded"

    # ── Up ───────────────────────────────────────────────────────────
    Write-Step "docker compose up -d"
    docker compose -f "$root\docker-compose.yml" up -d 2>&1 | ForEach-Object { Write-Host "  $_" }
    if ($LASTEXITCODE -ne 0) { Write-Fail "docker compose up FAILED" }

    # ── Czekaj na health check ────────────────────────────────────────
    Write-Step "Waiting for app health check at $appUrl/health"
    $ready = $false
    for ($i = 0; $i -lt 60; $i++) {
        Start-Sleep 2
        try {
            $r = Invoke-WebRequest "$appUrl/health" -TimeoutSec 3 -UseBasicParsing -EA SilentlyContinue
            if ($r.StatusCode -eq 200) { $ready = $true; break }
        } catch {}
        if ($i % 5 -eq 4) { Write-Host "  Waiting... ($($i+1)*2s)" -ForegroundColor DarkGray }
    }
    if (-not $ready) { Write-Fail "App health check FAILED after 120s" }
    Write-Ok "Health check passed"

    # ── Smoke Tests ───────────────────────────────────────────────────
    Write-Step "Smoke tests"
    $routes = @("/", "/restaurants", "/orders", "/reports", "/settings", "/health")
    foreach ($route in $routes) {
        try {
            $r = Invoke-WebRequest "$appUrl$route" -TimeoutSec 10 -UseBasicParsing -EA Stop
            Write-Ok "GET $route → $($r.StatusCode)"
        } catch {
            Write-Fail "GET $route → FAILED: $_"
        }
    }

    Write-Host "`n✅ Docker verify PASSED" -ForegroundColor Green
    Write-Host "   App URL: $appUrl" -ForegroundColor DarkGray

} finally {
    if (-not $KeepUp) {
        Write-Step "docker compose down"
        docker compose -f "$root\docker-compose.yml" down 2>&1 | Out-Null
        Write-Ok "Containers stopped"
    } else {
        Write-Host "`n  Containers left running (--KeepUp). Stop with: docker compose down" -ForegroundColor Yellow
    }
}

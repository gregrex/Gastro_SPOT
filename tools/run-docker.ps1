<#
.SYNOPSIS
    Uruchamia GASTRO-SPOT przez Docker Compose.
    Sprawdza prerekwizyty, tworzy .env, buduje i startuje kontenery,
    czeka na healthcheck i wypisuje URL.

.PARAMETER Build
    Wymuś przebudowanie obrazu Docker (domyślnie: tylko jeśli brak).

.PARAMETER KeepRunning
    Nie zatrzymuj kontenerów po uruchomieniu (domyślnie: zostaw uruchomione).

.PARAMETER SkipPrereqs
    Pomiń sprawdzanie prerekwizytów.

.EXAMPLE
    .\tools\run-docker.ps1
    .\tools\run-docker.ps1 -Build
#>
param(
    [switch]$Build,
    [switch]$SkipPrereqs
)

$root    = Split-Path $PSScriptRoot -Parent
$envFile = Join-Path $root ".env"
$envEx   = Join-Path $root ".env.example"

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "    ✅ $msg" -ForegroundColor Green }
function Write-Info($msg) { Write-Host "    ℹ️  $msg" -ForegroundColor DarkGray }
function Write-Fail($msg) { Write-Host "`n❌ $msg" -ForegroundColor Red; exit 1 }

Write-Host "`n🐳  GASTRO-SPOT — Docker Startup" -ForegroundColor Cyan

# ── Prereqs ───────────────────────────────────────────────────────────────
if (-not $SkipPrereqs) {
    Write-Step "Checking prerequisites"
    & "$PSScriptRoot\check-prerequisites.ps1" -Docker
    if ($LASTEXITCODE -ne 0) { Write-Fail "Prerequisites check failed." }
    Write-Ok "Prerequisites OK"
}

# ── .env ──────────────────────────────────────────────────────────────────
Write-Step "Configuration"
if (-not (Test-Path $envFile)) {
    Copy-Item $envEx $envFile
    Write-Ok ".env created from .env.example"
    Write-Info "Edit .env to customize ports and passwords before production!"
} else {
    Write-Ok ".env already exists"
}

# Read WEB_PORT from .env
$webPort = 8080
$portLine = Get-Content $envFile | Where-Object { $_ -match "^WEB_PORT\s*=" }
if ($portLine) { $webPort = ($portLine -split "=")[1].Trim() }
$appUrl = "http://localhost:$webPort"

# ── Docker build + up ─────────────────────────────────────────────────────
Write-Step "Building and starting containers"
$buildFlag = if ($Build) { "--build" } else { "" }
$cmd = if ($buildFlag) {
    "docker compose -f `"$root\docker-compose.yml`" up -d --build"
} else {
    "docker compose -f `"$root\docker-compose.yml`" up -d"
}
Invoke-Expression $cmd
if ($LASTEXITCODE -ne 0) { Write-Fail "docker compose up failed" }

# ── Wait for healthcheck ─────────────────────────────────────────────────
Write-Step "Waiting for app to become healthy (up to 120s)"
$ready = $false
for ($i = 0; $i -lt 60; $i++) {
    Start-Sleep 2
    try {
        $r = Invoke-WebRequest "$appUrl/health" -TimeoutSec 3 -UseBasicParsing -EA SilentlyContinue
        if ($r.StatusCode -eq 200) { $ready = $true; break }
    } catch {}
    if ($i % 5 -eq 4) { Write-Host "  waiting... $([int](($i+1)*2))s" -ForegroundColor DarkGray }
}
if (-not $ready) { Write-Fail "App health check failed after 120s. Run: docker compose logs web" }
Write-Ok "App is healthy"

# ── Summary ───────────────────────────────────────────────────────────────
Write-Host ""
Write-Host "✅  GASTRO-SPOT is running!" -ForegroundColor Green
Write-Host ""
Write-Host "   🌐 App (via Caddy):  http://localhost" -ForegroundColor White
Write-Host "   🌐 App (direct):     $appUrl" -ForegroundColor White
Write-Host "   🔑 Login:            admin@gastrospot.local / Admin@1234" -ForegroundColor White
Write-Host "   🩺 Health:           $appUrl/health" -ForegroundColor DarkGray
Write-Host ""
Write-Host "   📋 Logs:    docker compose logs -f web" -ForegroundColor DarkGray
Write-Host "   🛑 Stop:    .\tools\stop-docker.ps1" -ForegroundColor DarkGray

<#
.SYNOPSIS
    Uruchamia GASTRO-SPOT lokalnie (bez Dockera).
    Sprawdza prerekwizyty, startuje aplikację i wypisuje URL.

.PARAMETER Watch
    Uruchom z hot-reload (dotnet watch).

.PARAMETER Port
    Nadpisz port (domyślnie 5103).

.PARAMETER SkipPrereqs
    Pomiń sprawdzanie prerekwizytów.

.EXAMPLE
    .\tools\run-local.ps1
    .\tools\run-local.ps1 -Watch
    .\tools\run-local.ps1 -Port 7000
#>
param(
    [switch]$Watch,
    [int]$Port = 0,
    [switch]$SkipPrereqs
)

$root = Split-Path $PSScriptRoot -Parent
$webProj = Join-Path $root "GastroSpot.Web"

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "    ✅ $msg" -ForegroundColor Green }
function Write-Info($msg) { Write-Host "    ℹ️  $msg" -ForegroundColor DarkGray }

Write-Host "`n🚀  GASTRO-SPOT — Local Startup" -ForegroundColor Cyan

# ── Prereqs ───────────────────────────────────────────────────────────────
if (-not $SkipPrereqs) {
    Write-Step "Checking prerequisites"
    & "$PSScriptRoot\check-prerequisites.ps1"
    if ($LASTEXITCODE -ne 0) {
        Write-Host "`n❌ Prerequisites check failed. Fix issues above and retry." -ForegroundColor Red
        exit 1
    }
    Write-Ok "Prerequisites OK"
}

# ── Port setup ────────────────────────────────────────────────────────────
if ($Port -gt 0) {
    $env:ASPNETCORE_URLS = "http://localhost:$Port"
    $appUrl = "http://localhost:$Port"
} else {
    $appUrl = "http://localhost:5103"
}

# ── DB location info ──────────────────────────────────────────────────────
Write-Step "Database"
$dbPath = Join-Path ([System.IO.Path]::GetTempPath()) "gastrospot-dev.db"
if (Test-Path $dbPath) {
    Write-Ok "SQLite DB exists: $dbPath"
    Write-Info "Data PERSISTS between restarts. Use tools\db-reset.ps1 to wipe."
} else {
    Write-Info "SQLite DB will be created at: $dbPath"
    Write-Info "Migrations and seed data run automatically on first start."
}

# ── Start app ─────────────────────────────────────────────────────────────
Write-Step "Starting GastroSpot.Web"
Write-Info "URL: $appUrl"
Write-Info "Press Ctrl+C to stop"
Write-Host ""

if ($Watch) {
    Write-Info "Mode: dotnet watch (hot-reload enabled)"
    Set-Location $webProj
    dotnet watch run
} else {
    Set-Location $webProj
    dotnet run
}

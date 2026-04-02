<#
.SYNOPSIS
    Inicjalizuje bazę danych GASTRO-SPOT.
    Dla lokalnego dev: uruchamia aplikację żeby wykonała migracje i seed.
    Dla Docker: startuje kontener DB + web i czeka na zainicjowanie.

.PARAMETER Docker
    Zainicjuj bazę w środowisku Docker (startuje kontenery).

.EXAMPLE
    .\tools\db-init.ps1
    .\tools\db-init.ps1 -Docker
#>
param([switch]$Docker)

$root = Split-Path $PSScriptRoot -Parent

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "    ✅ $msg" -ForegroundColor Green }
function Write-Info($msg) { Write-Host "    ℹ️  $msg" -ForegroundColor DarkGray }
function Write-Fail($msg) { Write-Host "`n❌ $msg" -ForegroundColor Red; exit 1 }

Write-Host "`n🗄️  GASTRO-SPOT — Database Init" -ForegroundColor Cyan

if ($Docker) {
    Write-Step "Starting DB container"
    docker compose -f "$root\docker-compose.yml" up db -d
    if ($LASTEXITCODE -ne 0) { Write-Fail "Could not start db container" }

    Write-Step "Waiting for PostgreSQL to be healthy"
    $ready = $false
    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep 2
        $health = docker inspect --format "{{.State.Health.Status}}" "gastro_spot-db-1" 2>$null
        if (-not $health) { $health = docker compose -f "$root\docker-compose.yml" ps db --format "{{.Health}}" 2>$null }
        if ($health -match "healthy") { $ready = $true; break }
        if ($i % 5 -eq 4) { Write-Host "  waiting... $([int](($i+1)*2))s" -ForegroundColor DarkGray }
    }
    if (-not $ready) { Write-Fail "PostgreSQL did not become healthy in 60s" }
    Write-Ok "PostgreSQL is healthy"

    Write-Step "Starting web (applies migrations + seed on startup)"
    docker compose -f "$root\docker-compose.yml" up web -d
    Start-Sleep 5
    Write-Ok "Migrations and seed applied (check: docker compose logs web)"

} else {
    $dbPath = Join-Path ([System.IO.Path]::GetTempPath()) "gastrospot-dev.db"
    Write-Step "Local SQLite database"

    if (Test-Path $dbPath) {
        Write-Ok "DB already exists: $dbPath"
        Write-Info "To reset: .\tools\db-reset.ps1"
    } else {
        Write-Info "DB will be created at: $dbPath"
        Write-Info "Migrations and seed run automatically when you start the app."
        Write-Info "Run: .\tools\run-local.ps1 (or: cd GastroSpot.Web && dotnet run)"
    }
}

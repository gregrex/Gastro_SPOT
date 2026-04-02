<#
.SYNOPSIS
    Resetuje bazę danych GASTRO-SPOT do stanu początkowego.
    UWAGA: usuwa WSZYSTKIE dane. Następny start aplikacji odtworzy schema i seed.

.PARAMETER Docker
    Resetuj bazę PostgreSQL w kontenerze Docker (usuwa wolumen db_data).

.PARAMETER Force
    Nie pytaj o potwierdzenie.

.EXAMPLE
    .\tools\db-reset.ps1
    .\tools\db-reset.ps1 -Docker
    .\tools\db-reset.ps1 -Force
#>
param(
    [switch]$Docker,
    [switch]$Force
)

$root = Split-Path $PSScriptRoot -Parent

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "    ✅ $msg" -ForegroundColor Green }
function Write-Fail($msg) { Write-Host "`n❌ $msg" -ForegroundColor Red; exit 1 }

Write-Host "`n⚠️  GASTRO-SPOT — Database Reset" -ForegroundColor Yellow

if (-not $Force) {
    $confirm = Read-Host "This will DELETE ALL DATA. Type 'yes' to confirm"
    if ($confirm -ne "yes") { Write-Host "Aborted." -ForegroundColor DarkGray; exit 0 }
}

if ($Docker) {
    Write-Step "Stopping containers and removing DB volume"
    docker compose -f "$root\docker-compose.yml" down -v 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { Write-Fail "docker compose down -v failed" }
    Write-Ok "DB volume removed"
    Write-Host ""
    Write-Host "  Next step: run .\tools\run-docker.ps1 to restart (migrations will reapply)" -ForegroundColor DarkGray
} else {
    $dbPath = Join-Path ([System.IO.Path]::GetTempPath()) "gastrospot-dev.db"
    Write-Step "Removing SQLite database"
    if (Test-Path $dbPath) {
        Remove-Item $dbPath -Force
        Write-Ok "Deleted: $dbPath"
    } else {
        Write-Host "  ℹ️  DB not found at $dbPath — nothing to delete" -ForegroundColor DarkGray
    }
    # Also remove WAL/SHM files if exist
    @("$dbPath-wal", "$dbPath-shm") | ForEach-Object {
        if (Test-Path $_) { Remove-Item $_ -Force }
    }
    Write-Host ""
    Write-Host "  Next step: run .\tools\run-local.ps1 (migrations will reapply on startup)" -ForegroundColor DarkGray
}

<#
.SYNOPSIS
    Zatrzymuje i usuwa kontenery Docker GASTRO-SPOT.

.PARAMETER Volumes
    Usuń też wolumeny (DB data, Caddy data). UWAGA: usuwa dane PostgreSQL!

.EXAMPLE
    .\tools\stop-docker.ps1
    .\tools\stop-docker.ps1 -Volumes
#>
param([switch]$Volumes)

$root = Split-Path $PSScriptRoot -Parent

Write-Host "`n🛑  Stopping GASTRO-SPOT Docker containers" -ForegroundColor Cyan

if ($Volumes) {
    Write-Host "  ⚠️  Removing volumes too (database will be wiped)!" -ForegroundColor Yellow
    docker compose -f "$root\docker-compose.yml" down -v 2>&1 | Out-Null
} else {
    docker compose -f "$root\docker-compose.yml" down 2>&1 | Out-Null
}

if ($LASTEXITCODE -eq 0) {
    Write-Host "  ✅ Containers stopped" -ForegroundColor Green
    if ($Volumes) { Write-Host "  ✅ Volumes removed" -ForegroundColor Green }
} else {
    Write-Host "  ❌ docker compose down failed" -ForegroundColor Red
    exit 1
}

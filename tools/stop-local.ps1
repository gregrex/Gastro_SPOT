<#
.SYNOPSIS
    Zatrzymuje lokalnie uruchomioną instancję GASTRO-SPOT.
    Szuka procesu nasłuchującego na porcie 5103 (lub podanym) i go zabija.

.PARAMETER Port
    Port do sprawdzenia (domyślnie 5103).

.EXAMPLE
    .\tools\stop-local.ps1
    .\tools\stop-local.ps1 -Port 7000
#>
param([int]$Port = 5103)

Write-Host "`n🛑  Stopping GASTRO-SPOT local (port $Port)" -ForegroundColor Cyan

$lines = netstat -ano 2>$null | Select-String ":$Port\s+.*LISTENING"
if (-not $lines) {
    Write-Host "  ℹ️  No process found on port $Port — already stopped?" -ForegroundColor DarkGray
    exit 0
}

foreach ($line in $lines) {
    $pid = ($line -split '\s+')[-1]
    try {
        $proc = Get-Process -Id $pid -EA Stop
        Write-Host "  Stopping PID $pid ($($proc.ProcessName))..." -ForegroundColor Yellow
        Stop-Process -Id $pid -Force
        Write-Host "  ✅ Stopped" -ForegroundColor Green
    } catch {
        Write-Host "  ⚠️  Could not stop PID $pid: $_" -ForegroundColor Yellow
    }
}

param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('before', 'after503', 'afterRaised')]
    [string]$Phase,
    [int]$MaxConcurrentConnections = 100,
    [int]$Holders = 100,
    [int]$ProbeTimeoutSec = 12
)

# Sonda jednoczesnych polaczen - NADZOR30 2026-12-20T20:20 (pominar GOAL: pomiar
# MaxConcurrentConnections + konfigurowalny limit + TimeProvider w limiterze).
# Uruchamia REALNY proces Kestrel (dotnet GastroSpot.Web.dll) na wolnym porcie 127.0.0.1.
# Izolacja: srodowisko Testing, izolowana baza SQLite w %TEMP%, fikcyjne dane z seeda.
# Scenariusz: BASELINE GET -> N obwow Blazor (negotiate+WebSocket, trzymane otwarte)
# -> PROBE GET (N+1) -> zamkniecie holderow -> POSTCLOSE GET. Fakty odnotowuje ConnProbe.
# Faza 'before': produkt bez aplikacyjnego straznika 503 - jedyną obrona jest limit
# transportowy Kestrel (KestrelLimits:MaxConcurrentConnections); kontrola negatywna.
# Fazy 'after503'/'afterRaised': produkt ze straznikiem (limit konfigurowalny).

$ErrorActionPreference = 'Stop'
$repoRoot = 'D:\Projects\GASTRO_SPOT'
$webBin = Join-Path $repoRoot 'GastroSpot.Web\bin\Debug\net10.0'
$dll = Join-Path $webBin 'GastroSpot.Web.dll'
$probeExe = Join-Path $repoRoot '_nadzor30_conn_20261220\ConnProbe\bin\Debug\net10.0\ConnProbe.exe'
if (-not (Test-Path $dll)) { throw ('Brak builda: ' + $dll) }
if (-not (Test-Path $probeExe)) { throw ('Brak ConnProbe: ' + $probeExe) }

$dbFile = Join-Path $env:TEMP ('gastrospot-conn-probe-' + [Guid]::NewGuid().ToString('N') + '.db')

function Get-FreePort {
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try { return $listener.LocalEndpoint.Port } finally { $listener.Stop() }
}

$port = Get-FreePort
Write-Host ('[faza=' + $Phase + '] Wolny port: ' + $port)
Write-Host ('[faza=' + $Phase + '] Izolowana baza SQLite: ' + $dbFile)
Write-Host ('[faza=' + $Phase + '] KestrelLimits__MaxConcurrentConnections=' + $MaxConcurrentConnections + '; holders=' + $Holders + '; probeTimeout=' + $ProbeTimeoutSec + 's')

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = 'dotnet'
$psi.Arguments = '"' + $dll + '"'
$psi.WorkingDirectory = $webBin
$psi.UseShellExecute = $false
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.EnvironmentVariables['ASPNETCORE_ENVIRONMENT'] = 'Testing'
$psi.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Testing'
$psi.EnvironmentVariables['ASPNETCORE_URLS'] = 'http://127.0.0.1:' + $port
$psi.EnvironmentVariables['GASTROSPOT_SQLITE_PATH'] = $dbFile
$psi.EnvironmentVariables['ConnectionStrings__DefaultConnection'] = ''
$psi.EnvironmentVariables['KestrelLimits__MaxConcurrentConnections'] = [string]$MaxConcurrentConnections
$psi.EnvironmentVariables['KestrelLimits__HeadersTimeoutSeconds'] = '300'
$psi.EnvironmentVariables['KestrelLimits__KeepAliveTimeoutSeconds'] = '120'

$proc = [System.Diagnostics.Process]::Start($psi)
$stdoutTask = $proc.StandardOutput.ReadToEndAsync()
$stderrTask = $proc.StandardError.ReadToEndAsync()

function Stop-Proc {
    if ($proc -and -not $proc.HasExited) {
        $proc.Kill()
        $proc.WaitForExit(5000) | Out-Null
    }
}

try {
    $healthUrl = 'http://127.0.0.1:' + $port + '/api/health'
    $ready = $false
    $deadline = (Get-Date).AddSeconds(90)
    while ((Get-Date) -lt $deadline) {
        if ($proc.HasExited) { throw ('Proces aplikacji exited przed gotowoscia, kod: ' + $proc.ExitCode) }
        try {
            $r = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing -TimeoutSec 3
            if ($r.StatusCode -eq 200) { $ready = $true; break }
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $ready) { throw 'Serwer nie stal sie gotowym w 90 s.' }
    Write-Host ('[sonda] Serwer gotowy na ' + $healthUrl)

    & $probeExe $port $Holders '/' $ProbeTimeoutSec 2>&1 | ForEach-Object { Write-Host ([string]$_) }
}
finally {
    Stop-Proc
    Start-Sleep -Milliseconds 500
    $out = $stdoutTask.Result; $err = $stderrTask.Result
    if ($out) { Write-Host '--- stdout (proces) ---'; Write-Host $out }
    if ($err) { Write-Host '--- stderr (proces) ---'; Write-Host $err }
    Remove-Item -LiteralPath $dbFile -Force -ErrorAction SilentlyContinue
    Get-ChildItem (Join-Path $env:TEMP 'gastrospot-conn-probe-*.db') -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
}

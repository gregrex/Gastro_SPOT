param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('before', 'after')]
    [string]$Phase,
    [int]$BodyLimitBytes = 65536,
    [int]$HeadersTimeoutSeconds = 5,
    [int]$MaxConcurrentConnections = 100
)

# Sonda Kestrel - NADZOR30 2026-12-20 (punkt 8 CYBER-20261217: zaostrzenia Kestrel).
# Uruchamia REALNY proces Kestrel (dotnet GastroSpot.Web.dll) na wolnym porcie 127.0.0.1.
# Izolacja: srodowisko Testing, izolowana baza SQLite w %TEMP%, dane fikcyjne z seeda.
# Sonda A: cialo zadania ponad limit konfig (64 KiB), cialo ~200 kB -> oczekiwane 413 (po poprawce).
# Sonda B: celowo wolny strumien naglowkow -> po poprawce 408/zamkniecie po ~HeadersTimeoutSeconds.
# Sonda C: typowe zadania GET -> 200 z poprawnymi polskimi znakami UTF-8.
# Faza 'before': konfig KestrelLimits:* ignorowany przez produkt -> sonda A bez 413 (kontrola negatywna),
# sonda B domyka sie dopiero domyslnym ~12 s Kestrel.

$ErrorActionPreference = 'Stop'
$repoRoot = 'D:\Projects\GASTRO_SPOT'
$webBin = Join-Path $repoRoot 'GastroSpot.Web\bin\Debug\net10.0'
$dll = Join-Path $webBin 'GastroSpot.Web.dll'
if (-not (Test-Path $dll)) { throw ('Brak builda: ' + $dll) }

$dbFile = Join-Path $env:TEMP ('gastrospot-kestrel-probe-' + [Guid]::NewGuid().ToString('N') + '.db')

function Get-FreePort {
    $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try { return $listener.LocalEndpoint.Port } finally { $listener.Stop() }
}

$port = Get-FreePort
Write-Host ('[faza=' + $Phase + '] Wolny port: ' + $port)
Write-Host ('[faza=' + $Phase + '] Izolowana baza SQLite: ' + $dbFile)

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = 'dotnet'
$psi.Arguments = '"' + $dll + '"'
$psi.WorkingDirectory = $webBin
$psi.UseShellExecute = $false
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.EnvironmentVariables['ASPNETCORE_ENVIRONMENT'] = 'Testing'
$psi.EnvironmentVariables['ASPNETCORE_URLS'] = 'http://127.0.0.1:' + $port
$psi.EnvironmentVariables['GASTROSPOT_SQLITE_PATH'] = $dbFile
$psi.EnvironmentVariables['ConnectionStrings__DefaultConnection'] = ''
$psi.EnvironmentVariables['KestrelLimits__MaxRequestBodySizeBytes'] = [string]$BodyLimitBytes
$psi.EnvironmentVariables['KestrelLimits__HeadersTimeoutSeconds'] = [string]$HeadersTimeoutSeconds
$psi.EnvironmentVariables['KestrelLimits__MaxConcurrentConnections'] = [string]$MaxConcurrentConnections
$psi.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Testing'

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
        if ($proc.HasExited) { throw ('Proces aplikaci exited przed gotowoscia, kod: ' + $proc.ExitCode) }
        try {
            $r = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing -TimeoutSec 3
            if ($r.StatusCode -eq 200) { $ready = $true; break }
        } catch { Start-Sleep -Milliseconds 500 }
    }
    if (-not $ready) { throw 'Serwer nie stal sie gotowym w 90 s.' }
    Write-Host ('[sonda] Serwer gotowy na ' + $healthUrl)

    # Sonda A: cialo ponad limit -> oczekiwane 413
    $polishHead = 'Zażółć gęślą jaźń'
    $body = '{"restaurantId":1,"customerName":"' + $polishHead + '","note":"' + ('a' * 200000) + '"}'
    $bodyBytes = [System.Text.Encoding]::UTF8.GetBytes($body)
    Write-Host ('[sonda A] POST /api/orders, cialo UTF-8: ' + $bodyBytes.Length + ' bajtow (limit konfig: ' + $BodyLimitBytes + ')')
    try {
        $req = [System.Net.HttpWebRequest]::Create('http://127.0.0.1:' + $port + '/api/orders')
        $req.Method = 'POST'
        $req.ContentType = 'application/json; charset=utf-8'
        $req.ContentLength = $bodyBytes.Length
        $req.Timeout = 30000
        $rs = $req.GetRequestStream(); $rs.Write($bodyBytes, 0, $bodyBytes.Length); $rs.Close()
        $resp = $req.GetResponse()
        Write-Host ('[sonda A] Status: ' + [int]$resp.StatusCode + ' - odpowiedź serwera (limit nieegzekwowany)')
        $resp.Close()
    } catch [System.Net.WebException] {
        if ($_.Exception.Response -is [System.Net.HttpWebResponse]) {
            Write-Host ('[sonda A] Status: ' + [int]$_.Exception.Response.StatusCode)
        } else {
            Write-Host ('[sonda A] Wyjatek bez odpowiedzi: ' + $_.Exception.Message)
        }
    }

    # Sonda B: celowo wolny strumien naglowkow
    Write-Host ('[sonda B] TCP: czesc naglowkow HTTP bez pustej linii; oczekiwane 408/zamkniecie po ~' + $HeadersTimeoutSeconds + ' s (po poprawce)')
    $client = New-Object System.Net.Sockets.TcpClient
    $client.ReceiveTimeout = 20000
    $client.Connect('127.0.0.1', $port)
    $ns = $client.GetStream()
    $partial = "POST /api/orders HTTP/1.1`r`nHost: 127.0.0.1:$port`r`nContent-Type: application/json`r`n"
    $pb = [System.Text.Encoding]::ASCII.GetBytes($partial)
    $ns.Write($pb, 0, $pb.Length)
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $buf = New-Object byte[] 4096
    try {
        $n = $ns.Read($buf, 0, $buf.Length)
        $elapsed = [Math]::Round($sw.Elapsed.TotalSeconds, 1)
        if ($n -eq 0) {
            Write-Host ('[sonda B] Polaczenie zamkniete przez serwer po ' + $elapsed + ' s (bez tresci).')
        } else {
            $head = [System.Text.Encoding]::ASCII.GetString($buf, 0, [Math]::Min($n, 200)) -replace "`r`n", ' | '
            Write-Host ('[sonda B] Odpowiedz serwera po ' + $elapsed + ' s: ' + $head)
        }
    } catch {
        $elapsed = [Math]::Round($sw.Elapsed.TotalSeconds, 1)
        Write-Host ('[sonda B] Wyjatek po ' + $elapsed + ' s (' + $_.Exception.GetType().Name + '): ' + $_.Exception.Message)
    } finally {
        $sw.Stop(); $client.Close()
    }

    # Sonda C: typowe zadania z polskimi znakami
    $polishPattern = '[ąćęłńóśźżĄĘŁŃÓŚŹŻ]'
    $urls = @(('http://127.0.0.1:' + $port + '/api/restaurants'), ('http://127.0.0.1:' + $port + '/'))
    foreach ($url in $urls) {
        try {
            $r = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 15
            $text = if ($r.Content -is [byte[]]) { [System.Text.Encoding]::UTF8.GetString($r.Content) } else { [string]$r.Content }
            $hasPolish = $text -match $polishPattern
            Write-Host ('[sonda C] GET ' + $url + ' -> ' + $r.StatusCode + ', polskie znaki UTF-8 w tresci: ' + $hasPolish)
        } catch {
            Write-Host ('[sonda C] GET ' + $url + ' -> BLAD: ' + $_.Exception.Message)
        }
    }
}
finally {
    Stop-Proc
    Start-Sleep -Milliseconds 500
    $out = $stdoutTask.Result; $err = $stderrTask.Result
    if ($out) { Write-Host '--- stdout (proces) ---'; Write-Host $out }
    if ($err) { Write-Host '--- stderr (proces) ---'; Write-Host $err }
    Remove-Item -LiteralPath $dbFile -Force -ErrorAction SilentlyContinue
    Get-ChildItem (Join-Path $env:TEMP 'gastrospot-kestrel-probe-*.db') -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
}

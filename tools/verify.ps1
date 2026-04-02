<#
.SYNOPSIS
    Lokalna bramka jakości: build + unit tests + (opcjonalnie) E2E.

.PARAMETER SkipE2E
    Pomiń testy E2E (domyślnie uruchamiane).

.PARAMETER BaseUrl
    URL aplikacji dla testów E2E (domyślnie: http://localhost:5103).

.PARAMETER UsePublish
    Wymuś etap publish i uruchomienie aplikacji z opublikowanych plików.
    Domyślnie wyłączone dla stabilniejszego local verify.

.EXAMPLE
    .\tools\verify.ps1
    .\tools\verify.ps1 -SkipE2E
    .\tools\verify.ps1 -BaseUrl "http://localhost:5200"
#>
param(
    [switch]$SkipE2E,
    [switch]$UsePublish,
    [string]$BaseUrl = "http://localhost:5103"
)

$ErrorActionPreference = "Stop"
$root        = Split-Path $PSScriptRoot -Parent
$publishDir  = Join-Path (Join-Path $root "artifacts\verify") ("publish-" + (Get-Date -Format "yyyyMMddHHmmss"))
$artifactsE2E = Join-Path $root "artifacts\e2e"
$webProject  = Join-Path $root "GastroSpot.Web\GastroSpot.Web.csproj"
$sharedProject = Join-Path $root "GastroSpot.Shared\GastroSpot.Shared.csproj"
$infraProject = Join-Path $root "GastroSpot.Infrastructure\GastroSpot.Infrastructure.csproj"
$unitProject = Join-Path $root "tests\GastroSpot.Tests.Unit\GastroSpot.Tests.Unit.csproj"
$e2eProject  = Join-Path $root "tests\GastroSpot.Tests.E2E\GastroSpot.Tests.E2E.csproj"
$appProcess  = $null
$runFromPublish = $UsePublish.IsPresent

function Write-Step($msg)    { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)      { Write-Host "    OK: $msg" -ForegroundColor Green }
function Write-Fail($msg)    { Write-Host "    FAIL: $msg" -ForegroundColor Red; exit 1 }

function Invoke-ProjectBuild([string]$projectPath) {
    $result = dotnet build "$projectPath" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false 2>&1
    return @{ Output = $result; ExitCode = $LASTEXITCODE }
}

function Invoke-HardClean() {
    $paths = @(
        (Join-Path $root "GastroSpot.Web\bin"),
        (Join-Path $root "GastroSpot.Web\obj"),
        (Join-Path $root "GastroSpot.Shared\bin"),
        (Join-Path $root "GastroSpot.Shared\obj"),
        (Join-Path $root "GastroSpot.Infrastructure\bin"),
        (Join-Path $root "GastroSpot.Infrastructure\obj")
    )

    dotnet build-server shutdown | Out-Null
    foreach ($path in $paths) {
        if (Test-Path $path) {
            Remove-Item -Path $path -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

try {
    # ── 1. Build ──────────────────────────────────────────────────────
    Write-Step "Build: GastroSpot.Web"
    # Build explicitly in sequence to avoid intermittent project graph lock/race failures.
    $buildOut = @()
    $buildSucceeded = $true
    foreach ($project in @($sharedProject, $infraProject, $webProject)) {
        $buildResult = Invoke-ProjectBuild -projectPath $project
        $buildOut += $buildResult.Output
        if ($buildResult.ExitCode -ne 0) {
            $buildSucceeded = $false
            break
        }
    }
    if (-not $buildSucceeded) {
        Write-Host "    Build failed; running hard clean and retry..." -ForegroundColor Yellow
        Invoke-HardClean
        $buildOut = @()
        $buildSucceeded = $true
        foreach ($project in @($sharedProject, $infraProject, $webProject)) {
            $buildResult = Invoke-ProjectBuild -projectPath $project
            $buildOut += $buildResult.Output
            if ($buildResult.ExitCode -ne 0) {
                $buildSucceeded = $false
                break
            }
        }
    }
    if (-not $buildSucceeded) { $buildOut | Write-Host; Write-Fail "Build FAILED" }
    Write-Ok "Build succeeded"

    # ── 2. Unit Tests ─────────────────────────────────────────────────
    Write-Step "Unit Tests (xUnit)"
    $unitBinDebug = Join-Path $root "tests\GastroSpot.Tests.Unit\bin\Debug\net10.0"
    if (Test-Path $unitBinDebug) {
        Get-ChildItem -Path $unitBinDebug -Filter ".msCoverageSourceRootsMapping_*" -ErrorAction SilentlyContinue |
            Remove-Item -Force -ErrorAction SilentlyContinue
        Get-ChildItem -Path $unitBinDebug -Filter "CoverletSourceRootsMapping_*" -ErrorAction SilentlyContinue |
            Remove-Item -Force -ErrorAction SilentlyContinue
    }
    $unitOut = dotnet test "$unitProject" --nologo -q -p:CollectCoverage=false -maxCpuCount:1 -p:BuildInParallel=false 2>&1
    if ($LASTEXITCODE -ne 0) { $unitOut | Select-Object -Last 20 | Write-Host; Write-Fail "Unit tests FAILED" }
    $passed = ""
    $plMatch = ($unitOut | Select-String "zakończone powodzeniem:\s*(\d+)").Matches
    if ($plMatch.Count -gt 0) {
        $passed = $plMatch[0].Groups[1].Value
    }
    if ([string]::IsNullOrWhiteSpace($passed)) {
        $enMatch = ($unitOut | Select-String "Passed:\s*(\d+)").Matches
        if ($enMatch.Count -gt 0) {
            $passed = $enMatch[0].Groups[1].Value
        }
    }
    if ([string]::IsNullOrWhiteSpace($passed)) {
        $passed = "unknown"
    }
    Write-Ok "Unit tests: $passed passed"

    if ($SkipE2E) {
        Write-Host "`n✅ Verify OK (E2E skipped)" -ForegroundColor Green
        exit 0
    }

    if ($runFromPublish) {
        # Release transient locks from test/build workers before publish.
        dotnet build-server shutdown | Out-Null
        Start-Sleep -Seconds 2

        # ── 3. Publish App ────────────────────────────────────────────
        Write-Step "Publishing app to $publishDir"
        New-Item -ItemType Directory -Path $publishDir -Force | Out-Null
        $pubOut = $null
        $publishSucceeded = $false
        for ($attempt = 1; $attempt -le 3; $attempt++) {
            $pubOut = dotnet publish "$webProject" -c Release -o "$publishDir" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false 2>&1
            if ($LASTEXITCODE -eq 0) {
                $publishSucceeded = $true
                break
            }
            if ($attempt -lt 3) {
                Write-Host "    Publish retry $attempt/3 failed, retrying..." -ForegroundColor Yellow
                Start-Sleep -Seconds 2
            }
        }
        if (-not $publishSucceeded) {
            Write-Host "    Publish failed after retries; fallback to dotnet run --no-build." -ForegroundColor Yellow
            $runFromPublish = $false
        } else {
            Write-Ok "Published"
        }
    }
    else {
        Write-Step "Publishing app"
        Write-Host "    Skipped (default). Use -UsePublish to enable." -ForegroundColor DarkGray
    }

    # ── 4. Start App ──────────────────────────────────────────────────
    Write-Step "Starting app at $BaseUrl"
    $hostUrl = $BaseUrl -replace "localhost", "0.0.0.0"
    if ($runFromPublish) {
        $env:ASPNETCORE_URLS = $hostUrl
        $appProcess = Start-Process dotnet `
            -ArgumentList "GastroSpot.Web.dll" `
            -WorkingDirectory $publishDir `
            -PassThru -NoNewWindow
    }
    else {
        $appProcess = Start-Process dotnet `
            -ArgumentList "run", "--project", $webProject, "--no-build", "--no-launch-profile", "--urls", $hostUrl `
            -WorkingDirectory $root `
            -PassThru -NoNewWindow
    }

    $ready = $false
    $baseUri = [Uri]$BaseUrl
    $probeHost = if ($baseUri.Host -ieq "localhost") { "127.0.0.1" } else { $baseUri.Host }
    $probeBaseUrl = "$($baseUri.Scheme)://${probeHost}:$($baseUri.Port)"
    $port = if ($baseUri.IsDefaultPort) { if ($baseUri.Scheme -eq "https") { 443 } else { 80 } } else { $baseUri.Port }
    for ($i = 0; $i -lt 90; $i++) {
        Start-Sleep 1
        try {
            $r = Invoke-WebRequest "$probeBaseUrl/health" -TimeoutSec 2 -UseBasicParsing -EA SilentlyContinue
            if ($r.StatusCode -eq 200) { $ready = $true; break }
        } catch {}

        # Fallback: when health endpoint is temporarily unavailable, continue once TCP port is listening.
        try {
            $tcp = [System.Net.Sockets.TcpClient]::new()
            $connectTask = $tcp.ConnectAsync($probeHost, $port)
            if ($connectTask.Wait(500) -and $tcp.Connected) {
                $ready = $true
                $tcp.Close()
                break
            }
            $tcp.Close()
        } catch {}
    }
    if (-not $ready) { Write-Fail "App did not start within 90 s" }
    Write-Ok "App running (PID: $($appProcess.Id))"

    # ── 5. E2E Tests ──────────────────────────────────────────────────
    Write-Step "E2E Tests (Playwright)"
    New-Item -ItemType Directory -Force -Path $artifactsE2E | Out-Null
    $env:GASTROSPOT_BASE_URL   = $BaseUrl
    $env:GASTROSPOT_ARTIFACTS  = $artifactsE2E

    $e2eOut = dotnet test "$e2eProject" `
        --nologo --logger "console;verbosity=normal" -maxCpuCount:1 -p:BuildInParallel=false 2>&1

    if ($LASTEXITCODE -ne 0) {
        $e2eOut | Select-String "Failed|Error|Assert" | Select-Object -First 20 | Write-Host
        Write-Fail "E2E tests FAILED"
    }
    $e2ePassed = ""
    $e2ePlMatch = ($e2eOut | Select-String "zakończone powodzeniem:\s*(\d+)").Matches
    if ($e2ePlMatch.Count -gt 0) {
        $e2ePassed = $e2ePlMatch[0].Groups[1].Value
    }
    if ([string]::IsNullOrWhiteSpace($e2ePassed)) {
        $e2eEnMatch = ($e2eOut | Select-String "Passed:\s*(\d+)").Matches
        if ($e2eEnMatch.Count -gt 0) {
            $e2ePassed = $e2eEnMatch[0].Groups[1].Value
        }
    }
    if ([string]::IsNullOrWhiteSpace($e2ePassed)) {
        $e2ePassed = "unknown"
    }
    Write-Ok "E2E tests: $e2ePassed passed"

    $videoCount = (Get-ChildItem $artifactsE2E -Filter "*.webm" -Recurse -EA SilentlyContinue).Count
    Write-Host "    Videos: $videoCount in $artifactsE2E" -ForegroundColor DarkGray

    Write-Host "`n✅ All checks PASSED" -ForegroundColor Green

} finally {
    if ($null -ne $appProcess -and -not $appProcess.HasExited) {
        Write-Step "Stopping app (PID: $($appProcess.Id))"
        Stop-Process -Id $appProcess.Id -Force -ErrorAction SilentlyContinue
    }
}

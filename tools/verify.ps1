<#
.SYNOPSIS
    Lokalna bramka jakości: build + unit tests + (opcjonalnie) E2E.

.PARAMETER SkipE2E
    Pomiń testy E2E (domyślnie uruchamiane).

.PARAMETER BaseUrl
    URL aplikacji dla testów E2E (domyślnie: http://localhost:5103/app).

.PARAMETER UsePublish
    Wymuś etap publish i uruchomienie aplikacji z opublikowanych plików.
    Domyślnie wyłączone dla stabilniejszego local verify.

.PARAMETER E2EFilter
    Opcjonalny filtr testów E2E przekazywany do dotnet test.

.EXAMPLE
    .\tools\verify.ps1
    .\tools\verify.ps1 -SkipE2E
    .\tools\verify.ps1 -BaseUrl "http://localhost:5200"
#>
param(
    [switch]$SkipE2E,
    [switch]$UsePublish,
    [string]$BaseUrl = "http://localhost:5103/app",
    [string]$E2EFilter = ""
)

$ErrorActionPreference = "Stop"
$root        = Split-Path $PSScriptRoot -Parent
$publishDir  = Join-Path (Join-Path $root "artifacts\verify") ("publish-" + (Get-Date -Format "yyyyMMddHHmmss"))
$artifactsE2E = Join-Path $root "artifacts\e2e"
$webProject  = Join-Path $root "GastroSpot.Web\GastroSpot.Web.csproj"
$sharedProject = Join-Path $root "GastroSpot.Shared\GastroSpot.Shared.csproj"
$infraProject = Join-Path $root "GastroSpot.Infrastructure\GastroSpot.Infrastructure.csproj"
$unitProject = Join-Path $root "tests\GastroSpot.Tests.Unit\GastroSpot.Tests.Unit.csproj"
$integrationProject = Join-Path $root "tests\GastroSpot.Tests.Integration\GastroSpot.Tests.Integration.csproj"
$e2eProject  = Join-Path $root "tests\GastroSpot.Tests.E2E\GastroSpot.Tests.E2E.csproj"
$appProcess  = $null
$runFromPublish = $UsePublish.IsPresent

function Write-Step($msg)    { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Ok($msg)      { Write-Host "    OK: $msg" -ForegroundColor Green }
function Write-Fail($msg)    { Write-Host "    FAIL: $msg" -ForegroundColor Red; exit 1 }

function Invoke-ProjectBuild([string]$projectPath) {
    # Keep minimal verbosity instead of -q: with the current .NET 10 SDK, -q can
    # intermittently abort GenerateTargetFrameworkMonikerAttribute during a clean build.
    $result = dotnet build "$projectPath" --nologo -v:minimal -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false 2>&1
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

    # Give MSBuild/Defender time to release handles before recreating obj/bin.
    # Without this pause the first retry can fail in GenerateTargetFrameworkMonikerAttribute
    # even though the same project builds successfully a moment later.
    Start-Sleep -Seconds 5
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
    $unitOut = dotnet test "$unitProject" --nologo -v:minimal -p:CollectCoverage=false -maxCpuCount:1 -p:BuildInParallel=false 2>&1
    if ($LASTEXITCODE -ne 0) { $unitOut | Select-Object -Last 20 | Write-Host; Write-Fail "Unit tests FAILED" }
    $passed = ""
    $unitText = $unitOut -join "`n"
    $plMatch = [regex]::Match($unitText, '(?m)(?<!nie)powodzenie:\s*([0-9]+)')
    if ($plMatch.Success) { $passed = $plMatch.Groups[1].Value }
    if ([string]::IsNullOrWhiteSpace($passed)) {
        $enMatch = [regex]::Match($unitText, '(?m)Passed:\s*([0-9]+)')
        if ($enMatch.Success) { $passed = $enMatch.Groups[1].Value }
    }
    if ([string]::IsNullOrWhiteSpace($passed)) {
        $passed = "unknown"
    }
    Write-Ok "Unit tests: $passed passed"

    # ── 2b. Integration Tests ────────────────────────────────────────
    Write-Step "Integration Tests (xUnit)"
    $integrationOut = dotnet test "$integrationProject" --nologo -v:minimal -p:CollectCoverage=false -maxCpuCount:1 -p:BuildInParallel=false 2>&1
    if ($LASTEXITCODE -ne 0) { $integrationOut | Select-Object -Last 20 | Write-Host; Write-Fail "Integration tests FAILED" }
    $integrationPassed = ""
    $integrationText = $integrationOut -join "`n"
    $integrationPlMatch = [regex]::Match($integrationText, '(?m)(?<!nie)powodzenie:\s*([0-9]+)')
    if ($integrationPlMatch.Success) { $integrationPassed = $integrationPlMatch.Groups[1].Value }
    if ([string]::IsNullOrWhiteSpace($integrationPassed)) {
        $integrationEnMatch = [regex]::Match($integrationText, '(?m)Passed:\s*([0-9]+)')
        if ($integrationEnMatch.Success) { $integrationPassed = $integrationEnMatch.Groups[1].Value }
    }
    if ([string]::IsNullOrWhiteSpace($integrationPassed)) { $integrationPassed = "unknown" }
    Write-Ok "Integration tests: $integrationPassed passed"

    if ($SkipE2E) {
        Write-Host "`nVerify OK (E2E skipped)" -ForegroundColor Green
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
            # Avoid the SDK's intermittent quiet-mode publish failure on this
            # solution; use the same serialized settings as the verified manual
            # publish path and keep node reuse disabled.
            $pubOut = dotnet publish "$webProject" -c Release -o "$publishDir" --nologo -v:minimal -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false 2>&1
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
            Write-Host '    Publish failed after retries; fallback to dotnet run without rebuild.' -ForegroundColor Yellow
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
    $sqliteTestDb = Join-Path ([System.IO.Path]::GetTempPath()) ("gastrospot-e2e-{0}.db" -f $PID)
    $env:GASTROSPOT_SQLITE_PATH = $sqliteTestDb
    # Keep the freshly-created local database and the E2E credentials aligned.
    # This is deliberately limited to the non-production verification process.
    if ($env:ASPNETCORE_ENVIRONMENT -ne "Production") {
        if ([string]::IsNullOrWhiteSpace($env:GASTROSPOT_E2E_ADMIN_PASSWORD)) {
            $env:GASTROSPOT_E2E_ADMIN_PASSWORD = "Admin@1234"
        }
        $env:Seed__AdminPassword = $env:GASTROSPOT_E2E_ADMIN_PASSWORD
    }
    $baseUri = [Uri]$BaseUrl
    $bindHost = if ($baseUri.Host -ieq "localhost") { "0.0.0.0" } else { $baseUri.Host }
    $bindPort = if ($baseUri.IsDefaultPort) { if ($baseUri.Scheme -eq "https") { 443 } else { 80 } } else { $baseUri.Port }
    $hostUrl = "{0}://{1}:{2}" -f $baseUri.Scheme, $bindHost, $bindPort
    New-Item -ItemType Directory -Force -Path $artifactsE2E | Out-Null
    $appStdout = Join-Path $artifactsE2E "local-app.stdout.log"
    $appStderr = Join-Path $artifactsE2E "local-app.stderr.log"
    if ($runFromPublish) {
        $env:ASPNETCORE_URLS = $hostUrl
        $appProcess = Start-Process dotnet `
            -ArgumentList "GastroSpot.Web.dll" `
            -WorkingDirectory $publishDir `
            -RedirectStandardOutput $appStdout `
            -RedirectStandardError $appStderr `
            -PassThru -NoNewWindow
    }
    else {
        $appProcess = Start-Process dotnet `
            -ArgumentList "run", "--project", $webProject, "--no-build", "--no-launch-profile", "--urls", $hostUrl `
            -WorkingDirectory $root `
            -RedirectStandardOutput $appStdout `
            -RedirectStandardError $appStderr `
            -PassThru -NoNewWindow
    }

    $ready = $false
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

    $e2eArgs = @(
        "$e2eProject", "--nologo", "--logger", "console;verbosity=normal",
        "-maxCpuCount:1", "-p:BuildInParallel=false"
    )
    if (-not [string]::IsNullOrWhiteSpace($E2EFilter)) {
        $e2eArgs += @("--filter", $E2EFilter)
    }
    $e2eArgs += @("--", "NUnit.NumberOfTestWorkers=1")
    $e2eOut = dotnet test @e2eArgs 2>&1

    if ($LASTEXITCODE -ne 0) {
        $e2eOut | Select-String "Failed|Error|Assert" | Select-Object -First 20 | Write-Host
        Write-Fail "E2E tests FAILED"
    }
    $e2ePassed = ""
    $e2eText = $e2eOut -join "`n"
    $e2ePlMatch = [regex]::Match($e2eText, '(?m)(?<!nie)powodzenie:\s*([0-9]+)')
    if ($e2ePlMatch.Success) { $e2ePassed = $e2ePlMatch.Groups[1].Value }
    if ([string]::IsNullOrWhiteSpace($e2ePassed)) {
        $e2eEnMatch = [regex]::Match($e2eText, '(?m)Passed:\s*([0-9]+)')
        if ($e2eEnMatch.Success) { $e2ePassed = $e2eEnMatch.Groups[1].Value }
    }
    if ([string]::IsNullOrWhiteSpace($e2ePassed)) {
        # Some .NET SDK/NUnit combinations emit a localized summary that does
        # not contain the usual `Passed: N` token. The process exit code above
        # is still authoritative; use the discovered test list for a useful
        # deterministic count in that case.
        $listedTests = dotnet test "$e2eProject" --list-tests --no-build --nologo 2>&1
        $e2ePassed = @($listedTests | Where-Object { $_.ToString() -match '^\s{4}\S' }).Count
        if ($e2ePassed -eq 0) { $e2ePassed = "unknown" }
    }
    Write-Ok ("E2E tests completed ({0} passed)" -f $e2ePassed)
    Write-Host 'All checks PASSED' -ForegroundColor Green

} finally {
    if ($null -ne $appProcess -and -not $appProcess.HasExited) {
        Write-Step ('Stopping app (PID: {0})' -f $appProcess.Id)
        Stop-Process -Id $appProcess.Id -Force -ErrorAction SilentlyContinue
    }
    if (-not [string]::IsNullOrWhiteSpace($sqliteTestDb)) {
        Remove-Item -LiteralPath $sqliteTestDb -Force -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath "$sqliteTestDb-shm" -Force -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath "$sqliteTestDb-wal" -Force -ErrorAction SilentlyContinue
    }
    Remove-Item Env:GASTROSPOT_SQLITE_PATH -ErrorAction SilentlyContinue
}

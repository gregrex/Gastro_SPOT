# Test Runner Script for GASTRO-SPOT
# Starts the app, runs all tests, and reports results.
# Usage: .\scripts\test_all.ps1

param(
    [string]$BaseUrl = "http://localhost:5103",
    [switch]$SkipE2E,
    [switch]$SkipUnit
)

$ErrorActionPreference = "Stop"
$PSNativeCommandUseErrorActionPreference = $false
$root = Split-Path $PSScriptRoot -Parent
$publishDir = Join-Path $root "publish"
$appProcess = $null
$appAlreadyRunning = $false

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Success($msg) { Write-Host "    OK: $msg" -ForegroundColor Green }
function Write-Fail($msg) { Write-Host "    FAIL: $msg" -ForegroundColor Red }
function Get-PassedCount([object[]]$resultLines) {
    $patterns = @(
        "niepowodzenie:\s+\d+,\s+powodzenie:\s+(\d+)",
        "powodzenie:\s+(\d+)",
        "zako.*powodzeniem:\s+(\d+)",
        "pomy.*nie:\s+(\d+)",
        "Passed:\s+(\d+)"
    )

    foreach ($pattern in $patterns) {
        $match = $resultLines | Select-String $pattern | Select-Object -First 1
        if ($null -ne $match -and $match.Matches.Count -gt 0) {
            return $match.Matches[0].Groups[1].Value
        }
    }

    return "unknown"
}

try {
    # ── Unit Tests ──────────────────────────────────────────────────
    if (-not $SkipUnit) {
        Write-Step "Running unit tests..."
        $unitResult = dotnet test "$root\tests\GastroSpot.Tests.Unit\" -c Release --no-restore --logger "console;verbosity=minimal" 2>&1
        if ($LASTEXITCODE -eq 0) {
            $passed = Get-PassedCount $unitResult
            Write-Success "Unit tests: $passed passed"
        } else {
            Write-Fail "Unit tests FAILED"
            $unitResult | Select-Object -Last 20 | Write-Host
            exit 1
        }
    }

    # ── Start App ───────────────────────────────────────────────────
    if (-not $SkipE2E) {
        Write-Step "Starting GASTRO-SPOT app at $BaseUrl..."
        $listenUrl = $BaseUrl -replace "localhost", "0.0.0.0"
        $healthCheckUrl = $BaseUrl -replace "localhost", "127.0.0.1"

        # Check if already running
        try {
            $response = Invoke-WebRequest "$healthCheckUrl/health" -TimeoutSec 3 -UseBasicParsing -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                Write-Host "    App already running at $BaseUrl" -ForegroundColor Yellow
                $appAlreadyRunning = $true
            }
        } catch {
            $appAlreadyRunning = $false
        }

        if (-not $appAlreadyRunning) {
            Write-Step "Publishing app first..."
            $publishResult = dotnet publish "$root\GastroSpot.Web\" -c Release -o "$publishDir" --nologo --verbosity minimal 2>&1
            if ($LASTEXITCODE -ne 0) {
                Write-Fail "App publish FAILED"
                $publishResult | Select-Object -Last 30 | Write-Host
                exit 1
            }

            $env:ASPNETCORE_ENVIRONMENT = "Testing"
            $env:ASPNETCORE_URLS = $listenUrl
            $appProcess = Start-Process dotnet -ArgumentList "GastroSpot.Web.dll" -WorkingDirectory $publishDir -PassThru -NoNewWindow

            # Wait for app to be ready
            $ready = $false
            for ($i = 0; $i -lt 30; $i++) {
                Start-Sleep 1
                try {
                    $r = Invoke-WebRequest "$healthCheckUrl/health" -TimeoutSec 2 -UseBasicParsing -ErrorAction SilentlyContinue
                    if ($r.StatusCode -eq 200) { $ready = $true; break }
                } catch {}
            }

            if (-not $ready) {
                Write-Fail "App failed to start within 30 seconds"
                exit 1
            }
            Write-Success "App started (PID: $($appProcess.Id))"
        }

        # ── E2E Tests ───────────────────────────────────────────────
        Write-Step "Running E2E tests (video recording enabled)..."
        $env:GASTROSPOT_BASE_URL = $BaseUrl
        $e2eBuildResult = dotnet build "$root\tests\GastroSpot.Tests.E2E\" -c Release --nologo 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-Fail "E2E build FAILED"
            $e2eBuildResult | Select-Object -Last 30 | Write-Host
            exit 1
        }

        $e2eResult = dotnet test "$root\tests\GastroSpot.Tests.E2E\" -c Release --no-build --logger "console;verbosity=normal" 2>&1
        if ($LASTEXITCODE -eq 0) {
            $passed = Get-PassedCount $e2eResult
            Write-Success "E2E tests: $passed passed"
            $videoDir = "$root\tests\GastroSpot.Tests.E2E\bin\Debug\net10.0\videos"
            if (Test-Path $videoDir) {
                $videoCount = (Get-ChildItem $videoDir -Filter "*.webm").Count
                Write-Host "    Videos recorded: $videoCount (in $videoDir)" -ForegroundColor DarkGray
            }
        } else {
            Write-Fail "E2E tests FAILED"
            $e2eResult | Select-String "Niepowodzenie|Error|Assert" | Select-Object -First 20 | Write-Host
            exit 1
        }
    }

    Write-Host "`n✅ All tests passed!" -ForegroundColor Green

} finally {
    if ($null -ne $appProcess -and -not $appProcess.HasExited) {
        Write-Step "Stopping app (PID: $($appProcess.Id))..."
        Stop-Process -Id $appProcess.Id -Force
    }
}

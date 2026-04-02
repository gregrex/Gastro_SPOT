# Test Runner Script for GASTRO-SPOT
# Starts the app, runs all tests, and reports results.
# Usage: .\scripts\test_all.ps1

param(
    [string]$BaseUrl = "http://localhost:5103",
    [switch]$SkipE2E,
    [switch]$SkipUnit
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$publishDir = Join-Path $root "publish"
$appProcess = $null

function Write-Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Write-Success($msg) { Write-Host "    OK: $msg" -ForegroundColor Green }
function Write-Fail($msg) { Write-Host "    FAIL: $msg" -ForegroundColor Red }

try {
    # ── Unit Tests ──────────────────────────────────────────────────
    if (-not $SkipUnit) {
        Write-Step "Running unit tests..."
        $unitResult = dotnet test "$root\tests\GastroSpot.Tests.Unit\" --logger "console;verbosity=minimal" 2>&1
        if ($LASTEXITCODE -eq 0) {
            $passed = ($unitResult | Select-String "powodzenie:\s+(\d+)").Matches[0].Groups[1].Value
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

        # Check if already running
        try {
            $response = Invoke-WebRequest "$BaseUrl/health" -TimeoutSec 3 -UseBasicParsing -ErrorAction SilentlyContinue
            if ($response.StatusCode -eq 200) {
                Write-Host "    App already running at $BaseUrl" -ForegroundColor Yellow
                $appAlreadyRunning = $true
            }
        } catch {
            $appAlreadyRunning = $false
        }

        if (-not $appAlreadyRunning) {
            if (-not (Test-Path "$publishDir\GastroSpot.Web.dll")) {
                Write-Step "Publishing app first..."
                dotnet publish "$root\GastroSpot.Web\" -c Release -o "$publishDir" --nologo -q
            }

            $env:ASPNETCORE_URLS = $BaseUrl -replace "localhost", "0.0.0.0"
            $appProcess = Start-Process dotnet -ArgumentList "GastroSpot.Web.dll" -WorkingDirectory $publishDir -PassThru -NoNewWindow

            # Wait for app to be ready
            $ready = $false
            for ($i = 0; $i -lt 30; $i++) {
                Start-Sleep 1
                try {
                    $r = Invoke-WebRequest "$BaseUrl/health" -TimeoutSec 2 -UseBasicParsing -ErrorAction SilentlyContinue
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
        $e2eResult = dotnet test "$root\tests\GastroSpot.Tests.E2E\" --logger "console;verbosity=normal" 2>&1
        if ($LASTEXITCODE -eq 0) {
            $passed = ($e2eResult | Select-String "pomy.lnie:\s+(\d+)").Matches[0].Groups[1].Value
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

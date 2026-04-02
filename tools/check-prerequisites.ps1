<#
.SYNOPSIS
    Sprawdza wymagania środowiskowe do uruchomienia GASTRO-SPOT.
    Weryfikuje wersje narzędzi, porty i konfigurację.

.PARAMETER Docker
    Sprawdź też wymagania do uruchomienia przez Docker.

.EXAMPLE
    .\tools\check-prerequisites.ps1
    .\tools\check-prerequisites.ps1 -Docker
#>
param(
    [switch]$Docker
)

$ok     = $true
$errors = @()

function Write-Header($msg) { Write-Host "`n─── $msg ───────────────────────────" -ForegroundColor DarkCyan }
function Pass($label, $detail = "") {
    $d = if ($detail) { " ($detail)" } else { "" }
    Write-Host "  ✅  $label$d" -ForegroundColor Green
}
function Fail($label, $hint = "") {
    Write-Host "  ❌  $label" -ForegroundColor Red
    if ($hint) { Write-Host "      → $hint" -ForegroundColor Yellow }
    $script:ok = $false
    $script:errors += $label
}
function Warn($label, $hint = "") {
    Write-Host "  ⚠️   $label" -ForegroundColor Yellow
    if ($hint) { Write-Host "      → $hint" -ForegroundColor DarkYellow }
}

Write-Host "`n🔍  GASTRO-SPOT — Prerequisites Check" -ForegroundColor Cyan

# ── .NET SDK ──────────────────────────────────────────────────────────────
Write-Header ".NET SDK"
try {
    $dotnetVer = (dotnet --version 2>&1).Trim()
    if ($LASTEXITCODE -ne 0) { throw }
    $major = [int]($dotnetVer -split '\.')[0]
    if ($major -ge 10) {
        Pass ".NET SDK $dotnetVer"
    } elseif ($major -ge 8) {
        Warn ".NET SDK $dotnetVer (project targets .NET 10 — may fail)" "Install .NET 10 SDK: https://dotnet.microsoft.com/download"
    } else {
        Fail ".NET SDK $dotnetVer — minimum required: 10.0" "Install .NET 10 SDK: https://dotnet.microsoft.com/download"
    }
} catch {
    Fail ".NET SDK not found" "Install from: https://dotnet.microsoft.com/download"
}

# ── .NET Workloads ─────────────────────────────────────────────────────────
Write-Header "global.json / SDK pinning"
$globalJson = Join-Path (Split-Path $PSScriptRoot -Parent) "global.json"
if (Test-Path $globalJson) {
    $pinned = (Get-Content $globalJson -Raw | ConvertFrom-Json).sdk.version
    Pass "global.json pins SDK $pinned"
} else {
    Warn "No global.json — any compatible .NET SDK will be used"
}

# ── Environment / Config ──────────────────────────────────────────────────
Write-Header "Configuration files"
$root    = Split-Path $PSScriptRoot -Parent
$envFile = Join-Path $root ".env"
$envEx   = Join-Path $root ".env.example"

if (Test-Path $envFile) {
    Pass ".env exists"
} elseif (Test-Path $envEx) {
    Warn ".env not found (Docker mode uses .env)" "Run: Copy-Item .env.example .env"
} else {
    Fail ".env.example missing — repository may be corrupt"
}

# ── Port 5103 (local web) ─────────────────────────────────────────────────
Write-Header "Local port 5103"
$portUsed = netstat -ano 2>$null | Select-String ":5103\s" | Select-Object -First 1
if ($portUsed) {
    $pid = ($portUsed -split '\s+')[-1]
    Warn "Port 5103 already in use (PID $pid)" "Kill with: Stop-Process -Id $pid  or change port in launchSettings.json"
} else {
    Pass "Port 5103 is free"
}

# ── Git (optional) ────────────────────────────────────────────────────────
Write-Header "Optional tools"
try {
    $gitVer = (git --version 2>&1).Trim()
    if ($LASTEXITCODE -eq 0) { Pass "Git: $gitVer" } else { throw }
} catch {
    Warn "git not found (optional, not required to run)"
}

# ── Docker (only if -Docker flag) ─────────────────────────────────────────
if ($Docker) {
    Write-Header "Docker (required for docker startup)"
    try {
        $dv = docker version --format "{{.Server.Version}}" 2>&1
        if ($LASTEXITCODE -ne 0) { throw "Docker daemon not running" }
        Pass "Docker Engine $dv"
    } catch {
        Fail "Docker not running or not installed" "Start Docker Desktop or install from https://docs.docker.com/get-docker/"
    }
    try {
        $cv = (docker compose version 2>&1) -replace 'Docker Compose version ',''
        if ($LASTEXITCODE -ne 0) { throw }
        Pass "Docker Compose $cv"
    } catch {
        Fail "Docker Compose not found" "Included with Docker Desktop >= 24. Otherwise: https://docs.docker.com/compose/install/"
    }

    # Check ports 80, 443, 8080
    foreach ($p in @(80, 443, 8080)) {
        $used = netstat -ano 2>$null | Select-String ":$p\s" | Select-Object -First 1
        if ($used) {
            $pid2 = ($used -split '\s+')[-1]
            Warn "Port $p in use (PID $pid2)" "Adjust CADDY_PORT / WEB_PORT in .env"
        } else {
            Pass "Port $p is free"
        }
    }
}

# ── Summary ───────────────────────────────────────────────────────────────
Write-Host ""
if ($ok) {
    Write-Host "✅  All checks passed — ready to run GASTRO-SPOT!" -ForegroundColor Green
    exit 0
} else {
    Write-Host "❌  $($errors.Count) issue(s) found:" -ForegroundColor Red
    $errors | ForEach-Object { Write-Host "    • $_" -ForegroundColor Red }
    Write-Host "`nFix the issues above, then re-run this script." -ForegroundColor Yellow
    exit 1
}

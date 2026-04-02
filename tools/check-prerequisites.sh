#!/usr/bin/env bash
# check-prerequisites.sh — Sprawdza wymagania środowiskowe GASTRO-SPOT
# Usage: ./tools/check-prerequisites.sh [--docker]

DOCKER=false
for arg in "$@"; do [[ "$arg" == "--docker" ]] && DOCKER=true; done

ok=true
errors=()

green()  { echo -e "  ✅  $*"; }
red()    { echo -e "  ❌  $*"; ok=false; errors+=("$*"); }
yellow() { echo -e "  ⚠️   $*"; }
header() { echo -e "\n─── $* ───────────────────────────"; }

echo -e "\n🔍  GASTRO-SPOT — Prerequisites Check"

# ── .NET SDK ──────────────────────────────────────────────────────────────
header ".NET SDK"
if command -v dotnet &>/dev/null; then
    ver=$(dotnet --version 2>&1 | tr -d '[:space:]')
    major=$(echo "$ver" | cut -d. -f1)
    if [[ "$major" -ge 10 ]]; then
        green ".NET SDK $ver"
    elif [[ "$major" -ge 8 ]]; then
        yellow ".NET SDK $ver — project targets .NET 10, may fail → https://dotnet.microsoft.com/download"
    else
        red ".NET SDK $ver — minimum required: 10.0 → https://dotnet.microsoft.com/download"
    fi
else
    red ".NET SDK not found → https://dotnet.microsoft.com/download"
fi

# ── global.json ───────────────────────────────────────────────────────────
header "global.json / SDK pinning"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
if [[ -f "$ROOT/global.json" ]]; then
    pinned=$(python3 -c "import json;d=json.load(open('$ROOT/global.json'));print(d['sdk']['version'])" 2>/dev/null || echo "?")
    green "global.json pins SDK $pinned"
else
    yellow "No global.json — any compatible .NET SDK will be used"
fi

# ── .env ─────────────────────────────────────────────────────────────────
header "Configuration files"
if [[ -f "$ROOT/.env" ]]; then
    green ".env exists"
elif [[ -f "$ROOT/.env.example" ]]; then
    yellow ".env not found → cp .env.example .env"
else
    red ".env.example missing — repository may be corrupt"
fi

# ── Port 5103 ────────────────────────────────────────────────────────────
header "Local port 5103"
if lsof -iTCP:5103 -sTCP:LISTEN &>/dev/null 2>&1; then
    pid=$(lsof -iTCP:5103 -sTCP:LISTEN -t 2>/dev/null | head -1)
    yellow "Port 5103 in use (PID $pid) → kill $pid or change port in launchSettings.json"
else
    green "Port 5103 is free"
fi

# ── Git ──────────────────────────────────────────────────────────────────
header "Optional tools"
if command -v git &>/dev/null; then
    green "Git: $(git --version)"
else
    yellow "git not found (optional)"
fi

# ── Docker ───────────────────────────────────────────────────────────────
if [[ "$DOCKER" == "true" ]]; then
    header "Docker (required for docker startup)"
    if docker version &>/dev/null; then
        dv=$(docker version --format "{{.Server.Version}}" 2>/dev/null)
        green "Docker Engine $dv"
    else
        red "Docker not running → https://docs.docker.com/get-docker/"
    fi
    if docker compose version &>/dev/null; then
        cv=$(docker compose version 2>/dev/null | sed 's/Docker Compose version //')
        green "Docker Compose $cv"
    else
        red "Docker Compose not found → https://docs.docker.com/compose/install/"
    fi
    for p in 80 443 8080; do
        if lsof -iTCP:$p -sTCP:LISTEN &>/dev/null 2>&1; then
            pid=$(lsof -iTCP:$p -sTCP:LISTEN -t 2>/dev/null | head -1)
            yellow "Port $p in use (PID $pid) → adjust CADDY_PORT / WEB_PORT in .env"
        else
            green "Port $p is free"
        fi
    done
fi

# ── Summary ──────────────────────────────────────────────────────────────
echo ""
if [[ "$ok" == "true" ]]; then
    echo -e "✅  All checks passed — ready to run GASTRO-SPOT!"
    exit 0
else
    echo -e "❌  ${#errors[@]} issue(s) found:"
    for e in "${errors[@]}"; do echo "    • $e"; done
    echo -e "\nFix the issues above, then re-run this script."
    exit 1
fi

#!/usr/bin/env bash
# run-local.sh — Uruchamia GASTRO-SPOT lokalnie (bez Dockera)
# Usage: ./tools/run-local.sh [--watch] [--port PORT] [--skip-prereqs]

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
WATCH=false
PORT=5103
SKIP_PREREQS=false

while [[ $# -gt 0 ]]; do
    case "$1" in
        --watch)         WATCH=true ;;
        --port)          PORT="$2"; shift ;;
        --skip-prereqs)  SKIP_PREREQS=true ;;
    esac
    shift
done

echo -e "\n🚀  GASTRO-SPOT — Local Startup"

# ── Prereqs ───────────────────────────────────────────────────────────────
if [[ "$SKIP_PREREQS" == "false" ]]; then
    echo -e "\n==> Checking prerequisites"
    bash "$ROOT/tools/check-prerequisites.sh"
    if [[ $? -ne 0 ]]; then
        echo -e "\n❌ Prerequisites check failed. Fix issues above and retry."
        exit 1
    fi
fi

# ── DB info ───────────────────────────────────────────────────────────────
DB_PATH="${TMPDIR:-/tmp}/gastrospot-dev.db"
echo -e "\n==> Database"
if [[ -f "$DB_PATH" ]]; then
    echo "    ✅ SQLite DB exists: $DB_PATH"
    echo "    ℹ️  Data PERSISTS between restarts. Use tools/db-reset.sh to wipe."
else
    echo "    ℹ️  SQLite DB will be created at: $DB_PATH"
    echo "    ℹ️  Migrations and seed data run automatically on first start."
fi

# ── Start ─────────────────────────────────────────────────────────────────
echo -e "\n==> Starting GastroSpot.Web"
echo    "    URL: http://localhost:$PORT"
echo    "    Press Ctrl+C to stop"
echo ""

export ASPNETCORE_URLS="http://localhost:$PORT"
cd "$ROOT/GastroSpot.Web"

if [[ "$WATCH" == "true" ]]; then
    echo "    Mode: dotnet watch (hot-reload enabled)"
    dotnet watch run
else
    dotnet run
fi

#!/usr/bin/env bash
# stop-local.sh — Zatrzymuje lokalną instancję GASTRO-SPOT
# Usage: ./tools/stop-local.sh [PORT]

PORT="${1:-5103}"
echo -e "\n🛑  Stopping GASTRO-SPOT local (port $PORT)"

pid=$(lsof -iTCP:$PORT -sTCP:LISTEN -t 2>/dev/null | head -1)
if [[ -z "$pid" ]]; then
    echo "  ℹ️  No process on port $PORT — already stopped?"
    exit 0
fi

proc=$(ps -p "$pid" -o comm= 2>/dev/null)
echo "  Stopping PID $pid ($proc)..."
kill "$pid" 2>/dev/null && echo "  ✅ Stopped" || { kill -9 "$pid" 2>/dev/null && echo "  ✅ Force-stopped"; }

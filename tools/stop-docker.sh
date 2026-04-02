#!/usr/bin/env bash
# stop-docker.sh — Zatrzymuje kontenery Docker GASTRO-SPOT
# Usage: ./tools/stop-docker.sh [--volumes]

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VOLUMES=false
[[ "$1" == "--volumes" ]] && VOLUMES=true

echo -e "\n🛑  Stopping GASTRO-SPOT Docker containers"
cd "$ROOT"

if [[ "$VOLUMES" == "true" ]]; then
    echo "  ⚠️  Removing volumes too (database will be wiped)!"
    docker compose down -v
else
    docker compose down
fi

[[ $? -eq 0 ]] && echo "  ✅ Containers stopped" || { echo "  ❌ Failed"; exit 1; }

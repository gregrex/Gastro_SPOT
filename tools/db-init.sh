#!/usr/bin/env bash
# db-init.sh — Inicjalizuje bazę danych GASTRO-SPOT
# Usage: ./tools/db-init.sh [--docker]

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DOCKER=false
[[ "$1" == "--docker" ]] && DOCKER=true

echo -e "\n🗄️  GASTRO-SPOT — Database Init"

if [[ "$DOCKER" == "true" ]]; then
    echo -e "\n==> Starting DB container"
    cd "$ROOT"
    docker compose up db -d || { echo "❌ Could not start db container"; exit 1; }

    echo -e "\n==> Waiting for PostgreSQL"
    for i in $(seq 1 30); do
        sleep 2
        health=$(docker compose ps db --format "{{.Health}}" 2>/dev/null || echo "")
        [[ "$health" == "healthy" ]] && echo "    ✅ PostgreSQL healthy" && break
        [[ $((i % 5)) -eq 0 ]] && echo "    waiting... $((i*2))s"
        [[ $i -eq 30 ]] && echo "❌ PostgreSQL not healthy after 60s" && exit 1
    done

    echo -e "\n==> Starting web (applies migrations + seed on startup)"
    docker compose up web -d
    sleep 5
    echo "    ✅ Done (check: docker compose logs web)"

else
    DB_PATH="${TMPDIR:-/tmp}/gastrospot-dev.db"
    echo -e "\n==> Local SQLite database"
    if [[ -f "$DB_PATH" ]]; then
        echo "    ✅ DB already exists: $DB_PATH"
        echo "    ℹ️  To reset: ./tools/db-reset.sh"
    else
        echo "    ℹ️  DB will be created at: $DB_PATH"
        echo "    ℹ️  Migrations and seed run automatically on first app start."
        echo "    ℹ️  Run: ./tools/run-local.sh"
    fi
fi

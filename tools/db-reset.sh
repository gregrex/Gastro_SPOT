#!/usr/bin/env bash
# db-reset.sh — Resetuje bazę danych GASTRO-SPOT
# UWAGA: usuwa WSZYSTKIE dane!
# Usage: ./tools/db-reset.sh [--docker] [--force]

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DOCKER=false
FORCE=false

while [[ $# -gt 0 ]]; do
    case "$1" in
        --docker)  DOCKER=true ;;
        --force)   FORCE=true ;;
    esac
    shift
done

echo -e "\n⚠️  GASTRO-SPOT — Database Reset"

if [[ "$FORCE" == "false" ]]; then
    read -p "This will DELETE ALL DATA. Type 'yes' to confirm: " confirm
    [[ "$confirm" != "yes" ]] && echo "Aborted." && exit 0
fi

if [[ "$DOCKER" == "true" ]]; then
    echo -e "\n==> Stopping containers and removing DB volume"
    cd "$ROOT"
    docker compose down -v
    [[ $? -ne 0 ]] && echo "❌ docker compose down -v failed" && exit 1
    echo "    ✅ DB volume removed"
    echo ""
    echo "  Next step: ./tools/run-docker.sh (migrations will reapply)"
else
    DB_PATH="${TMPDIR:-/tmp}/gastrospot-dev.db"
    echo -e "\n==> Removing SQLite database"
    if [[ -f "$DB_PATH" ]]; then
        rm -f "$DB_PATH" "$DB_PATH-wal" "$DB_PATH-shm"
        echo "    ✅ Deleted: $DB_PATH"
    else
        echo "    ℹ️  DB not found at $DB_PATH — nothing to delete"
    fi
    echo ""
    echo "  Next step: ./tools/run-local.sh (migrations will reapply on startup)"
fi

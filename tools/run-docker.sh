#!/usr/bin/env bash
# run-docker.sh — Uruchamia GASTRO-SPOT przez Docker Compose
# Usage: ./tools/run-docker.sh [--build] [--skip-prereqs]

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BUILD=false
SKIP_PREREQS=false

while [[ $# -gt 0 ]]; do
    case "$1" in
        --build)         BUILD=true ;;
        --skip-prereqs)  SKIP_PREREQS=true ;;
    esac
    shift
done

echo -e "\n🐳  GASTRO-SPOT — Docker Startup"

# ── Prereqs ───────────────────────────────────────────────────────────────
if [[ "$SKIP_PREREQS" == "false" ]]; then
    echo -e "\n==> Checking prerequisites"
    bash "$ROOT/tools/check-prerequisites.sh" --docker
    if [[ $? -ne 0 ]]; then
        echo -e "\n❌ Prerequisites check failed."
        exit 1
    fi
fi

# ── .env ──────────────────────────────────────────────────────────────────
echo -e "\n==> Configuration"
if [[ ! -f "$ROOT/.env" ]]; then
    cp "$ROOT/.env.example" "$ROOT/.env"
    echo "    ✅ .env created from .env.example"
    echo "    ℹ️  Edit .env to customize ports and passwords!"
else
    echo "    ✅ .env already exists"
fi

WEB_PORT=$(grep '^WEB_PORT' "$ROOT/.env" | cut -d= -f2 | tr -d '[:space:]' || echo "8080")
WEB_PORT="${WEB_PORT:-8080}"
APP_URL="http://localhost:$WEB_PORT"

# ── Docker up ─────────────────────────────────────────────────────────────
echo -e "\n==> Building and starting containers"
cd "$ROOT"
if [[ "$BUILD" == "true" ]]; then
    docker compose up -d --build
else
    docker compose up -d
fi
[[ $? -ne 0 ]] && echo -e "\n❌ docker compose up failed" && exit 1

# ── Healthcheck ───────────────────────────────────────────────────────────
echo -e "\n==> Waiting for app to become healthy (up to 120s)"
for i in $(seq 1 60); do
    sleep 2
    if curl -sf "$APP_URL/health" &>/dev/null; then
        echo "    ✅ App is healthy (${i}x2s)"
        break
    fi
    [[ $((i % 5)) -eq 0 ]] && echo "    waiting... $((i*2))s"
    if [[ $i -eq 60 ]]; then
        echo -e "\n❌ Health check failed after 120s. Run: docker compose logs web"
        exit 1
    fi
done

# ── Summary ───────────────────────────────────────────────────────────────
echo ""
echo -e "✅  GASTRO-SPOT is running!"
echo ""
echo "   🌐 App (via Caddy):  http://localhost"
echo "   🌐 App (direct):     $APP_URL"
echo "   🔑 Login:            admin@gastrospot.local / Admin@1234"
echo "   🩺 Health:           $APP_URL/health"
echo ""
echo "   📋 Logs:    docker compose logs -f web"
echo "   🛑 Stop:    ./tools/stop-docker.sh"

#!/usr/bin/env bash
# docker-verify.sh — build + up + smoke + down dla środowiska Docker
# Usage: ./tools/docker-verify.sh [--keep-up]

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
KEEP_UP=false

for arg in "$@"; do
  case "$arg" in
    --keep-up) KEEP_UP=true ;;
  esac
done

step() { echo -e "\n==> $*"; }
ok() { echo "    OK: $*"; }
fail() { echo "    FAIL: $*"; exit 1; }

step "Checking Docker"
if ! docker version >/dev/null 2>&1; then
  fail "Docker is not available or not running."
fi
ok "Docker available"

if [[ ! -f "$ROOT/.env" ]]; then
  step "Creating .env from .env.example"
  cp "$ROOT/.env.example" "$ROOT/.env"
  ok ".env created"
else
  ok ".env already exists"
fi

WEB_PORT="$(grep '^WEB_PORT=' "$ROOT/.env" | cut -d= -f2 | tr -d '[:space:]' || true)"
WEB_PORT="${WEB_PORT:-8080}"
APP_URL="http://localhost:${WEB_PORT}"

cleanup() {
  if [[ "$KEEP_UP" == "false" ]]; then
    step "docker compose down"
    docker compose -f "$ROOT/docker-compose.yml" down >/dev/null 2>&1 || true
    ok "Containers stopped"
  else
    echo -e "\nContainers left running (--keep-up). Stop with: docker compose down"
  fi
}
trap cleanup EXIT

step "docker compose build"
docker compose -f "$ROOT/docker-compose.yml" build --no-cache || fail "docker compose build FAILED"
ok "Build succeeded"

step "docker compose up -d"
docker compose -f "$ROOT/docker-compose.yml" up -d || fail "docker compose up FAILED"
ok "Containers started"

step "Waiting for app health check at $APP_URL/health"
ready=false
for i in $(seq 1 90); do
  sleep 2
  if curl -sf "$APP_URL/health" >/dev/null 2>&1; then
    ready=true
    break
  fi
  if (( i % 10 == 0 )); then
    echo "    waiting... $((i*2))s"
  fi
done

if [[ "$ready" != "true" ]]; then
  fail "App health check failed after 180s"
fi
ok "Health check passed"

step "Smoke tests"
for route in / /restaurants /orders /reports /settings /health; do
  code="$(curl -s -o /dev/null -w "%{http_code}" "$APP_URL$route")"
  if [[ "$code" =~ ^[23] ]]; then
    ok "GET $route -> $code"
  else
    fail "GET $route -> $code"
  fi
done

echo -e "\n✅ Docker verify PASSED"
echo "   App URL: $APP_URL"

#!/usr/bin/env bash
# verify-running.sh — Sprawdza czy GASTRO-SPOT jest zdrowy
# Usage: ./tools/verify-running.sh [--docker] [--url URL]

BASE_URL=""
DOCKER=false

while [[ $# -gt 0 ]]; do
    case "$1" in
        --docker)  DOCKER=true ;;
        --url)     BASE_URL="$2"; shift ;;
    esac
    shift
done

[[ "$DOCKER" == "true" && -z "$BASE_URL" ]] && BASE_URL="http://localhost:8080"
[[ -z "$BASE_URL" ]] && BASE_URL="http://localhost:5103"

ok=true

echo -e "\n🔎  GASTRO-SPOT — Verify Running ($BASE_URL)"

check() {
    local route="$1"
    code=$(curl -s -o /dev/null -w "%{http_code}" --max-time 10 -L "$BASE_URL$route" 2>/dev/null)
    if [[ "$code" =~ ^[23] ]]; then
        echo "  ✅ GET $route → $code"
    else
        echo "  ❌ GET $route → $code"
        ok=false
    fi
}

echo -e "\n==> Health check"
check "/health"

echo -e "\n==> Key pages"
for route in "/" "/login" "/restaurants" "/orders" "/reports"; do
    check "$route"
done

echo ""
if [[ "$ok" == "true" ]]; then
    echo "✅  App is running and responding correctly!"
    echo "   🌐 Open: $BASE_URL"
    echo "   🔑 Login: admin@gastrospot.local / Admin@1234"
    exit 0
else
    echo "❌  Some checks failed — see above."
    echo "   • Local: see terminal running dotnet run"
    echo "   • Docker: docker compose logs web"
    exit 1
fi

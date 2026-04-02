#!/usr/bin/env bash
# verify.sh — lokalna bramka jakości: build + unit + E2E
# Usage: ./tools/verify.sh [--skip-e2e] [--use-publish] [--base-url http://localhost:5103]

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
WEB_PROJECT="$ROOT/GastroSpot.Web/GastroSpot.Web.csproj"
SHARED_PROJECT="$ROOT/GastroSpot.Shared/GastroSpot.Shared.csproj"
INFRA_PROJECT="$ROOT/GastroSpot.Infrastructure/GastroSpot.Infrastructure.csproj"
UNIT_PROJECT="$ROOT/tests/GastroSpot.Tests.Unit/GastroSpot.Tests.Unit.csproj"
E2E_PROJECT="$ROOT/tests/GastroSpot.Tests.E2E/GastroSpot.Tests.E2E.csproj"
ARTIFACTS_E2E="$ROOT/artifacts/e2e"
VERIFY_ARTIFACTS="$ROOT/artifacts/verify"
PUBLISH_DIR="$ROOT/artifacts/verify/publish-$(date +%Y%m%d%H%M%S)"
BASE_URL="http://localhost:5103"
SKIP_E2E=false
RUN_FROM_PUBLISH=false
APP_PID=""
APP_LOG=""

while [[ $# -gt 0 ]]; do
  case "$1" in
    --skip-e2e) SKIP_E2E=true ;;
    --base-url)
      BASE_URL="$2"
      shift
      ;;
    --use-publish)
      RUN_FROM_PUBLISH=true
      ;;
    *)
      echo "Unknown argument: $1" >&2
      exit 1
      ;;
  esac
  shift
done

step() { echo -e "\n==> $*"; }
ok() { echo "    OK: $*"; }
fail() { echo "    FAIL: $*"; exit 1; }

hard_clean() {
  dotnet build-server shutdown >/dev/null 2>&1 || true
  rm -rf "$ROOT/GastroSpot.Web/bin" "$ROOT/GastroSpot.Web/obj" \
         "$ROOT/GastroSpot.Shared/bin" "$ROOT/GastroSpot.Shared/obj" \
         "$ROOT/GastroSpot.Infrastructure/bin" "$ROOT/GastroSpot.Infrastructure/obj" 2>/dev/null || true
}

cleanup() {
  if [[ -n "$APP_PID" ]] && kill -0 "$APP_PID" >/dev/null 2>&1; then
    step "Stopping app (PID: $APP_PID)"
    kill -9 "$APP_PID" >/dev/null 2>&1 || true
  fi
}
trap cleanup EXIT

step "Build: GastroSpot.Web"
if ! dotnet build "$SHARED_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false; then
  echo "    Build failed (Shared); running hard clean and retry..."
  hard_clean
  dotnet build "$SHARED_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false || fail "Build FAILED (Shared)"
fi

if ! dotnet build "$INFRA_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false; then
  echo "    Build failed (Infrastructure); running hard clean and retry..."
  hard_clean
  dotnet build "$SHARED_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false || fail "Build FAILED (Shared)"
  dotnet build "$INFRA_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false || fail "Build FAILED (Infrastructure)"
fi

if ! dotnet build "$WEB_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false; then
  echo "    Build failed; running hard clean and retry..."
  hard_clean
  dotnet build "$SHARED_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false || fail "Build FAILED (Shared)"
  dotnet build "$INFRA_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false || fail "Build FAILED (Infrastructure)"
  dotnet build "$WEB_PROJECT" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false -p:NodeReuse=false || fail "Build FAILED (Web)"
fi
ok "Build succeeded"

step "Unit Tests (xUnit)"
UNIT_BIN_DEBUG="$ROOT/tests/GastroSpot.Tests.Unit/bin/Debug/net10.0"
if [[ -d "$UNIT_BIN_DEBUG" ]]; then
  rm -f "$UNIT_BIN_DEBUG"/.msCoverageSourceRootsMapping_* 2>/dev/null || true
  rm -f "$UNIT_BIN_DEBUG"/CoverletSourceRootsMapping_* 2>/dev/null || true
fi
dotnet test "$UNIT_PROJECT" --nologo -q -p:CollectCoverage=false -maxCpuCount:1 -p:BuildInParallel=false || fail "Unit tests FAILED"
ok "Unit tests passed"

if [[ "$SKIP_E2E" == "true" ]]; then
  echo -e "\n✅ Verify OK (E2E skipped)"
  exit 0
fi

if [[ "$RUN_FROM_PUBLISH" == "true" ]]; then
  dotnet build-server shutdown >/dev/null 2>&1 || true
  sleep 2

  step "Publishing app to $PUBLISH_DIR"
  mkdir -p "$PUBLISH_DIR"
  publish_ok=false
  for attempt in 1 2 3; do
    if dotnet publish "$WEB_PROJECT" -c Release -o "$PUBLISH_DIR" --nologo -q -maxCpuCount:1 -p:BuildInParallel=false; then
      publish_ok=true
      break
    fi
    if [[ "$attempt" -lt 3 ]]; then
      echo "    Publish retry $attempt/3 failed, retrying..."
      sleep 2
    fi
  done

  if [[ "$publish_ok" == "true" ]]; then
    ok "Published"
  else
    echo "    Publish failed after retries; fallback to dotnet run --no-build."
    RUN_FROM_PUBLISH=false
  fi
else
  step "Publishing app"
  echo "    Skipped (default). Use --use-publish to enable."
fi

step "Starting app at $BASE_URL"
HOST_URL="${BASE_URL/localhost/0.0.0.0}"
mkdir -p "$VERIFY_ARTIFACTS"
APP_LOG="$VERIFY_ARTIFACTS/app-verify-$(date +%Y%m%d%H%M%S).log"
if [[ "$RUN_FROM_PUBLISH" == "true" ]]; then
  (
    cd "$PUBLISH_DIR"
    ASPNETCORE_URLS="$HOST_URL" dotnet GastroSpot.Web.dll >"$APP_LOG" 2>&1
  ) &
  APP_PID=$!
else
  (
    cd "$ROOT"
    dotnet run --project "$WEB_PROJECT" --no-build --no-launch-profile --urls "$HOST_URL" >"$APP_LOG" 2>&1
  ) &
  APP_PID=$!
fi

ready=false
PROBE_BASE_URL="$BASE_URL"
if [[ "$BASE_URL" == http://localhost:* ]]; then
  PROBE_BASE_URL="http://127.0.0.1:${BASE_URL##*:}"
fi

for _ in $(seq 1 90); do
  sleep 1
  if ! kill -0 "$APP_PID" >/dev/null 2>&1; then
    break
  fi

  if curl -sf "$PROBE_BASE_URL/health" >/dev/null 2>&1; then
    ready=true
    break
  fi

  # Fallback for cases where /health is delayed but TCP port is already listening.
  if curl -s --connect-timeout 1 "$PROBE_BASE_URL" >/dev/null 2>&1; then
    ready=true
    break
  fi
done

if [[ "$ready" != "true" ]]; then
  if [[ -f "$APP_LOG" ]]; then
    echo "    Last app log lines:" >&2
    tail -n 50 "$APP_LOG" >&2 || true
  fi
  fail "App did not start within 90 s"
fi
ok "App running (PID: $APP_PID)"
echo "    Startup log: $APP_LOG"

step "E2E Tests (Playwright)"
mkdir -p "$ARTIFACTS_E2E"
export GASTROSPOT_BASE_URL="$BASE_URL"
export GASTROSPOT_ARTIFACTS="$ARTIFACTS_E2E"
dotnet test "$E2E_PROJECT" --nologo --logger "console;verbosity=normal" -maxCpuCount:1 -p:BuildInParallel=false || fail "E2E tests FAILED"
ok "E2E tests passed"

VIDEO_COUNT="$(find "$ARTIFACTS_E2E" -type f -name '*.webm' | wc -l | tr -d '[:space:]')"
echo "    Videos: ${VIDEO_COUNT} in $ARTIFACTS_E2E"

echo -e "\n✅ All checks PASSED"

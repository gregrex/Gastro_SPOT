#!/usr/bin/env bash
# find-free-port.sh — znajdź wolny port TCP w zakresie
# Usage: ./tools/find-free-port.sh [START_PORT] [END_PORT]

set -euo pipefail

START_PORT="${1:-5000}"
END_PORT="${2:-9000}"

if ! [[ "$START_PORT" =~ ^[0-9]+$ && "$END_PORT" =~ ^[0-9]+$ ]]; then
  echo "Błąd: START_PORT i END_PORT muszą być liczbami." >&2
  exit 1
fi

if (( START_PORT > END_PORT )); then
  echo "Błąd: START_PORT musi być <= END_PORT." >&2
  exit 1
fi

is_port_in_use() {
  local port="$1"

  if command -v ss >/dev/null 2>&1; then
    ss -ltn "( sport = :$port )" 2>/dev/null | grep -q ":$port"
    return $?
  fi

  if command -v lsof >/dev/null 2>&1; then
    lsof -iTCP:"$port" -sTCP:LISTEN >/dev/null 2>&1
    return $?
  fi

  # netstat fallback (Windows Git Bash / older Linux images)
  netstat -an 2>/dev/null | grep -E "[\.:]${port}[[:space:]]" | grep -qi LISTEN
  return $?
}

for ((p=START_PORT; p<=END_PORT; p++)); do
  if ! is_port_in_use "$p"; then
    echo "$p"
    exit 0
  fi

done

echo "Brak wolnych portów w zakresie ${START_PORT}-${END_PORT}" >&2
exit 1

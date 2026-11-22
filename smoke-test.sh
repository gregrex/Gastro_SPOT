#!/usr/bin/env bash
set -Eeuo pipefail

DOMAIN="${1:-gastrospot.gbcom1.vps.ovh.net}"
echo "Smoke tests: ${DOMAIN}"

check_status() {
    local label="$1"
    local url="$2"
    local status
    status="$(curl --fail --silent --show-error --output /dev/null --write-out '%{http_code}' "${url}")"
    if [[ "${status}" != "200" ]]; then
        echo "FAIL: ${label} (${status})" >&2
        exit 1
    fi
    echo "OK: ${label}"
}

check_status 'landing' "https://${DOMAIN}/"
check_status 'web login' "https://${DOMAIN}/app/login"
check_status 'api health' "https://${DOMAIN}/api/health"

health="$(curl --fail --silent --show-error "https://${DOMAIN}/health")"
if [[ "${health}" != *Healthy* ]]; then
    echo "FAIL: health (${health})" >&2
    exit 1
fi
echo 'OK: health'

#!/usr/bin/env bash
set -Eeuo pipefail

# Lightweight operational monitor. It has no provider-specific dependency:
# metrics go to stdout/a textfile and alerts are sent only when a webhook is
# explicitly configured. Missing configuration is reported, never guessed.
PROJECT_NAME="${PROJECT_NAME:-gastrospot}"
DEPLOY_DIR="${DEPLOY_DIR:-/opt/apps/${PROJECT_NAME}}"
BASE_URL="${BASE_URL:-}"
BACKUP_DIR="${BACKUP_DIR:-/opt/apps/backups/${PROJECT_NAME}}"
METRICS_FILE="${METRICS_FILE:-}"
ALERT_WEBHOOK_URL="${ALERT_WEBHOOK_URL:-}"
ALERT_FILE="${ALERT_FILE:-/var/log/${PROJECT_NAME}-monitor.alerts.log}"
DISK_THRESHOLD_PERCENT="${DISK_THRESHOLD_PERCENT:-85}"
MAX_BACKUP_AGE_HOURS="${MAX_BACKUP_AGE_HOURS:-26}"

failures=()
metrics=()
timestamp="$(date +%s)"

record_metric() { metrics+=("$1 $2"); }
fail_check() { failures+=("$1"); }

if [[ -z "${BASE_URL}" ]]; then
    fail_check 'BASE_URL is not configured'
else
    health_body="$(curl --fail --silent --show-error --max-time 10 "${BASE_URL%/}/api/health" 2>/dev/null || true)"
    if [[ "${health_body}" == *'Healthy'* ]]; then
        record_metric gastrospot_health_status 1
    else
        record_metric gastrospot_health_status 0
        fail_check "health endpoint failed: ${BASE_URL%/}/api/health"
    fi
fi

if [[ -f "${DEPLOY_DIR}/docker-compose.production.yml" ]]; then
    record_metric gastrospot_deploy_dir_present 1
else
    record_metric gastrospot_deploy_dir_present 0
    fail_check "deploy directory/config missing: ${DEPLOY_DIR}"
fi

disk_percent="$(df -P "${DEPLOY_DIR}" 2>/dev/null | awk 'NR==2 {gsub(/%/,"",$5); print $5}')"
if [[ "${disk_percent:-}" =~ ^[0-9]+$ ]]; then
    record_metric gastrospot_disk_used_percent "${disk_percent}"
    if (( disk_percent >= DISK_THRESHOLD_PERCENT )); then
        fail_check "disk usage ${disk_percent}% >= ${DISK_THRESHOLD_PERCENT}%"
    fi
else
    record_metric gastrospot_disk_used_percent -1
    fail_check "disk usage unavailable for ${DEPLOY_DIR}"
fi

latest_backup="$(find "${BACKUP_DIR}" -maxdepth 1 -type f -name '*.tar.gz' -printf '%T@ %p\n' 2>/dev/null | sort -nr | head -n1 || true)"
if [[ -n "${latest_backup}" ]]; then
    backup_epoch="${latest_backup%% *}"
    backup_path="${latest_backup#* }"
    backup_age_seconds="$(awk -v now="${timestamp}" -v created="${backup_epoch}" 'BEGIN { printf "%d", now-created }')"
    record_metric gastrospot_backup_age_seconds "${backup_age_seconds}"
    record_metric gastrospot_backup_present 1
    if (( backup_age_seconds > MAX_BACKUP_AGE_HOURS * 3600 )); then
        fail_check "backup too old (${backup_path}, ${backup_age_seconds}s)"
    fi
else
    record_metric gastrospot_backup_age_seconds -1
    record_metric gastrospot_backup_present 0
    fail_check "no backup found in ${BACKUP_DIR}"
fi

record_metric gastrospot_monitor_timestamp "${timestamp}"
printf '%s\n' "${metrics[@]}" | tee "${METRICS_FILE:-/dev/stdout}" >/dev/null

if (( ${#failures[@]} > 0 )); then
    alert="[${PROJECT_NAME}] monitor alert: $(IFS='; '; echo "${failures[*]}")"
    mkdir -p "$(dirname "${ALERT_FILE}")" 2>/dev/null || true
    printf '%s %s\n' "$(date --iso-8601=seconds)" "${alert}" >> "${ALERT_FILE}" 2>/dev/null || true
    if [[ -n "${ALERT_WEBHOOK_URL}" ]]; then
        payload="$(printf '%s' "${alert}" | sed 's/\\/\\\\/g; s/"/\\"/g')"
        curl --fail --silent --show-error --max-time 10 \
            -H 'Content-Type: application/json' \
            --data "{\"text\":\"${payload}\"}" \
            "${ALERT_WEBHOOK_URL}" >/dev/null
    fi
    printf 'MONITOR ALERT: %s\n' "${alert}" >&2
    exit 1
fi

printf 'MONITOR OK: %s\n' "${PROJECT_NAME}"

#!/usr/bin/env bash
set -Eeuo pipefail

PROJECT_NAME="${PROJECT_NAME:-gastrospot}"
DEPLOY_DIR="${DEPLOY_DIR:-/opt/apps/${PROJECT_NAME}}"
BACKUP_ARCHIVE="${1:-}"
COMPOSE_FILE="${DEPLOY_DIR}/docker-compose.production.yml"
COMPOSE_EXTRA_FILE="${COMPOSE_EXTRA_FILE:-}"
COMPOSE_FILES=(-f "${COMPOSE_FILE}")
[[ -n "${COMPOSE_EXTRA_FILE}" ]] && COMPOSE_FILES+=(-f "${COMPOSE_EXTRA_FILE}")

fail() { printf '[gastrospot] ERROR: %s\n' "$*" >&2; exit 1; }

[[ -n "${BACKUP_ARCHIVE}" ]] || fail 'Podaj ścieżkę do archiwum backupu.'
[[ -f "${BACKUP_ARCHIVE}" ]] || fail "Brak archiwum: ${BACKUP_ARCHIVE}"
[[ -f "${DEPLOY_DIR}/.env" ]] || fail 'Brak produkcyjnego .env.'
[[ -f "${COMPOSE_FILE}" ]] || fail 'Brak docker-compose.production.yml.'
[[ "${RESTORE_DATABASE:-}" == 'YES_I_UNDERSTAND' ]] || \
    fail 'Restore nadpisuje dane. Ustaw RESTORE_DATABASE=YES_I_UNDERSTAND.'

WORK_DIR="$(mktemp -d)"
trap 'rm -rf "${WORK_DIR}"' EXIT
tar -xzf "${BACKUP_ARCHIVE}" -C "${WORK_DIR}"
[[ -s "${WORK_DIR}/database.sql" ]] || fail 'Archiwum nie zawiera database.sql.'

docker compose -p "${PROJECT_NAME}" --env-file "${DEPLOY_DIR}/.env" "${COMPOSE_FILES[@]}" \
    exec -T db sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"' \
    < "${WORK_DIR}/database.sql"
printf 'Restore bazy zakończony z: %s\n' "${BACKUP_ARCHIVE}"

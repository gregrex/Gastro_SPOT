#!/usr/bin/env bash
set -Eeuo pipefail

PROJECT_NAME="${PROJECT_NAME:-gastrospot}"
DEPLOY_DIR="${DEPLOY_DIR:-/opt/apps/${PROJECT_NAME}}"
BACKUP_DIR="${BACKUP_DIR:-/opt/apps/backups/${PROJECT_NAME}}"
COMPOSE_FILE="${DEPLOY_DIR}/docker-compose.production.yml"
COMPOSE_EXTRA_FILE="${COMPOSE_EXTRA_FILE:-}"
COMPOSE_FILES=(-f "${COMPOSE_FILE}")
[[ -n "${COMPOSE_EXTRA_FILE}" ]] && COMPOSE_FILES+=(-f "${COMPOSE_EXTRA_FILE}")
CADDYFILE_PATH="${CADDYFILE_PATH:-/opt/apps/appfactory/current/deploy/Caddyfile}"
TIMESTAMP="$(date +%Y%m%d_%H%M%S)"
ARCHIVE="${BACKUP_DIR}/${PROJECT_NAME}_${TIMESTAMP}.tar.gz"
WORK_DIR="$(mktemp -d)"
trap 'rm -rf "${WORK_DIR}"' EXIT

[[ -f "${DEPLOY_DIR}/.env" ]] || { echo 'Brak pliku .env.' >&2; exit 1; }
mkdir -p "${BACKUP_DIR}"
chmod 700 "${BACKUP_DIR}"

docker compose -p "${PROJECT_NAME}" --env-file "${DEPLOY_DIR}/.env" "${COMPOSE_FILES[@]}" \
    exec -T db sh -c 'pg_dump -U "$POSTGRES_USER" "$POSTGRES_DB"' > "${WORK_DIR}/database.sql"
cp "${DEPLOY_DIR}/.env" "${WORK_DIR}/.env"
cp "${COMPOSE_FILE}" "${WORK_DIR}/docker-compose.production.yml"
cp "${DEPLOY_DIR}/Caddyfile.fragment" "${WORK_DIR}/Caddyfile.fragment" 2>/dev/null || true
if [[ -r "${CADDYFILE_PATH}" ]]; then
    cp "${CADDYFILE_PATH}" "${WORK_DIR}/shared-Caddyfile"
fi

if [[ -f "${WORK_DIR}/Caddyfile.fragment" ]]; then
    tar_inputs=(database.sql .env docker-compose.production.yml Caddyfile.fragment)
else
    tar_inputs=(database.sql .env docker-compose.production.yml)
fi
[[ -f "${WORK_DIR}/shared-Caddyfile" ]] && tar_inputs+=(shared-Caddyfile)
tar -czf "${ARCHIVE}" -C "${WORK_DIR}" "${tar_inputs[@]}"
chmod 600 "${ARCHIVE}"
find "${BACKUP_DIR}" -type f -name '*.tar.gz' -mtime +7 -delete
printf 'Backup utworzony: %s\n' "${ARCHIVE}"

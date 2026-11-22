#!/usr/bin/env bash
set -Eeuo pipefail

PROJECT_NAME="${PROJECT_NAME:-gastrospot}"
REPO_URL="${REPO_URL:-https://github.com/gregrex/Gastro_SPOT.git}"
REF="${1:-${DEPLOY_REF:-master}}"
DEPLOY_DIR="${DEPLOY_DIR:-/opt/apps/${PROJECT_NAME}}"
COMPOSE_FILE="${DEPLOY_DIR}/docker-compose.production.yml"
COMPOSE_EXTRA_FILE="${COMPOSE_EXTRA_FILE:-}"
COMPOSE_FILES=(-f "${COMPOSE_FILE}")
[[ -n "${COMPOSE_EXTRA_FILE}" ]] && COMPOSE_FILES+=(-f "${COMPOSE_EXTRA_FILE}")

log() { printf '[gastrospot] %s\n' "$*"; }
fail() { printf '[gastrospot] ERROR: %s\n' "$*" >&2; exit 1; }
env_value() { grep -E "^$1=" .env | head -n1 | cut -d= -f2- || true; }

for command_name in docker git curl; do
    command -v "$command_name" >/dev/null 2>&1 || fail "Brak wymagania: ${command_name}"
done
docker compose version >/dev/null 2>&1 || fail 'Docker Compose nie jest dostępny.'
docker network inspect caddy_proxy >/dev/null 2>&1 || \
    fail 'Brak istniejącej sieci Docker caddy_proxy. Podłącz wspólny Caddy przed wdrożeniem.'

if [[ -e "${DEPLOY_DIR}" && ! -d "${DEPLOY_DIR}" ]]; then
    fail "Ścieżka ${DEPLOY_DIR} istnieje, ale nie jest katalogiem."
fi
sudo mkdir -p "${DEPLOY_DIR}"
sudo chown "${USER}:${USER}" "${DEPLOY_DIR}"

if [[ ! -d "${DEPLOY_DIR}/.git" ]]; then
    if [[ -n "$(find "${DEPLOY_DIR}" -mindepth 1 -maxdepth 1 -print -quit)" ]]; then
        fail "Katalog ${DEPLOY_DIR} nie jest pusty i nie zawiera repozytorium Git."
    fi
    git clone --branch "${REF}" --single-branch "${REPO_URL}" "${DEPLOY_DIR}"
fi

cd "${DEPLOY_DIR}"
if [[ ! -f .env ]]; then
    [[ -f .env.production.example ]] || fail 'Brak .env.production.example.'
    cp .env.production.example .env
    chmod 600 .env
    fail 'Utworzono .env z przykładu. Uzupełnij sekrety i uruchom skrypt ponownie.'
fi

POSTGRES_PASSWORD="$(env_value POSTGRES_PASSWORD)"
SEED_ADMIN_PASSWORD="$(env_value SEED_ADMIN_PASSWORD)"
LEGAL_CUSTOMER_SUPPORT_EMAIL="$(env_value LEGAL_CUSTOMER_SUPPORT_EMAIL)"
LEGAL_COMPLAINT_EMAIL="$(env_value LEGAL_COMPLAINT_EMAIL)"
[[ -n "${POSTGRES_PASSWORD}" && "${POSTGRES_PASSWORD}" != CHANGE_ME* ]] || \
    fail 'POSTGRES_PASSWORD jest puste albo przykładowe.'
[[ -n "${SEED_ADMIN_PASSWORD}" && "${SEED_ADMIN_PASSWORD}" != CHANGE_ME* ]] || \
    fail 'SEED_ADMIN_PASSWORD jest puste albo przykładowe.'
[[ -n "${LEGAL_CUSTOMER_SUPPORT_EMAIL}" && "${LEGAL_CUSTOMER_SUPPORT_EMAIL}" != CHANGE_ME* ]] || \
    fail 'LEGAL_CUSTOMER_SUPPORT_EMAIL jest puste albo przykładowe.'
[[ -n "${LEGAL_COMPLAINT_EMAIL}" && "${LEGAL_COMPLAINT_EMAIL}" != CHANGE_ME* ]] || \
    fail 'LEGAL_COMPLAINT_EMAIL jest puste albo przykładowe.'

docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" config --quiet
docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" up -d --build --remove-orphans
log 'Status usług:'
docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" ps
log 'Smoke test publiczny: ./smoke-test.sh <domena>'
log 'Dodaj Caddyfile.fragment do wspólnego Caddy i wykonaj jego reload.'

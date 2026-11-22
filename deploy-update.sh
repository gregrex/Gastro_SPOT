#!/usr/bin/env bash
set -Eeuo pipefail

PROJECT_NAME="${PROJECT_NAME:-gastrospot}"
REF="${1:-${DEPLOY_REF:-master}}"
DEPLOY_DIR="${DEPLOY_DIR:-/opt/apps/${PROJECT_NAME}}"
COMPOSE_FILE="${DEPLOY_DIR}/docker-compose.production.yml"
COMPOSE_EXTRA_FILE="${COMPOSE_EXTRA_FILE:-}"
COMPOSE_FILES=(-f "${COMPOSE_FILE}")
[[ -n "${COMPOSE_EXTRA_FILE}" ]] && COMPOSE_FILES+=(-f "${COMPOSE_EXTRA_FILE}")

fail() { printf '[gastrospot] ERROR: %s\n' "$*" >&2; exit 1; }
[[ -d "${DEPLOY_DIR}/.git" ]] || fail "Brak repozytorium w ${DEPLOY_DIR}. Użyj deploy-first.sh."
[[ -f "${DEPLOY_DIR}/.env" ]] || fail 'Brak .env; aktualizacja została zatrzymana.'
cd "${DEPLOY_DIR}"

PREVIOUS_COMMIT="$(git rev-parse HEAD)"
rollback_on_error() {
    local exit_code=$?
    trap - ERR
    if [[ "${ROLLBACK_ON_FAILURE:-1}" == '1' && -n "${PREVIOUS_COMMIT}" ]]; then
        printf '[gastrospot] Aktualizacja nieudana (%s). Próba rollbacku do %s.\n' "${exit_code}" "${PREVIOUS_COMMIT}" >&2
        git checkout --detach "${PREVIOUS_COMMIT}" >/dev/null 2>&1 || true
        docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" \
            up -d --build --remove-orphans >/dev/null 2>&1 || true
    fi
    exit "${exit_code}"
}
trap rollback_on_error ERR

env_value() { grep -E "^$1=" .env | head -n1 | cut -d= -f2- || true; }
LEGAL_CUSTOMER_SUPPORT_EMAIL="$(env_value LEGAL_CUSTOMER_SUPPORT_EMAIL)"
LEGAL_COMPLAINT_EMAIL="$(env_value LEGAL_COMPLAINT_EMAIL)"
[[ -n "${LEGAL_CUSTOMER_SUPPORT_EMAIL}" && "${LEGAL_CUSTOMER_SUPPORT_EMAIL}" != CHANGE_ME* ]] || \
    fail 'LEGAL_CUSTOMER_SUPPORT_EMAIL jest puste albo przykładowe.'
[[ -n "${LEGAL_COMPLAINT_EMAIL}" && "${LEGAL_COMPLAINT_EMAIL}" != CHANGE_ME* ]] || \
    fail 'LEGAL_COMPLAINT_EMAIL jest puste albo przykładowe.'

bash ./backup.sh
git diff --quiet || fail 'Repozytorium produkcyjne ma lokalne zmiany; aktualizacja zatrzymana.'
git fetch --prune origin "${REF}"

if git show-ref --verify --quiet "refs/remotes/origin/${REF}"; then
    git checkout "${REF}"
    git pull --ff-only origin "${REF}"
else
    git checkout --detach "${REF}"
fi

docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" config --quiet
docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" up -d --build --remove-orphans
docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" exec -T web \
    curl --fail --silent --show-error http://localhost:8080/health >/dev/null

trap - ERR

printf 'Wersja wdrożona: %s\n' "${REF}"
printf 'Commit: %s\n' "$(git rev-parse HEAD)"
printf 'Data: %s\n' "$(date --iso-8601=seconds)"
printf 'Status kontenerów:\n'
docker compose -p "${PROJECT_NAME}" --env-file .env "${COMPOSE_FILES[@]}" ps
printf 'Adres aplikacji: https://%s/app/login\n' "${DOMAIN:-gastrospot.gbcom1.vps.ovh.net}"
printf 'Adres API: https://%s/api/restaurants\n' "${DOMAIN:-gastrospot.gbcom1.vps.ovh.net}"
printf 'Rollback: git checkout <poprzedni-commit> && docker compose -p %s --env-file .env %s up -d --build\n' "${PROJECT_NAME}" "${COMPOSE_FILES[*]}"

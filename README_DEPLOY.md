# GASTRO-SPOT — Przewodnik Wdrożeniowy

## Architektura
- **Landing:** `nginx:alpine` serwujący `docs/landing.html` (wyłącznie sieć Docker `caddy_proxy`)
- **App:** `.NET 10 Blazor Server` (wewnętrzna sieć Docker `caddy_proxy`)
- **DB:** `PostgreSQL 16` (wyłącznie wewnętrzna sieć projektu)
- **API Mobile:** `/api` (wbudowane w App, obsługuje natywne aplikacje MAUI)

## Szybki Start (Produkcja)
1. Skopiuj pliki na serwer do `/opt/apps/gastrospot`.
2. `cp .env.production.example .env` i uzupełnij hasła oraz zatwierdzone kontakty `LEGAL_CUSTOMER_SUPPORT_EMAIL` i `LEGAL_COMPLAINT_EMAIL`.
   Dodatkowe szablony usług znajdują się w `.env.backend.production.example`, `.env.web.production.example`, `.env.landing.production.example` i `.env.mobile.production.example`.
3. `./deploy-first.sh`
4. Dodaj fragment `Caddyfile.fragment` do wspólnego Caddy (Caddy musi być podłączony do sieci `caddy_proxy`).
5. `sudo systemctl reload caddy`

## Szybki Start (Testy sslip.io)
1. Użyj `.env.sslip.io.example`.
2. Zaktualizuj `DOMAIN` w Caddyfile na `gastrospot.51.254.140.87.sslip.io`.

Dla odizolowanego stagingu użyj `Caddyfile.staging.fragment` i domeny
`gastrospot-staging.51.254.140.87.sslip.io`; fragment kieruje wyłącznie do
kontenerów `gastrospot_staging_*` i nie zmienia routingu produkcyjnego.

## Monitoring i Diagnostyka
- Logi aplikacji: `docker compose logs -f web`
- Logi bazy: `docker compose logs -f db`
- Health checks: `curl https://<domain>/health` oraz `curl https://<domain>/api/health`
- Monitoring: `monitor.sh` sprawdza health, dysk, katalog wdrożenia i świeżość backupu; opcjonalnie zapisuje metryki Prometheus i wysyła webhook alertowy.

## Izolowany smoke test lokalny

Na hoście bez współdzielonej sieci Caddy można uruchomić bezpieczny test obrazu:

```powershell
docker compose --env-file .env.production.example -f docker-compose.production.yml -f docker-compose.local-smoke.yml up -d
curl http://localhost:55103/health
curl http://localhost:55104/
docker compose --env-file .env.production.example -f docker-compose.production.yml -f docker-compose.local-smoke.yml down -v
```

## Restore i rollback

Backup zawiera dump PostgreSQL, `.env`, compose i opcjonalny fragment Caddy. Restore wymaga jawnego potwierdzenia:

```bash
RESTORE_DATABASE=YES_I_UNDERSTAND ./restore.sh /opt/apps/backups/gastrospot/gastrospot_YYYYMMDD_HHMMSS.tar.gz
```

Rollback aplikacji wykonuj do poprzedniego commita, po czym uruchom `deploy-update.sh`/Compose i ponownie wykonaj smoke test. Nie zatrzymuj kontenerów innych projektów.

Skrypty `backup.sh`, `restore.sh`, `deploy-first.sh` i `deploy-update.sh` przyjmują opcjonalne `COMPOSE_EXTRA_FILE`, co pozwala testować izolowany staging z dodatkowym override bez zmiany produkcyjnego Compose.

Używa wyłącznie localhost i osobnego wolumenu testowego.

## Backup
Backupy są przechowywane w `/opt/apps/backups/gastrospot`. Skrypt `backup.sh` powinien być dodany do crona:
`0 3 * * * cd /opt/apps/gastrospot && /usr/bin/env bash backup.sh`

Przed zmianą wspólnego Caddyfile wykonaj backup z `CADDYFILE_PATH` wskazującym na
rzeczywistą ścieżkę konfiguracji Caddy (domyślnie `/opt/apps/appfactory/current/deploy/Caddyfile`).

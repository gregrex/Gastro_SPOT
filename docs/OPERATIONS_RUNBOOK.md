# GASTRO-SPOT — runbook operacyjny

## Zakres

Ten runbook opisuje codzienną kontrolę wdrożenia, backupy, alerty i reakcję na awarie. Nie zawiera sekretów; wartości środowiskowe są podawane poza repozytorium.

## Monitoring

`monitor.sh` sprawdza:

- `GET <BASE_URL>/api/health`;
- obecność katalogu i produkcyjnego Compose;
- zużycie dysku względem `DISK_THRESHOLD_PERCENT`;
- obecność i wiek najnowszego backupu względem `MAX_BACKUP_AGE_HOURS`.

Przykład uruchomienia na serwerze:

```bash
BASE_URL=https://gastrospot.gbcom1.vps.ovh.net \
PROJECT_NAME=gastrospot \
DEPLOY_DIR=/opt/apps/gastrospot \
BACKUP_DIR=/opt/apps/backups/gastrospot \
METRICS_FILE=/var/lib/node_exporter/textfile_collector/gastrospot.prom \
bash monitor.sh
```

Wynik metryk jest w formacie Prometheus textfile. Jeżeli ustawiono `ALERT_WEBHOOK_URL`, awaria wysyła prosty JSON webhooka; niezależnie od webhooka monitor zapisuje komunikat do `ALERT_FILE` i zwraca kod wyjścia `1`.

Przykładowy cron — po dostosowaniu ścieżek i uprawnień:

```cron
*/5 * * * * cd /opt/apps/gastrospot && BASE_URL=https://gastrospot.gbcom1.vps.ovh.net PROJECT_NAME=gastrospot DEPLOY_DIR=/opt/apps/gastrospot BACKUP_DIR=/opt/apps/backups/gastrospot /usr/bin/env bash monitor.sh >> /var/log/gastrospot-monitor.log 2>&1
0 3 * * * cd /opt/apps/gastrospot && /usr/bin/env bash backup.sh >> /var/log/gastrospot-backup.log 2>&1
```

Webhook i katalog metryk muszą być skonfigurowane przez administratora; nie wpisujemy ich do repozytorium.

## Objawy i reakcje

### Health nie jest `Healthy`

```bash
cd /opt/apps/gastrospot
docker compose -p gastrospot --env-file .env -f docker-compose.production.yml ps
docker compose -p gastrospot --env-file .env -f docker-compose.production.yml logs --tail=200 web db
curl --fail https://gastrospot.gbcom1.vps.ovh.net/api/health
```

Jeżeli problem pojawił się po aktualizacji, zatrzymaj dalsze wdrożenia i użyj rollbacku z `deploy-update.sh`. Nie usuwaj wolumenu bazy podczas diagnozy.

### Brak świeżego backupu

1. Sprawdź miejsce na dysku i log cron.
2. Uruchom `backup.sh` ręcznie.
3. Zweryfikuj, że archiwum zawiera `database.sql` i ma uprawnienia `600`.
4. Nie nadpisuj istniejącego backupu bez zachowania kopii.

### Restore

Restore jest operacją destrukcyjną i wymaga jawnego potwierdzenia:

```bash
RESTORE_DATABASE=YES_I_UNDERSTAND \
PROJECT_NAME=gastrospot \
DEPLOY_DIR=/opt/apps/gastrospot \
bash restore.sh /opt/apps/backups/gastrospot/gastrospot_YYYYMMDD_HHMMSS.tar.gz
```

Po restore wykonaj healthcheck, logowanie i podstawowy smoke test. Wynik zapisz w raporcie incydentu.

## Zasady bezpieczeństwa

- Nie publikuj portów bazy ani aplikacji bezpośrednio na interfejsie publicznym.
- Nie wpisuj sekretów do logów, promptów, repozytorium ani historii shell.
- Przed zmianą wspólnego Caddy wykonaj backup konfiguracji.
- Po ekspozycji sekretu unieważnij go i wygeneruj nowy poza repozytorium.
- Po każdej zmianie produkcyjnej sprawdź `/health`, `/api/health`, logi i backup.

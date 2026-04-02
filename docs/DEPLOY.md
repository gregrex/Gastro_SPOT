# Wdrożenie produkcyjne — GASTRO-SPOT

## Przegląd strategii wdrożenia

GASTRO-SPOT obsługuje dwie główne strategie wdrożenia:

1. **Docker Compose** — zalecane dla VPS/serwerów dedykowanych
2. **Bezpośrednie uruchomienie .NET** — dla środowisk bez Docker

Obecna wersja (v1.0.0) korzysta z **serwisów mock in-memory**, co oznacza brak persystencji danych po restarcie. Produkcyjne wdrożenie z bazą danych planowane jest w kolejnych wersjach (patrz `CHANGELOG.md`).

---

## Wymagania serwera produkcyjnego

| Zasób | Minimum | Zalecane |
|-------|---------|----------|
| CPU | 1 vCPU | 2 vCPU |
| RAM | 512 MB | 1 GB |
| Dysk | 2 GB | 10 GB |
| OS | Ubuntu 22.04 LTS | Ubuntu 24.04 LTS |
| .NET Runtime | 10.0 (jeśli bez Docker) | — |
| Docker | 24.x | najnowszy |

---

## Wdrożenie przez Docker Compose (zalecane)

### 1. Przygotowanie serwera

```bash
# Aktualizacja systemu
sudo apt update && sudo apt upgrade -y

# Instalacja Docker
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker $USER
newgrp docker

# Instalacja Docker Compose plugin
sudo apt install docker-compose-plugin -y
```

### 2. Pobranie kodu źródłowego

```bash
git clone <URL_REPOZYTORIUM> /opt/gastrospot
cd /opt/gastrospot
```

### 3. Konfiguracja zmiennych środowiskowych

```bash
cp .env.example .env
nano .env
```

Minimalna konfiguracja produkcyjna:

```env
WEB_PORT=8080
APP_URL=https://gastrospot.twojadomena.pl
ASPNETCORE_ENVIRONMENT=Production
```

### 4. Konfiguracja domeny i TLS (Caddy)

Edytuj `Caddyfile`:

```
gastrospot.twojadomena.pl {
    reverse_proxy web:8080
    encode gzip
    header {
        X-Content-Type-Options nosniff
        X-Frame-Options SAMEORIGIN
        Referrer-Policy strict-origin-when-cross-origin
        Strict-Transport-Security "max-age=63072000; includeSubDomains; preload"
    }
    log {
        output file /var/log/caddy/gastrospot.log
    }
}
```

### 5. Uruchomienie produkcyjne

```bash
docker compose up --build -d
docker compose ps
```

### 6. Weryfikacja wdrożenia

```bash
curl -s https://gastrospot.twojadomena.pl/health | jq .
```

---

## Wdrożenie bezpośrednie (.NET bez Docker)

### 1. Instalacja .NET Runtime na Ubuntu

```bash
wget https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb
sudo apt update
sudo apt install dotnet-runtime-10.0 -y
```

### 2. Publikacja aplikacji (lokalnie lub na CI)

```bash
dotnet publish GastroSpot.Web/GastroSpot.Web.csproj \
  --configuration Release \
  --runtime linux-x64 \
  --output ./publish \
  --self-contained false
```

### 3. Przesłanie na serwer

```bash
rsync -avz ./publish/ user@serwer:/opt/gastrospot/app/
```

### 4. Konfiguracja systemd

Utwórz plik `/etc/systemd/system/gastrospot.service`:

```ini
[Unit]
Description=GastroSpot Web App
After=network.target

[Service]
Type=notify
User=www-data
WorkingDirectory=/opt/gastrospot/app
ExecStart=/usr/bin/dotnet /opt/gastrospot/app/GastroSpot.Web.dll
Restart=always
RestartSec=5
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:5103

[Install]
WantedBy=multi-user.target
```

```bash
sudo systemctl daemon-reload
sudo systemctl enable gastrospot
sudo systemctl start gastrospot
sudo systemctl status gastrospot
```

---

## Konfiguracja HTTPS / TLS

### Opcja A: Caddy (automatyczny TLS przez Let's Encrypt) — zalecane

Caddy automatycznie pobiera i odnawia certyfikaty. Wystarczy podać domenę w `Caddyfile`.

### Opcja B: Nginx + Certbot

```nginx
server {
    listen 443 ssl;
    server_name gastrospot.twojadomena.pl;
    ssl_certificate /etc/letsencrypt/live/gastrospot.twojadomena.pl/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/gastrospot.twojadomena.pl/privkey.pem;

    location / {
        proxy_pass http://localhost:5103;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
    }
}
```

> **Ważne:** Blazor Server wymaga obsługi WebSocket. Upewnij się, że proxy nie blokuje połączeń WebSocket (`Upgrade: websocket`).

---

## Strategia aktualizacji (Zero Downtime)

### Aktualizacja przez Docker Compose

```bash
cd /opt/gastrospot

# Pobierz nowy kod
git pull origin main

# Przebuduj i uruchom nową wersję
docker compose up --build -d

# Sprawdź logi po aktualizacji
docker compose logs -f web
```

### Rollback do poprzedniej wersji

```bash
git log --oneline -10
git checkout <POPRZEDNI_COMMIT>
docker compose up --build -d
```

---

## Backup i przywracanie danych

### Obecny stan (v1.0.0 — dane in-memory)

W bieżącej wersji aplikacja nie posiada persystentnej bazy danych. Wszystkie dane są tworzone w pamięci przy starcie. **Backup danych nie jest wymagany.**

### Przyszłe wersje (baza danych)

Planowane jest wprowadzenie persystencji danych. Po tym etapie strategia backup będzie obejmować:

```bash
# Przykładowy backup PostgreSQL (planowane)
pg_dump -U gastrospot gastrospot_db > backup_$(date +%Y%m%d).sql

# Automatyczny backup przez cron (codziennie o 3:00)
0 3 * * * pg_dump -U gastrospot gastrospot_db > /backups/gastrospot_$(date +\%Y\%m\%d).sql
```

---

## Monitorowanie

```bash
# Status kontenerów
docker compose ps

# Użycie zasobów
docker stats

# Health check co minutę (przykład cron)
* * * * * curl -sf http://localhost:8080/health || echo "GastroSpot DOWN" | mail -s "Alert" admin@firma.pl
```

---

## Checklist wdrożeniowy

- [ ] Serwer spełnia wymagania minimalne
- [ ] Docker i Docker Compose zainstalowane
- [ ] Plik `.env` skonfigurowany (domena, porty)
- [ ] `Caddyfile` skonfigurowany z domeną produkcyjną
- [ ] DNS domeny wskazuje na IP serwera
- [ ] Porty 80 i 443 otwarte w firewall
- [ ] `docker compose up --build -d` uruchomiony pomyślnie
- [ ] Health check zwraca `{"status":"Healthy"}`
- [ ] HTTPS działa (`curl -I https://twojadomena.pl`)
- [ ] Aplikacja dostępna przez przeglądarkę

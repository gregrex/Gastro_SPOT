# Uruchamianie przez Docker — GASTRO-SPOT

## Wymagania wstępne

| Narzędzie | Wersja | Polecenie weryfikacji |
|-----------|--------|----------------------|
| Docker Desktop | 24.x+ | `docker --version` |
| Docker Compose | v2.x+  | `docker compose version` |

.NET SDK **nie jest potrzebny** do uruchomienia przez Docker.

Automatyczna weryfikacja:
```powershell
.\tools\check-prerequisites.ps1 -Docker
```

---

## Stos technologiczny (docker-compose)

```
┌─────────────────────────────────────────────────────┐
│  Caddy :80/:443   (reverse proxy + automatyczny TLS) │
│       ↓                                              │
│  web   :8080      (Blazor App + ASP.NET Core 10)     │
│       ↓                                              │
│  db    :5432      (PostgreSQL 16)                    │
└─────────────────────────────────────────────────────┘
```

Sieć wewnętrzna: `gastrospot`
Wolumeny: `db_data`, `caddy_data`, `caddy_config`

---

## Szybki start (3 kroki)

```powershell
# 1. Skopiuj konfigurację (tylko raz)
Copy-Item .env.example .env

# 2. Uruchom wszystko
docker compose up -d --build

# 3. Otwórz przeglądarkę
# http://localhost    (przez Caddy)
# http://localhost:8080  (bezpośrednio)
```

Login: **admin@gastrospot.local** / **Admin@1234**

Lub użyj skryptu automatycznego:
```powershell
.\tools\run-docker.ps1
```

Weryfikacja smoke (PowerShell / bash):

```powershell
.\tools\docker-verify.ps1
```

```bash
./tools/docker-verify.sh
```

---

## Konfiguracja (.env)

Skopiuj i dostosuj plik `.env`:

```bash
cp .env.example .env
```

Kluczowe zmienne:

| Zmienna | Domyślna | Opis |
|---------|----------|------|
| `WEB_PORT` | `8080` | Port aplikacji webowej |
| `CADDY_PORT` | `80` | Port HTTP Caddy |
| `CADDY_HTTPS_PORT` | `443` | Port HTTPS Caddy |
| `DOMAIN` | `localhost` | Domena (Caddy config) |
| `POSTGRES_DB` | `gastrospot` | Nazwa bazy danych |
| `POSTGRES_USER` | `gastrospot` | Użytkownik PostgreSQL |
| `POSTGRES_PASSWORD` | `change_this_in_production` | **Zmień w produkcji!** |
| `SEED_ADMIN_EMAIL` | `admin@gastrospot.local` | Email konta admina |
| `SEED_ADMIN_PASSWORD` | `Admin@1234` | Hasło admina (min. 8 znaków, cyfra) |

Pełny opis zmiennych: [ENV_REFERENCE.md](./ENV_REFERENCE.md)

---

## Uruchamianie

### Pierwsze uruchomienie (build + start)

```bash
docker compose up -d --build
```

### Kolejne uruchomienia (bez rebuild)

```bash
docker compose up -d
```

### Przebudowanie po zmianach kodu

```bash
docker compose down
docker compose up -d --build
```

---

## Baza danych

PostgreSQL startuje jako kontener `db`. Dane są persistowane w wolumenie `db_data`.

**Migracje i seed** uruchamiają się automatycznie gdy kontener `web` startuje.
Aplikacja czeka na healthcheck PostgreSQL przed startem.

Dane nie są tracone przy `docker compose down` (wolumen zostaje).
Dane są usuwane tylko przy `docker compose down -v`.

---

## Weryfikacja działania

```bash
# Status kontenerów
docker compose ps

# Health check
curl http://localhost:8080/health

# Logi aplikacji
docker compose logs web

# Logi na żywo
docker compose logs -f web

# Logi bazy
docker compose logs db
```

Lub użyj skryptu:
```powershell
.\tools\verify-running.ps1 -Docker
```

---

## Reverse proxy Caddy

`Caddyfile` konfiguruje Caddy jako proxy:

```
{$DOMAIN:localhost} {
    reverse_proxy web:8080
}
```

### Tryb dev (localhost)

Caddy serwuje HTTP na porcie 80. Brak certyfikatów TLS.

### Tryb produkcyjny (własna domena)

```env
# .env
DOMAIN=gastrospot.example.com
```

Caddy automatycznie uzyska certyfikat Let's Encrypt gdy:
- Domena wskazuje na serwer (DNS → publiczne IP)
- Porty 80 i 443 są otwarte w firewall

---

## Zatrzymywanie

```powershell
# Zatrzymaj kontenery (dane zachowane)
.\tools\stop-docker.ps1

# Zatrzymaj i usuń dane
.\tools\stop-docker.ps1 -Volumes

# Lub ręcznie:
docker compose down        # zachowaj dane
docker compose down -v     # usuń dane (wolumeny)
```

---

## Reset bazy danych

```powershell
.\tools\db-reset.ps1 -Docker   # zatrzymuje kontenery + usuwa wolumen db_data
.\tools\run-docker.ps1          # ponowne uruchomienie z czystą bazą
```

---

## Rozwiązywanie problemów

### Kontener `web` nie startuje

```bash
docker compose logs web
# Sprawdź błędy inicjalizacji
```

Najczęstsze przyczyny:
- PostgreSQL jeszcze nie gotowy (healthcheck nie zaliczył)
- Błędny connection string w `.env`

### Port 8080 lub 80 jest zajęty

Zmień w `.env`:
```env
WEB_PORT=9090
CADDY_PORT=8888
```

### Caddy nie może uzyskać certyfikatu TLS

- Domena musi wskazywać na publiczne IP serwera
- Porty 80 i 443 muszą być dostępne z internetu
- Sprawdź: `docker compose logs caddy`

### Błąd "Caddyfile not found"

Upewnij się, że jesteś w katalogu głównym projektu (zawiera `Caddyfile`).

### PostgreSQL restart loop

```bash
docker compose logs db
docker compose down -v   # usuń stary/zepsuty wolumen
docker compose up -d --build
```

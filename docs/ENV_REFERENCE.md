# ENV Reference — GASTRO-SPOT

Opis wszystkich zmiennych środowiskowych używanych przez projekt.
Plik `.env` (stworzony z `.env.example`) jest jedynym źródłem konfiguracji dla uruchomień Docker.

---

## Zmienne aplikacji webowej

| Zmienna | Domyślna | Wymagana w Docker | Opis |
|---------|----------|-------------------|------|
| `WEB_PORT` | `8080` | ✅ | Port, na którym kontener `web` jest dostępny na hoście |
| `APP_URL` | `http://localhost:8080` | opcjonalnie | Publiczny URL aplikacji (używany w e-mailach, jeśli skonfigurowane) |
| `ASPNETCORE_ENVIRONMENT` | `Production` | opcjonalnie | `Development` lub `Production` — wpływa na error pages, szczegółowość błędów |
| `ASPNETCORE_URLS` | `http://+:8080` | nie (auto) | Adresy, na których ASP.NET Core nasłuchuje wewnątrz kontenera |

---

## PostgreSQL (tylko Docker)

| Zmienna | Domyślna | Wymagana | Opis |
|---------|----------|----------|------|
| `POSTGRES_DB` | `gastrospot` | ✅ | Nazwa bazy danych PostgreSQL |
| `POSTGRES_USER` | `gastrospot` | ✅ | Użytkownik bazy danych |
| `POSTGRES_PASSWORD` | `change_this_in_production` | ✅ | Hasło bazy danych. **Zmień w produkcji!** |
| `DB_PORT` | `5432` | opcjonalnie | Port PostgreSQL na hoście (dla bezpośredniego dostępu / narzędzi) |

> Connection string jest budowany automatycznie przez `docker-compose.yml`:
> `Host=db;Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}`

---

## Seed / inicjalizacja

| Zmienna | Domyślna | Opis |
|---------|----------|------|
| `SEED_ADMIN_EMAIL` | `admin@gastrospot.local` | Email konta administratora tworzonego przy pierwszym starcie |
| `SEED_ADMIN_PASSWORD` | `Admin@1234` | Hasło konta admina. Min. 8 znaków, musi zawierać cyfrę. **Zmień w produkcji!** |

> Konto jest tworzone tylko raz (gdy nie istnieje). Zmiana wartości po pierwszym starcie nie aktualizuje hasła istniejącego konta.

---

## Caddy — Reverse Proxy

| Zmienna | Domyślna | Opis |
|---------|----------|------|
| `CADDY_PORT` | `80` | Port HTTP Caddy na hoście |
| `CADDY_HTTPS_PORT` | `443` | Port HTTPS Caddy na hoście |
| `DOMAIN` | `localhost` | Domena dla konfiguracji Caddy (użyta w `Caddyfile` jako `{$DOMAIN}`) |

> Przy `DOMAIN=localhost` Caddy serwuje tylko HTTP.
> Przy `DOMAIN=gastrospot.example.com` i publicznym IP Caddy automatycznie uzyska certyfikat TLS (Let's Encrypt).

---

## Lokalne dev (bez Docker)

Lokalnie nie używa się `.env` — konfiguracja pochodzi z `appsettings*.json` i `launchSettings.json`:

| Źródło | Klucz | Wartość domyślna |
|--------|-------|------------------|
| `launchSettings.json` | `applicationUrl` | `http://localhost:5103` |
| `appsettings.json` | `ConnectionStrings:DefaultConnection` | `""` (→ SQLite fallback) |
| `appsettings.json` | `Seed:AdminEmail` | `admin@gastrospot.local` |
| `appsettings.json` | `Seed:AdminPassword` | `Admin@1234` |

**SQLite fallback:** gdy `ConnectionStrings:DefaultConnection` jest pusty, aplikacja używa:
- Windows: `%TEMP%\gastrospot-dev.db`
- Linux/macOS: `/tmp/gastrospot-dev.db`

---

## Zmienne lokalne (override przez env)

Każdy klucz z `appsettings.json` można nadpisać przez zmienną środowiskową używając `__` jako separatora:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;..."
$env:Seed__AdminPassword = "NoweDemoHaslo1"
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

---

## .env.example — pełna zawartość

```env
# Application
WEB_PORT=8080
APP_URL=http://localhost:8080

# Database (PostgreSQL) — używane tylko w Docker
POSTGRES_DB=gastrospot
POSTGRES_USER=gastrospot
POSTGRES_PASSWORD=change_this_in_production
DB_PORT=5432

# Admin seed credentials (change for production!)
SEED_ADMIN_EMAIL=admin@gastrospot.local
SEED_ADMIN_PASSWORD=Admin@1234

# Caddy reverse proxy
CADDY_PORT=80
CADDY_HTTPS_PORT=443
DOMAIN=localhost

# ASP.NET Core
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:8080
```

---

## Checklist bezpieczeństwa (produkcja)

- [ ] `POSTGRES_PASSWORD` zmienione na silne, losowe hasło
- [ ] `SEED_ADMIN_PASSWORD` zmienione (min. 12 znaków, cyfra + wielka litera)
- [ ] `DOMAIN` ustawione na prawdziwą domenę
- [ ] Plik `.env` **nie jest commitowany** do repozytorium (`.gitignore` go ignoruje)
- [ ] `ASPNETCORE_ENVIRONMENT=Production` (blokuje szczegółowe stack trace)

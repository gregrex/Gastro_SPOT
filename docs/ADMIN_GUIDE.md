# Przewodnik administratora — GASTRO-SPOT

## Przegląd

Ten dokument skierowany jest do administratorów systemu GASTRO-SPOT. Opisuje konfigurację aplikacji, zarządzanie środowiskiem, diagnostykę oraz planowane funkcje administracyjne.

---

## Architektura systemu z perspektywy administratora

```
[Przeglądarka] ──── HTTPS ──── [Caddy Reverse Proxy]
                                        │
                                        ▼
                               [GastroSpot.Web]
                               Blazor Server (SignalR)
                                        │
                                        ▼
                               [GastroSpot.Shared]
                               Serwisy mock in-memory
```

**Brak zewnętrznych zależności runtime:**
- Brak bazy danych (dane w pamięci)
- Brak cache Redis
- Brak kolejki wiadomości
- Brak zewnętrznych API

---

## Konfiguracja aplikacji

### Pliki konfiguracyjne

| Plik | Środowisko | Opis |
|------|-----------|------|
| `appsettings.json` | Wszystkie | Bazowa konfiguracja |
| `appsettings.Development.json` | Development | Logi debug, szczegółowe błędy |
| `appsettings.Production.json` | Production | Logi minimalne, tryb produkcji |
| `.env` | Docker | Zmienne środowiskowe kontenerów |

### Konfiguracja logowania

`appsettings.Production.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.AspNetCore.SignalR": "Warning",
      "GastroSpot": "Information"
    }
  },
  "AllowedHosts": "*"
}
```

### Konfiguracja Blazor SignalR

Blazor Server wymaga utrzymania połączenia WebSocket. Parametry można dostosować w `Program.cs`:

```csharp
builder.Services.AddServerSideBlazor(options =>
{
    options.DetailedErrors = false; // false w Production!
    options.DisconnectedCircuitMaxRetained = 100;
    options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(3);
    options.JSInteropDefaultCallTimeout = TimeSpan.FromSeconds(60);
    options.MaxBufferedUnacknowledgedRenderBatches = 10;
});
```

---

## Zarządzanie środowiskiem

### Zmienne środowiskowe (produkcja)

```env
# Wymagane
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:8080

# Docker
WEB_PORT=8080
APP_URL=https://gastrospot.twojadomena.pl

# Opcjonalne (przyszłe wersje)
# DB_CONNECTION_STRING=...
# REDIS_URL=...
```

### Zmiana konfiguracji bez redeploymentu

Przez zmienne środowiskowe Docker:

```bash
# Edytuj .env
nano .env

# Restart serwisu (z nową konfiguracją)
docker compose up -d --force-recreate web
```

---

## System ról i uwierzytelnianie

### Stan obecny (v1.0.0)

> ⚠️ **Aplikacja nie posiada obecnie systemu uwierzytelniania ani autoryzacji.**

Wszystkie funkcje aplikacji są dostępne bez logowania. Jest to świadoma decyzja projektowa dla etapu MVP/demonstracyjnego.

### Roadmap uwierzytelniania (planowane wersje)

| Wersja | Planowana funkcja |
|--------|------------------|
| v1.1.0 | Podstawowe logowanie (login/hasło) |
| v1.2.0 | Role: `Administrator`, `Manager`, `Pracownik` |
| v1.3.0 | OAuth2 / OpenID Connect (Microsoft, Google) |
| v2.0.0 | Pełne RBAC, audyt logowania, 2FA |

### Planowane role (v1.2.0+)

| Rola | Uprawnienia |
|------|------------|
| `Administrator` | Pełny dostęp, zarządzanie użytkownikami, konfiguracja systemu |
| `Manager` | Zarządzanie restauracjami, menu, zamówieniami, raporty |
| `Pracownik` | Podgląd zamówień, aktualizacja statusów |
| `Gość` | Tylko podgląd (read-only) |

---

## Diagnostyka i monitorowanie

### Health Check

```bash
# Prosty test dostępności
curl http://localhost:5103/health

# Z formatowaniem JSON
curl -s http://localhost:5103/health | python3 -m json.tool

# Test przez Docker
docker exec gastrospot_web_1 curl -s http://localhost:8080/health
```

### Logi aplikacji

```bash
# Docker — logi na żywo
docker compose logs -f web

# Docker — ostatnie 100 linii
docker compose logs --tail=100 web

# systemd (bez Docker)
journalctl -u gastrospot -f
journalctl -u gastrospot --since "1 hour ago"
```

### Metryki systemowe

```bash
# Użycie CPU/RAM przez kontener
docker stats gastrospot_web_1

# Szczegóły kontenera
docker inspect gastrospot_web_1

# Połączenia sieciowe
netstat -tlnp | grep 5103
```

---

## Zarządzanie danymi

### Obecny stan (in-memory mock)

Dane inicjalizowane przy starcie:
- 3 restauracje
- 5 zamówień (różne statusy)
- Pozycje menu dla każdej restauracji

**Reset danych:** Wystarczy zrestartować aplikację.

```bash
docker compose restart web
```

### Modyfikacja danych startowych (seed)

Dane seed zdefiniowane są w `GastroSpot.Shared/Services/Mock*Service.cs`. Aby zmienić dane demonstracyjne, edytuj odpowiedni plik serwisu i przebuduj aplikację.

---

## Aktualizacje systemu

### Procedura aktualizacji (Docker)

```bash
# 1. Zatrzymaj aplikację
docker compose stop web

# 2. Utwórz backup konfiguracji
cp .env .env.backup.$(date +%Y%m%d)

# 3. Pobierz nową wersję kodu
git pull origin main

# 4. Sprawdź zmiany w .env.example
diff .env.example .env

# 5. Przebuduj i uruchom
docker compose up --build -d web

# 6. Weryfikacja
curl http://localhost:8080/health
docker compose logs --tail=20 web
```

### Rollback

```bash
git log --oneline -5
git checkout <POPRZEDNI_COMMIT_SHA>
docker compose up --build -d web
```

---

## Bezpieczeństwo

### Aktualny stan bezpieczeństwa

- Brak uwierzytelniania (planowane w v1.1.0)
- Brak danych wrażliwych (mock data)
- Brak połączeń z zewnętrznymi API
- HTTPS przez Caddy (produkcja)

### Zalecenia dla środowiska produkcyjnego

1. **Ustaw Caddy jako reverse proxy** — nie wystawiaj portu 5103/8080 bezpośrednio
2. **Ogranicz dostęp przez firewall** — pozwól na ruch tylko przez port 80/443
3. **Monitoruj logi** — wykrywaj anomalie w dostępie
4. **Regularnie aktualizuj** — śledź security patches dla .NET i Caddy
5. **Ustaw timeout sesji SignalR** — zapobiega wiszącym połączeniom

### Nagłówki bezpieczeństwa HTTP (Caddy)

```
Strict-Transport-Security "max-age=63072000; includeSubDomains"
X-Content-Type-Options nosniff
X-Frame-Options SAMEORIGIN
Referrer-Policy strict-origin-when-cross-origin
Content-Security-Policy "default-src 'self'; script-src 'self' 'unsafe-inline' 'unsafe-eval'; style-src 'self' 'unsafe-inline'"
```

---

## Kontakt i eskalacja

W przypadku problemów produkcyjnych:

1. Sprawdź logi: `docker compose logs web`
2. Sprawdź health check: `curl /health`
3. Sprawdź zasoby: `docker stats`
4. Zrestartuj serwis: `docker compose restart web`
5. W razie braku rozwiązania — rollback do poprzedniej wersji

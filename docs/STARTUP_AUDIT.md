# Startup Audit — GASTRO-SPOT

Data audytu: 2026-03-17  
Audytor: Autonomous Agent (Senior Full-Stack + DevOps)

---

## 1. Stan przed audytem

### Co działało

| Obszar | Stan |
|--------|------|
| Lokalne uruchomienie (`dotnet run`) | ✅ działało |
| SQLite auto-fallback | ✅ działało |
| Docker compose (web + db + caddy) | ✅ działało |
| Health endpoint `/health` | ✅ działało |
| Testy jednostkowe (113) | ✅ zielone |
| Testy E2E (51) | ✅ zielone |

### Problemy i luki (przed audytem)

| Problem | Priorytet | Opis |
|---------|-----------|------|
| **Dokumentacja niezgodna z kodem** | P0 | `RUN_LOCAL.md` twierdziło że app używa "mock in-memory services" i "dane resetują się przy restarcie" — fałszywe (EF Core + SQLite persystuje dane) |
| **Brak README.md** | P0 | Projekt nie miał pliku README.md w katalogu głównym |
| **Brak TROUBLESHOOTING.md** | P1 | Brak scentralizowanego przewodnika diagnostycznego |
| **Brak ENV_REFERENCE.md** | P1 | Zmienne środowiskowe nie były opisane |
| **Brak DEMO_LOGIN.md** | P1 | Dane logowania nie były zebranie w jednym miejscu |
| **Brak skryptów run/stop/db** | P1 | Istniały tylko `verify.ps1` i `docker-verify.ps1` — brak `run-local`, `run-docker`, `stop-*`, `db-init`, `db-reset` |
| **Brak check-prerequisites** | P1 | Brak skryptu weryfikacji środowiska |
| **QUICK_START.md nieaktualny** | P2 | Opisywał wczesną fazę projektu bez EF Core, Identity, bazy |
| **RUN_DOCKER.md niezgodny** | P1 | Opisywał stary docker-compose bez PostgreSQL i Caddy |
| **Brak FIRST_RUN_CHECKLIST.md** | P1 | Brak checklisty dla nowego użytkownika |

---

## 2. Co zostało naprawione

### Dokumentacja

| Plik | Akcja | Zmiany |
|------|-------|--------|
| `docs/RUN_LOCAL.md` | **Przepisany** | Usunięto fałszywe info o mock services; dodano info o SQLite, lokalizacji DB, logowaniu, persystencji danych |
| `docs/RUN_DOCKER.md` | **Przepisany** | Dostosowano do aktualnego compose (PostgreSQL + Caddy); dodano opis stosu, konfiguracji, resetowania DB |
| `README.md` | **Utworzony** | Quick Start (lokalny + Docker), linki do docs, struktura projektu, technologia |
| `docs/DEMO_LOGIN.md` | **Utworzony** | Dane logowania, role, wymagania hasła, reset awaryjny |
| `docs/FIRST_RUN_CHECKLIST.md` | **Utworzony** | Ścieżka A (lokalnie) i B (Docker) z checkbox'ami |
| `docs/TROUBLESHOOTING.md` | **Utworzony** | 15+ typowych problemów z objawem, przyczyną, naprawą |
| `docs/ENV_REFERENCE.md` | **Utworzony** | Opis wszystkich zmiennych, SQLite fallback, checklist bezpieczeństwa |

### Skrypty narzędziowe (tools/)

| Skrypt | Opis |
|--------|------|
| `check-prerequisites.ps1/.sh` | Weryfikacja .NET SDK, Docker, portów — czytelne komunikaty z linkami |
| `run-local.ps1/.sh` | Start lokalny z prereq check, info o DB, URL |
| `run-docker.ps1/.sh` | Start Docker: prereqs, `.env` auto-create, build, healthcheck wait, URL summary |
| `verify-running.ps1/.sh` | Smoke test działającej aplikacji: `/health` + kluczowe trasy |
| `stop-local.ps1/.sh` | Zatrzymanie procesu na porcie 5103 |
| `stop-docker.ps1/.sh` | `docker compose down` (z opcją `-Volumes`) |
| `db-init.ps1/.sh` | Informacja o stanie DB (lokalnie) lub start kontenera db (Docker) |
| `db-reset.ps1/.sh` | Usunięcie SQLite file lub `docker compose down -v`, z potwierdzeniem |

---

## 3. Architektura uruchomienia

### Tryb lokalny

```
User
  └→ dotnet run (GastroSpot.Web)
       ├→ EF Core migrations (auto, startup)
       ├→ Identity seed (admin user, auto)
       └→ SQLite: %TEMP%\gastrospot-dev.db
          (persists between restarts)
```

Port: **5103** | Login: admin@gastrospot.local / Admin@1234

### Tryb Docker

```
User → Caddy :80/:443
          └→ web :8080 (Blazor App)
                └→ db :5432 (PostgreSQL 16)
                     └→ volume: db_data
```

Port Caddy: **80** | Port direct: **8080** | Login: admin@gastrospot.local / Admin@1234

---

## 4. Ścieżka minimalnego startu

**Lokalnie (3 kroki, 2 minuty):**
1. Zainstaluj .NET 10 SDK
2. `cd GastroSpot.Web && dotnet run`
3. Otwórz http://localhost:5103, zaloguj: admin@gastrospot.local / Admin@1234

**Docker (4 kroki, 5-10 minut przy cold build):**
1. Zainstaluj Docker Desktop
2. `Copy-Item .env.example .env`
3. `docker compose up -d --build`
4. Otwórz http://localhost, zaloguj: admin@gastrospot.local / Admin@1234

---

## 5. Ocena procesu uruchomienia (po audycie)

| Kryterium | Ocena | Uwagi |
|-----------|-------|-------|
| Liczba kroków (lokalnie) | ⭐⭐⭐⭐⭐ | 2 kroki (lub 1 przez skrypt) |
| Automatyzacja DB | ⭐⭐⭐⭐⭐ | Migracje + seed automatyczne na starcie |
| Dokumentacja | ⭐⭐⭐⭐ | Kompletna, aktualna |
| Diagnostyka błędów | ⭐⭐⭐⭐ | TROUBLESHOOTING.md + skrypty verify |
| Konfiguracja | ⭐⭐⭐⭐ | .env.example + ENV_REFERENCE.md |
| Powtarzalność | ⭐⭐⭐⭐⭐ | db-reset + seed = deterministyczny stan |

---

## 6. Znane ryzyka i ograniczenia

| Ryzyko | Poziom | Mitygacja |
|--------|--------|-----------|
| SQLite nie obsługuje współbieżności produkcyjnej | Niski (dev only) | W Docker używany jest PostgreSQL |
| Docker healthcheck czeka do 120s przy cold start | Średni | Normalny czas pierwszego budowania obrazu |
| MAUI App (mobilna) — ograniczone wsparcie | Niski | Nie jest częścią krytycznej ścieżki |
| `.env` z domyślnymi hasłami w produkcji | Wysoki | Jasna dokumentacja, checklist bezpieczeństwa |
| Brak HTTPS lokalnie (tylko HTTP) | Niski (dev only) | `dotnet dev-certs https --trust` opisane w TROUBLESHOOTING |

---

## 7. Co warto zrobić dalej (P2)

| Zadanie | Priorytet | Uzasadnienie |
|---------|-----------|--------------|
| Playwright smoke test na CI/CD (GitHub Actions) | P2 | Automatyczne weryfikacja po każdym push |
| `docker-compose.override.yml` dla dev | P2 | Port mapowanie lokalne, volume mounts do hot-reload |
| Health check z informacją o stanie DB | P2 | Obecnie `/health` nie sprawdza połączenia z bazą |
| Zmiana hasła admina przez UI (wymuszona przy pierwszym logowaniu) | P2 | Bezpieczeństwo demo credentials |
| Dokumentacja wdrożenia na konkretne platformy (Fly.io, VPS, Azure) | P2 | Ułatwienie wdrożenia produkcyjnego |

---

## 8. Weryfikacja końcowa

```
✅ README.md z Quick Start (lokalny + Docker)
✅ docs/RUN_LOCAL.md — aktualny, zgodny z kodem
✅ docs/RUN_DOCKER.md — aktualny, opisuje PostgreSQL + Caddy
✅ docs/FIRST_RUN_CHECKLIST.md — ścieżka A i B
✅ docs/TROUBLESHOOTING.md — 15+ scenariuszy
✅ docs/ENV_REFERENCE.md — wszystkie zmienne opisane
✅ docs/DEMO_LOGIN.md — dane logowania + role + reset
✅ tools/check-prerequisites.ps1/.sh
✅ tools/run-local.ps1/.sh
✅ tools/run-docker.ps1/.sh
✅ tools/verify-running.ps1/.sh
✅ tools/stop-local.ps1/.sh
✅ tools/stop-docker.ps1/.sh
✅ tools/db-init.ps1/.sh
✅ tools/db-reset.ps1/.sh
✅ .env.example — kompletny
✅ Testy: 51/51 E2E + 113/113 Unit (zielone)
```

**Wynik: Projekt gotowy do przekazania nowemu użytkownikowi bez ukrytej wiedzy.**

# Audit Plan — GASTRO-SPOT

**Data:** 2026-03-30  
**Audytor:** Senior Full-Stack + QA + DevOps  
**Wersja:** 1.3.4-dev (aktualizacja)  
**Poprzedni status:** PRODUCTION_READINESS_REPORT.md — Frontend gotowy, mock data  

---

## Podsumowanie stanu

GASTRO-SPOT to aplikacja zarządzania restauracjami zbudowana w .NET 10 Blazor Web App (Interactive Server). Frontend jest kompletny i przetestowany (64 unit + 35 E2E testów). Aplikacja używa danych in-memory (mock). Brakuje infrastruktury produkcyjnej, uwierzytelniania i bazy danych.

### Wyniki bramek

| Bramka | Status | Szczegóły |
|--------|--------|-----------|
| Build (Web) | ✅ PASS | 0 errors, 0 warnings |
| Unit Tests | ✅ PASS | 113/113 |
| E2E Tests | ✅ PASS | 58/58 (pełny przebieg lokalny) |
| Docker | ❌ BLOCKED (środowisko) | Docker daemon niedostępny w bieżącej sesji |
| Auth | ✅ PASS | ASP.NET Identity + role |
| Real DB | ✅ PASS | EF Core (SQLite dev / PostgreSQL prod) |
| CI/CD | ✅ PASS | `.github/workflows/ci.yml` |
| Docs | ✅ PASS | komplet plików w `docs/` |

---

## P0 — Krytyczne (blokują produkcję)

### P0-001: Brak bazy danych — dane in-memory tracone po restarcie
- **Ryzyko:** KRYTYCZNE — dane produkcyjne niedostępne
- **Plik:** `GastroSpot.Shared/Services/` — `MockRestaurantService.cs`, `MockOrderService.cs`, `MockMenuItemService.cs`
- **Plan:** Dodać Entity Framework Core + SQLite/PostgreSQL, migracje, seed
- **Estymacja:** 3–5 dni (implementacja + testy)
- **Alternatywa (tymczasowa):** Eksport/import danych JSON, flagowanie jako "DEMO MODE"

### P0-002: Brak uwierzytelniania — wszystkie trasy publiczne
- **Ryzyko:** KRYTYCZNE — brak kontroli dostępu
- **Plik:** `GastroSpot.Web/Program.cs`
- **Plan:** ASP.NET Core Identity lub OIDC (Keycloak/Auth0)
- **Estymacja:** 3–5 dni (implementacja + testy autoryzacji)
- **Uwaga:** Widok `Settings.razor` wymaga roli Admin

### P0-003: Brak Dockera — brak konteneryizacji
- **Ryzyko:** WYSOKIE — brak przewidywalnego środowiska uruchomieniowego
- **Plan:** Dockerfile + docker-compose.yml + .env.example + Caddyfile
- **Status:** ✅ ZREALIZOWANE
- **Estymacja:** 0.5 dnia

---

## P1 — Ważne (utrudniają produkcję)

### P1-001: Brak CI/CD pipeline
- **Ryzyko:** WYSOKIE — ręczne wdrożenia, brak automatycznej bramki jakości
- **Plan:** GitHub Actions: build → unit test → E2E (w Dockerze) → deploy
- **Status:** ✅ ZREALIZOWANE — `.github/workflows/ci.yml`
- **Estymacja:** 1–2 dni

### P1-002: Brak eksportu raportów (PDF/Excel)
- **Ryzyko:** ŚREDNIE — ograniczone możliwości biznesowe
- **Status:** ✅ ZREALIZOWANE — eksport Excel (ClosedXML) + eksport CSV (JS interop) w `Reports/Index.razor`
- **Dotyczy:** `Reports/Index.razor`

### P1-003: E2E testy dla Menu (pozycje menu) — brak pokrycia
- **Ryzyko:** ŚREDNIE — CRUD menu bez testów automatycznych
- **Plan:** Dodać `MenuTests.cs` z testami dla `/restaurants/1/menu`
- **Status:** ✅ ZREALIZOWANE — 8 testów w `MenuTests.cs`

### P1-004: Brak structured logging (Serilog)
- **Ryzyko:** ŚREDNIE — trudna diagnostyka w produkcji
- **Plan:** Dodać `Serilog` z sinks: Console (JSON) + File
- **Status:** ✅ ZREALIZOWANE — `Serilog.AspNetCore` + `Serilog.Sinks.File` dodane do `Program.cs`
- **Plik:** `GastroSpot.Web/Program.cs`

### P1-005: Hardcoded port 5103 w testach E2E
- **Ryzyko:** NISKIE-ŚREDNIE — testy nieparametryzowalne
- **Status:** ✅ NAPRAWIONE — env var `GASTROSPOT_BASE_URL`
- **Plik:** `tests/GastroSpot.Tests.E2E/GastroSpotTestBase.cs`

### P1-006: Artefakty E2E w katalogu bin (nie /artifacts/e2e/)
- **Ryzyko:** NISKIE — trudne zbieranie artefaktów CI
- **Status:** ✅ NAPRAWIONE — video + trace w `/artifacts/e2e/`

### P1-007: Ustawienia aplikacji nie są trwałe
- **Ryzyko:** ŚREDNIE — ustawienia tracone po restarcie
- **Status:** ✅ ZREALIZOWANE — persystencja localStorage przez `IJSRuntime` w `Settings.razor`

### P1-008: E2E testy niezsynchronizowane z polonizacją UI (v1.3.x)
- **Ryzyko:** WYSOKI — fałszywe oczekiwania powodowały fałszywe pozytywne wyniki lub awarie CI
- **Pliki:** `RestaurantTests.cs`, `OrderTests.cs`, `MenuTests.cs`, `ReportsTests.cs`, `NavigationTests.cs`
- **Status:** ✅ NAPRAWIONE (v1.3.2) — ~30 oczekiwań tekstowych zaktualizowanych do polskich tytułów/nagłówków/placeholderów

### P1-009: Brakujące logowanie w SetUp fixture’ów E2E
- **Ryzyko:** WYSOKI — 4 fixture'y uzyskały dostęp do chronionych tras bez autentykacji
- **Pliki:** `RestaurantTests.cs`, `OrderTests.cs`, `MenuTests.cs`, `ReportsTests.cs`
- **Status:** ✅ NAPRAWIONE (v1.3.2) — dodano `[SetUp] LoginAsAdminAsync()` do wszystkich 4 fixture’ów

### P1-010: Brak pokrycia E2E dla Ustawień (FR-006)
- **Ryzyko:** ŚrEDNIE — kluczowa strona bez testów regresji
- **Status:** ✅ NAPRAWIONE (v1.3.2) — `SettingsTests.cs` z 5 testami (FR-006.1–4)

### P1-011: Brak skryptów bash dla pełnej bramki QA/Docker
- **Ryzyko:** ŚREDNIE — brak spójnego workflow na Linux/macOS i runnerach CI opartych o bash
- **Status:** ✅ NAPRAWIONE (v1.3.3-dev) — dodano `tools/verify.sh`, `tools/docker-verify.sh`, `tools/find-free-port.sh`

### P1-012: Niestabilna lokalna bramka `verify.ps1` (MSBuild lock/race)
- **Ryzyko:** WYSOKIE — fałszywe niepowodzenia quality gate blokujące walidację E2E
- **Status:** 🟡 W TRAKCIE — wdrożono mitigacje (serial build/test/publish, cleanup mappingów coverage, retry/fallback publish), ale środowiskowo występują nadal sporadyczne błędy locków MSBuild (`_DiscoverMvcApplicationParts`, `_CopyResolvedFilesToPublishPreserveNewest`)
- **Plan domknięcia:** uruchamiać gate w świeżym terminalu po `dotnet build-server shutdown` oraz dodać osobny krok hard-clean (`dotnet clean + usunięcie obj/bin`) przed buildem w skrypcie

---

## P2 — Ulepszenia (do następnej wersji)

### P2-001: MAUI — konflikt namespace `GastroSpot.MauiApp`
- **Opis:** `MauiApp` koliduje z klasą SDK — MAUI nie buduje się z głównego solution
- **Plan:** Dodać `GlobalUsings.cs` z `global using MauiApp = Microsoft.Maui.Hosting.MauiApp`
- **Status:** ✅ NAPRAWIONE — `GastroSpot.MauiApp/GlobalUsings.cs` dodany

### P2-002: Dashboard — N+1 ładowanie pozycji menu
- **Opis:** `Home.razor` ładuje pozycje menu dla każdej restauracji osobno w pętli
- **Plan:** Dodać `IMenuItemService.GetAllAsync()` lub aggregate method
- **Status:** ✅ NAPRAWIONE — `GetAllAsync()` dodane do interface + mock, `Home.razor` używa jednego wywołania

### P2-003: Brak paginacji w serwisach (zwracają wszystko)
- **Opis:** Przy dużej liczbie rekordów — wydajność i pamięć
- **Plan:** Dodać `PageRequest/PageResponse` do serwisów
- **Estymacja:** 1–2 dni (po P0-001)

### P2-004: E2E testy mobilne (MAUI/Appium)
- **Opis:** Brak automatycznych testów mobilnych
- **Plan:** Appium + MAUI.UITest dla kluczowych przepływów
- **Estymacja:** 3–5 dni (po P2-001)

### P2-005: Telemetria / monitoring (Application Insights lub OpenTelemetry)
- **Plan:** Dodać OTEL z exporterem do Prometheus/Grafana lub App Insights
- **Estymacja:** 1–2 dni

### P2-006: Internacjonalizacja (i18n)
- **Opis:** Teksty UI tylko po angielsku, mimo polskich użytkowników (Jan Kowalski w danych demo)
- **Plan:** Blazor localization + polskie tłumaczenia
- **Estymacja:** 2–3 dni

### P2-007: Dark/Light mode toggle
- **Opis:** Aplikacja jest tylko w trybie Dark — brak wyboru motywu
- **Plan:** `data-theme` toggle w Layout, persystencja w localStorage
- **Estymacja:** 0.5 dnia

---

## Kolejność realizacji

```
Sprint 1 (Infrastruktura): ✅ ZAKOŃCZONY
  P0-003 Docker ✅
  P1-006 E2E artefakty ✅
  P1-004 Serilog logging ✅
  P1-001 CI/CD pipeline ✅
  health-endpoint ✅

Sprint 1.5 (Quick wins): ✅ ZAKOŃCZONY
  P2-001 MAUI namespace fix ✅
  P2-002 Dashboard N+1 fix ✅
  P1-003 E2E testy Menu ✅
  P1-005 E2E BaseUrl env var ✅

Sprint 2 (Backend produkcyjny): ✅ ZAKOŃCZONY
  P0-001 Baza danych (EF Core + PostgreSQL) ✅
  P0-002 Uwierzytelnianie (ASP.NET Identity) ✅
  P1-007 Trwałe ustawienia (localStorage) ✅
  P1-002 Eksport raportów (Excel + CSV) ✅

Sprint 3 (Synchronizacja testów E2E): ✅ ZAKOŃCZONY
  P1-008 Polonizacja oczekiwań testów ✅
  P1-009 [SetUp] LoginAsAdminAsync() w 4 fixture'ach ✅
  P1-010 SettingsTests.cs (FR-006) ✅
  FR-002.5 RestaurantDetails_DeleteButton test ✅
  NU1510 ostrzeżenie — usunięta zbędna referencja ✅

Sprint 4 (Jakość i Mobile):
  P1-011 Bash QA scripts ✅
  P1-012 Stabilizacja verify.ps1 🟡
  P2-003 Paginacja
  P2-004 MAUI E2E testy
  P2-005 Telemetria
```

---

## Macierz ryzyk

| Ryzyko | Prawdopodobieństwo | Wpływ | Mitigacja |
|--------|--------------------|-------|-----------|
| Dane tracone (mock) | PEWNE | KRYTYCZNY | P0-001: EF Core + DB |
| Nieautoryzowany dostęp | PEWNE | KRYTYCZNY | P0-002: Auth |
| Błędy w produkcji bez logów | WYSOKIE | WYSOKI | P1-004: Serilog |
| Testy flakey (timeout Blazor) | ŚREDNIE | ŚREDNI | Zwiększyć timeouty, retry |
| MAUI nie buduje się | PEWNE | NISKI | P2-001 |

---

## Definicja Done (DoD) dla P0+P1

- [ ] Brak P0 w: UI/UX, biznes/traceability, jakość repo, testy
- [ ] Build + testy zielone (web: unit + E2E)  
- [ ] Docker: `docker compose up` → aplikacja dostępna
- [ ] Health check: `GET /health` → `{"status":"Healthy"}`
- [ ] Dokumentacja kompletna (BUILD, RUN_LOCAL, RUN_DOCKER, DEPLOY, QA_GUIDE)
- [ ] E2E artefakty (video + trace) w `/artifacts/e2e/`
- [ ] RCM: zero GAP dla wymagań P0

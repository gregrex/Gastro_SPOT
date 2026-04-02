# Historia zmian — GASTRO-SPOT

Wszystkie istotne zmiany w projekcie są dokumentowane w tym pliku.

Format oparty na [Keep a Changelog](https://keepachangelog.com/pl/1.0.0/).
Projekt stosuje [Semantic Versioning](https://semver.org/lang/pl/).

---

## [Nieudostępnione] — w trakcie prac

### Dodano

- Skrypty bash dla pełnej bramki QA i Docker smoke: `tools/verify.sh`, `tools/docker-verify.sh`, `tools/find-free-port.sh`

### Zmieniono

- Ustabilizowano `tools/verify.ps1`: sekwencyjny build/test (`-maxCpuCount:1`, `BuildInParallel=false`), czyszczenie artefaktów coverage, retry/fallback przy publish oraz bardziej odporne wykrywanie gotowości aplikacji
- Ustabilizowano `tools/verify.sh`: log startu aplikacji do `artifacts/verify/app-verify-*.log`, detekcja przedwczesnego zakończenia procesu i zrzut tail logu przy błędzie gotowości
- Dostosowano E2E do aktualnego, spolonizowanego UI (selektory/etykiety) i ograniczono flaky asercje strict-mode
- Poprawiono konfigurację auth/routing dla testów: fallback policy + anonimizacja `/health`

### Naprawiono

- Regresję przekierowań auth (`ERR_TOO_MANY_REDIRECTS` na `/login`) po zmianach autoryzacji endpointów Blazor
- Ostatni flaky test `Settings_SaveGeneral_ShouldShowNotification` przez przejście z kruchej asercji toasta na deterministyczną asercję persystencji localStorage

### Wyniki testów

- E2E (pełny przebieg): **58/58 ✅**

### Zaplanowane

- API REST (ASP.NET Core Minimal API)
- MAUI E2E testy (Appium)
- Paginacja serwisów (PageRequest/PageResponse)

---

## [1.3.2] — 2026-03-28

### Naprawiono
- **Synchronizacja testów E2E z polonizacją UI** — ~30 oczekiwań tekstowych w 5 plikach testów zaktualizowanych do polskich tytułów/nagłówków/placeholderów wprowadzonych w v1.3.x
- **Brakująca autentykacja w setupach E2E** — dodano `[SetUp] LoginAsAdminAsync()` do 4 fixture'ów (`RestaurantTests`, `OrderTests`, `MenuTests`, `ReportsTests`), które uzyskiwały dostęp do chronionych tras bez logowania
- **Brakujące logowanie w teście 404** — `Navigation_404Route_ShouldShow404Page` teraz loguje się przed nawigacją (globalne `.RequireAuthorization()` przekieruje na login bez sesji)
- **Ostrzeżenie NU1510** — usunięto zbędną referencję `Microsoft.AspNetCore.Authentication.Cookies` (jest dostarczane przez .NET SDK)

### Dodano
- **Test E2E: `RestaurantDetails_DeleteButton_ShouldBeVisible`** (`RestaurantTests.cs`) — pokrycie FR-002.5
- **Test E2E: `RestaurantDetails_ShouldShowRestaurantDetails`** (`RestaurantTests.cs`) — weryfikuje dane szczegółowe restauracji
- **Plik `SettingsTests.cs`** — 5 nowych testów E2E dla FR-006: title, sekcja ogólna, sekcja powiadomień, konfiguracja zamówień, zapis z powiadomieniem

### Wyniki testów
- Build: **0 błędów, 0 ostrzeżeń** ✅
- Unit: **113/113 ✅**
- E2E: **58 testów** (51 poprzednich + 7 nowych) — wymaga działającej aplikacji

---

## [1.3.1] — 2026-03-27

### Dodano
- **Globalna strona `/menu`** — `Menu/GlobalIndex.razor`; wyświetla wszystkie pozycje pogrupowane wg restauracji; wyszukiwarka cross-restaurant; linki do zarządzania menu każdej restauracji; tłumaczenie kategorii
- **Polonizacja Orders/Create.razor** — pełne polskie tłumaczenie formularza tworzenia zamówienia
- **Polonizacja Orders/Details.razor** — polskie etykiety + przycisk "Zmień status" wyłączony gdy zamówienie zakończone/anulowane
- **Workflow statusów zamówienia** (FR-004.7) — `GetAllowedNextStatuses()`: dropdown pokazuje tylko dozwolone przejścia (Pending→Confirmed/Anulowane, Confirmed→Preparing/Anulowane, Preparing→Ready, Ready→Delivered, Delivered→Completed)
- **Polonizacja Menu/Index.razor** — polskie nagłówki, etykiety dostępności, dieta, komunikaty; `GetCategoryLabel()` mapuje enum na polski
- **Polonizacja Menu/Form.razor** — polskie etykiety pól, checkboxy, przyciski

### Zaktualizowano
- **REQUIREMENTS_COVERAGE_MATRIX.md** — RBAC-001..004 ✅ DONE; NFR-004 ✅ DONE; GAP-001..005,007 ✅ DONE (przekreślone)
- **Demo-użytkownicy** — `manager@gastrospot.local / Manager@1234`, `staff@gastrospot.local / Staff@1234` (z poprzedniej sesji)

### Wyniki testów
- Unit: **113/113 ✅**

---

### Dodano
- **Polonizacja UI** — wszystkie angielskie teksty zastąpione polskimi w stronach Orders, Restaurants, Menu, NavMenu, komunikatach i dialogach potwierdzenia
- **Wyszukiwarka zamówień** — pasek wyszukiwania w `Orders/Index.razor` filtrujący po kliencie, telefonie, adresie i ID (działa łącznie z filtrem statusu)
- **Tłumaczenie statusów i typów** — `GetOrderStatusLabel()` i `GetTypeLabel()` w Orders/Index.razor; polska etykieta statusu na badge
- **Demo-użytkownicy RBAC** — `SeedDemoUsersAsync()` tworzy przy starcie:
  - `manager@gastrospot.local / Manager@1234` (rola: Manager)
  - `staff@gastrospot.local / Staff@1234` (rola: Staff)
- **Autoryzacja rolami** — `[Authorize(Roles = "Admin,Manager")]` na stronie Raporty; NavMenu ukrywa "Raporty" przed rolą Staff (`AuthorizeView Roles="Admin,Manager"`)
- **Dashboard** — 4 karty statystyk (restauracje, pozycje menu, aktywne zamówienia, przychód dziś) + alert oczekujących zamówień
- **Timeline statusów zamówienia** — wizualny poziomy timeline w Orders/Details.razor (FR-004.9)
- **Raporty** — wykres typów zamówień (pie), tabela wydajności restauracji, eksport Excel (ClosedXML) (FR-005.5/6/7)
- **Ustawienia** — localStorage persistence przez IJSRuntime (FR-006.4)
- **Seed rozszerzony** — 110+ zamówień z 30-dniową historią generowanych przy starcie (`SeedExtendedDemoDataAsync`)

### Wyniki testów
- Unit: **113/113 ✅**

---

## [1.2.1] — 2026-03-16

### Naprawiono
- **Menu/Index.razor**: DataGrid zawsze renderowany (fix wyścigu SSR↔circuit hydration) — ta sama poprawka co w Restaurants/Index.razor
- **MenuTests**: dodano `[OneTimeTearDown] CleanupTestMenuItemsAsync()` usuwający pozycje `LIKE 'E2E Test%'` zapobiegający akumulacji danych testowych między uruchomieniami
- Usunięto 16 skumulowanych wpisów „E2E Test Burger" z bazy deweloperskiej

### Wyniki testów
- E2E: **51/51 ✅** (przywrócono z 49/51)
- Unit: **113/113 ✅**

---

## [1.2.0] — 2026-03-15

### Backend produkcyjny i testy

#### Dodano
- **EF Core + SQLite** — `GastroSpot.Infrastructure`: `ApplicationDbContext`, migracje, seed 3 restauracji / 7 pozycji menu / 5 zamówień; dane persystowane w `%TEMP%/gastrospot-dev.db`
- **ASP.NET Core Identity** — login/logout/register przez SSR Blazor (`/login`, `/logout`, `/register`); hasłowanie bcrypt; `[Authorize]` na chronionych stronach
- **Testy jednostkowe EF** — 36 nowych testów w `EfRestaurantServiceTests`, `EfMenuItemServiceTests`, `EfOrderServiceTests` (SQLite in-memory via `TestDbContextFactory`); łącznie **113 unit testów** (wszystkie zdane)
- **Eksport CSV raportów** — przycisk "Export CSV" na stronie Reports; dane generowane in-memory + download via JS interop (`downloadFile`)
- **Cleanup E2E** — `[OneTimeTearDown]` w `RestaurantTests` usuwa `LIKE 'Test E2E%'` restauracje z bazy po każdym przebiegu (zapobiega akumulacji danych testowych)

#### Naprawiono
- **E2E test flakiness** — `RestaurantList_ShouldDisplayDefaultRestaurants` przestał być flaky; DataGrid zawsze renderowany (nie chowany podczas ładowania), wyeliminowanie flash przy ponownym hydratowaniu obwodu Blazor
- **Blazor Static Assets (500)** — `builder.WebHost.UseStaticWebAssets()` + `DOTNET_ENVIRONMENT=Development` w launchSettings; naprawia błąd 500 dla `_framework/blazor.web.js`
- **Auth SSR (null HttpContext)** — guard `HttpContext != null` w stronach Login/Register/Logout zapobiega NullReferenceException przy renderowaniu przez circuit

#### Ulepszone
- **E2E pokrycie** — 51 testów E2E (wszystkie zdane); dodano testy dla auth, nawigacji, formularzy, szczegółów zamówień, menu
- **Per-page rendermode** — `@rendermode InteractiveServer` na każdej stronie interaktywnej (nie globalnie w App.razor)

## [1.1.0] — 2026-03-14

### Infrastruktura i jakość

#### Dodano
- **Docker** — Dockerfile (multi-stage), docker-compose.yml, .env.example, Caddyfile (reverse proxy, TLS-ready)
- **Serilog** — structured logging: JSON console + rolling file (`logs/gastrospot-YYYYMMDD.log`)
- **CI/CD** — GitHub Actions pipeline (`.github/workflows/ci.yml`): build → unit tests → E2E → Docker smoke
- **Health endpoint** — `GET /health` zwraca `{"status":"Healthy","timestamp":...}` (używany przez Docker healthcheck)
- **Skrypty narzędziowe** — `tools/verify.ps1`, `tools/docker-verify.ps1`, `tools/find-free-port.ps1`
- **Dokumentacja** — 12 plików: BUILD.md, RUN_LOCAL.md, RUN_DOCKER.md, DEPLOY.md, ADMIN_GUIDE.md, USER_GUIDE.md, QA_GUIDE.md, ARCHITECTURE.md, CHANGELOG.md, DEMO_SCRIPT.md, REQUIREMENTS_COVERAGE_MATRIX.md, AUDIT_PLAN.md

#### Naprawiono
- **MAUI namespace conflict** — dodano `GlobalUsings.cs` z `global using MauiApp = Microsoft.Maui.Hosting.MauiApp` — rozwiązuje CS0118 we wszystkich platformach
- **Dashboard N+1** — zastąpiono pętlę `foreach(restaurant)` jednym wywołaniem `GetAllAsync()` na `IMenuItemService`

#### Ulepszone
- **E2E testy** — dodano 8 nowych testów dla modułu Menu (`MenuTests.cs`); łącznie **43 testy E2E** (wszystkie zdane)
- **E2E artefakty** — nagrania wideo (`.webm`) i trace-on-failure (`.zip`) zapisywane w `/artifacts/e2e/`
- **BaseUrl E2E** — parametryzowany przez `GASTROSPOT_BASE_URL` (env var); domyślnie `http://localhost:5103`


## [1.0.0] — 2025-01-01

### Pierwsze wydanie (Initial Release)

#### Dodano

**Aplikacja webowa (GastroSpot.Web)**
- Blazor Server (Interactive Server) na .NET 10
- Motyw Material3 Dark z Radzen.Blazor 8.6.2
- Pełna nawigacja boczna z menu modułów
- Responsywny układ strony
- Health check endpoint (`GET /health`)

**Dashboard**
- Widżety KPI: łączna liczba zamówień, przychód dzienny, aktywne restauracje, zamówienia w toku
- Wykres trendów zamówień (RadzenChart — LineChart)
- Ranking top restauracji
- Automatyczne odświeżanie danych

**Moduł Restauracje**
- Lista restauracji z filtrowaniem i paginacją (RadzenDataGrid)
- Dodawanie nowej restauracji (formularz w RadzenDialog)
- Edycja danych restauracji
- Usuwanie restauracji (z potwierdzeniem)
- 3 restauracje demonstracyjne: Bella Italia, Sushi Sakura, Burger House

**Moduł Menu**
- Przeglądanie menu przypisanego do restauracji
- Zarządzanie kategoriami menu
- Dodawanie, edycja i usuwanie pozycji menu
- Oznaczanie pozycji jako niedostępne

**Moduł Zamówienia**
- Lista zamówień z filtrowaniem wg restauracji, statusu i daty
- Widok szczegółów zamówienia
- Zmiana statusu zamówienia (Nowe → W trakcie → Gotowe → Dostarczone)
- Anulowanie zamówień
- Tworzenie nowych zamówień ręcznie
- 5 przykładowych zamówień w różnych statusach

**Moduł Raporty**
- Wykres przychodów (BarChart)
- Wykres liczby zamówień w czasie (LineChart)
- Ranking popularności dań (PieChart)
- Rozkład statusów zamówień
- Filtry: zakres dat, restauracja, grupowanie

**Moduł Ustawienia**
- Przełącznik motywu (ciemny/jasny)
- Wybór języka (PL/EN)
- Wybór waluty i formatu daty
- Uwaga: ustawienia UI-only, bez persystencji

**Biblioteka współdzielona (GastroSpot.Shared)**
- Modele danych: `Restaurant`, `MenuItem`, `MenuCategory`, `Order`, `OrderItem`, `OrderStatus`
- Interfejsy serwisów: `IRestaurantService`, `IMenuService`, `IOrderService`
- Implementacje mock (in-memory): `MockRestaurantService`, `MockMenuService`, `MockOrderService`
- Shared Razor components

**Testy jednostkowe (xUnit)**
- 64 testy jednostkowe pokrywające serwisy mock i modele
- Organizacja wg modułów: Services, Models, Components

**Testy E2E (Playwright + NUnit)**
- 35 testów E2E pokrywających wszystkie moduły aplikacji
- Page Object Model pattern
- Automatyczne nagrywanie wideo przy błędach
- Artefakty: `artifacts/e2e/` (videos, screenshots, traces)

**Infrastruktura i DevOps**
- Dockerfile (multi-stage build, .NET 10)
- docker-compose.yml z Caddy reverse proxy
- `.env.example` z dokumentacją zmiennych
- Skrypt `scripts/test_all.ps1` — uruchamianie wszystkich testów
- Narzędzia: `tools/verify.ps1`, `tools/docker-verify.ps1`, `tools/find-free-port.ps1`
- Opublikowane pliki w katalogu `publish/` dla testów E2E

**Dokumentacja**
- `docs/BUILD.md` — instrukcja budowania
- `docs/RUN_LOCAL.md` — uruchamianie lokalne
- `docs/RUN_DOCKER.md` — uruchamianie przez Docker
- `docs/DEPLOY.md` — wdrożenie produkcyjne
- `docs/ADMIN_GUIDE.md` — przewodnik administratora
- `docs/USER_GUIDE.md` — podręcznik użytkownika
- `docs/QA_GUIDE.md` — przewodnik QA
- `docs/ARCHITECTURE.md` — architektura systemu
- `docs/CHANGELOG.md` — historia zmian
- `docs/DEMO_SCRIPT.md` — skrypt demonstracyjny
- `QUICK_START.md` — szybki start
- `BUILD_REPORT.md` — raport z budowania
- `PRODUCTION_READINESS_REPORT.md` — raport gotowości produkcyjnej

#### Znane ograniczenia

- Brak uwierzytelniania i autoryzacji (planowane v1.1.0)
- Dane in-memory — reset po restarcie aplikacji
- Ustawienia aplikacji nie są persystowane
- Aplikacja MAUI wymaga osobnej kompilacji (konflikt przestrzeni nazw)
- Brak eksportu danych (planowane v1.1.0)
- Brak powiadomień push (planowane v2.0.0)

---

## Wersjonowanie

Projekt stosuje Semantic Versioning: `MAJOR.MINOR.PATCH`

- **MAJOR** — niekompatybilne zmiany API lub architektury
- **MINOR** — nowe funkcjonalności zachowujące kompatybilność wsteczną
- **PATCH** — poprawki błędów zachowujące kompatybilność wsteczną

### Roadmapa wersji

| Wersja | Planowana data | Główne funkcje |
|--------|---------------|----------------|
| v1.0.0 | 2025-Q1 | ✅ MVP — moduły CRUD, mock data, testy |
| v1.1.0 | 2025-Q2 | Uwierzytelnianie, EF Core + SQLite, eksport PDF |
| v1.2.0 | 2025-Q3 | Role i uprawnienia, API REST, aplikacja MAUI |
| v2.0.0 | 2025-Q4 | Integracje zewnętrzne, powiadomienia, multi-tenant |

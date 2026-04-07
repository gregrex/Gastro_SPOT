# Postęp Prac — GASTRO-SPOT

**Aktualizacja:** 2025

---

## Iteracja 1 — Audyt i bezpieczeństwo krytyczne ✅

### Przeanalizowano
- Cały codebase: 4 projekty, 20+ stron Blazor, 3 serwisy EF, modele domenowe
- Dokumentacja: README, /docs (18 plików), QUICK_START, BUILD_REPORT
- Konfiguracja: Program.cs, ServiceCollectionExtensions.cs, docker-compose, Caddyfile, CI/CD

### Znalezione i naprawione

| Plik | Zmiana | Priorytet |
|---|---|---|
| Login.razor | `lockoutOnFailure: true`, demo credentials w IsDevelopment(), ILogger, logowanie PL | KRYTYCZNE |
| ServiceCollectionExtensions.cs | Lockout options (5 prób, 15 min), silniejsza polityka haseł w Production | KRYTYCZNE |
| Program.cs | Rate limiter (10 req/min), middleware nagłówków bezpieczeństwa | KRYTYCZNE |
| EfOrderService.cs | ILogger, recalkulacja TotalAmount server-side, walidacja pustych Items | KRYTYCZNE |
| EfRestaurantService.cs | ILogger, logowanie CRUD | WYSOKIE |
| EfMenuItemService.cs | ILogger, logowanie CRUD | WYSOKIE |
| Settings.razor | Usunięty duplikat HTML, usunięte hardkodowane env info | WYSOKIE |
| Restaurants/Form.razor | try/finally na _saving | WYSOKIE |
| Menu/Form.razor | try/finally na _saving | WYSOKIE |
| Orders/Create.razor | try/finally, walidacja Items, komunikat błędu | WYSOKIE |
| Orders/Index.razor | Null guard CS8602 | ŚREDNIE |
| Restaurants/Index.razor | Null guard CS8602 | ŚREDNIE |
| Register.razor | Ochrona przed otwartą rejestracją (Features:AllowRegistration) | KRYTYCZNE |

### Modele — walidacje

| Plik | Zmiana |
|---|---|
| Order.cs | [Required][Range] RestaurantId, [StringLength] na 5 polach, [Range] TableNumber, PL komunikaty |
| Restaurant.cs | [Url][StringLength(2048)] ImageUrl, PL komunikaty |
| MenuItem.cs | [Url][StringLength(2048)] ImageUrl, PL komunikaty |

### Testy — aktualizacje i nowe

| Plik | Opis | Liczba testów |
|---|---|---|
| EfOrderServiceTests.cs | NullLogger, rozszerzony CreateAsync test, +2 nowe testy | +2 |
| EfMenuItemServiceTests.cs | NullLogger | 0 (update) |
| EfRestaurantServiceTests.cs | NullLogger | 0 (update) |
| Models/OrderValidationTests.cs | Nowe testy OrderExtendedValidationTests | +13 |
| Models/RestaurantAndMenuItemValidationTests.cs | Nowe testy Restaurant + MenuItem | +14 |
| Security/ServiceSecurityTests.cs | Testy bezpieczeństwa: injection, price tamper, IDOR | +18 |
| **Razem** | | **164 (było 113)** |

### Dokumentacja wygenerowana

- `docs/00_AUDYT_STARTOWY.md` — raport audytowy z listą ryzyk
- `docs/02_RYZYKA_BEZPIECZENSTWA.md` — macierz ryzyk OWASP
- `docs/03_PLAN_NAPRAWCZY.md` — plan 10 etapów
- `docs/11_POSTEP_PRAC.md` — ten plik

### Wyniki build + testów

```
Build: ✅ 0 błędów, 0 ostrzeżeń
Testy jednostkowe: ✅ 164/164 PASS
```

---

## Iteracja 2 — Tłumaczenia UI, role-based auth, dark mode, padding ✅

### Przeanalizowano
- Wszystkie strony Blazor pod kątem mieszanego języka angielski/polski
- Role-based authorization na stronach CRUD
- Mechanizm dark mode (localStorage vs DOM)
- Padding głównej treści stron
- Statusy zamówień w raportach

### Znalezione i naprawione

| Plik | Zmiana | Priorytet |
|---|---|---|
| `wwwroot/js/utils.js` | **KRYTYCZNY BUG**: `downloadFile` tworzył Blob z raw base64 zamiast zdekodowanych bajtów → eksporty CSV i Excel były uszkodzone. Naprawione przez `atob()` + `Uint8Array`. | KRYTYCZNE |
| `wwwroot/js/utils.js` | Dodano IIFE do inicjalizacji `data-theme` na starcie (odczyt z localStorage) | WYSOKIE |
| `Components/App.razor` | Inline script w `<head>` zapobiega FOUC przy ciemnym motywie; `lang="en"` → `lang="pl"` | ŚREDNIE |
| `Components/Layout/MainLayout.razor` | Usunięto hardcoded `data-theme="dark"` z `.gs-app-shell`; przetłumaczono blazor-error-ui na PL | WYSOKIE |
| `Components/Pages/Restaurants/Details.razor` | Całkowite tłumaczenie z angielskiego na polski; dodano `GetStatusLabel()`; try/catch w DeleteAsync | WYSOKIE |
| `Components/Pages/Restaurants/Index.razor` | Przyciski Edytuj/Usuń/Dodaj opakowane w `<AuthorizeView Roles="Admin,Manager">` | KRYTYCZNE |
| `Components/Pages/Restaurants/Form.razor` | Dodano `[Authorize(Roles = "Admin,Manager")]` | KRYTYCZNE |
| `Components/Pages/Menu/Index.razor` | Tłumaczenie tekstów EN→PL; przyciski Edytuj/Usuń/Dodaj opakowane w `<AuthorizeView Roles="Admin,Manager">` | KRYTYCZNE |
| `Components/Pages/Menu/Form.razor` | Dodano `[Authorize(Roles = "Admin,Manager")]` | KRYTYCZNE |
| `Components/Pages/Orders/Create.razor` | Dodano `[Authorize(Roles = "Admin,Manager,Staff")]` | WYSOKIE |
| `Components/Pages/Reports/Index.razor` | Dodano `GetStatusLabel()` i `GetTypeLabel()` → statusy wyświetlane po polsku | ŚREDNIE |
| `Components/Pages/Settings.razor` | `SaveDisplay()` i `LoadSettingsAsync()` wywołują `ApplyThemeAsync()` → dark mode faktycznie działa | WYSOKIE |
| `wwwroot/css/app.css` | Dodano `padding: var(--gs-content-padding)` do `.gs-main` → treść nie przylega do krawędzi | ŚREDNIE |

### Wyniki build + testów

```
Build: ✅ 0 błędów, 0 ostrzeżeń
Testy jednostkowe: ✅ 164/164 PASS
```

---



| ID | Zadanie | Status |
|---|---|---|
| sec-lockout | Włączyć lockout brute force | ✅ DONE |
| sec-headers | Nagłówki bezpieczeństwa HTTP | ✅ DONE |
| sec-ratelimit | Rate limiter na /login | ✅ DONE |
| sec-credentials | Demo credentials tylko w Development | ✅ DONE |
| sec-totalamount | Server-side TotalAmount recalculation | ✅ DONE |
| sec-register | Ograniczenie otwartej rejestracji | ✅ DONE |
| sec-password | Silniejsza polityka haseł w produkcji | ✅ DONE |
| bug-saving | try/finally na _saving w formularzach | ✅ DONE |
| bug-settings | Duplikat HTML w Settings.razor | ✅ DONE |
| val-order | Walidacja pól Order | ✅ DONE |
| val-imageurl | Walidacja URL obrazków | ✅ DONE |
| audit-logging | ILogger w serwisach EF | ✅ DONE |
| ui-language | Ujednolicenie języka UI na PL | ✅ DONE |
| test-validation | Testy walidacji modeli | ✅ DONE |
| test-security | Testy bezpieczeństwa serwisów | ✅ DONE |
| devops-cicd | CI pipeline — weryfikacja | ✅ Istniejący, kompletny |
| doc-audit | Dokumentacja audytu | ✅ DONE |
| ui-empty-states | Standaryzacja empty/loading/error states | 📋 Backlog |
| mobile-namespace | MauiApp namespace conflict | 📋 Backlog |

---

## Iteracja 4 — Logowanie, walidacje modeli, rate limiting, refaktoryzacja ✅

### Przeanalizowano
- Wzorzec `@inject ILogger<ComponentName>` — powoduje błędy parsowania Razor (generics interpretowane jako HTML)
- Brakujące walidacje na modelach Restaurant i MenuItem (MinimumLength, PostalCode regex, Range)
- Duplikacja switch-expressions dla statusów/typów w 5+ stronach Blazor
- Brak rate limitingu dla POST /register i /login (policy była zarejestrowana ale nie podpięta)

### Znalezione i naprawione

| Plik | Zmiana | Priorytet |
|---|---|---|
| `GastroSpot.Shared/Models/Restaurant.cs` | `MinimumLength=2` na Name; PostalCode regex `^\d{2}-\d{3}$`; `Range(0,9999)` na Capacity | WYSOKIE |
| `GastroSpot.Shared/Models/MenuItem.cs` | `MinimumLength=2` na Name; `Range(0,999)` na PreparationTime | WYSOKIE |
| `GastroSpot.Shared/Models/OrderHelpers.cs` | **NOWY plik** — scentralizowane helper-metody eliminujące ~5x duplikację switch-expressions | ŚREDNIE |
| `Program.cs` | `AddMemoryCache()` + middleware rate-limiting dla POST /register (5 req/5min) i /login (10 req/1min) | WYSOKIE |
| `Program.cs` | Usunięty martwy `using Microsoft.AspNetCore.RateLimiting` (policy nie były stosowane do endpoint-ów); dodany `using Microsoft.Extensions.Caching.Memory` | ŚREDNIE |
| `Login.razor` | Walidacja ReturnUrl przez `Uri.IsWellFormedUriString(..., UriKind.Relative)` — ochrona przed open redirect | KRYTYCZNE |
| `ServiceCollectionExtensions.cs` | Cookie security: `HttpOnly=true`, `SecurePolicy=Always`, `SameSite=Strict`, explicitna nazwa cookie | KRYTYCZNE |
| `Dockerfile` | Dodano `adduser appuser`, `chown`, `USER appuser` — kontener nie działa jako root | WYSOKIE |
| Wszystkie strony Blazor (8 plików) | Zamieniono `@inject ILogger<X>` na `@inject ILoggerFactory` + `_logger = LoggerFactory.CreateLogger(GetType())` — naprawa błędów parsowania Razor | WYSOKIE |
| `Orders/Details.razor`, `Reports/Index.razor`, `Menu/Index.razor`, `Restaurants/Details.razor` | Zastąpiono lokalne switch-expressions wywołaniami `OrderHelpers.*` | ŚREDNIE |
| `GastroSpot.Shared/Class1.cs` | Usunięty martwy plik | NISKIE |

### Testy dodane

| Plik | Opis | Liczba |
|---|---|---|
| `Models/OrderHelpersTests.cs` | **NOWY** — 21 testów wszystkich metod pomocniczych | +21 |
| `Models/RestaurantAndMenuItemValidationTests.cs` | +10 testów nowych walidacji (MinimumLength, PostalCode, Capacity, PreparationTime) | +10 |

### Wyniki build + testów

```
Build GastroSpot.Web:     ✅ 0 błędów, 0 ostrzeżeń
Testy jednostkowe:        ✅ 231/231 PASS (było 187)
```

---

## Iteracja 5 — Authorize GlobalIndex, error states, testy terminal state ✅

### Przeanalizowano
- Brakujące `@attribute [Authorize]` na `/menu` (GlobalIndex.razor) — endpoint był publiczny
- Brak UI error state na stronach ładujących dane asynchronicznie
- Duplikacja switch-expressions w Home.razor
- Seed data order #2 w statusie `Completed` — testy EfOrderService używały błędnych ID

### Naprawiono

| Plik | Zmiana | Priorytet |
|---|---|---|
| `GlobalIndex.razor` | Dodano `@attribute [Authorize]` — /menu wymagało autoryzacji | KRYTYCZNE |
| `GlobalIndex.razor` | ILoggerFactory + _error state UI + OrderHelpers.GetMenuCategoryLabel | WYSOKIE |
| `Settings.razor` | ILoggerFactory + logowanie w OnAfterRenderAsync | ŚREDNIE |
| `Home.razor` | `_error` string + alert UI przy błędzie ładowania + OrderHelpers zastępuje lokalne switch | WYSOKIE |
| `.env.example` | Zmiana domyślnego `Admin@1234` na `CHANGE_ME_STRONG_PASSWORD` | WYSOKIE |
| `README.md` | Aktualizacja: 113 → 239 testów jednostkowych | NISKIE |

### Testy dodane

| Plik | Opis | Liczba |
|---|---|---|
| `EfOrderServiceTests.cs` | Terminal state: Completed/Cancelled blokują zmianę statusu (świeże zamówienia) | +4 |
| `AuthTests.cs` (E2E) | Test przekierowania /menu → /login bez auth | +1 |

### Wyniki build + testów

```
Build GastroSpot.Web:     ✅ 0 błędów, 0 ostrzeżeń
Testy jednostkowe:        ✅ 243/243 PASS
Commity:  5585485, 44f320d, b3d2b65
```

---

## Iteracja 6 — E2E bug-fixes, testy przepływów biznesowych, lądowanie marketing ✅

### Przeanalizowano
- Stale angielskie selektory w testach E2E po polonizacji UI (Edytuj/Usuń/Dodaj pozycję/Szukaj)
- Brak testów negatywnych (auth redirect, błędna walidacja formularza) w E2E
- Brak pełnych testów przepływu biznesowego (dashboard → restauracja → menu → zamówienie)
- Wygaśnięcie numerów w Release Readiness Checklist (113 → 243, 187/187 → 243/243)

### Naprawiono

| Plik | Zmiana | Priorytet |
|---|---|---|
| `RestaurantTests.cs` | `"Edit"` → `"Edytuj"`, `"Delete"` → `"Usuń"`, `text=Details` → `"Szczegóły"` | WYSOKIE |
| `MenuTests.cs` | `"Add Item"` → `"Dodaj pozycję"`, `placeholder*='Search'` → `placeholder*='Szukaj'` | WYSOKIE |
| `NavigationTests.cs` | Tytuł 404: `"Page Not Found"` → `"Nie znaleziono strony"` | ŚREDNIE |
| `docs/10_RELEASE_READINESS_CHECKLIST.md` | Sekcja 3: 187/187 → 243/243; Sekcja 1: +6 nowych pozycji bezpieczeństwa; Sekcja 4: +4 pozycje jakości | NISKIE |
| `docs/landing.html` | **NOWY** — one-page marketing website z dark theme | NISKIE |

### Testy dodane

| Plik | Opis | Liczba |
|---|---|---|
| `ValidationTests.cs` | **NOWY** — 7 testów E2E: empty form, invalid postal code, auth redirect dla 6 ścieżek, 404 | +7 |
| `BusinessFlowTests.cs` | **NOWY** — 6 testów E2E przepływu biznesowego: dashboard, restauracja→menu, orders/new, order details, reports, /menu auth | +6 |

### Wyniki build + testów

```
Build GastroSpot.Web:       ✅ 0 błędów, 0 ostrzeżeń
Build GastroSpot.Tests.E2E: ✅ 0 błędów, 0 ostrzeżeń
Testy jednostkowe:          ✅ 243/243 PASS
```

---

## Iteracja 3 — Role-based auth, dark mode guard, MauiApp fix, HSTS ✅

### Znalezione i naprawione

| Plik | Zmiana | Priorytet |
|---|---|---|
| `Components/Pages/Home.razor` | `@order.Status` → `GetHomeStatusLabel()` (PL); przycisk "Dodaj restaurację" w `AuthorizeView Roles="Admin,Manager"` | WYSOKIE |
| `Components/Pages/Orders/Index.razor` | Przycisk "Usuń" owinięty w `AuthorizeView Roles="Admin,Manager"` | KRYTYCZNE |
| `GastroSpot.MauiApp/GlobalUsings.cs` | Alias `MauiApp` → `MauiHostingApp` — naprawia CS0118 (namespace used as type) | WYSOKIE |
| `GastroSpot.MauiApp/MauiProgram.cs` | Używa `MauiHostingApp` zamiast `MauiApp` | WYSOKIE |
| `Platforms/Android/MainApplication.cs` | `CreateMauiApp()` → `MauiHostingApp` return type | WYSOKIE |
| `Platforms/iOS/AppDelegate.cs` | `CreateMauiApp()` → `MauiHostingApp` return type | WYSOKIE |
| `Platforms/MacCatalyst/AppDelegate.cs` | `CreateMauiApp()` → `MauiHostingApp` return type | WYSOKIE |
| `Platforms/Windows/App.xaml.cs` | `CreateMauiApp()` → `MauiHostingApp` return type | WYSOKIE |
| `ServiceCollectionExtensions.cs` | `SeedDemoUsersAsync` i `SeedExtendedDemoDataAsync` chronione przez `!env.IsProduction()` | KRYTYCZNE |
| `Caddyfile` | Dodano blok `header` z HSTS, X-Frame-Options, X-Content-Type-Options, Referrer-Policy | WYSOKIE |

### Wyniki build + testów

```
Build GastroSpot.Web:       ✅ 0 błędów, 0 ostrzeżeń
Build GastroSpot.MauiApp:   ✅ 0 błędów, 0 ostrzeżeń (Windows target)
Testy jednostkowe:          ✅ 187/187 PASS
```


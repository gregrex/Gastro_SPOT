# Audyt Startowy — GASTRO-SPOT

**Data audytu:** 2025  
**Audytor:** Copilot Autonomiczny Agent (Senior/Principal)  
**Wersja aplikacji:** 1.0.0 (pre-release)

---

## 1. Aktualny stan architektury

### Architektura

```
GastroSpot.Web          — Blazor Server (.NET 10), strony, layout, auth UI
GastroSpot.Infrastructure  — EF Core, migracje, Identity, EfXxxService
GastroSpot.Shared       — modele domenowe, interfejsy serwisów, Mock*Service
GastroSpot.MauiApp      — Blazor Hybrid + MAUI (mobile)
tests/GastroSpot.Tests.Unit  — xUnit + FluentAssertions + SQLite in-memory
tests/GastroSpot.Tests.E2E   — Playwright + NUnit
```

### Wzorzec przepływu danych

```
Strona Blazor → I*Service (DI) → Ef*Service → IDbContextFactory<ApplicationDbContext> → SQLite/PostgreSQL
```

Brak REST API — cała logika biznesowa przez Blazor Server SignalR.

### Autoryzacja

- ASP.NET Identity z cookie (8h sliding expiration)
- Role: `Admin`, `Manager`, `Staff`
- `FallbackPolicy = DefaultPolicy` — wszystkie strony wymagają auth domyślnie
- Strony publiczne oznaczone `[AllowAnonymous]`

---

## 2. Lista modułów

| Moduł | Opis |
|---|---|
| Auth | Login, Register, Logout |
| Restauracje | CRUD restauracji |
| Menu | CRUD pozycji menu |
| Zamówienia | CRUD zamówień, zmiana statusu |
| Raporty | Widok statystyk/KPI |
| Ustawienia | Preferencje użytkownika (localStorage) |
| Dashboard | Strona główna z ostatnimi zamówieniami |
| Health | Endpoint `/health` |

---

## 3. Wyniki audytu bezpieczeństwa

### 3.1 Problemy KRYTYCZNE — NAPRAWIONE

| # | Problem | Status |
|---|---|---|
| K1 | `lockoutOnFailure: false` — brak blokady po błędnych logowaniach | ✅ NAPRAWIONE |
| K2 | Brak konfiguracji lockout w Identity options | ✅ NAPRAWIONE |
| K3 | Demo credentials widoczne dla anonimowych użytkowników na /login | ✅ NAPRAWIONE — ukryte poza Development |
| K4 | Brak nagłówków bezpieczeństwa HTTP (CSP, X-Frame-Options, itd.) | ✅ NAPRAWIONE |
| K5 | Brak rate limitera na endpointach | ✅ NAPRAWIONE — fixed-window 10 req/min |
| K6 | TotalAmount zamówienia przyjmowany od klienta bez weryfikacji | ✅ NAPRAWIONE — recalkulacja server-side |
| K7 | Otwarta rejestracja — dowolny użytkownik może się zarejestrować | ✅ NAPRAWIONE — chroniona flagą Features:AllowRegistration |

### 3.2 Problemy WYSOKIE — NAPRAWIONE

| # | Problem | Status |
|---|---|---|
| W1 | Brak walidacji że zamówienie ma co najmniej 1 pozycję | ✅ NAPRAWIONE |
| W2 | `_saving = true` nie resetowane po wyjątku (3 formularze) | ✅ NAPRAWIONE — try/finally |
| W3 | Brak ILogger w EfOrderService, EfRestaurantService, EfMenuItemService | ✅ NAPRAWIONE |
| W4 | Duplikat bloku HTML w Settings.razor | ✅ NAPRAWIONE |
| W5 | Hardkodowane "Środowisko: Development" w Settings.razor | ✅ NAPRAWIONE |
| W6 | Polityka haseł zbyt słaba dla produkcji | ✅ NAPRAWIONE — silniejsza w ENV=Production |

### 3.3 Problemy ŚREDNIE — NAPRAWIONE

| # | Problem | Status |
|---|---|---|
| S1 | Brak walidacji URL dla ImageUrl (Restaurant, MenuItem) | ✅ NAPRAWIONE — [Url] + [StringLength(2048)] |
| S2 | Braki [Required]/[Range] na polach Order.RestaurantId, TableNumber | ✅ NAPRAWIONE |
| S3 | Brak [StringLength] na polach CustomerName, CustomerPhone, CustomerEmail | ✅ NAPRAWIONE |
| S4 | CS8602 null dereference w Orders/Index i Restaurants/Index | ✅ NAPRAWIONE |
| S5 | BL0008 ostrzeżenia w Login/Register | ✅ NAPRAWIONE — pragma suppress |
| S6 | Mieszany język PL/EN w UI | ✅ NAPRAWIONE — ujednolicony PL |

### 3.4 Problemy NISKIE — DO OBSERWACJI

| # | Problem | Rekomendacja |
|---|---|---|
| N1 | Ustawienia użytkownika tylko w localStorage | ✅ NAPRAWIONE — persystencja server-side w `AspNetUsers` + sync do localStorage |
| N2 | MauiApp namespace conflict | Backlog — naprawić przy Mobile milestone |
| N3 | Brak CSRF explicit (Blazor Server ma CSRF protection built-in) | Zaakceptowane — Blazor SIgnalR nie potrzebuje CSRF token |
| N4 | Seed data demo nie jest oddzielona od produkcji flagą środowiska | Backlog — dodać `if (IsDevelopment)` guard |

---

## 4. Lista brakujących walidacji (STAN PRZED AUDYTEM)

| Model/Formularz | Brakujące walidacje |
|---|---|
| Order.RestaurantId | [Required], [Range(1, int.MaxValue)] |
| Order.CustomerName | [StringLength(100, MinimumLength=2)] |
| Order.CustomerPhone | [StringLength(30)] |
| Order.CustomerEmail | [StringLength(200)] |
| Order.SpecialInstructions | [StringLength(1000)] |
| Order.TableNumber | [Range(0, 999)] |
| Order.DeliveryAddress | [StringLength(500)] |
| OrderItem.Quantity | [Range(1, 999)] |
| OrderItem.Notes | [StringLength(500)] |
| Restaurant.ImageUrl | [Url], [StringLength(2048)] |
| MenuItem.ImageUrl | [Url], [StringLength(2048)] |
| Orders/Create | Brak walidacji pustych Items |

Wszystkie powyższe zostały naprawione.

---

## 5. Lista brakujących testów (STAN PRZED AUDYTEM)

| Typ | Brakujące |
|---|---|
| Jednostkowe — serwisy | EfOrderService.CreateAsync z pustymi Items |
| Jednostkowe — modele | Walidacja pól Order, Restaurant, MenuItem |
| Bezpieczeństwo | SQL injection payloads, price manipulation, IDOR |
| Integracyjne | Brak — dodane jako testy serwisów z SQLite in-memory |

Wszystkie powyższe zostały dodane (164 testów łącznie, było 113).

---

## 6. Problemy UX/UI (STAN PRZED AUDYTEM)

| Strona | Problem | Status |
|---|---|---|
| Home.razor | Nagłówki kolumn w języku angielskim | ✅ NAPRAWIONE |
| Reports/Index.razor | KPI labels w języku angielskim | ✅ NAPRAWIONE |
| Orders/Details.razor | PageTitle w języku angielskim | ✅ NAPRAWIONE |
| Settings.razor | Duplikat bloku po angielsku | ✅ NAPRAWIONE |
| Orders/Create.razor | Brak komunikatu o braku pozycji | ✅ NAPRAWIONE |

---

## 7. Problemy DevOps/deployment

| Obszar | Stan |
|---|---|
| CI/CD pipeline | ✅ Istniejący — restore → build → test → docker → smoke test |
| Health check | ✅ Endpoint /health zaimplementowany |
| Docker | ✅ Dockerfile + docker-compose z PostgreSQL + Caddy |
| Zmienne środowiskowe | ✅ .env.example z dokumentacją |
| Sekrety | ⚠️ Seed admin password w konfiguracji — zmieniać przez Seed:AdminPassword |

---

## 8. Priorytety po audycie

```
KRYTYCZNE  → wszystkie naprawione ✅
WYSOKIE    → wszystkie naprawione ✅
ŚREDNIE    → wszystkie naprawione ✅
NISKIE     → w backlogu, akceptowalne ryzyka resztkowe
```

---

## 9. Ryzyka resztkowe

1. **Seed admin password** — domyślne `Admin@1234` musi być zmienione przy pierwszym wdrożeniu produkcyjnym (udokumentowane w QUICK_START.md)
2. **Ustawienia UI w localStorage** — pozostają tylko jako cache/browser sync dla niewrażliwych preferencji po wdrożeniu persystencji server-side
3. **Rejestracja** — wyłączona w produkcji, ale jeśli `Features:AllowRegistration=true` zostanie przypadkowo włączone, dowolna osoba może się zarejestrować bez zatwierdzenia admina
4. **MauiApp** — projekt z konfliktem namespace wyłączony z głównego build — do naprawienia przy Mobile milestone

---

## 10. Audyt Runda 2 — wyniki i naprawione błędy

**Data:** 2025  
**Znalezione:** 9 problemów (1 krytyczny, 4 wysokie, 4 średnie/niskie)

### 10.1 KRYTYCZNE — NAPRAWIONE

| # | Problem | Plik | Status |
|---|---|---|---|
| R2-K1 | CI pipeline startował app z `ASPNETCORE_ENVIRONMENT=Production` bez `SEED_ADMIN_PASSWORD` — app odmawia startu i rzuca `InvalidOperationException`, E2E testy nigdy nie mogły przejść | `.github/workflows/ci.yml` | ✅ NAPRAWIONE — zmieniono na `Development` |

### 10.2 WYSOKIE — NAPRAWIONE

| # | Problem | Plik | Status |
|---|---|---|---|
| R2-W1 | `bool.Parse(v)` w `GetBoolAsync` może rzucić `FormatException` jeśli localStorage zawiera uszkodzoną/nieoczekiwaną wartość | `Settings.razor:214` | ✅ NAPRAWIONE — `bool.TryParse` z fallback |
| R2-W2 | `DateTime.Today` (czas lokalny serwera) zamiast `DateTime.UtcNow.Date` — niespójność z resztą kodu, błędne obliczenie dzisiejszego przychodu w strefach innych niż UTC | `Home.razor:139` | ✅ NAPRAWIONE |
| R2-W3 | Angielski tekst błędu `"An error has occurred."` w `.blazor-error-boundary::after` — aplikacja jest po polsku | `wwwroot/app.css:46` | ✅ NAPRAWIONE — zmieniono na `"Wystąpił błąd."` |
| R2-W4 | Przycisk "Dodaj pierwszą restaurację" w empty state widoczny dla wszystkich ról (w tym Staff) bez sprawdzenia uprawnień | `Restaurants/Index.razor:48-50` | ✅ NAPRAWIONE — opakowany w `<AuthorizeView Roles="Admin,Manager">` |

### 10.3 ŚREDNIE/NISKIE — NAPRAWIONE

| # | Problem | Plik | Status |
|---|---|---|---|
| R2-S1 | Brak `Severity = NotificationSeverity.Error` w `LoadAsync` catch block | `Orders/Index.razor:110-114` | ✅ NAPRAWIONE |
| R2-S2 | Niedziałający przycisk `notifications` w nagłówku — dezorientuje użytkowników | `MainLayout.razor:12` | ✅ NAPRAWIONE — usunięty |
| R2-S3 | Hardkodowana wersja `"1.0.0"` w health check zamiast Assembly version | `Program.cs:185` | ✅ NAPRAWIONE — `Assembly.GetExecutingAssembly().GetName().Version` |
| R2-S4 | Brak limitów zasobów CPU/RAM dla kontenerów Docker | `docker-compose.yml` | ✅ NAPRAWIONE — dodano `deploy.resources.limits` (1 CPU, 512M) |

### 10.4 Nowe testy dodane (Runda 2)

- `tests/GastroSpot.Tests.Unit/Security/BugFixRegressionTests.cs` — 14 nowych testów regresyjnych:
  - `TodayRevenue_OrdersWithUtcDate_AreCountedToday`
  - `TodayRevenue_CancelledOrders_AreExcluded`
  - `BoolTryParse_VariousLocalStorageValues_ReturnsFallbackOnInvalidInput` (8 przypadków)
  - `BoolParse_InvalidValues_WouldThrow_ButTryParseDoesNot` (4 przypadki)

**Łączna liczba testów:** 257 (było 243, dodano 14)

### 10.5 Stan po Rundzie 2

```
KRYTYCZNE  → wszystkie naprawione ✅
WYSOKIE    → wszystkie naprawione ✅
ŚREDNIE    → wszystkie naprawione ✅
NISKIE     → w backlogu
```

---

## 11. Audyt Runda 3 — E2E hardening i autoryzacja warstwy serwisowej

**Data:** 2025  
**Znalezione:** 3 problemy systemowe + drift kilku testów E2E

### 11.1 WYSOKIE — NAPRAWIONE

| # | Problem | Plik | Status |
|---|---|---|---|
| R3-W1 | Statyczne assety były objęte fallback auth, przez co anonimowy `/login` pobierał CSS/JS przez redirect do `/login?ReturnUrl=...` i ładował stronę błędu | `Program.cs` | ✅ NAPRAWIONE — `app.MapStaticAssets().AllowAnonymous()` |
| R3-W2 | Pełny przebieg E2E wpadał w ochronę brute-force na `POST /login`, mimo że była to poprawna automatyzacja testów | `Program.cs`, `.github/workflows/ci.yml`, `scripts/test_all.ps1` | ✅ NAPRAWIONE — środowisko `Testing` wyłącza limiter tylko dla automatycznych testów |
| R3-W3 | Serwisy EF ufały ochronie UI i nie miały własnego guardu auth/role check | `EfRestaurantService.cs`, `EfMenuItemService.cs`, `EfOrderService.cs` | ✅ NAPRAWIONE — wymagane auth na odczytach i role na mutacjach |

### 11.2 ŚREDNIE — NAPRAWIONE

| # | Problem | Plik | Status |
|---|---|---|---|
| R3-S1 | Formularz restauracji nie wystawiał pola `PostalCode`, mimo że model i walidacja je posiadały | `Restaurants/Form.razor` | ✅ NAPRAWIONE |
| R3-S2 | Kilka testów E2E było przestarzałych względem aktualnego UI/SSR navigation | `tests/GastroSpot.Tests.E2E/*` | ✅ NAPRAWIONE |
| R3-S3 | Brak spójnego audit loggingu dla create/update/delete/status-change i odrzuconych operacji | `EfRestaurantService.cs`, `EfMenuItemService.cs`, `EfOrderService.cs` | ✅ NAPRAWIONE |

### 11.3 Testy i wynik po Rundzie 3

- `tests/GastroSpot.Tests.Unit` → **258/258 PASS**
- `tests/GastroSpot.Tests.E2E` → **72/72 PASS**
- Smoke E2E po zmianach service-layer auth → **10/10 PASS**

### 11.4 Ryzyko resztkowe po Rundzie 3

Największe pozostałe ryzyko to **brak modelu ownership w domenie**:

- `Restaurant`, `MenuItem`, `Order` nie mają `OwnerId`, `ManagerId`, `UserId` ani relacji użytkownik-restauracja,
- więc pełne resource-level authorization (np. „manager widzi tylko swoje restauracje”) wymaga zmiany modelu danych, migracji EF i decyzji biznesowej,
- obecna iteracja wprowadza bezpieczny baseline: serwisy nie przyjmują już anon access i nie ufają wyłącznie ochronie stron.

---

## 12. Audyt Runda 4 — groundwork pod ownership i ślad aktora zmian

**Data:** 2025  
**Cel:** przygotowanie domeny i bazy pod przyszłe resource-level authorization bez łamania obecnych przepływów

### 12.1 Co wdrożono

| Obszar | Zmiana | Status |
|---|---|---|
| Modele domenowe | Dodano `CreatedByUserId` / `UpdatedByUserId` do `Restaurant`, `MenuItem`, `Order` | ✅ |
| Warstwa EF | Dodano mapowanie kolumn (`maxLength: 450`) w `ApplicationDbContext` | ✅ |
| Migracje | Dodano migrację `AddActorAuditFields` | ✅ |
| Serwisy | `EfRestaurantService`, `EfMenuItemService`, `EfOrderService` zapisują aktora z `ICurrentUserContext` przy create/update/status change | ✅ |
| Testy | Rozszerzono testy jednostkowe o asercje `CreatedByUserId` / `UpdatedByUserId` | ✅ |

### 12.2 Wynik

To **nie jest jeszcze pełny ownership model**, ale system:

- zapisuje kto utworzył i kto ostatnio modyfikował kluczowe zasoby,
- ma już trwały ślad w danych i migracji,
- jest przygotowany do kolejnego kroku: filtrowania zasobów oraz odmowy dostępu do „cudzych” rekordów.

### 12.3 Stan po Rundzie 4

- `dotnet build GastroSpot.Web\GastroSpot.Web.csproj -c Release` → ✅
- `dotnet test tests\GastroSpot.Tests.Unit\ -c Release --no-restore` → ✅ **258/258 PASS**

### 12.4 Ryzyko resztkowe po Rundzie 4

Wciąż brakuje decyzji domenowej:

- czy manager ma jedną czy wiele restauracji,
- czy staff jest przypisany do restauracji,
- czy ograniczenia mają działać po `CreatedByUserId`, po przypisaniu do restauracji, czy po osobnej tabeli powiązań.

Bez tej decyzji nie da się poprawnie wdrożyć finalnego IDOR-safe resource scoping.

---

## 13. Audyt Runda 5 — finalny ownership model i IDOR hardening

**Data:** 2025  
**Cel:** zamknięcie luki ownership przez realne przypisanie restauracji do managera oraz scoped access w serwisach

### 13.1 Co wdrożono

| Obszar | Zmiana | Status |
|---|---|---|
| Model domenowy | Dodano `Restaurant.ManagerUserId` | ✅ |
| Baza danych | Dodano migrację `AddRestaurantManagerOwnership` | ✅ |
| Seed/demo | Demo manager dostaje przypisanie do restauracji #1 poza Production | ✅ |
| Odczyty managera | `Restaurant` i `MenuItem` są filtrowane do restauracji managera | ✅ |
| Odczyty zamówień | `Admin` widzi wszystko, `Manager` tylko swoje restauracje, `Staff` tylko własne zamówienia (`CreatedByUserId`) | ✅ |
| Mutacje managera | create/update/delete dla restaurant/menu/order są sprawdzane po ownership restauracji | ✅ |
| Anti-tamper | update ścieżki w serwisach opierają autoryzację na rekordzie z bazy, nie na payloadzie klienta | ✅ |

### 13.2 Przyjęty model bezpieczeństwa

1. **Admin** — pełny dostęp do wszystkich zasobów.
2. **Manager** — dostęp tylko do restauracji, menu i zamówień przypisanych przez `Restaurant.ManagerUserId` lub historycznie powiązanych przez `CreatedByUserId`.
3. **Staff** — może pracować tylko na zamówieniach, które sam utworzył (`Order.CreatedByUserId`).

### 13.3 Testy i wynik po Rundzie 5

- `dotnet build GastroSpot.Web\GastroSpot.Web.csproj -c Release` → ✅
- `dotnet test tests\GastroSpot.Tests.Unit\ -c Release --no-restore` → ✅ **263/263 PASS**
- `dotnet test tests\GastroSpot.Tests.E2E\ -c Release --no-build --filter TestCategory=Smoke` → ✅ **10/10 PASS**

### 13.4 Ryzyko resztkowe po Rundzie 5

Ownership jest już wdrożony i egzekwowany na poziomie serwisów. Pozostaje tylko ograniczenie funkcjonalne, nie krytyczna luka:

- `Staff` nie ma jeszcze osobnej relacji „przypisanie do restauracji”, więc model opiera jego zakres na `CreatedByUserId` zamówienia,
- jeśli w przyszłości potrzebne będzie operowanie przez staff na wszystkich zamówieniach własnej restauracji, trzeba dodać osobne powiązanie user ↔ restaurant.


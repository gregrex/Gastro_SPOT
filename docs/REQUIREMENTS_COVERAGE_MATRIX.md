# Requirements Coverage Matrix — GASTRO-SPOT

**Data:** 2026-08-24
**Wersja:** 1.3.4-dev  
**Status:** PARTIAL — lokalny obraz i izolowany staging VPS przechodzą; otwarte pozostają publikacja produkcyjna po uzupełnieniu danych i sekretów oraz pełne testy manualne dostępności/mobile

---

## Legenda statusów

| Status | Opis |
|--------|------|
| ✅ DONE | W pełni zaimplementowane i pokryte testem |
| 🟡 PARTIAL | Częściowo zaimplementowane lub brak testu |
| ❌ MISSING | Nie zaimplementowane |
| ⬛ OUT_OF_SCOPE | Poza zakresem MVP z uzasadnieniem |

---

## FR — Wymagania Funkcjonalne

### FR-001: Dashboard / Przegląd systemu

| ID | Wymaganie | Backend | Web | Mobile | Status | Pliki | Test |
|----|-----------|---------|-----|--------|--------|-------|------|
| FR-001.1 | Wyświetl liczbę restauracji | EF | ✅ | ❌ | ✅ DONE | Home.razor | DashboardTests.Dashboard_ShouldDisplayStatisticsCards |
| FR-001.2 | Wyświetl liczbę pozycji menu | EF | ✅ | ❌ | ✅ DONE | Home.razor | DashboardTests.Dashboard_ShouldDisplayStatisticsCards |
| FR-001.3 | Wyświetl łączną liczbę zamówień | EF | ✅ | ❌ | ✅ DONE | Home.razor | DashboardTests.Dashboard_ShouldDisplayStatisticsCards |
| FR-001.4 | Wyświetl całkowity przychód | EF | ✅ | ❌ | ✅ DONE | Home.razor | DashboardTests.Dashboard_ShouldDisplayStatisticsCards |
| FR-001.5 | Wyświetl zamówienia wg statusów (Pending/Preparing/Ready/Delivered) | EF | ✅ | ❌ | ✅ DONE | Home.razor | DashboardTests |
| FR-001.6 | Wyświetl ostatnie zamówienia (5 rekordów) | EF | ✅ | ❌ | ✅ DONE | Home.razor | DashboardTests.Dashboard_ShouldDisplayRecentOrders |
| FR-001.7 | Szybkie akcje: nawigacja do Restauracje/Zamówienia/Raporty | — | ✅ | ❌ | ✅ DONE | Home.razor | DashboardTests.Dashboard_QuickActions_ShouldNavigateToRestaurants |

### FR-002: Zarządzanie restauracjami

| ID | Wymaganie | Backend | Web | Mobile | Status | Pliki | Test |
|----|-----------|---------|-----|--------|--------|-------|------|
| FR-002.1 | Lista restauracji z paginacją | Mock | ✅ | ❌ | 🟡 | Restaurants/Index.razor | RestaurantTests.RestaurantList_ShouldDisplayDefaultRestaurants |
| FR-002.2 | Wyszukiwanie restauracji | Mock | ✅ | ❌ | 🟡 | Restaurants/Index.razor | RestaurantTests.RestaurantList_SearchBar_ShouldFilter |
| FR-002.3 | Dodaj restaurację (formularz + walidacja) | Mock | ✅ | ❌ | 🟡 | Restaurants/Form.razor | RestaurantTests.RestaurantForm_Create_ShouldCreateAndRedirect |
| FR-002.4 | Edytuj restaurację | Mock | ✅ | ❌ | 🟡 | Restaurants/Form.razor | RestaurantTests |
| FR-002.5 | Usuń restaurację (z potwierdzeniem) | Mock | ✅ | ✅ | ✅ DONE | Restaurants/Index.razor | RestaurantTests: RestaurantDetails_DeleteButton_ShouldBeVisible |
| FR-002.6 | Szczegóły restauracji (read-only) | Mock | ✅ | ❌ | 🟡 | Restaurants/Details.razor | RestaurantTests.RestaurantDetails_ShouldLoad_WithCorrectData |
| FR-002.7 | Statusy restauracji (Active/Inactive/UnderMaintenance/Closed) | Mock | ✅ | ❌ | 🟡 | Restaurant.cs | RestaurantServiceTests |
| FR-002.8 | Walidacja pól (Name, Address, City wymagane; Email, Phone, URL format) | Model | ✅ | ❌ | 🟡 | Restaurant.cs | ModelValidationTests |
| FR-002.9 | Nawigacja do Menu restauracji z widoku szczegółów | Mock | ✅ | ❌ | 🟡 | Restaurants/Details.razor | RestaurantTests.RestaurantDetails_ShouldHaveMenuNavigationButton |

### FR-003: Zarządzanie menu

| ID | Wymaganie | Backend | Web | Mobile | Status | Pliki | Test |
|----|-----------|---------|-----|--------|--------|-------|------|
| FR-003.1 | Lista pozycji menu restauracji | Mock | ✅ | ❌ | 🟡 | Menu/Index.razor | — |
| FR-003.2 | Dodaj pozycję menu (formularz + walidacja) | Mock | ✅ | ❌ | 🟡 | Menu/Form.razor | — |
| FR-003.3 | Edytuj pozycję menu | Mock | ✅ | ❌ | 🟡 | Menu/Form.razor | — |
| FR-003.4 | Usuń pozycję menu | Mock | ✅ | ❌ | 🟡 | Menu/Index.razor | — |
| FR-003.5 | Kategorie menu (Starter/Main/Dessert/Beverage/Side/Special) | Mock | ✅ | ❌ | 🟡 | MenuItem.cs | MenuItemServiceTests |
| FR-003.6 | Oznaczenia dietetyczne (Vegetarian/Vegan/GlutenFree) | Model | ✅ | ❌ | 🟡 | MenuItem.cs | MenuItemServiceTests |
| FR-003.7 | Dostępność pozycji (IsAvailable toggle) | Mock | ✅ | ❌ | 🟡 | MenuItem.cs | — |
| FR-003.8 | Czas przygotowania (PreparationTime) | Model | ✅ | ❌ | 🟡 | MenuItem.cs | — |
| FR-003.9 | Walidacja ceny (0.01–10000) | Model | ✅ | ❌ | 🟡 | MenuItem.cs | ModelValidationTests |

### FR-004: Zarządzanie zamówieniami

| ID | Wymaganie | Backend | Web | Mobile | Status | Pliki | Test |
|----|-----------|---------|-----|--------|--------|-------|------|
| FR-004.1 | Lista zamówień (wszystkie/wg restauracji) | Mock | ✅ | ❌ | 🟡 | Orders/Index.razor | OrderTests.OrderList_ShouldDisplayDefaultOrders |
| FR-004.2 | Filtrowanie zamówień wg statusu | Mock | ✅ | ❌ | 🟡 | Orders/Index.razor | OrderTests.OrderList_FilterByStatus_ShouldFilterResults |
| FR-004.3 | Wyszukiwanie zamówień (imię klienta, telefon, ID) | EF | ✅ | ❌ | ✅ DONE | Orders/Index.razor | — |
| FR-004.4 | Tworzenie zamówienia (formularz wieloetapowy) | Mock | ✅ | ❌ | 🟡 | Orders/Create.razor | OrderTests.OrderCreate_ShouldHaveCustomerInfoSection |
| FR-004.5 | Wybór restauracji → automatyczne ładowanie menu | Mock | ✅ | ❌ | 🟡 | Orders/Create.razor | OrderTests.OrderCreate_SelectRestaurant_ShouldLoadMenuItems |
| FR-004.6 | Typy zamówień (DineIn/TakeAway/Delivery) | Model | ✅ | ❌ | 🟡 | Order.cs | OrderServiceTests |
| FR-004.7 | Zmiana statusu zamówienia (workflow) | Mock | ✅ | ❌ | 🟡 | Orders/Index.razor | OrderTests |
| FR-004.8 | Szczegóły zamówienia (pozycje, status, klient) | Mock | ✅ | ❌ | 🟡 | Orders/Details.razor | OrderTests.OrderDetails_ShouldLoad_WithOrderInfo |
| FR-004.9 | Historia statusów zamówienia | EF | ✅ | ❌ | ✅ DONE | Orders/Details.razor | OrderTests.OrderDetails_ShouldShowStatusTimeline |
| FR-004.10 | Walidacja danych klienta (Name wymagane, Email/Phone format) | Model | ✅ | ❌ | 🟡 | Order.cs | ModelValidationTests |

### FR-005: Raporty i analityka

| ID | Wymaganie | Backend | Web | Mobile | Status | Pliki | Test |
|----|-----------|---------|-----|--------|--------|-------|------|
| FR-005.1 | Łączna liczba zamówień | Mock | ✅ | ❌ | 🟡 | Reports/Index.razor | ReportsTests.Reports_ShouldDisplaySummaryCards |
| FR-005.2 | Łączny przychód | Mock | ✅ | ❌ | 🟡 | Reports/Index.razor | ReportsTests.Reports_ShouldDisplaySummaryCards |
| FR-005.3 | Średnia wartość zamówienia | Mock | ✅ | ❌ | 🟡 | Reports/Index.razor | ReportsTests |
| FR-005.4 | Rozkład statusów zamówień (progress bar) | Mock | ✅ | ❌ | 🟡 | Reports/Index.razor | ReportsTests.Reports_ShouldDisplayOrderStatusDistribution |
| FR-005.5 | Rozkład typów zamówień | EF | ✅ | ❌ | ✅ DONE | Reports/Index.razor | ReportsTests |
| FR-005.6 | Wydajność restauracji (tabela: zamówienia, przychód, śr. zamówienie) | EF | ✅ | ❌ | ✅ DONE | Reports/Index.razor | ReportsTests.Reports_ShouldDisplayRestaurantPerformance |
| FR-005.7 | Eksport raportów (Excel) | ClosedXML | ✅ | ❌ | ✅ DONE | Reports/Index.razor | — |

### FR-006: Ustawienia

| ID | Wymaganie | Backend | Web | Mobile | Status | Pliki | Test |
|----|-----------|---------|-----|--------|--------|-------|------|
| FR-006.1 | Ustawienia ogólne (nazwa, waluta, strefa czasowa, język) | UI only | ✅ | ✅ | ✅ DONE | Settings.razor | SettingsTests: Settings_ShouldDisplayGeneralSection |
| FR-006.2 | Ustawienia powiadomień | UI only | ✅ | ✅ | ✅ DONE | Settings.razor | SettingsTests: Settings_ShouldDisplayNotificationsSection |
| FR-006.3 | Konfiguracja zamówień (domyślny typ, auto-confirm) | UI only | ✅ | ✅ | ✅ DONE | Settings.razor | SettingsTests: Settings_ShouldDisplayOrdersConfigSection |
| FR-006.4 | Trwałe zapisywanie ustawień | localStorage | ✅ | ✅ | ✅ DONE | Settings.razor | SettingsTests: Settings_SaveGeneral_ShouldShowNotification |

---

## NFR — Wymagania Niefunkcjonalne

| ID | Wymaganie | Status | Uwagi |
|----|-----------|--------|-------|
| NFR-001 | Health check endpoint `/health` | ✅ DONE | Program.cs → `/health` JSON response |
| NFR-002 | HTTPS redirect + HSTS | ✅ DONE | Program.cs |
| NFR-003 | Antiforgery (CSRF) | ✅ DONE | app.UseAntiforgery() |
| NFR-004 | Structured logging | ✅ DONE | Serilog JSON console + rolling file — v1.1.0 |
| NFR-005 | Error handling (strona błędu) | ✅ DONE | Error.razor, ReconnectModal.razor |
| NFR-006 | 404 Not Found page | ✅ DONE | NotFound.razor |
| NFR-007 | Paginacja listy danych | ✅ DONE | `PagedResult<T>` w kontraktach serwisów, implementacji mock/EF, endpointach API oraz `LoadData` gridów restauracji/menu/zamówień |
| NFR-008 | Responsywność (mobile web) | 🟡 PARTIAL | CSS breakpointy w app.css; nie w pełni przetestowane |
| NFR-009 | Dostępność (ARIA, focus, kontrast) | 🟡 PARTIAL | Podstawowe ARIA w komponentach bazowych |
| NFR-010 | Wydajność (brak N+1 w UI) | ✅ DONE | Dashboard używa jednego wywołania `GetAllAsync()` dla pozycji menu |

---

## RBAC — Role i Uprawnienia

| ID | Wymaganie | Status | Uwagi |
|----|-----------|--------|-------|
| RBAC-001 | Uwierzytelnianie użytkowników | ✅ DONE | ASP.NET Identity + cookie auth (8h) — v1.2.0 |
| RBAC-002 | Role: Admin, Manager, Pracownik | ✅ DONE | Roles.Admin/Manager/Staff; seed demo-users — v1.3.0 |
| RBAC-003 | Autoryzacja tras | ✅ DONE | `.RequireAuthorization()` globalnie; Raporty → Admin,Manager — v1.3.0 |
| RBAC-004 | Logowanie / wylogowanie | ✅ DONE | Login.razor, Logout.razor (SSR) — v1.2.0 |

---

## Pokrycie testami

| Obszar | Unit | E2E | Łącznie |
|--------|------|-----|---------|
| Dashboard | — | 5 testów | 5 |
| Restauracje | 11 testów | 11 testów | 22 |
| Menu (pozycje) | 13 testów | 8 testów | 21 |
| Zamówienia | 14 testów | 9 testów | 23 |
| Raporty | — | 5 testów | 5 |
| Nawigacja | — | 6 testów | 6 |
| Ustawienia | — | 5 testów | 5 |
| Walidacja modeli | 26 testów | — | 26 |
| **RAZEM** | **114** | **58** | **172** |

> Uwaga: pełny przebieg E2E został potwierdzony lokalnie wynikiem **76/76 PASS**, w tym scenariuszami centrum prywatności i publicznych stron prawnych. Testy jednostkowe obejmują obecnie 284 przypadki.

---

## Braki MVP (P0)

| ID | Brak | Priorytet | Status |
|----|------|-----------|--------|
| ~~GAP-001~~ | ~~Brak prawdziwej bazy danych~~ | ~~P0~~ | ✅ DONE — EF Core + SQLite/PostgreSQL (v1.2.0) |
| ~~GAP-002~~ | ~~Brak uwierzytelniania~~ | ~~P0~~ | ✅ DONE — ASP.NET Identity (v1.2.0) |
| ~~GAP-003~~ | ~~Brak Docker/docker-compose~~ | ~~P1~~ | ✅ DONE — docker-compose + Caddy (v1.1.0) |
| ~~GAP-004~~ | ~~Brak CI/CD~~ | ~~P1~~ | ✅ DONE — GitHub Actions ci.yml (v1.1.0) |
| ~~GAP-005~~ | ~~Brak eksportu raportów~~ | ~~P1~~ | ✅ DONE — CSV + Excel (ClosedXML) + PDF (tekstowy generator bez natywnej zależności) |
| ~~GAP-006~~ | ~~E2E testy dla Menu niedostępne~~ | ~~P1~~ | ✅ DONE — `MenuTests.cs` (8 testów E2E) |
| ~~GAP-007~~ | ~~Ustawienia nie są trwałe~~ | ~~P2~~ | ✅ DONE — localStorage persistence (v1.3.0) |
| ~~GAP-008~~ | ~~MAUI build — konflikt namespace~~ | ~~P2~~ | ✅ DONE — alias `MauiApp` w `GastroSpot.MauiApp/GlobalUsings.cs` |

| GAP-009 | Niestabilna lokalna bramka `verify.ps1` (locki/race MSBuild) | P1 | 🟡 PARTIAL — wdrożone retry/fallback/serial build, wymaga dalszej stabilizacji środowiska |

---

## Aktualizacja pokrycia reguł biznesowych (2026-05-29)

| Reguła | Implementacja | Test Unit | Test Integration | Status |
|---|---|---|---|---|
| BR-ORD-001 Zamówienie musi mieć pozycje | `GastroSpot.Shared/Domain/OrderBusinessRules.cs` + `EfOrderService.CreateAsync` | `EfOrderServiceTests.CreateAsync_WithNoItems_ThrowsInvalidOperationException` | `OrderWorkflowIntegrationTests.ShouldRejectDeliveryOrder_WhenAddressMissing` | ✅ DONE |
| BR-ORD-002 Spójność typu zamówienia | `OrderBusinessRules.ValidateOrderTypeConsistency` | `EfOrderServiceTests.CreateAsync_ShouldRejectDelivery_WhenAddressMissing` + analogiczne | `OrderWorkflowIntegrationTests.ShouldCreateDeliveryOrder_WhenAddressProvided` | ✅ DONE |
| BR-ORD-003 Kwota liczona po stronie serwera | `OrderBusinessRules.CalculateTotalAmount` + `EfOrderService` | `EfOrderServiceTests.CreateAsync_RecalculatesTotalAmount_WhenItemTotalPriceIsManipulated` | `OrderWorkflowIntegrationTests.ShouldCreateDeliveryOrder_WhenAddressProvided` | ✅ DONE |
| BR-ORD-004 Workflow statusów | `OrderBusinessRules.EnsureValidStatusTransition` | `EfOrderServiceTests.UpdateStatusAsync_ShouldRejectInvalidTransition_WhenSkippingWorkflowSteps` | `OrderWorkflowIntegrationTests.ShouldRejectStatusUpdate_WhenTransitionIsInvalid` | ✅ DONE |
| BR-ORD-005 Cena i dostępność pozycji menu po stronie serwera | `EfOrderService.CreateAsync` (mapowanie z `MenuItems`) | `EfOrderServiceTests.CreateAsync_ShouldUseMenuPrice_WhenClientSendsLowerUnitPrice` + `CreateAsync_ShouldRejectOrder_WhenMenuItemBelongsToAnotherRestaurant` + `CreateAsync_ShouldRejectOrder_WhenMenuItemIsUnavailable` | `OrderWorkflowIntegrationTests.ShouldRejectOrder_WhenMenuItemIsFromAnotherRestaurant` + `ShouldRejectOrder_WhenMenuItemIsUnavailable` | ✅ DONE |

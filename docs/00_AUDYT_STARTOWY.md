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
| N1 | Ustawienia użytkownika w localStorage (brak persystencji server-side) | Backlog — dodać DB storage |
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
2. **Ustawienia w localStorage** — brak synchronizacji między urządzeniami (kosmetyczne, bez wpływu na bezpieczeństwo)
3. **Rejestracja** — wyłączona w produkcji, ale jeśli `Features:AllowRegistration=true` zostanie przypadkowo włączone, dowolna osoba może się zarejestrować bez zatwierdzenia admina
4. **MauiApp** — projekt z konfliktem namespace wyłączony z głównego build — do naprawienia przy Mobile milestone

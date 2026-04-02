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

## Status todos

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

## Co pozostało do zrobienia (backlog)

1. **UI empty/loading states** — standaryzacja Skeleton/Spinner/EmptyState komponentów
2. **MauiApp namespace fix** — `GastroSpot.MauiApp` klasa vs namespace
3. **HSTS w Caddyfile** — `Strict-Transport-Security` header
4. **Seed data guard** — `if (IsDevelopment())` na seed demo data
5. **CAPTCHA** — rozważyć dla publicznego wdrożenia
6. **Server-side ustawienia** — migracja z localStorage do DB

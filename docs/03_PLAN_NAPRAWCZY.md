# Plan Naprawczy — GASTRO-SPOT

**Data:** 2025  
**Status:** Etap 1–4 ZAKOŃCZONY, Etap 5 W TOKU

---

## Etap 1: Krytyczne bezpieczeństwo ✅ ZAKOŃCZONY

| Zadanie | Status |
|---|---|
| Włączyć lockoutOnFailure=true w Login.razor | ✅ |
| Skonfigurować Identity lockout options (5 prób, 15 min) | ✅ |
| Ukryć demo credentials poza Development | ✅ |
| Dodać middleware nagłówków bezpieczeństwa (CSP, X-Frame-Options, itd.) | ✅ |
| Dodać rate limiter (10 req/min na /login) | ✅ |
| Recalkulacja TotalAmount server-side w EfOrderService | ✅ |
| Ograniczyć rejestrację flagą Features:AllowRegistration | ✅ |
| Wzmocnić politykę haseł w produkcji (12 znaków, upper, special) | ✅ |

## Etap 2: Walidacje front + back ✅ ZAKOŃCZONY

| Zadanie | Status |
|---|---|
| Walidacja Order.RestaurantId [Required][Range] | ✅ |
| Walidacja Order pól tekstowych [StringLength] | ✅ |
| Walidacja OrderItem.Quantity [Range] | ✅ |
| Walidacja Restaurant.ImageUrl i MenuItem.ImageUrl [Url] | ✅ |
| Walidacja pustych pozycji zamówienia (frontend + backend) | ✅ |
| Tłumaczenie komunikatów walidacyjnych na PL | ✅ |
| try/finally na _saving w 3 formularzach | ✅ |

## Etap 3: Testy jednostkowe i integracyjne ✅ ZAKOŃCZONY

| Zadanie | Liczba testów | Status |
|---|---|---|
| EfOrderService — testy CRUD (rozszerzony o items) | +2 nowe | ✅ |
| EfMenuItemService — testy CRUD | istniejące | ✅ |
| EfRestaurantService — testy CRUD | istniejące | ✅ |
| OrderExtendedValidationTests — testy modelu Order | 13 nowych | ✅ |
| RestaurantAndMenuItemValidationTests — testy modeli | 14 nowych | ✅ |
| ServiceSecurityTests — testy bezpieczeństwa serwisów | 18 nowych | ✅ |
| Aktualizacja konstruktorów testów (ILogger) | 3 pliki | ✅ |
| **Łącznie:** | **164/164** | ✅ |

## Etap 4: Testy E2E i scenariusze użytkownika

| Zadanie | Status |
|---|---|
| E2E pipeline w CI (GitHub Actions) | ✅ Działa w środowisku `Testing` |
| Testy E2E: logowanie, CRUD restauracji, zamówień | ✅ 72/72 PASS |
| Playwright + NUnit konfiguracja | ✅ Istniejąca |

## Etap 5: Refaktoryzacja architektury

| Zadanie | Status |
|---|---|
| Dodanie ILogger do wszystkich serwisów EF | ✅ ZROBIONE |
| Ujednolicenie logiki serwisów | ✅ ZROBIONE |
| Naprawienie null CS8602 warningów | ✅ ZROBIONE |
| Martwy kod, duplikaty | Zidentyfikowane, usunięty duplikat Settings.razor |
| Service-layer authorization guard (auth + role checks) | ✅ ZROBIONE |
| Audit logging operacji create/update/delete/status-change | ✅ ZROBIONE |
| Groundwork ownership: `CreatedByUserId` / `UpdatedByUserId` + migracja EF | ✅ ZROBIONE |
| Model ownership zasobów (admin all / manager own restaurant / staff own orders) | ✅ ZROBIONE |

## Etap 6: Redesign UI/UX web

| Zadanie | Status |
|---|---|
| Ujednolicenie języka UI na PL (Home, Reports, Orders) | ✅ ZROBIONE |
| Naprawienie pomieszanych PL/EN nagłówków | ✅ ZROBIONE |
| Usunięcie duplikatu HTML w Settings | ✅ ZROBIONE |
| Komunikat o pustej liście zamówień | ✅ ZROBIONE |
| Loading/empty states — standaryzacja | ✅ ZROBIONE |
| Design system — dalsze ujednolicenie | 📋 Backlog |

## Etap 7: Redesign UI/UX mobile

| Zadanie | Status |
|---|---|
| MauiApp namespace conflict | 📋 Backlog (blokuje build) |
| Mobile UX improvements | 📋 Po naprawie namespace |

## Etap 8: Zabezpieczenie bazy, konfiguracji i sekretów

| Zadanie | Status |
|---|---|
| Connection string poza repo (zmienne env) | ✅ Istniejące przez .env |
| Migracje automatyczne | ✅ Istniejące |
| Seed admin password przez konfigurację | ✅ Istniejące (Seed:AdminPassword) |
| SQLite dev / PostgreSQL prod separacja | ✅ Istniejące |
| Seed demo data — oddzielona od produkcji | 📋 Backlog (dodać env guard) |

## Etap 9: CI/CD, Docker, health checks

| Zadanie | Status |
|---|---|
| GitHub Actions pipeline | ✅ Istniejący |
| Health check endpoint | ✅ Istniejący |
| Docker + docker-compose | ✅ Istniejące |
| Caddy reverse proxy | ✅ Istniejący |
| Smoke tests po deploy | ✅ Istniejące w CI |

## Etap 10: Finalne porządki i release readiness

| Zadanie | Status |
|---|---|
| Audyt startowy | ✅ docs/00_AUDYT_STARTOWY.md |
| Ryzyka bezpieczeństwa | ✅ docs/02_RYZYKA_BEZPIECZENSTWA.md |
| Plan naprawczy | ✅ docs/03_PLAN_NAPRAWCZY.md (ten plik) |
| Postęp prac | ✅ docs/11_POSTEP_PRAC.md |
| Release readiness checklist | ✅ docs/10_RELEASE_READINESS_CHECKLIST.md |

---

## Priorytety backlogowe (pozostałe)

| Priorytet | Zadanie | Status |
|---|---|---|
| Wysoki | Rate limiting /register i /login (Blazor SSR middleware) | ✅ ZROBIONE (iteracja 4) |
| Wysoki | CSP we wszystkich środowiskach (nie tylko produkcja) | ✅ ZROBIONE (iteracja 4) |
| Wysoki | Walidacja seed password w produkcji — fail-fast | ✅ ZROBIONE (iteracja 4) |
| Wysoki | Cookie security (HttpOnly, Secure, SameSite) | ✅ ZROBIONE (iteracja 4) |
| Wysoki | Docker non-root user + curl healthcheck | ✅ ZROBIONE (iteracja 4) |
| Wysoki | Blokada terminalnych stanów zamówień (Completed/Cancelled) | ✅ ZROBIONE (iteracja 4) |
| Wysoki | Scentralizowane helper-metody etykiet (OrderHelpers.cs) | ✅ ZROBIONE (iteracja 4) |
| Wysoki | Logowanie błędów we wszystkich stronach Blazor | ✅ ZROBIONE (iteracja 4) |
| Środni | Standaryzacja empty/loading/error states w UI | ✅ ZROBIONE |
| Niski | CAPTCHA na logowaniu przy publicznym wdrożeniu | 📋 Backlog |
| Niski | Server-side ustawienia (migracja z localStorage do DB) | ✅ ZROBIONE |

---

## Iteracja 4 — Podsumowanie zmian

| Etap | Zadanie | Status |
|---|---|---|
| Bezpieczeństwo | Cookie: HttpOnly, Secure=Always, SameSite=Strict | ✅ |
| Bezpieczeństwo | Open redirect fix w Login.razor (ReturnUrl) | ✅ |
| Bezpieczeństwo | Rate limiting POST /register (5 req/5min) i /login (10 req/1min) | ✅ |
| Bezpieczeństwo | CSP we wszystkich środowiskach | ✅ |
| Bezpieczeństwo | Seed password fail-fast w produkcji | ✅ |
| Bezpieczeństwo | Blokada statusów terminalnych (Completed/Cancelled) | ✅ |
| DevOps | Dockerfile non-root + curl dla healthcheck | ✅ |
| Walidacje | MinimumLength=2 dla Name, PostalCode regex, Capacity/PreparationTime Range | ✅ |
| Refaktoryzacja | OrderHelpers.cs — eliminacja duplikacji switch w 5 stronach | ✅ |
| Jakość | ILoggerFactory + logowanie we wszystkich catch-blokach | ✅ |
| Testy | +44 nowych testów (231 łącznie, było 187) | ✅ |

**Wyniki końcowe iteracji 4:**
```
Build: ✅ 0 błędów, 0 ostrzeżeń
Testy jednostkowe: ✅ 231+/231+ PASS
```

| Niski | Guard `IsDevelopment()` na seed demo data |

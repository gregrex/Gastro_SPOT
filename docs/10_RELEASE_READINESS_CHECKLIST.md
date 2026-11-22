# Release Readiness Checklist — GASTRO-SPOT

**Data ostatniej aktualizacji:** 2026-08-24

> **Status release: PARTIAL / NIE PRODUCTION READY.** Build, testy, Docker, lokalny smoke oraz izolowany staging VPS przechodzą. Publikacja produkcyjna wymaga zatwierdzonych kontaktów prawnych, nowych sekretów i czystego commita.

---

## Sekcja 1: Bezpieczeństwo

| # | Wymaganie | Status | Uwagi |
|---|---|---|---|
| 1.1 | Blokada konta po 5 błędnych logowaniach | ✅ | 15 min lockout |
| 1.2 | Rate limiting na endpointach auth | ✅ | 10 req/min fixed-window |
| 1.3 | Nagłówki bezpieczeństwa HTTP | ✅ | CSP, X-Frame-Options, Referrer-Policy |
| 1.4 | Silna polityka haseł w produkcji | ✅ | 12 znaków, upper, special |
| 1.5 | Demo credentials ukryte w produkcji | ✅ | Tylko w IsDevelopment() |
| 1.6 | Rejestracja chroniona konfiguracją | ✅ | Features:AllowRegistration |
| 1.7 | Server-side walidacja kwoty zamówienia | ✅ | TotalAmount recalculowany |
| 1.8 | Brak SQL injection (EF Core ORM) | ✅ | Parametryzowane zapytania |
| 1.9 | CSRF protection | ✅ | Blazor Server SignalR (built-in) |
| 1.10 | Bezpieczne cookie auth | ✅ | HttpOnly, SlidingExpiration=8h |
| 1.11 | Connection string poza repozytorium | ✅ | .env + zmienne środowiskowe |
| 1.12 | Admin password poza bazowym appsettings.json | ✅ | Domyślne hasło tylko dla Development / env |
| 1.13 | **PRZED WDROŻENIEM: zmienić admin password** | ⚠️ | Zmienić w .env (fail-fast blokuje brak/seed dev w Prod) |
| 1.14 | HTTPS (Caddy reverse proxy) | ✅ | Automatyczny TLS |
| 1.15 | Role-based auth na stronach CRUD (Admin/Manager) | ✅ | Restaurants, Menu, Orders — AuthorizeView |
| 1.16 | Seed demo data tylko poza Production | ✅ | IHostEnvironment guard w InitializeDatabaseAsync |
| 1.17 | HSTS header w Caddyfile | ✅ | max-age=31536000; includeSubDomains; preload |
| 1.18 | Cookie security (HttpOnly, SameSite=Strict, Secure) | ✅ | ServiceCollectionExtensions |
| 1.19 | Ochrona open redirect w Login.razor | ✅ | Uri.IsWellFormedUriString Relative |
| 1.20 | Kontener Docker nie działa jako root | ✅ | appuser w Dockerfile |
| 1.21 | Terminal state guard w UpdateStatusAsync | ✅ | Completed/Cancelled → InvalidOperationException |
| 1.22 | GlobalIndex /menu wymaga autoryzacji | ✅ | @attribute [Authorize] dodany |
| 1.23 | .env.example bez domyślnego hasła Admin@1234 | ✅ | CHANGE_ME_STRONG_PASSWORD |

## Sekcja 2: Walidacja danych

| # | Wymaganie | Status |
|---|---|---|
| 2.1 | Walidacja modelu Order (wszystkie pola) | ✅ |
| 2.2 | Walidacja modelu Restaurant | ✅ |
| 2.3 | Walidacja modelu MenuItem | ✅ |
| 2.4 | Walidacja URL dla ImageUrl | ✅ |
| 2.5 | Walidacja minimalnej liczby pozycji zamówienia | ✅ |
| 2.6 | Komunikaty walidacji po polsku | ✅ |
| 2.7 | Walidacja frontendowa (EditForm + DataAnnotationsValidator) | ✅ |
| 2.8 | Walidacja backendowa (serwisy) | ✅ |

## Sekcja 3: Testy

| # | Wymaganie | Status | Liczba |
|---|---|---|---|
| 3.1 | Testy jednostkowe serwisów EF | ✅ | 284 |
| 3.2 | Testy walidacji modeli | ✅ | w puli 284 |
| 3.3 | Testy bezpieczeństwa serwisów | ✅ | w puli 284 |
| 3.4 | Testy E2E (Playwright) | ✅ | 76/76 lokalnie |
| 3.5 | Wszystkie testy przechodzą | ✅ | **284 unit + 5 integration + 76 E2E** |
| 3.6 | 0 błędów buildu | ✅ | 0 errors |
| 3.7 | 0 ostrzeżeń buildu | ✅ | 0 warnings |

## Sekcja 4: Jakość kodu

| # | Wymaganie | Status |
|---|---|---|
| 4.1 | ILogger w serwisach EF | ✅ |
| 4.2 | Null safety (no CS8602) | ✅ |
| 4.3 | Brak duplikatów kodu | ✅ |
| 4.4 | try/finally na loading states | ✅ |
| 4.5 | Spójny język UI (PL) | ✅ |
| 4.6 | Brak hardkodowanych sekretów w kodzie | ✅ |
| 4.7 | Dark mode działa dynamicznie (localStorage + data-theme) | ✅ |
| 4.8 | MauiApp namespace conflict naprawiony | ✅ | alias `MauiHostingApp`; Release build zweryfikowany |
| 4.9 | Seed demo data chroniona przed Production | ✅ | `IHostEnvironment` guard |
| 4.10 | OrderHelpers — centralizacja switch-expressions | ✅ | Eliminacja ~5× duplikacji |
| 4.11 | ILoggerFactory pattern na wszystkich stronach Blazor | ✅ | Zamiast `@inject ILogger<T>` |
| 4.12 | Error state UI na stronach ładujących dane | ✅ | `_error` string + alert danger |
| 4.13 | E2E testy używają polskich tekstów UI | ✅ | Naprawiono stale angielskie selektory |

## Sekcja 5: DevOps i deployment

| # | Wymaganie | Status |
|---|---|---|
| 5.1 | Dockerfile | ✅ |
| 5.2 | docker-compose (PostgreSQL + Caddy + app) | ✅ |
| 5.3 | Health check endpoint `/health` | ✅ |
| 5.4 | CI/CD pipeline (GitHub Actions) | ✅ |
| 5.5 | Migracje automatyczne na starcie | ✅ | PostgreSQL snapshot i świeża baza zweryfikowane w lokalnym smoke |
| 5.6 | Zmienne środowiskowe udokumentowane | ✅ |
| 5.7 | .env.example z komentarzami | ✅ |
| 5.8 | Smoke tests po deploy | ✅ | lokalny Docker i izolowany staging VPS: `/health`, `/api/health`, landing |
| 5.9 | Backup / restore / rollback | ✅ staging | backup, restore świeżej bazy i automatyczny rollback przetestowane na stagingu; produkcyjny target nadal nieopublikowany |
| 5.10 | Monitoring / metryki / alerty | ✅ staging | `monitor.sh` sprawdza health, dysk i wiek backupu; test staging wykrył i po usunięciu artefaktów potwierdził stan dysku |

## Sekcja 6: Dokumentacja

| # | Wymaganie | Status |
|---|---|---|
| 6.1 | README z instrukcją uruchomienia | ✅ |
| 6.2 | QUICK_START.md | ✅ |
| 6.3 | Audyt startowy | ✅ |
| 6.4 | Ryzyka bezpieczeństwa | ✅ |
| 6.5 | Plan naprawczy | ✅ |
| 6.6 | Postęp prac | ✅ |
| 6.7 | ENV_REFERENCE.md | ✅ |
| 6.8 | DEPLOY.md | ✅ |
| 6.9 | DEMO_LOGIN.md z kontami admin/manager/user | ✅ |

---

## Akcje wymagane PRZED wdrożeniem produkcyjnym

```bash
# 1. Zmień domyślne hasło admina (OBOWIĄZKOWE)
# W pliku .env lub zmiennej środowiskowej:
Seed__AdminPassword=TwojeBardzoBezpieczneHaslo!123

# 2. Wygeneruj silny klucz JWT / Data Protection Key
# (ASP.NET Data Protection automatycznie generuje key na starcie)

# 3. Ustaw connection string do PostgreSQL
ConnectionStrings__DefaultConnection=Host=...;Database=...;Username=...;Password=...

# 4. Sprawdź że ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_ENVIRONMENT=Production

# 5. Upewnij się że Features:AllowRegistration=false (domyślnie false)
# Nowych użytkowników tworzyć przez panel admina
```

---

## Ryzyka resztkowe (akceptowane)

| Ryzyko | Mitygacja |
|---|---|
| Domyślne hasło admina | Wymóg zmiany przed wdrożeniem (dokumentacja) |
| Ustawienia w localStorage | Tylko cache/sync niewrażliwych preferencji UI; źródło prawdy jest po stronie serwera |
| Brak CAPTCHA | Akceptowane dla wewnętrznego systemu |
| MauiApp namespace conflict | Mobile build wyłączony — naprawa w następnym etapie |

---

**Ocena gotowości:** 🟡 **PARTIAL — NIE OZNACZAĆ JAKO PRODUCTION READY**

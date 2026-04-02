# Ryzyka Bezpieczeństwa — GASTRO-SPOT

**Kategorie:** OWASP Top 10 / OWASP ASVS Level 1-2  
**Data:** 2025

---

## Status ryzyk

### 🔴 KRYTYCZNE — WSZYSTKIE NAPRAWIONE

#### R01 — Brak blokady po nieudanych logowaniach (Brute Force)
- **Podatność:** OWASP A07:2021 — Identification and Authentication Failures
- **Opis:** `lockoutOnFailure: false` i brak konfiguracji Identity lockout umożliwiały nieograniczone próby logowania
- **Naprawa:** `lockoutOnFailure: true`, `MaxFailedAccessAttempts=5`, `DefaultLockoutTimeSpan=15min`
- **Status:** ✅ NAPRAWIONE

#### R02 — Manipulacja ceną zamówienia (Price Tampering)
- **Podatność:** OWASP A04:2021 — Insecure Design
- **Opis:** `TotalAmount` był przyjmowany z body HTTP bez weryfikacji — klient mógł wysłać `0.01`
- **Naprawa:** `EfOrderService.CreateAsync` recalkuluje `TotalAmount = Items.Sum(i => i.TotalPrice)` server-side
- **Status:** ✅ NAPRAWIONE

#### R03 — Brak nagłówków bezpieczeństwa HTTP
- **Podatność:** OWASP A05:2021 — Security Misconfiguration
- **Opis:** Brak `X-Content-Type-Options`, `X-Frame-Options`, `CSP`, `Referrer-Policy`, `Permissions-Policy`
- **Naprawa:** Middleware bezpieczeństwa w `Program.cs` (tylko poza Development)
- **Status:** ✅ NAPRAWIONE

#### R04 — Brak rate limitingu (DoS / credential stuffing)
- **Podatność:** OWASP A04:2021 — Insecure Design
- **Opis:** Brak limitu żądań — możliwe ataki DoS i credential stuffing
- **Naprawa:** `AddRateLimiter` — fixed-window 10 req/min na endpoint `/login`, fallback 429
- **Status:** ✅ NAPRAWIONE

#### R05 — Demo credentials widoczne anonimowym użytkownikom
- **Podatność:** OWASP A01:2021 — Broken Access Control
- **Opis:** Login.razor pokazywał `admin@gastrospot.local / Admin@1234` każdemu odwiedzającemu
- **Naprawa:** Blok demo credentials w `@if (Env.IsDevelopment())`
- **Status:** ✅ NAPRAWIONE

#### R06 — Otwarta rejestracja w systemie zarządzania restauracją
- **Podatność:** OWASP A01:2021 — Broken Access Control
- **Opis:** Dowolna osoba mogła się zarejestrować i uzyskać dostęp do systemu
- **Naprawa:** Register.razor sprawdza `IsDevelopment() || Config["Features:AllowRegistration"]`
- **Status:** ✅ NAPRAWIONE

---

### 🟡 WYSOKIE — NAPRAWIONE

#### R07 — Brak walidacji minimalnej liczby pozycji zamówienia
- **Opis:** Możliwe złożenie zamówienia bez żadnych pozycji — puste zamówienie w bazie
- **Naprawa:** `EfOrderService.CreateAsync` + walidacja frontendowa w `Orders/Create.razor`
- **Status:** ✅ NAPRAWIONE

#### R08 — Brak logowania audytowego w serwisach
- **Opis:** Żaden z 3 serwisów EF nie logował operacji CRUD — brak audytu
- **Naprawa:** `ILogger<T>` wstrzyknięty we wszystkich 3 serwisach, logi dla każdej operacji
- **Status:** ✅ NAPRAWIONE

#### R09 — Słaba polityka haseł
- **Opis:** `RequireUppercase=false`, `RequireNonAlphanumeric=false`, `RequiredLength=8` — za słabe na produkcję
- **Naprawa:** W `ASPNETCORE_ENVIRONMENT=Production`: `RequiredLength=12`, `RequireUppercase=true`, `RequireNonAlphanumeric=true`
- **Status:** ✅ NAPRAWIONE

---

### 🟠 ŚREDNIE — NAPRAWIONE

#### R10 — Brak walidacji URL dla obrazków (XSS via ImageUrl)
- **Opis:** `Restaurant.ImageUrl` i `MenuItem.ImageUrl` akceptowały dowolne wartości w tym `javascript:alert(1)`
- **Naprawa:** `[Url]` + `[StringLength(2048)]` na obu polach
- **Status:** ✅ NAPRAWIONE

#### R11 — Braki [StringLength] — potencjalny DoS przez duże payloady
- **Opis:** Pola `CustomerName`, `SpecialInstructions`, `DeliveryAddress` bez limitu długości
- **Naprawa:** Dodano `[StringLength]` na wszystkich polach Order
- **Status:** ✅ NAPRAWIONE

#### R12 — Wyciek informacji środowiskowej
- **Opis:** Settings.razor wyświetlał "Środowisko: Development" i "Baza danych: SQLite (dev)" każdemu
- **Naprawa:** Usunięto hardkodowane informacje
- **Status:** ✅ NAPRAWIONE

---

### 🟢 NISKIE — AKCEPTOWANE / BACKLOG

#### R13 — Seed admin password w konfiguracji
- **Opis:** `Seed:AdminPassword` domyślnie `Admin@1234` — musi być zmienione przed wdrożeniem
- **Ryzyko resztkowe:** Niskie — udokumentowane w QUICK_START.md jako pierwsze działanie
- **Mitygacja:** Zmienić przez zmienną środowiskową `Seed__AdminPassword`

#### R14 — Ustawienia w localStorage (brak szyfrowania)
- **Opis:** Preferencje UI w localStorage — nie są danymi wrażliwymi
- **Ryzyko resztkowe:** Brak — preferencje estetyczne (ciemny motyw, układ)
- **Mitygacja:** Akceptowane

#### R15 — Brak HSTS w Dockerfile/Caddy
- **Opis:** HSTS powinien być konfigurowany na poziomie reverse proxy (Caddy)
- **Ryzyko resztkowe:** Niskie — Caddy automatycznie obsługuje HTTPS, ale HSTS header warto dodać
- **Mitygacja:** Dodać `Strict-Transport-Security` w Caddyfile dla produkcji

#### R16 — Brak Captcha na logowaniu
- **Opis:** Rate limiter działa per-IP, ale brak CAPTCHA
- **Ryzyko resztkowe:** Średnie dla publicznego internetu, niskie dla intranetu
- **Mitygacja:** Backlog — rozważyć reCAPTCHA v3 przy publicznym wdrożeniu

---

## Macierz ryzyk

| ID | Podatność | Prawdopodobieństwo | Wpływ | Ryzyko końcowe | Status |
|---|---|---|---|---|---|
| R01 | Brute force | Wysokie | Krytyczne | **Krytyczne** | ✅ |
| R02 | Price tampering | Średnie | Krytyczne | **Krytyczne** | ✅ |
| R03 | Brak nagłówków | Wysokie | Wysokie | **Wysokie** | ✅ |
| R04 | Brak rate limit | Wysokie | Wysokie | **Wysokie** | ✅ |
| R05 | Demo credentials | Wysokie | Wysokie | **Wysokie** | ✅ |
| R06 | Otwarta rejestracja | Wysokie | Wysokie | **Wysokie** | ✅ |
| R07 | Puste zamówienia | Niskie | Średnie | **Niskie** | ✅ |
| R08 | Brak auditlog | Średnie | Średnie | **Średnie** | ✅ |
| R09 | Słabe hasła | Średnie | Wysokie | **Wysokie** | ✅ |
| R10 | XSS via URL | Niskie | Wysokie | **Średnie** | ✅ |
| R11 | DoS via payload | Niskie | Średnie | **Niskie** | ✅ |
| R12 | Info leak | Średnie | Niskie | **Niskie** | ✅ |
| R13 | Default password | Niskie | Krytyczne | **Wysokie** | ⚠️ Resztkowe |
| R14 | localStorage | Niskie | Niskie | **Minimalne** | ✅ Akceptowane |
| R15 | Brak HSTS | Niskie | Niskie | **Niskie** | 📋 Backlog |
| R16 | Brak CAPTCHA | Niskie | Średnie | **Niskie** | 📋 Backlog |

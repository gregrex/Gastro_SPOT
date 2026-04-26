# Hardening bazy i konfiguracji — GASTRO-SPOT

---

## 1. Baza danych

### Środowiska

- **Development / Testing:** SQLite fallback
- **Production:** PostgreSQL

### Zasady

- migracje uruchamiane automatycznie przy starcie
- connection string poza repozytorium
- seed demo users i demo data tylko poza Production
- EF Core i parametryzacja zapytań jako domyślna ochrona przed SQL injection

---

## 2. Konta i sekrety

- `Seed__AdminPassword` musi być ustawione bezpiecznie przed wdrożeniem
- produkcja ma fail-fast dla domyślnego hasła admina
- `.env` nie może być commitowany
- hasła DB i admina trzymać w zmiennych środowiskowych / secret store

---

## 3. Dane i ownership

Aktualne pola hardeningowe:

- `CreatedByUserId`
- `UpdatedByUserId`
- `Restaurant.ManagerUserId`

Pozwalają one:

- audytować aktora zmian
- egzekwować ownership managera
- ograniczać staff do własnych zamówień

---

## 4. Konfiguracja aplikacji

### Wymagane ustawienia produkcyjne

- `ASPNETCORE_ENVIRONMENT=Production`
- poprawny `ConnectionStrings__DefaultConnection`
- bezpieczne `Seed__AdminPassword`
- rejestracja publiczna wyłączona, jeśli nie jest potrzebna

### Middleware bezpieczeństwa

- CSP
- `X-Frame-Options`
- `X-Content-Type-Options`
- `Referrer-Policy`
- bezpieczne cookie auth

---

## 5. Operacyjne checklisty

- przed deployem sprawdzić `/health`
- po deployu wykonać smoke tests
- monitorować logi aplikacji przy starcie migracji i seedingu
- nie uruchamiać produkcji na domyślnych hasłach

---

## 6. Ryzyka resztkowe

- brak osobnej relacji `Staff ↔ Restaurant`; aktualnie staff jest bezpiecznie ograniczony do własnych zamówień
- przy publicznym wdrożeniu warto rozważyć CAPTCHA jako dodatkową warstwę ochrony auth

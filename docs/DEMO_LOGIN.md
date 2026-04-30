# Dane logowania demo — GASTRO-SPOT

## Lokalne uruchomienie i Docker

| Pole | Wartość |
|------|---------|
| **URL** (lokalnie) | http://localhost:5103 |
| **URL** (Docker) | http://localhost lub http://localhost:8080 |
| **Ekran startowy** | landing page dla anonimowych, dashboard po logowaniu |

---

## Konto jest tworzone automatycznie

Konta demo tworzone są przez seed przy pierwszym starcie aplikacji poza Production.
Konfiguracja pochodzi z:

- `appsettings.Development.json` → domyślny seed lokalny
- `appsettings.json` → bazowa konfiguracja bez domyślnego hasła admina
- Docker: zmienne `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD` w `.env`

## Konta demo

| Rola | Email | Hasło | Przeznaczenie |
|------|-------|-------|---------------|
| `Admin` | `admin@gastrospot.local` | `Admin@1234` | pełny panel, raporty, zarządzanie lokalami |
| `Manager` | `manager@gastrospot.local` | `Manager@1234` | widok przypisanej restauracji i danych ownership |
| `Staff` / zwykły użytkownik | `user@gastrospot.local` | `User@1234` | dashboard użytkownika i własna kolejka pracy |

---

## Zmiana hasła

### Zmiana przez UI

Po zalogowaniu → ikona profilu → "Zarządzanie kontem" → zmiana hasła.

### Zmiana w konfiguracji (Docker/.env)

```env
SEED_ADMIN_EMAIL=admin@mojadomena.pl
SEED_ADMIN_PASSWORD=MojeNowe!Haslo123
```

> ⚠️ Zmiana w `.env` dotyczy tylko nowo tworzonych kont (seed).
> Istniejące konto w bazie nie jest automatycznie aktualizowane.

---

## Wymagania hasła

- Minimalna długość: **8 znaków**
- Wymagana cyfra: **tak**
- Wymagana wielka litera: **w produkcji tak**
- Wymagany znak specjalny: **w produkcji tak**
- Unikalne email: tak

---

## Role użytkowników

| Rola | Uprawnienia |
|------|-------------|
| `Admin` | Pełny dostęp do wszystkich funkcji |
| `Manager` | Zarządzanie przypisanymi restauracjami, menu, zamówieniami i raportami |
| `Staff` | Własna kolejka zamówień, aktualizacja statusów, dashboard użytkownika |

> W produkcji nie udostępniaj haseł demo publicznie. Traktuj je wyłącznie jako dane dla środowisk developerskich, testowych i pokazowych.

---

## Typowe błędy logowania

| Komunikat | Przyczyna | Rozwiązanie |
|-----------|-----------|-------------|
| "Invalid email or password" | Błędne dane | Sprawdź wielkie litery w haśle |
| "This email is already taken" | Email zduplikowany | Użyj innego emaila |
| Przekierowanie z powrotem do /login | Sesja wygasła | Zaloguj się ponownie |

---

## Reset hasła admina (awaryjnie)

Jeśli utracono hasło:

### Lokalnie (SQLite)

```powershell
# 1. Zresetuj bazę (usuwa wszystkich użytkowników + dane)
.\tools\db-reset.ps1

# 2. Uruchom ponownie — seed odtworzy konto admin
dotnet run
```

### Docker (PostgreSQL)

```powershell
# 1. Zatrzymaj i usuń bazę
.\tools\db-reset.ps1 -Docker

# 2. Uruchom ponownie z nowym hasłem w .env
.\tools\run-docker.ps1
```

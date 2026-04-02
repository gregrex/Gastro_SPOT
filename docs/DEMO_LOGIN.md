# Dane logowania demo — GASTRO-SPOT

## Lokalne uruchomienie i Docker

| Pole | Wartość |
|------|---------|
| **URL** (lokalnie) | http://localhost:5103/login |
| **URL** (Docker) | http://localhost/login lub http://localhost:8080/login |
| **Email** | `admin@gastrospot.local` |
| **Hasło** | `Admin@1234` |
| **Rola** | Admin (pełny dostęp) |

---

## Konto jest tworzone automatycznie

Konto admina tworzone jest przez seed przy pierwszym starcie aplikacji.
Konfiguracja pochodzi z:

- `appsettings.json` → klucze `Seed:AdminEmail` / `Seed:AdminPassword`
- Docker: zmienne `SEED_ADMIN_EMAIL` / `SEED_ADMIN_PASSWORD` w `.env`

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
- Wymagana wielka litera: nie
- Wymagany znak specjalny: nie
- Unikalne email: tak

---

## Role użytkowników

| Rola | Uprawnienia |
|------|-------------|
| `Admin` | Pełny dostęp do wszystkich funkcji |
| `Manager` | Zarządzanie restauracjami i menu (bez ustawień systemu) |
| `Staff` | Podgląd zamówień, aktualizacja statusów |

Nowe konta można tworzyć przez panel Identity (planowane).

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

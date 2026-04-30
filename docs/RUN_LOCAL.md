# Uruchamianie lokalne — GASTRO-SPOT

## Wymagania wstępne

| Narzędzie | Wersja | Polecenie weryfikacji |
|-----------|--------|----------------------|
| .NET SDK  | 10.x   | `dotnet --version`   |
| System OS | Windows / macOS / Linux | — |

Baza danych, Node.js i Docker **nie są potrzebne** do lokalnego uruchomienia.
Aplikacja używa SQLite (plik w katalogu tymczasowym systemu).

Automatyczna weryfikacja:
```powershell
.\tools\check-prerequisites.ps1
```

---

## Szybki start (3 kroki)

```powershell
# 1. Sklonuj / przejdź do katalogu projektu
cd C:\projekty\GASTRO_SPOT

# 2. Uruchom aplikację
cd GastroSpot.Web
dotnet run
```

Otwórz przeglądarkę: **http://localhost:5103**

```
# 3. Otwórz landing page i użyj jednego z kont demo
URL:      http://localhost:5103
```

Lub użyj skryptu automatycznego:
```powershell
.\tools\run-local.ps1
```

---

## Baza danych

Aplikacja używa **SQLite** z automatycznym fallbackiem gdy brak connection stringa.

- **Lokalizacja pliku:** `%TEMP%\gastrospot-dev.db` (Windows) lub `/tmp/gastrospot-dev.db` (Linux/macOS)
- **Migracje:** uruchamiane automatycznie przy starcie aplikacji
- **Seed danych:** konto admina tworzone automatycznie przy pierwszym starcie
- **Dane PERSYSTUJĄ** między restartami (plik SQLite zachowuje dane)

> ⚠️ Dane NIE resetują się przy restarcie. Użyj `.\tools\db-reset.ps1` aby wyczyścić bazę.

### Demo dane startowe

| Zasób | Szczegóły |
|-------|-----------|
| Restauracje | 3 lokalizacje demonstracyjne |
| Pozycje menu | 7 pozycji seedowanych + gotowe relacje |
| Zamówienia | 5 rekordów bazowych + 31 dni realistycznej historii poza Production |
| Konta demo | admin, manager, user/staff |

---

## Tryby uruchamiania

### Tryb Development (domyślny)

```bash
cd GastroSpot.Web
dotnet run
```

Port: **5103** | URL: http://localhost:5103

### Tryb Development z hot-reload

```bash
cd GastroSpot.Web
dotnet watch run
```

Hot reload przeładowuje automatycznie po zmianach w `.razor`, `.css`, `.cs`.

### Tryb Release (symulacja produkcji)

```bash
cd GastroSpot.Web
dotnet run --configuration Release
```

### Zmiana portu

```powershell
# Tymczasowo (przez zmienną środowiskową)
$env:ASPNETCORE_URLS = "http://localhost:7000"
dotnet run

# Na stałe: edytuj GastroSpot.Web/Properties/launchSettings.json
```

---

## Konfiguracja

### appsettings.json

Aplikacja czyta konfigurację w kolejności (malejący priorytet):
1. Zmienne środowiskowe
2. `appsettings.Development.json`
3. `appsettings.json`

Klucz connection string:
```json
"ConnectionStrings": {
    "DefaultConnection": ""   // pusty = SQLite fallback
}
```

### Connection string PostgreSQL (opcjonalnie)

Jeśli chcesz używać PostgreSQL lokalnie:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Database=gastrospot;Username=gastrospot;Password=secret"
dotnet run
```

---

## Nawigacja po aplikacji

| URL | Opis |
|-----|------|
| `/` | Landing page dla anonimowych / dashboard po zalogowaniu |
| `/login` | Logowanie |
| `/restaurants` | Zarządzanie restauracjami |
| `/restaurants/{id}/menu` | Menu restauracji |
| `/orders` | Zamówienia |
| `/reports` | Raporty i eksport CSV |
| `/settings` | Ustawienia (UI) |
| `/health` | Health check (JSON) |

---

## Health check

```bash
curl http://localhost:5103/health
```

Oczekiwana odpowiedź:
```json
{"status":"Healthy","timestamp":"2026-01-01T12:00:00Z","version":"1.0.0","entries":{}}
```

---

## Logi

Logi w trybie Development pojawiają się w konsoli i w pliku:

```
GastroSpot.Web/logs/gastrospot-YYYY-MM-DD.log
```

Poziom logowania (domyślnie `Information`) można zmienić w `appsettings.Development.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```

---

## Zatrzymywanie

```powershell
# Ctrl+C w terminalu, lub:
.\tools\stop-local.ps1
```

---

## Rozwiązywanie problemów

### Port 5103 jest zajęty

```powershell
# Sprawdź PID
netstat -ano | findstr :5103

# Zwolnij port automatycznie
.\tools\stop-local.ps1

# Lub zmień port
$env:ASPNETCORE_URLS = "http://localhost:5200"
dotnet run
```

### Aplikacja startuje ale brak danych

```powershell
# Sprawdź logi konsoli — czy migracja się udała
# Zresetuj bazę i pozwól na ponowne seed
.\tools\db-reset.ps1
dotnet run
```

### Konta demo po pierwszym starcie

| Rola | Email | Hasło | Uwagi |
|---|---|---|---|
| Admin | `admin@gastrospot.local` | `Admin@1234` | Pełny widok admin/dashboard/raporty |
| Manager | `manager@gastrospot.local` | `Manager@1234` | Zakres przypisanej restauracji |
| Użytkownik operacyjny | `user@gastrospot.local` | `User@1234` | Dashboard użytkownika i własna kolejka pracy |

### Blazor nie wyświetla strony / pusta strona

Sprawdź console w DevTools przeglądarki (F12). Najczęstsze przyczyny:
- Zablokowany WebSocket (SignalR) — sprawdź firewall
- Błąd circuit hydration — odśwież stronę (F5)

### "Unable to open database file"

SQLite nie może zapisać pliku tymczasowego. Sprawdź uprawnienia do `%TEMP%`.

```powershell
echo $env:TEMP   # sprawdź ścieżkę
# Lub ustaw własną ścieżkę:
$env:ConnectionStrings__DefaultConnection = "Data Source=C:\gastrospot.db"
dotnet run
```


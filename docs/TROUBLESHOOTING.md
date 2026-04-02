# Rozwiązywanie problemów — GASTRO-SPOT

Przewodnik diagnostyczny dla typowych problemów przy uruchamianiu i używaniu GASTRO-SPOT.

---

## Uruchomienie lokalne

### ❌ "Port 5103 is already in use"

**Objaw:** `System.IO.IOException: Failed to bind to address http://127.0.0.1:5103`

**Przyczyna:** Inny proces używa portu 5103 (poprzednia instancja aplikacji lub inny program).

**Naprawa:**
```powershell
# Znajdź PID procesu
netstat -ano | findstr :5103

# Zabij proces (podaj PID z powyższego)
Stop-Process -Id <PID>

# Lub użyj skryptu
.\tools\stop-local.ps1

# Alternatywnie — zmień port
$env:ASPNETCORE_URLS = "http://localhost:5200"
dotnet run
```

---

### ❌ "Unable to open database file"

**Objaw:** `SQLiteException: unable to open database file`

**Przyczyna:** Brak uprawnień zapisu do katalogu `%TEMP%` lub `C:\Users\<user>\AppData\Local\Temp`.

**Naprawa:**
```powershell
# Sprawdź ścieżkę temp
echo $env:TEMP

# Ustaw własną ścieżkę DB
$env:ConnectionStrings__DefaultConnection = "Data Source=C:\gastrospot-dev.db"
dotnet run
```

---

### ❌ "An error occurred while applying migrations"

**Objaw:** Błąd migracji EF Core przy starcie.

**Przyczyna:** Uszkodzona lub niezgodna baza SQLite (np. po downgrade aplikacji).

**Naprawa:**
```powershell
# Usuń bazę i pozwól na pełną reinicjalizację
.\tools\db-reset.ps1 -Force
dotnet run
```

---

### ❌ Strona logowania nie pojawia się / Blazor nie ładuje UI

**Objaw:** Pusta strona lub komunikat "An unhandled error has occurred."

**Możliwe przyczyny:**

1. **WebSocket zablokowany** — Blazor Server wymaga WebSocket (SignalR)
   - Sprawdź firewall/antywirus
   - W DevTools (F12) → Network → szukaj `_blazor` WebSocket → błąd?

2. **Błąd inicjalizacji po stronie serwera** — sprawdź logi konsoli
   ```powershell
   # Sprawdź logi aplikacji
   type GastroSpot.Web\logs\gastrospot-*.log | tail -50
   ```

3. **Stary cache przeglądarki** — odśwież: `Ctrl+Shift+R` (hard refresh)

---

### ❌ Dane nie wyświetlają się / pusta lista

**Objaw:** Tabele/listy są puste mimo że dane powinny istnieć.

**Przyczyna:** Migracja lub seed nie uruchomiły się poprawnie.

**Diagnostyka:**
```powershell
# Sprawdź, czy DB istnieje i ma dane
python -c "
import sqlite3, os
p = os.path.join(os.environ['TEMP'], 'gastrospot-dev.db')
print('DB exists:', os.path.exists(p))
if os.path.exists(p):
    c=sqlite3.connect(p).cursor()
    c.execute('SELECT name FROM sqlite_master WHERE type=chr(116)+chr(97)+chr(98)+chr(108)+chr(101)')
    print('Tables:', [r[0] for r in c.fetchall()])
"
```

**Naprawa:** Zresetuj bazę:
```powershell
.\tools\db-reset.ps1 -Force
dotnet run
```

---

### ❌ "Your connection is not private" (HTTPS)

**Objaw:** Przeglądarka blokuje https://localhost:7197

**Przyczyna:** Brak lub niezaufany certyfikat dev.

**Naprawa:**
```powershell
# Zainstaluj / zaufaj dev-cert
dotnet dev-certs https --trust

# Lub używaj HTTP (bez HTTPS)
$env:ASPNETCORE_URLS = "http://localhost:5103"
dotnet run
```

---

## Docker

### ❌ `docker compose up` — build fails

**Objaw:** `ERROR: failed to solve: ...`

**Przyczyna:** Brak połączenia z internetem do pobrania obrazów lub błąd w Dockerfile.

**Diagnostyka:**
```bash
docker compose build --no-cache web 2>&1 | tail -30
```

**Naprawa:**
```bash
# Usuń stare obrazy i przebuduj
docker compose down
docker system prune -f
docker compose up -d --build
```

---

### ❌ Kontener `web` restartsuje w pętli

**Objaw:** `docker compose ps` → web status: `Restarting`

**Diagnostyka:**
```bash
docker compose logs web --tail 50
```

**Typowe przyczyny:**
- PostgreSQL nie jest jeszcze gotowy (baza `db` nadal startuje)
  - Poczekaj 30s i sprawdź ponownie
- Błędne `POSTGRES_PASSWORD` w `.env`
- Baza danych uszkodzona

**Naprawa:**
```bash
# Opcja 1: Poczekaj i sprawdź status
docker compose ps
docker compose logs db --tail 20

# Opcja 2: Reset danych
.\tools\stop-docker.ps1 -Volumes
.\tools\run-docker.ps1 -Build
```

---

### ❌ "Port 8080 is already in use"

**Objaw:** `Bind for 0.0.0.0:8080 failed: port is already allocated`

**Naprawa:**
```powershell
# Znajdź co używa portu
netstat -ano | findstr :8080

# Zmień WEB_PORT w .env
notepad .env
# WEB_PORT=9090

docker compose up -d
```

---

### ❌ Caddy nie startuje / port 80 zajęty

**Objaw:** Kontener `caddy` nie startuje lub krashuje.

```bash
docker compose logs caddy --tail 20
```

**Przyczyna:** Port 80 lub 443 zajęty przez inny serwis (np. IIS, Apache, nginx).

**Naprawa:**
```env
# .env
CADDY_PORT=8888
CADDY_HTTPS_PORT=8443
```

Lub wyłącz Caddy i używaj bezpośrednio `http://localhost:8080`:
```bash
docker compose up -d db web   # bez caddy
```

---

### ❌ PostgreSQL "role does not exist" / connection refused

**Objaw:** `FATAL: role "gastrospot" does not exist` lub `Connection refused`

**Przyczyna:** Baza uruchomiona ze starym wolumenem z innymi credentials, lub baza jeszcze nie gotowa.

**Naprawa:**
```powershell
# Pełny reset
.\tools\db-reset.ps1 -Docker -Force
.\tools\run-docker.ps1 -Build
```

---

## Konta i uwierzytelnianie

### ❌ "Invalid email or password"

Sprawdź:
1. Czy używasz danych: `admin@gastrospot.local` / `Admin@1234` (z `.env` lub `appsettings.json`)
2. Czy nie ma spacji na początku/końcu emaila lub hasła
3. Czy aplikacja poprawnie uruchomiła seed (sprawdź logi startu)

Jeśli seed się nie uruchomił:
```powershell
# Lokalnie
.\tools\db-reset.ps1 -Force && dotnet run

# Docker
.\tools\db-reset.ps1 -Docker -Force && .\tools\run-docker.ps1
```

---

### ❌ Przekierowanie na `/login` bez możliwości zalogowania

**Przyczyna:** Ciasteczko sesji wygasło lub jest niezgodne (np. po przebudowaniu aplikacji).

**Naprawa:** Wyczyść ciasteczka przeglądarki dla `localhost` lub otwórz w trybie prywatnym.

---

## .NET SDK

### ❌ "The current .NET SDK does not support targeting .NET 10.0"

**Objaw:** `NETSDK1045`

**Naprawa:** Zainstaluj .NET 10 SDK:
- https://dotnet.microsoft.com/download/dotnet/10.0

Weryfikacja po instalacji:
```powershell
dotnet --version   # powinno wyświetlić 10.x.x
```

---

## Diagnostyka ogólna

### Pełna diagnostyka środowiska
```powershell
.\tools\check-prerequisites.ps1 -Docker
```

### Weryfikacja działającej aplikacji
```powershell
.\tools\verify-running.ps1          # lokalne (port 5103)
.\tools\verify-running.ps1 -Docker  # Docker (port 8080)
```

### Gdzie szukać logów

| Środowisko | Lokalizacja logów |
|-----------|-------------------|
| Lokalne | Konsola terminalu + `GastroSpot.Web/logs/gastrospot-*.log` |
| Docker | `docker compose logs web` |
| Docker na żywo | `docker compose logs -f web` |

---

## Nadal nie działa?

1. Uruchom `.\tools\check-prerequisites.ps1`
2. Sprawdź `.\tools\verify-running.ps1`
3. Przejrzyj logi aplikacji (konsola lub `docker compose logs web`)
4. Zresetuj bazę: `.\tools\db-reset.ps1 -Force`
5. Pełny rebuild: `.\tools\run-docker.ps1 -Build` lub `dotnet build && dotnet run`

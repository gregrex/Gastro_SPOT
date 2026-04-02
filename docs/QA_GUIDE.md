# Przewodnik QA — GASTRO-SPOT

## Przegląd infrastruktury testowej

GASTRO-SPOT posiada dwupoziomową strategię testowania:

| Poziom | Framework | Liczba testów | Czas wykonania |
|--------|-----------|--------------|----------------|
| Jednostkowe (Unit) | xUnit | 64 testy | ~5-10 sekund |
| End-to-End (E2E) | Playwright + NUnit | 35 testów | ~2-5 minut |

---

## Struktura katalogów testowych

```
tests/
├── GastroSpot.Tests.Unit/           # Testy jednostkowe (xUnit)
│   ├── Services/                    # Testy serwisów mock
│   ├── Models/                      # Testy modeli danych
│   └── Components/                  # Testy komponentów Blazor
│
└── GastroSpot.Tests.E2E/            # Testy E2E (Playwright + NUnit)
    ├── Tests/                       # Scenariusze testowe
    │   ├── DashboardTests.cs
    │   ├── RestaurantsTests.cs
    │   ├── MenuTests.cs
    │   ├── OrdersTests.cs
    │   └── ReportsTests.cs
    ├── PageObjects/                 # Page Object Model
    └── Helpers/                     # Narzędzia pomocnicze

artifacts/
├── e2e/                             # Wyniki testów E2E (zrzuty, nagrania)
│   ├── videos/                      # Nagrania wideo sesji testowych
│   ├── screenshots/                 # Zrzuty ekranu przy błędach
│   └── traces/                      # Playwright traces
└── demo/                            # Nagrania demonstracyjne
```

---

## Testy jednostkowe (xUnit)

### Uruchamianie wszystkich testów jednostkowych

```bash
dotnet test tests\GastroSpot.Tests.Unit\ -p:CollectCoverage=false
```

### Uruchamianie z raportem pokrycia kodu

```bash
dotnet test tests\GastroSpot.Tests.Unit\ \
  -p:CollectCoverage=true \
  -p:CoverageOutputFormat=cobertura \
  -p:CoverageOutput=./coverage.xml
```

### Uruchamianie wybranych testów

```bash
# Filtrowanie po nazwie klasy
dotnet test tests\GastroSpot.Tests.Unit\ --filter "FullyQualifiedName~RestaurantService"

# Filtrowanie po metodzie testowej
dotnet test tests\GastroSpot.Tests.Unit\ --filter "DisplayName~GetAllRestaurants"

# Filtrowanie po kategorii
dotnet test tests\GastroSpot.Tests.Unit\ --filter "Category=Services"
```

### Uruchamianie z verbose output

```bash
dotnet test tests\GastroSpot.Tests.Unit\ --logger "console;verbosity=detailed"
```

### Co testują testy jednostkowe?

- **Serwisy Mock** — poprawność zwracanych danych, CRUD operations
- **Modele** — walidacja, właściwości, obliczenia
- **Logika biznesowa** — kalkulacje cen, statusy zamówień
- **Pomocniki** — formatowanie dat, walut, narzędzia

---

## Testy E2E (Playwright + NUnit)

### Wymagania wstępne

Testy E2E wymagają **działającej instancji aplikacji**. Aplikacja musi być uruchomiona przed wykonaniem testów.

#### Krok 1: Uruchom aplikację

```bash
# Opcja A: Z kodu źródłowego
cd GastroSpot.Web
dotnet run

# Opcja B: Z opublikowanych plików (zalecane dla CI)
dotnet publish GastroSpot.Web/ -c Release -o ./publish
dotnet ./publish/GastroSpot.Web.dll
```

Upewnij się, że aplikacja odpowiada:

```bash
curl http://localhost:5103/health
# Oczekiwane: {"status":"Healthy",...}
```

#### Krok 2: Zainstaluj przeglądarki Playwright (jednorazowo)

```bash
dotnet build tests\GastroSpot.Tests.E2E\ -c Debug

pwsh tests\GastroSpot.Tests.E2E\bin\Debug\net10.0\playwright.ps1 install chromium
# Opcjonalnie: install firefox, webkit
```

#### Krok 3: Uruchom testy E2E

```bash
dotnet test tests\GastroSpot.Tests.E2E\
```

### Opcje uruchamiania testów E2E

```bash
# Tryb headed (widoczna przeglądarka) — przydatne przy debugowaniu
$env:HEADED=1
dotnet test tests\GastroSpot.Tests.E2E\

# Konkretna przeglądarka
$env:BROWSER=firefox
dotnet test tests\GastroSpot.Tests.E2E\

# Spowolnienie akcji (ms) — do debugowania
$env:SLOW_MO=500
dotnet test tests\GastroSpot.Tests.E2E\

# Filtrowanie scenariuszy
dotnet test tests\GastroSpot.Tests.E2E\ --filter "Category=Dashboard"
```

### Nagrywanie wideo

Testy E2E automatycznie nagrywają wideo przy błędach. Konfiguracja w `playwright.config.cs` lub `NUnit.runsettings`:

```json
{
  "video": "retain-on-failure",
  "screenshot": "only-on-failure",
  "trace": "retain-on-failure"
}
```

Nagrania zapisywane są do: `artifacts/e2e/videos/`

Aby nagrywać zawsze (niezależnie od wyniku):

```bash
$env:PLAYWRIGHT_VIDEO=on
dotnet test tests\GastroSpot.Tests.E2E\
```

---

## Skrypt zbiorczy (wszystkie testy)

Skrypt `scripts\test_all.ps1` uruchamia testy jednostkowe i E2E sekwencyjnie:

```powershell
.\scripts\test_all.ps1
```

Co robi skrypt:
1. Buduje rozwiązanie
2. Uruchamia testy jednostkowe
3. Uruchamia aplikację w tle (z `publish/`)
4. Czeka na health check
5. Uruchamia testy E2E
6. Zatrzymuje aplikację
7. Zbiera artefakty do `artifacts/`

```powershell
# Z dodatkowym logowaniem
.\scripts\test_all.ps1 -Verbose

# Pominięcie testów E2E
.\scripts\test_all.ps1 -SkipE2E

# Pominięcie testów jednostkowych
.\scripts\test_all.ps1 -SkipUnit
```

---

## Artefakty testowe

### Lokalizacja artefaktów

```
artifacts/
├── e2e/
│   ├── videos/          # .webm — nagrania wideo (przy błędach)
│   ├── screenshots/     # .png — zrzuty ekranu (przy błędach)
│   ├── traces/          # .zip — Playwright traces
│   └── test-results.xml # NUnit XML report
└── demo/
    └── *.webm           # Nagrania demonstracyjne
```

### Otwieranie Playwright Trace (debugowanie)

```bash
# Otwórz trace w przeglądarce
pwsh tests\GastroSpot.Tests.E2E\bin\Debug\net10.0\playwright.ps1 show-trace artifacts\e2e\traces\test_trace.zip
```

Playwright Trace Viewer pokazuje:
- Każdą akcję testu krok po kroku
- Zrzuty ekranu przed i po akcji
- Network requests
- Console logs
- Selektor użyty do znalezienia elementu

---

## Interpretacja wyników testów

### Format wyniku (NUnit XML)

```xml
<test-results total="35" passed="35" failed="0" errors="0" skipped="0">
  <test-suite name="DashboardTests">
    <test-case name="Dashboard_ShouldShowKPIWidgets" result="Passed" time="1.234" />
  </test-suite>
</test-results>
```

### Interpretacja statusów

| Status | Znaczenie | Działanie |
|--------|-----------|-----------|
| `Passed` | Test przeszedł pomyślnie | — |
| `Failed` | Asercja nie spełniona | Sprawdź stack trace i zrzut ekranu |
| `Error` | Wyjątek podczas testu | Sprawdź logi aplikacji |
| `Skipped` | Test pominięty (`[Skip]`) | Brak wymaganego środowiska |

### Typowe przyczyny błędów E2E

1. **Aplikacja nie jest uruchomiona** — uruchom `dotnet run` w `GastroSpot.Web/`
2. **Zły URL** — sprawdź `APP_URL` lub domyślny `http://localhost:5103`
3. **Timeout** — aplikacja wolno odpowiada; zwiększ `timeout` w konfiguracji
4. **Element nie znaleziony** — zmiana selektora w UI; zaktualizuj Page Object

---

## Integracja CI/CD (GitHub Actions)

Przykładowy workflow:

```yaml
name: Tests

on: [push, pull_request]

jobs:
  unit-tests:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'
      - run: dotnet test tests/GastroSpot.Tests.Unit/ -p:CollectCoverage=false

  e2e-tests:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'
      - run: dotnet publish GastroSpot.Web/ -c Release -o ./publish
      - run: dotnet ./publish/GastroSpot.Web.dll &
      - run: sleep 10 && curl http://localhost:5103/health
      - run: pwsh tests/GastroSpot.Tests.E2E/bin/Debug/net10.0/playwright.ps1 install chromium
      - run: dotnet test tests/GastroSpot.Tests.E2E/
      - uses: actions/upload-artifact@v4
        if: failure()
        with:
          name: e2e-artifacts
          path: artifacts/e2e/
```

---

## Narzędzia pomocnicze

```powershell
# Weryfikacja środowiska testowego
.\tools\verify.ps1

# Weryfikacja Docker
.\tools\docker-verify.ps1

# Znalezienie wolnego portu
.\tools\find-free-port.ps1
```

Linux/macOS (bash):

```bash
# Weryfikacja środowiska testowego
./tools/verify.sh

# Weryfikacja Docker
./tools/docker-verify.sh

# Znalezienie wolnego portu
./tools/find-free-port.sh
```

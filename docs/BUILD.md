# Budowanie projektu GASTRO-SPOT

## Wymagania systemowe

| Składnik | Minimalna wersja | Zalecana wersja |
|----------|-----------------|-----------------|
| .NET SDK | 10.0.0 | 10.0.x (najnowszy) |
| Node.js | 18.x | 20.x LTS |
| Git | 2.x | najnowszy |
| Docker (opcjonalnie) | 24.x | najnowszy |
| Docker Compose (opcjonalnie) | 2.x | najnowszy |

Sprawdzenie zainstalowanego SDK:

```bash
dotnet --version
# Oczekiwany wynik: 10.0.xxx
```

---

## Klonowanie repozytorium

```bash
git clone <URL_REPOZYTORIUM>
cd GASTRO_SPOT
```

---

## Struktura rozwiązania

Plik rozwiązania `GastroSpot.sln` zawiera następujące projekty:

```
GastroSpot.sln
├── GastroSpot.Web/          # Blazor Web App (Interactive Server)
├── GastroSpot.Shared/       # Modele, serwisy mock, komponenty współdzielone
├── tests/
│   ├── GastroSpot.Tests.Unit/   # 113 testów jednostkowych (xUnit)
│   └── GastroSpot.Tests.E2E/    # 58 testów E2E (Playwright + NUnit, baseline)
```

> **Uwaga:** `GastroSpot.MauiApp/` NIE jest częścią głównego pliku `.sln` z powodu konfliktu przestrzeni nazw. Buduje się go osobno (patrz sekcja MAUI poniżej).

---

## Przywracanie zależności NuGet

```bash
# Z poziomu katalogu głównego projektu
dotnet restore GastroSpot.sln
```

Kluczowe pakiety NuGet:
- `Radzen.Blazor` 8.6.2 — komponenty UI (licencja bezpłatna)
- `Microsoft.Playwright` — testy E2E
- `xunit` / `NUnit` — frameworki testów

---

## Budowanie projektu webowego

### Debug (rozwój)

```bash
dotnet build GastroSpot.Web/GastroSpot.Web.csproj --configuration Debug
```

### Release (produkcja)

```bash
dotnet build GastroSpot.Web/GastroSpot.Web.csproj --configuration Release
```

### Budowanie całego rozwiązania

```bash
dotnet build GastroSpot.sln --configuration Release
```

---

## Publikacja aplikacji webowej

```bash
dotnet publish GastroSpot.Web/GastroSpot.Web.csproj \
  --configuration Release \
  --output ./publish \
  --self-contained false
```

Opublikowane pliki trafiają do katalogu `publish/`. Ten katalog jest używany przez testy E2E do uruchamiania aplikacji w trybie produkcyjnym.

---

## Budowanie aplikacji MAUI (osobna kompilacja)

Ze względu na konflikt przestrzeni nazw z `GastroSpot.Shared`, aplikacja MAUI wymaga osobnego procesu budowania:

```bash
cd GastroSpot.MauiApp
dotnet build GastroSpot.MauiApp/GastroSpot.MauiApp.csproj --configuration Debug
```

Wymagania dodatkowe dla MAUI:
- Windows 10/11 z włączonym trybem dewelopera
- Zainstalowane Workload MAUI: `dotnet workload install maui`

---

## Budowanie testów

### Testy jednostkowe (xUnit)

```bash
dotnet build tests/GastroSpot.Tests.Unit/ --configuration Debug
```

### Testy E2E (Playwright + NUnit)

```bash
dotnet build tests/GastroSpot.Tests.E2E/ --configuration Debug

# Instalacja przeglądarek Playwright (jednorazowo)
pwsh tests/GastroSpot.Tests.E2E/bin/Debug/net10.0/playwright.ps1 install chromium
```

---

## Zmienne środowiskowe

| Zmienna | Domyślna wartość | Opis |
|---------|-----------------|------|
| `ASPNETCORE_ENVIRONMENT` | `Development` | Środowisko ASP.NET Core |
| `ASPNETCORE_URLS` | `http://localhost:5103` | Adres nasłuchiwania aplikacji |
| `WEB_PORT` | `8080` | Port w konfiguracji Docker |
| `API_PORT` | `8081` | Port API w konfiguracji Docker |
| `APP_URL` | `http://localhost:5103` | Adres URL aplikacji (dla testów E2E) |

Ustawienie zmiennych (PowerShell):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "http://localhost:5103"
```

Ustawienie zmiennych (bash/Linux):

```bash
export ASPNETCORE_ENVIRONMENT=Production
export ASPNETCORE_URLS=http://localhost:5103
```

---

## Typowe błędy i rozwiązania

### Błąd: `The framework 'Microsoft.AspNetCore.App', version '10.0.0' was not found`

**Rozwiązanie:** Zainstaluj .NET 10 SDK ze strony [https://dotnet.microsoft.com/download](https://dotnet.microsoft.com/download).

### Błąd: `Package 'Radzen.Blazor 8.6.2' is not compatible with 'net10.0'`

**Rozwiązanie:** Wyczyść cache NuGet i ponów przywracanie:

```bash
dotnet nuget locals all --clear
dotnet restore GastroSpot.sln
```

### Błąd kompilacji MAUI: `CS0436` (konflikt nazw)

**Rozwiązanie:** Buduj projekt MAUI osobno, poza głównym rozwiązaniem (patrz sekcja MAUI powyżej).

---

## Weryfikacja budowania

Po pomyślnym zbudowaniu sprawdź, czy plik wykonywalny istnieje:

```bash
ls GastroSpot.Web/bin/Release/net10.0/
# lub
ls publish/
```

Możesz też uruchomić skrypt weryfikacyjny:

```powershell
.\tools\verify.ps1
```

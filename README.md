# GASTRO-SPOT

System zarządzania restauracjami — Blazor Web App (.NET 10) + SQLite/PostgreSQL.

---

## ⚡ Quick Start (lokalnie, 2 minuty)

**Wymaganie:** .NET 10 SDK ([pobierz](https://dotnet.microsoft.com/download/dotnet/10.0))

```powershell
# 1. Uruchom aplikację
cd GastroSpot.Web
dotnet run

# 2. Otwórz przeglądarkę
http://localhost:5103

# 3. Wejdź na landing page i zaloguj się
http://localhost:5103
```

Baza danych (SQLite) tworzona automatycznie przy pierwszym starcie. Strona główna działa jako **landing page dla anonimowych** i **dashboard po zalogowaniu**.

---

## 🐳 Quick Start (Docker)

**Wymaganie:** Docker Desktop ([pobierz](https://docs.docker.com/get-docker/))

```powershell
# 1. Konfiguracja
Copy-Item .env.example .env

# 2. Start
docker compose up -d --build

# 3. Otwórz
http://localhost        (przez Caddy proxy)
http://localhost:8080   (bezpośrednio)

# Konta demo opisane w docs/DEMO_LOGIN.md
```

---

## 🛠️ Skrypty narzędziowe

```powershell
.\tools\check-prerequisites.ps1       # Weryfikacja środowiska
.\tools\run-local.ps1                  # Start lokalny
.\tools\run-docker.ps1                 # Start Docker
.\tools\verify-running.ps1             # Smoke test działającej aplikacji
.\tools\stop-local.ps1                 # Stop lokalny
.\tools\stop-docker.ps1                # Stop Docker
.\tools\db-reset.ps1                   # Reset bazy (lokalnie)
.\tools\db-reset.ps1 -Docker          # Reset bazy (Docker)
```

---

## 📁 Struktura projektu

```
GastroSpot.Web/          ← Blazor Web App (frontend + backend)
GastroSpot.Infrastructure/ ← EF Core, Identity, usługi biznesowe
GastroSpot.Shared/       ← Modele, interfejsy, komponenty shared
GastroSpot.MauiApp/      ← Aplikacja mobilna (MAUI)
tests/
  GastroSpot.Tests.E2E/  ← Testy E2E (Playwright, 51 testów)
  GastroSpot.Tests.Unit/ ← Testy jednostkowe (239 testów)
docs/                    ← Dokumentacja
tools/                   ← Skrypty narzędziowe
```

---

## 📚 Dokumentacja

| Dokument | Opis |
|----------|------|
| [docs/RUN_LOCAL.md](docs/RUN_LOCAL.md) | Uruchomienie lokalne krok po kroku |
| [docs/RUN_DOCKER.md](docs/RUN_DOCKER.md) | Uruchomienie przez Docker |
| [docs/FIRST_RUN_CHECKLIST.md](docs/FIRST_RUN_CHECKLIST.md) | Checklist pierwszego uruchomienia |
| [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) | Rozwiązywanie typowych problemów |
| [docs/ENV_REFERENCE.md](docs/ENV_REFERENCE.md) | Opis wszystkich zmiennych środowiskowych |
| [docs/DEMO_LOGIN.md](docs/DEMO_LOGIN.md) | Dane logowania demo |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Architektura systemu |
| [docs/DEPLOY.md](docs/DEPLOY.md) | Wdrożenie produkcyjne |
| [docs/QA_GUIDE.md](docs/QA_GUIDE.md) | Uruchamianie testów |

---

## 🧪 Testy

```powershell
# Jednostkowe (239 testów)
dotnet test tests/GastroSpot.Tests.Unit

# E2E / Playwright (51 testów) — wymaga działającej aplikacji na :5103
dotnet test tests/GastroSpot.Tests.E2E

# Pełna bramka: build + unit + E2E
.\tools\verify.ps1
```

---

## 🔧 Technologia

- **Backend/Web:** ASP.NET Core 10 + Blazor Server (Interactive SSR)
- **ORM:** Entity Framework Core 10 + Identity
- **DB lokalnie:** SQLite (automatyczny fallback)
- **DB produkcja:** PostgreSQL 16
- **UI:** Radzen Blazor Components
- **Logi:** Serilog (konsola + plik)
- **Proxy:** Caddy (Docker)
- **Testy:** NUnit + Playwright (E2E), xUnit + FluentAssertions (unit)

---

## 👥 Konta demo

Środowiska nieprodukcyjne seedują gotowe konta:

| Rola | Login | Hasło |
|---|---|---|
| Administrator | `admin@gastrospot.local` | `Admin@1234` |
| Manager | `manager@gastrospot.local` | `Manager@1234` |
| Użytkownik operacyjny | `user@gastrospot.local` | `User@1234` |

W produkcji hasło administratora **musi** zostać podane przez `Seed__AdminPassword` lub `.env`; bazowe `appsettings.json` nie przechowuje już domyślnego hasła.

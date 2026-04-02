# First Run Checklist — GASTRO-SPOT

Kompletna lista kroków dla nowego użytkownika uruchamiającego projekt od zera.
Zaznacz każdy krok po wykonaniu.

---

## Ścieżka A: Uruchomienie lokalne (bez Dockera)

### 1. Wymagania
- [ ] .NET 10 SDK zainstalowany (`dotnet --version` → `10.x.x`)
- [ ] Dostęp do katalogu projektu

Weryfikacja automatyczna:
```powershell
.\tools\check-prerequisites.ps1
```

### 2. Konfiguracja
- [ ] Brak konieczności kopiowania `.env` dla trybu lokalnego
- [ ] (Opcjonalnie) Przejrzyj `GastroSpot.Web/appsettings.json`

### 3. Start
```powershell
cd GastroSpot.Web
dotnet run
```
- [ ] W konsoli widać: `Now listening on: http://localhost:5103`
- [ ] Brak błędów `FAIL` lub `Exception` w konsoli

### 4. Weryfikacja bazy
- [ ] W konsoli widać migracje EF Core (lub "Database already up to date")
- [ ] W konsoli widać seed admina (lub "Admin user already exists")

### 5. Weryfikacja aplikacji
- [ ] Otwórz http://localhost:5103 → strona logowania się wyświetla
- [ ] Zaloguj się: `admin@gastrospot.local` / `Admin@1234`
- [ ] Dashboard wyświetla KPI
- [ ] Menu boczne: Restauracje, Zamówienia, Raporty są dostępne
- [ ] Health check: http://localhost:5103/health → `{"status":"Healthy"...}`

### 6. Smoke test automatyczny
```powershell
.\tools\verify-running.ps1
```
- [ ] Wszystkie checkmarki zielone

---

## Ścieżka B: Uruchomienie przez Docker

### 1. Wymagania
- [ ] Docker Desktop zainstalowany i uruchomiony
- [ ] Docker Compose v2 dostępny

Weryfikacja:
```powershell
.\tools\check-prerequisites.ps1 -Docker
```

### 2. Konfiguracja
- [ ] Plik `.env` istnieje (`Copy-Item .env.example .env`)
- [ ] W `.env` zmienione `POSTGRES_PASSWORD` (dla produkcji)
- [ ] W `.env` zmienione `SEED_ADMIN_PASSWORD` (dla produkcji)

### 3. Start
```powershell
docker compose up -d --build
```
- [ ] Build zakończony bez błędów
- [ ] `docker compose ps` → wszystkie usługi `healthy`

### 4. Weryfikacja
- [ ] http://localhost/login otwiera stronę logowania (przez Caddy)
- [ ] http://localhost:8080/health → `{"status":"Healthy"...}`
- [ ] Logowanie: `admin@gastrospot.local` / `Admin@1234`
- [ ] Dashboard wyświetla dane

### 5. Smoke test automatyczny
```powershell
.\tools\verify-running.ps1 -Docker
```
- [ ] Wszystkie checkmarki zielone

---

## Weryfikacja funkcji biznesowych

### Restauracje
- [ ] `/restaurants` → lista restauracji (min. 3 demo)
- [ ] Kliknij restaurację → podgląd szczegółów
- [ ] "Add Restaurant" → formularz → wypełnij → zapisz → restauracja pojawia się na liście

### Menu
- [ ] Wejdź w restaurację → zakładka "Menu"
- [ ] Lista pozycji menu jest widoczna
- [ ] Dodaj pozycję menu → pojawia się na liście

### Zamówienia
- [ ] `/orders` → lista zamówień
- [ ] Zmień status zamówienia → zaktualizowany w UI

### Raporty
- [ ] `/reports` → wykresy i statystyki się ładują
- [ ] Przycisk "Export CSV" → pobiera plik

---

## Po zakończeniu

Zatrzymaj aplikację:
```powershell
# Lokalnie
Ctrl+C   # lub: .\tools\stop-local.ps1

# Docker
.\tools\stop-docker.ps1
```

---

## Szybki reset (jeśli coś poszło nie tak)

```powershell
# Lokalnie — usuń bazę i zacznij od nowa
.\tools\db-reset.ps1 -Force
dotnet run

# Docker — usuń wszystko i zacznij od nowa
.\tools\db-reset.ps1 -Docker -Force
.\tools\run-docker.ps1 -Build
```

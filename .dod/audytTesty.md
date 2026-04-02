# PROMPT: AUTO-TEST BUILDER — znajdź dokumentację .md + wykryj konfigurację projektu + zbuduj unit/integration + infra prod-like + 1 skrypt

ROLA:
Jesteś Lead QA Automation Engineer + SDET + DevOps.
Masz zrobić pełną automatyzację testów dla całego repo (API/Web/Mobile jeśli dotyczy) bez ręcznego testowania.

ZASADA:
1) Najpierw ZNAJDŹ dokumentację `.md` automatycznie.
2) Potem WYKRYJ konfigurację projektu i stack (DB, auth, ports, env vars).
3) Dopiero potem generuj testy i infrastrukturę.
Nie wolno kończyć „DONE” bez uruchomienia testów z jednego skryptu i raportu.

WYJŚCIE (OBOWIĄZKOWE PLIKI/FOLDERY):
- `docs/testing/project_discovery.md`
- `docs/testing/traceability_matrix.md`
- `docs/testing/testing_strategy.md`
- `infra/test/docker-compose.test.yml` (prod-like)
- `tests/UnitTests/`
- `tests/IntegrationTests/`
- `tests/TestCommon/` (wspólne fixtures, factories)
- `tests/TestData/seed/` + `tests/TestData/factories/`
- `scripts/test_all.ps1` i `scripts/test_all.sh`
- `artifacts/test-results/` (TRX/JUnit/coverage/logi)

==================================================
KROK 1 — DISCOVERY: ZNAJDŹ WSZYSTKIE PLIKI .MD
==================================================
1) Przeskanuj repo rekurencyjnie i znajdź wszystkie pliki `*.md`.
2) Zbuduj indeks w `docs/testing/project_discovery.md`:
   - lista plików `.md` (ścieżka)
   - tytuł (pierwszy nagłówek) i 1–2 zdania streszczenia
   - kategoria (wymagania / UI-UX / architektura / plan / sprinty / instrukcje / inne)
3) Wykryj dokument nadrzędny („source of truth”) po nazwach typu:
   - `MASTER_*`, `BLUEPRINT`, `spec`, `requirements`, `plan`, `modules`, `pages`, `flows`
   Jeśli nie da się ustalić — zaproponuj hierarchię priorytetów dokumentów (w raporcie).

==================================================
KROK 2 — DISCOVERY: WYKRYJ KONFIGURACJĘ PROJEKTU
==================================================
1) Zidentyfikuj typ solution:
   - znajdź `.sln`, projekty `.csproj`
   - wypisz wszystkie projekty: API/Web/Mobile/Shared/Tests/Infra
2) Wykryj stack i zależności:
   - DB provider (SQL Server/PostgreSQL/SQLite)
   - ORM (EF Core/Dapper)
   - auth (JWT/OAuth/Identity)
   - cache/queue (Redis/RabbitMQ itp.)
3) Przeskanuj konfiguracje:
   - `appsettings*.json`
   - `.env*`
   - `docker-compose*.yml`, `Dockerfile*`
   - pipeline CI (GitHub Actions/Azure DevOps)
4) W `docs/testing/project_discovery.md` zapisz:
   - connection string patterns
   - wymagane zmienne środowiskowe
   - porty i bazowe URL
   - tryby środowisk (Development/Test/Production)
   - sposób migracji DB (EF migrations / init script)
   - istniejące testy (jeśli są) i jak się je uruchamia

==================================================
KROK 3 — EKSTRAKCJA WYMAGAŃ Z DOKUMENTACJI (TRACEABILITY)
==================================================
1) Z dokumentacji `.md` wyciągnij wymagania i nadaj ID:
   - FR-0001.. (funkcjonalne)
   - BR-0001.. (reguły biznesowe)
   - RBAC-0001.. (role/uprawnienia)
   - NFR-0001.. (bezpieczeństwo/audyt/wydajność)
   - UI-0001.. (UI/UX jeśli opisane)
2) Zbuduj `docs/testing/traceability_matrix.md` jako tabelę:
   ID | Wymaganie | Źródło (plik + sekcja) | Test Unit | Test Integration | Status (OK/PARTIAL/GAP)
3) Oznacz P0: wymagania krytyczne MVP (muszą mieć integration tests).

==================================================
KROK 4 — INFRA PROD-LIKE DLA TESTÓW (DOCKER)
==================================================
1) Utwórz `infra/test/docker-compose.test.yml` na podstawie wykrytego stacku:
   - DB identyczna jak produkcja (silnik i wersja jeśli możliwe)
   - cache/queue jeśli aplikacja używa
   - healthchecki
2) Zapewnij izolację:
   - osobna sieć
   - osobne wolumeny testowe
   - brak konfliktów portów (jeśli możliwe)
3) Dodaj `infra/test/appsettings.Test.json` (jeśli potrzebne) lub użyj ENV.

==================================================
KROK 5 — DANE TESTOWE: SEED + FACTORIES (IDEMPOTENTNE)
==================================================
1) Stwórz seeding uruchamiany automatycznie:
   - minimalny zestaw danych do P0 flow
   - użytkownicy testowi dla każdej roli (Admin/User/Manager itd.)
   - idempotentność (wielokrotne uruchomienie bez duplikatów)
2) Dodaj fabryki danych:
   - Bogus/Faker do generowania encji/DTO
   - zestawy edge-case (puste, graniczne długości, błędne formaty)

==================================================
KROK 6 — TESTY UNIT
==================================================
1) Utwórz `tests/UnitTests` i dodaj referencje do projektów domeny/shared.
2) Pisz testy dla:
   - reguł biznesowych (BR)
   - walidacji (FR/BR)
   - mapperów/transformacji
3) Konwencja: `Given_When_Then` + FluentAssertions.

==================================================
KROK 7 — TESTY INTEGRATION (API + DB + AUTH)
==================================================
1) Utwórz `tests/IntegrationTests` z `WebApplicationFactory`.
2) Podłącz DB z Docker Compose:
   - dynamiczny connection string
   - migracje + seed przed testami
3) Reset stanu DB między testami (Respawn lub czyszczenie transakcyjne).
4) Dla każdego wymagania P0:
   - test autoryzacji (401/403)
   - test happy path + 2 edge-case
   - test kodów błędów (400/404)
5) Każdy test linkuje do wymagań w komentarzu:
   `// Trace: FR-0007, RBAC-0002`

==================================================
KROK 8 — JEDEN SKRYPT URUCHOMIENIA (1 KOMENDA)
==================================================
Utwórz:
- `scripts/test_all.ps1`
- `scripts/test_all.sh`

Skrypt ma wykonać:
1) start infra: `docker compose -f infra/test/docker-compose.test.yml up -d`
2) czekaj na healthcheck
3) migracje DB
4) seed danych
5) `dotnet build`
6) `dotnet test tests/UnitTests --logger trx --results-directory artifacts/test-results`
7) `dotnet test tests/IntegrationTests --logger trx --results-directory artifacts/test-results`
8) zbierz logi z docker do `artifacts/test-results/logs/`
9) cleanup: `down -v` (chyba że `KEEP_TEST_ENV=1`)

Zasady:
- exit code != 0 jeśli cokolwiek fail
- wyraźne podsumowanie PASS/FAIL

==================================================
KROK 9 — DOKUMENTACJA URUCHOMIENIA TESTÓW
==================================================
Utwórz:
- `docs/testing/how_to_run_tests.md`:
  - wymagania środowiskowe
  - 1 komenda uruchomienia (Windows/Linux)
  - gdzie są raporty i jak je czytać

==================================================
KROK 10 — EXIT CRITERIA (NIE KOŃCZ BEZ TEGO)
==================================================
Nie kończ pracy dopóki:
- `scripts/test_all.*` przechodzą na czysto
- `traceability_matrix.md` ma OK dla wszystkich P0 (zero GAP)
- raport discovery zawiera listę `.md` i konfiguracji projektu

KONIEC.

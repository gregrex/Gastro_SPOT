# Plan budowy i porządkowania projektu

## Etap 1 — Analiza projektu
- **Cel:** pełna identyfikacja warstw i zależności.
- **Pliki do zmiany:** `docs/00_assumptions.md`.
- **Zadania:** przegląd solution, mapowanie warstw API/Application/Domain/Infrastructure/UI/Tests.
- **Kryteria ukończenia:** udokumentowany stan bieżący i luki.
- **Ryzyka:** mylne przypisanie odpowiedzialności serwisów.
- **Testy do wykonania:** build + unit tests (bazowe).

## Etap 2 — Spis reguł biznesowych
- **Cel:** formalny katalog reguł gotowy do mapowania na kod i testy.
- **Pliki do zmiany:** `docs/business-rules.md`.
- **Zadania:** opis reguł z wejściem, poprawnością, wyjątkami, brzegami i scenariuszami.
- **Kryteria ukończenia:** komplet reguł dla Orders/Restaurant/Menu/Security.
- **Ryzyka:** pominięcie reguł ukrytych w UI.
- **Testy do wykonania:** walidacja pokrycia reguł testami unit/integration.

## Etap 3 — Uporządkowanie modeli
- **Cel:** uporządkowanie modeli domenowych i odpowiedzialności.
- **Pliki do zmiany:** `GastroSpot.Shared/Models/*`, `GastroSpot.Shared/Domain/*`.
- **Zadania:** separacja reguł domenowych do `Shared.Domain`, wskazanie braków DTO/Request/Response.
- **Kryteria ukończenia:** reguły domenowe nie są rozproszone po UI.
- **Ryzyka:** duplikacja walidacji DataAnnotations i reguł domenowych.
- **Testy do wykonania:** testy jednostkowe walidacji modeli i reguł.

## Etap 4 — Walidacje i wyjątki
- **Cel:** spójna obsługa błędów domenowych i walidacyjnych.
- **Pliki do zmiany:** `GastroSpot.Shared/Domain/*`, `GastroSpot.Infrastructure/Services/EfOrderService.cs`.
- **Zadania:** domenowy wyjątek walidacyjny, reguły workflow statusów i typu zamówienia.
- **Kryteria ukończenia:** odrzucenie nielegalnych danych po stronie serwera.
- **Ryzyka:** regresja istniejących scenariuszy testowych.
- **Testy do wykonania:** unit + integration dla reguł BR-ORD-001..004.

## Etap 5 — Testy jednostkowe
- **Cel:** pokrycie pozytywne/negatywne/brzegowe dla reguł.
- **Pliki do zmiany:** `tests/GastroSpot.Tests.Unit/Services/EfOrderServiceTests.cs`.
- **Zadania:** scenariusze błędnych danych, no-op status, nielegalne przejścia.
- **Kryteria ukończenia:** testy nazwane zgodnie z intencją i przechodzące lokalnie.
- **Ryzyka:** niestabilne testy zależne od seed danych.
- **Testy do wykonania:** `dotnet test tests/GastroSpot.Tests.Unit`.

## Etap 6 — Testy integracyjne
- **Cel:** potwierdzenie reguł na realnym przepływie EF Core + SQLite.
- **Pliki do zmiany:** `tests/GastroSpot.Tests.Integration/*`, `GastroSpot.sln`.
- **Zadania:** nowy projekt testowy i testy workflow zamówień.
- **Kryteria ukończenia:** zielone testy integracyjne dla kluczowych reguł.
- **Ryzyka:** różnice zachowania DB providerów.
- **Testy do wykonania:** `dotnet test tests/GastroSpot.Tests.Integration`.

## Etap 7 — ADR-y
- **Cel:** jawne decyzje techniczne dla utrzymania projektu.
- **Pliki do zmiany:** `docs/adr/ADR-0001..0004*.md`.
- **Zadania:** architektura warstwowa, walidacja, wyjątki, strategia testów.
- **Kryteria ukończenia:** każde ADR ma status, kontekst, decyzję, alternatywy i konsekwencje.
- **Ryzyka:** nieaktualne decyzje bez ownera.
- **Testy do wykonania:** przegląd zgodności ADR z implementacją.

## Etap 8 — Komentarze przy kodzie
- **Cel:** opisać wyłącznie pułapki i wyjątki.
- **Pliki do zmiany:** `GastroSpot.Infrastructure/Services/EfOrderService.cs`.
- **Zadania:** krótkie komentarze dla nietypowych reguł finansowych/workflow.
- **Kryteria ukończenia:** brak komentarzy oczywistych, są tylko biznesowo krytyczne.
- **Ryzyka:** nadmierny komentarz zaszumiający kod.
- **Testy do wykonania:** code review + testy regresji.

## Etap 9 — Refaktoryzacja
- **Cel:** usunięcie rozproszonej logiki reguł i uproszczenie serwisu.
- **Pliki do zmiany:** `EfOrderService`, `Shared.Domain`.
- **Zadania:** centralizacja reguł biznesowych i utrzymanie kompatybilności.
- **Kryteria ukończenia:** pojedyncze źródło prawdy dla reguł zamówień.
- **Ryzyka:** niezamierzone zmiany kontraktu błędów.
- **Testy do wykonania:** pełny build + wszystkie testy automatyczne.

## Etap 10 — Weryfikacja końcowa
- **Cel:** potwierdzenie Definition of Done.
- **Pliki do zmiany:** `docs/REQUIREMENTS_COVERAGE_MATRIX.md` (aktualizacja pokrycia).
- **Zadania:** uruchomienie build/test, aktualizacja śladu wymagań.
- **Kryteria ukończenia:** build green, testy green, dokumentacja spójna.
- **Ryzyka:** rozjazd dokumentacji z kodem po kolejnych zmianach.
- **Testy do wykonania:** `dotnet build GastroSpot.Web/GastroSpot.Web.csproj`, `dotnet test`.

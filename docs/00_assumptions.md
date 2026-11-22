# 00 — Założenia robocze

## Kontekst

Analiza została wykonana na solution `GastroSpot.sln` (Web + Shared + Infrastructure + MAUI + testy Unit/E2E). Projekt działa jako **Blazor Server** bez osobnej warstwy REST API dla logiki biznesowej.

## Warstwy i mapowanie projektu

| Warstwa | Projekt / lokalizacja | Uwagi |
|---|---|---|
| UI | `GastroSpot.Web` | Komponenty Blazor (`Components/Pages/*`) |
| Application | `GastroSpot.Shared.Services` + `GastroSpot.Infrastructure.Services` | Brak osobnego projektu `Application`; serwisy pełnią tę rolę |
| Domain | `GastroSpot.Shared.Models` + `GastroSpot.Shared.Domain` | Encje + reguły domenowe |
| Infrastructure | `GastroSpot.Infrastructure` | EF Core, Identity, DbContext, seed |
| API | brak dedykowanego projektu API | Endpointy HTTP ograniczone głównie do `/health` |
| Tests | `tests/GastroSpot.Tests.Unit`, `tests/GastroSpot.Tests.Integration`, `tests/GastroSpot.Tests.E2E` | Unit + Integration + E2E |

## Założenia architektoniczne

1. W obecnym zakresie utrzymujemy architekturę warstwową bez wydzielania nowego projektu API.
2. Reguły biznesowe krytyczne (workflow statusu, spójność typu zamówienia, integralność kwoty) są egzekwowane po stronie serwera.
3. Nie usuwamy istniejącej logiki UI; walidacja domenowa ma być dodatkową warstwą bezpieczeństwa.
4. DTO/Request/Response pozostają brakujące jako osobna warstwa kontraktów — projekt nie ma osobnych endpointów API, więc obecnie dominują modele domenowe w UI.
5. Testy E2E pozostają bez zmian funkcjonalnych (wymagają uruchomionej aplikacji); regresja reguł biznesowych jest pokryta Unit + Integration.

## Zidentyfikowane luki (stan wejściowy)

1. Brak pełnej walidacji workflow statusów (`OrderStatus`) w serwisie EF.
2. Brak reguł spójności pól zależnych od typu zamówienia (Delivery/DineIn/TakeAway).
3. `TotalAmount` mogło być podatne na manipulację po stronie klienta.
4. Brak dedykowanego projektu IntegrationTests.
5. Brak formalnych ADR dla kluczowych decyzji walidacji i obsługi wyjątków.

## Status po wdrożeniu aktualnym

1. Reguły statusów, spójności typu zamówienia i integralności kwoty zostały przeniesione do `Shared.Domain` i egzekwowane w serwisie EF.
2. Dodano ochronę ceny pozycji: `UnitPrice` i `TotalPrice` są nadpisywane z aktualnego cennika `MenuItems` po stronie serwera.
3. Dodano projekt `tests/GastroSpot.Tests.Integration` dla testów przepływu EF + reguł domenowych.

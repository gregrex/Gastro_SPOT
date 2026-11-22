<!-- PORTFOLIO-AUDIT-START -->
# GASTRO_SPOT — pełny opis

Przegląd: 2026-11-15. Klasyfikacja: **aplikacja gastronomiczna**.

## Przeznaczenie i odbiorcy

GASTRO-SPOT — zarządzanie restauracjami w Blazor .NET 10 z SQLite/PostgreSQL; zakres z menu, obsługi lokalu i zamówień.

Odbiorcy: Klienci gastronomii, właściciele food trucków

## Stan i ocena

**52% — szacunek ukończenia zakresu docelowego, z niepewnością około ±15 punktów procentowych (dla koncepcji i archiwów ±25).**

Dawny opis foodtruck marketplace nie przesądza aktywnego zakresu zarządzania restauracją.

TargetFramework z manifestów: net10.0.

Ocena obejmuje drogę od obecnego materiału do wersji użytecznej dla odbiorcy końcowego. Obecność kodu, APK, modeli, deklaracji README lub dawnych raportów testowych nie oznacza odbioru produkcyjnego. W tym audycie nie uruchamiano aplikacji, instalatorów, treningów ani wdrożeń. Przegląd dotyczy struktury i wybranych materiałów, nie każdej linii kodu.

## Materiały stanowiące podstawę przeglądu

- [README.md](<README.md>)
- [docker_dev/README.md](<docker_dev/README.md>)
- [koniec/README.md](<koniec/README.md>)
- [koniec/STATUS.md](<koniec/STATUS.md>)
- [docker-compose.yml](<docker-compose.yml>)
- [Dockerfile](<Dockerfile>)
- [GastroSpot.sln](<GastroSpot.sln>)
- [docker_dev/Dockerfile](<docker_dev/Dockerfile>)
- [GastroSpot.Infrastructure/GastroSpot.Infrastructure.csproj](<GastroSpot.Infrastructure/GastroSpot.Infrastructure.csproj>)
- [docs/landing.html](<docs/landing.html>)
- [GastroSpot.Web/Program.cs](<GastroSpot.Web/Program.cs>)
- [GastroSpot.Infrastructure/Data/ApplicationDbContext.cs](<GastroSpot.Infrastructure/Data/ApplicationDbContext.cs>)
- [GastroSpot.Infrastructure/Data/ApplicationUser.cs](<GastroSpot.Infrastructure/Data/ApplicationUser.cs>)
- [GastroSpot.Infrastructure/Extensions/ServiceCollectionExtensions.cs](<GastroSpot.Infrastructure/Extensions/ServiceCollectionExtensions.cs>)

## Weryfikacja i granice dowodów

Znalezione przykładowe pliki związane z testami (nie potwierdza to ich wyniku):

- [tests/GastroSpot.Tests.E2E/GastroSpotTestBase.cs](<tests/GastroSpot.Tests.E2E/GastroSpotTestBase.cs>)
- [tests/GastroSpot.Tests.Integration/OrderWorkflowIntegrationTests.cs](<tests/GastroSpot.Tests.Integration/OrderWorkflowIntegrationTests.cs>)
- [tests/GastroSpot.Tests.E2E/Tests/AuthTests.cs](<tests/GastroSpot.Tests.E2E/Tests/AuthTests.cs>)

Plan dojścia do wydania: [plandokonczenia.md](plandokonczenia.md). Zasoby do potwierdzenia: [braki.md](braki.md).
<!-- PORTFOLIO-AUDIT-END -->

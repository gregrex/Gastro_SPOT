# ADR-0001 - Warstwowa architektura bez osobnego API

## Status

Accepted

## Kontekst

Projekt jest aplikacją Blazor Server, gdzie logika biznesowa jest konsumowana bezpośrednio przez komponenty UI przez serwisy. Nie ma potrzeby utrzymywania osobnego transportu HTTP dla operacji domenowych.

## Decyzja

Utrzymujemy architekturę warstwową:
- UI (`GastroSpot.Web`)
- Domain (`GastroSpot.Shared.Models` + `GastroSpot.Shared.Domain`)
- Application/Use-cases (`I*Service` + `Ef*Service`)
- Infrastructure (`GastroSpot.Infrastructure`)

Bez tworzenia nowego projektu Web API w tym etapie.

## Alternatywy

1. Wydzielenie ASP.NET Web API i przeniesienie całej logiki do endpointów.
2. Minimal API dla części operacji zamówień.

## Konsekwencje

**Plusy:** mniejsza złożoność wdrożenia, szybszy rozwój modułów UI.  
**Minusy:** brak kontraktów REST/DTO na granicy procesu.  
**Ryzyka:** przy rozwoju mobile/API-first może być potrzebna migracja do osobnej warstwy kontraktów.

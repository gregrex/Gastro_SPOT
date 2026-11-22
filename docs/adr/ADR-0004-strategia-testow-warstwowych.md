# ADR-0004 - Strategia testów warstwowych (Unit + Integration + E2E)

## Status

Accepted

## Kontekst

Projekt miał Unit i E2E, ale brakowało dedykowanego projektu IntegrationTests dla reguł domenowych wykonywanych na realnym EF Core.

## Decyzja

Utrzymujemy trzy poziomy testów:
- **UnitTests**: szybkie testy reguł i serwisów.
- **IntegrationTests**: przepływy z `ApplicationDbContext` (SQLite in-memory) i serwisami EF.
- **E2E**: scenariusze użytkownika przez UI (Playwright).

## Alternatywy

1. Tylko Unit + E2E.
2. Tylko E2E dla krytycznych reguł.
3. Integracja wyłącznie na PostgreSQL Testcontainers.

## Konsekwencje

**Plusy:** lepsze wykrywanie regresji między warstwami.  
**Minusy:** dłuższy czas pełnego pipeline.  
**Ryzyka:** różnice SQLite vs PostgreSQL dla części zapytań i ograniczeń.

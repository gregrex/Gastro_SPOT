# Architektura systemu — GASTRO-SPOT

> Ten dokument jest skróconym wejściem do architektury. Szczegółowy, aktualny opis znajduje się w `docs/01_ARCHITEKTURA_AKTUALNA.md`.

---

## Aktualny model rozwiązania

GASTRO-SPOT działa jako wielowarstwowe rozwiązanie .NET 10:

- `GastroSpot.Web` — aplikacja Blazor Server
- `GastroSpot.Infrastructure` — EF Core, Identity, migracje, serwisy EF
- `GastroSpot.Shared` — modele, interfejsy, komponenty bazowe
- `GastroSpot.MauiApp` — klient mobilny

Nie obowiązuje już stary opis oparty wyłącznie o mock/in-memory jako model docelowy. Aktualny runtime produkcyjny zakłada EF Core i persystencję danych.

---

## Przepływ wysokiego poziomu

```text
Przeglądarka / MAUI
        ↓
  Blazor Server UI
        ↓
  I*Service interfaces
        ↓
  Ef*Service implementations
        ↓
  ApplicationDbContext / EF Core
        ↓
 SQLite (dev/test) lub PostgreSQL (prod)
```

---

## Bezpieczeństwo architektoniczne

- auth oparty o ASP.NET Identity
- role: `Admin`, `Manager`, `Staff`
- ownership w serwisach:
  - `Admin` → pełny dostęp
  - `Manager` → własne restauracje/menu/zamówienia
  - `Staff` → własne zamówienia

---

## Dokumenty powiązane

- `docs/01_ARCHITEKTURA_AKTUALNA.md`
- `docs/05_STANDARDY_WALIDACJI.md`
- `docs/07_HARDENING_BAZY_I_KONFIGURACJI.md`
- `docs/08_PIPELINE_I_DEPLOY.md`

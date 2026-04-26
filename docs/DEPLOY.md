# Wdrożenie — GASTRO-SPOT

> Aktualny opis procesu wdrożenia i pipeline znajduje się w `docs/08_PIPELINE_I_DEPLOY.md`. Ten plik zostaje jako skrócony przewodnik operacyjny.

---

## Wspierane tryby

1. **Docker Compose** — rekomendowany
2. **Publish + dotnet** — środowiska bez Docker

---

## Minimalne kroki wdrożenia

### Docker

```powershell
copy .env.example .env
docker compose up -d --build
```

### Bez Docker

```powershell
dotnet publish GastroSpot.Web\GastroSpot.Web.csproj -c Release -o .\publish
dotnet .\publish\GastroSpot.Web.dll
```

---

## Warunki poprawnego wdrożenia

- `ASPNETCORE_ENVIRONMENT=Production`
- bezpieczne `Seed__AdminPassword`
- poprawny connection string dla PostgreSQL
- działający `/health`
- smoke tests po wdrożeniu

---

## Ważne

Ten dokument nie opisuje już rozwiązania jako systemu wyłącznie mock/in-memory. Aktualny system używa EF Core, migracji i rzeczywistej persystencji danych.

---

## Dokumenty powiązane

- `docs/07_HARDENING_BAZY_I_KONFIGURACJI.md`
- `docs/08_PIPELINE_I_DEPLOY.md`
- `docs/10_RELEASE_READINESS_CHECKLIST.md`

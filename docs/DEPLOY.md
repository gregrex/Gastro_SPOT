# Wdrożenie — GASTRO-SPOT

> Aktualny opis procesu wdrożenia i pipeline znajduje się w `README_DEPLOY.md` oraz `docs/08_PIPELINE_I_DEPLOY.md`. Ten plik jest skróconym przewodnikiem operacyjnym.

---

## Wspierane tryby

1. **Docker Compose + Caddy** — rekomendowany dla produkcji
2. **Publish + dotnet** — środowiska bez Docker

---

## Minimalne kroki wdrożenia

### Docker

```powershell
copy .env.example .env
# ustaw bezpieczne hasla i connection string w .env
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
- bezpieczne `Seed__AdminPassword` lub `SEED_ADMIN_PASSWORD`
- poprawny connection string dla PostgreSQL
- działający `/health`
- smoke tests po wdrożeniu

## Checklist operacyjny

1. Skopiuj `.env.production.example` do `.env` na serwerze i ustaw silne hasła oraz zatwierdzone kontakty prawne.
2. Ustaw `DOMAIN`, `POSTGRES_PASSWORD` i `SEED_ADMIN_PASSWORD`.
3. Uruchom `./deploy-first.sh` albo `docker compose -f docker-compose.production.yml up -d --build` po przygotowaniu sieci `caddy_proxy`.
4. Zweryfikuj `https://twoja-domena/health` i uruchom `./smoke-test.sh twoja-domena`.
5. Przed aktualizacją wykonaj `./backup.sh`; w razie awarii użyj `restore.sh` i rollbacku do poprzedniego commita.

---

## Ważne

Ten dokument nie opisuje już rozwiązania jako systemu wyłącznie mock/in-memory. Aktualny system używa EF Core, migracji i rzeczywistej persystencji danych.

---

## Dokumenty powiązane

- `docs/07_HARDENING_BAZY_I_KONFIGURACJI.md`
- `docs/08_PIPELINE_I_DEPLOY.md`
- `docs/10_RELEASE_READINESS_CHECKLIST.md`

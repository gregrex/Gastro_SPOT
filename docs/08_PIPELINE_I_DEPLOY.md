# Pipeline i deploy — GASTRO-SPOT

---

## 1. Pipeline referencyjny

Docelowa kolejność:

1. restore
2. build
3. unit tests
4. smoke / E2E
5. publish
6. docker build / deploy
7. smoke po wdrożeniu

---

## 2. Stan aktualny

- build solution przechodzi
- testy są uruchamialne przez `tools\verify.ps1` (unit, integration, opcjonalnie E2E)
- E2E działają w środowisku `Testing`
- `/health` jest gotowy do smoke i monitoringu
- `backup.sh`, `restore.sh` oraz automatyczny rollback w `deploy-update.sh` są przygotowane i zweryfikowane na izolowanym stagingu VPS; produkcyjny target nadal wymaga zatwierdzonych sekretów i clean commita
- `monitor.sh` i `OPERATIONS_RUNBOOK.md` dostarczają kontroli health, dysku, świeżości backupu, metryk textfile oraz opcjonalnego webhook alertu

---

## 3. Lokalne komendy operacyjne

```powershell
dotnet build GastroSpot.sln -c Release
powershell -ExecutionPolicy Bypass -File .\tools\verify.ps1
dotnet publish GastroSpot.Web\GastroSpot.Web.csproj -c Release -o .\publish
docker compose up -d --build
```

---

## 4. Zasady dla E2E

- aplikacja testowa musi startować w `ASPNETCORE_ENVIRONMENT=Testing`
- pełny runner publikuje świeżą wersję aplikacji przed startem
- health check runnera idzie po `127.0.0.1`, nie po potencjalnie niejednoznacznym `localhost`

---

## 5. Deploy

### Docker

- reverse proxy: Caddy
- aplikacja web
- PostgreSQL

### Po wdrożeniu

- sprawdzić `/health`
- uruchomić smoke tests
- potwierdzić logowanie admina
- sprawdzić logi startu migracji

---

## 6. Artefakty jakości

- `artifacts\` — logi i artefakty E2E
- `publish\` — wynik publikacji web

---

## 7. Powiązane dokumenty

- `docs/DEPLOY.md`
- `docs/ENV_REFERENCE.md`
- `docs/10_RELEASE_READINESS_CHECKLIST.md`

# Przewodnik QA — GASTRO-SPOT

> Aktualna strategia testów jest utrzymywana w `docs/06_STRATEGIA_TESTOW.md`. Ten plik pozostaje jako skrót dla QA/manual checks.

---

## Aktualny stan

- unit: **263 passed**
- pełne E2E: **72 passed**
- smoke E2E: **10 passed**

---

## Komendy referencyjne

```powershell
dotnet build GastroSpot.sln -c Release
dotnet test tests\GastroSpot.Tests.Unit\ -c Release --no-restore
dotnet test tests\GastroSpot.Tests.E2E\ -c Release --no-build --filter TestCategory=Smoke
powershell -ExecutionPolicy Bypass -File .\scripts\test_all.ps1
```

---

## Zakres manual smoke

1. Logowanie admina
2. Dashboard
3. Lista restauracji
4. Lista menu
5. Lista zamówień
6. Raporty
7. `/health`

---

## Artefakty

- `artifacts\` — logi i artefakty testów E2E
- `scripts\test_all.ps1` — oficjalny lokalny runner QA

---

## Dokumenty powiązane

- `docs/06_STRATEGIA_TESTOW.md`
- `docs/10_RELEASE_READINESS_CHECKLIST.md`

# Strategia testów — GASTRO-SPOT

---

## 1. Cel

Testy mają chronić:

- logikę biznesową
- bezpieczeństwo dostępu
- walidację danych
- główne przepływy użytkownika
- operacyjność po wdrożeniu

---

## 2. Warstwy testów

| Warstwa | Narzędzie | Cel |
|---|---|---|
| Unit | xUnit | logika modeli i serwisów |
| E2E | Playwright + NUnit | scenariusze użytkownika i routing |
| Smoke | Playwright filter `TestCategory=Smoke` | szybka weryfikacja po zmianie/deploy |

---

## 3. Zakres obowiązkowy

### Unit

- serwisy EF
- walidacja modeli
- ownership / authorization
- helpery biznesowe

### E2E

- logowanie i wylogowanie
- dashboard i nawigacja
- restauracje
- menu
- zamówienia
- raporty

---

## 4. Aktualny stan jakości

- unit: **263 passed**
- pełne E2E: **72 passed**
- smoke E2E: **10 passed**

---

## 5. Komendy referencyjne

```powershell
dotnet build GastroSpot.sln -c Release
dotnet test tests\GastroSpot.Tests.Unit\ -c Release --no-restore
dotnet test tests\GastroSpot.Tests.E2E\ -c Release --no-build --filter TestCategory=Smoke
powershell -ExecutionPolicy Bypass -File .\scripts\test_all.ps1
```

---

## 6. Zasady dodawania testów

- każda istotna poprawka bezpieczeństwa powinna mieć regresję
- każda nowa reguła walidacji powinna mieć test pozytywny i negatywny
- przy zmianach w UI preferować smoke lub pełne E2E dla krytycznych ścieżek
- przy ownership i rolach testować także scenariusze odmowy dostępu

---

## 7. Artefakty i diagnostyka

- logi i artefakty E2E trafiają do `artifacts\`
- trace i video są podstawowym źródłem diagnostyki problemów UI
- `scripts\test_all.ps1` jest referencyjnym runnerem lokalnym

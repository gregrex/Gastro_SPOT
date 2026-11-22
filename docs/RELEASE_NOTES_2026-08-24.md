# GASTRO-SPOT — release notes 2026-08-24

## Status

`PARTIAL / NIE PRODUCTION READY`

Ten snapshot jest zweryfikowany lokalnie i na izolowanym stagingu, ale nie jest jeszcze publikacją produkcyjną.

## Zawartość wydania

- centralna konfiguracja prawna i publiczne strony prawne;
- centrum prywatności z rejestrem żądań, statusami, terminem 30 dni i historią;
- eksport danych, anonimizacja żądań przy usunięciu konta oraz konfigurowalna retencja;
- wersjonowany rejestr akceptacji Regulaminu i Polityki prywatności podczas rejestracji;
- poprawki bezpieczeństwa, autoryzacji, rate limitingu i audytu operacji;
- paginacja serwisów i endpointów API;
- raporty CSV/Excel/PDF;
- lokalizacja PL/EN, landing one-page, SEO i dokumentacja;
- PostgreSQL-compatible migrations i produkcyjny Docker Compose;
- Caddy fragment, split env templates, backup/restore/rollback;
- `/health` i `/api/health`;
- `monitor.sh` z metrykami i alertami;
- testy jednostkowe, integracyjne i Playwright E2E.

## Dowody weryfikacji

| Obszar | Dowód | Wynik |
|---|---|---|
| Build | `tools/verify.ps1 -SkipE2E` | OK |
| Unit | 284 testy | OK |
| Integration | 5 testów | OK |
| E2E | pełna bramka Playwright po dodaniu centrum prywatności i stron prawnych | 76/76 |
| Local Docker | świeża baza PostgreSQL, health, landing | OK |
| VPS staging | izolowany projekt na localhost portach 58103/58104 | OK |
| Backup/restore | backup i odtworzenie świeżego wolumenu | OK |
| Rollback | celowy błąd obrazu, automatyczny powrót do poprzedniego commita | OK |
| Monitoring | health, backup age, dysk, metryki | OK; alert dyskowy aktywny przy 89% |

## Otwarte bramki

Przed produkcją należy jeszcze:

1. uzyskać urzędowy odpis KRS i zatwierdzić rolę GBCOM;
2. zatwierdzić kontakty obsługi i reklamacji oraz finalne teksty prawne;
3. wygenerować i przekazać sekrety produkcyjne poza repozytorium;
4. wykonać clean commit, pipeline CI i oznaczony artefakt/tag;
5. podłączyć zatwierdzony monitoring/webhook i rozwiązać alert wysokiego zużycia dysku na VPS;
6. wykonać publiczny smoke test po dodaniu fragmentu do wspólnego Caddy.

Reklamy, płatności i AI Relay pozostają wyłączone, ponieważ nie są częścią obecnego produktu i nie mają wymaganych konfiguracji dostawców.

# Rejestr dostawców i polityka retencji

## Rejestr dostawców (`DataProcessorRegistry`)

| Dostawca / usługa | Rola | Kategorie danych | Lokalizacja / transfer | Status |
|---|---|---|---|---|
| VPS OVH / infrastruktura | hosting — kwalifikacja wymaga umowy | dane kont i dane tenantów | do potwierdzenia w umowie i regionie | `BRAK DANYCH` |
| PostgreSQL | baza danych aplikacji | konta, dane operacyjne | na VPS; potwierdzić backupy | `WARUNKOWO` |
| SMTP OVH (`ssl0.ovh.net`) | dostawca poczty, tylko po aktywacji | adres odbiorcy, treść wiadomości | do potwierdzenia | `NIEAKTYWNY` |
| Caddy / Docker | komponenty infrastruktury | techniczne metadane żądań | na VPS | `DOTYCZY` |
| Google/AdSense/AdMob/Analytics | brak aktywnej integracji | — | — | `NIE DOTYCZY` |

Przed produkcją trzeba uzupełnić datę weryfikacji, politykę dostawcy, umowę powierzenia, retencję i podstawę transferu dla każdej aktywnej usługi. Sekrety nie mogą trafić do repozytorium.

## Retencja (`DataRetentionPolicy`)

| Kategoria | Reguła do zatwierdzenia | Działanie techniczne |
|---|---|---|
| Sesje/cookies | do wygaśnięcia sesji, maksymalnie zgodnie z konfiguracją Identity | cookie HttpOnly/SameSite; brak cookie marketingowych |
| Konto aktywne | przez czas korzystania z usługi | Identity; usunięcie wymaga procesu administratora tenantowego |
| Konto zamknięte | okres do ustalenia z obowiązkami prawnymi i roszczeniami | anonimizacja/usunięcie po zatwierdzeniu polityki |
| Zamówienia i dane operacyjne | okres biznesowy/księgowy do ustalenia | retencja tenantowa; nie usuwać automatycznie bez decyzji |
| Logi bezpieczeństwa | ograniczony okres do ustalenia | Serilog rolling, maks. 7 plików lokalnie; potwierdzić produkcyjny retencjon |
| Backupy | 7 dni w skrypcie backupu, do potwierdzenia | szyfrowanie/ACL po stronie serwera, chmod 600 |
| Zgody i wersje dokumentów | przez okres wymagany do wykazania rozliczalności | rejestr `DocumentAcceptanceRecords`; retencję produkcyjną trzeba zatwierdzić |

Automatyczne usuwanie danych osobowych poza sesjami i backupami nie jest jeszcze aktywne, dlatego ten punkt pozostaje jawnie otwartym zadaniem przed pełnym wdrożeniem prawnym.

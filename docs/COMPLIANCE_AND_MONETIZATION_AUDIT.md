# Audyt płatności, reklam, CMP i zgodności

**Data audytu:** 24 sierpnia 2026 r.  
**Zakres:** GASTRO-SPOT Web, .NET MAUI, Shared i Infrastructure

## Ustalenia z audytu

GASTRO-SPOT jest panelem B2B do obsługi restauracji. Aktualne funkcje obejmują konta i role, restauracje, menu, zamówienia, raporty i preferencje użytkownika. W kodzie i konfiguracji nie ma modelu Premium/Pro, katalogu produktów, checkoutu, subskrypcji, entitlementów ani płatnego dostępu.

| Obszar | Decyzja | Dowód / konsekwencja |
|---|---|---|
| Płatności Web | Nie wdrażać w bieżącym zakresie | Brak produktu płatnego, cennika i procesu sprzedaży; brak bezpiecznego powodu do dodawania operatora |
| Google Play Billing / App Store | Nie wdrażać | Aplikacja MAUI nie udostępnia zakupów cyfrowych ani funkcji Premium |
| AdSense Web | Wyłączone / nie wdrażać | Panel operacyjny nie ma naturalnych placementów reklamowych; reklamy mogłyby ujawniać dane kontekstowe i pogarszać UX |
| AdMob Mobile | Wyłączone / nie wdrażać | Brak uzasadnionego punktu reklamowego i brak produkcyjnych App ID/Ad Unit ID; identyfikator wydawcy nie jest takim ID |
| CMP / TCF | Brak skryptów reklamowych, więc brak aktywnego CMP | Nie są ładowane AdSense, AdMob, analityka reklamowa ani trackery; nie zapisujemy `consent=true` jako substytutu CMP |
| AI Relay / lokalne video | Poza zakresem | Repozytorium nie zawiera AI Relay ani kontraktów `/api/v1/jobs`; nie dodano obcego systemu |

## Warunki zmiany decyzji

Przed uruchomieniem płatności trzeba zdefiniować produkt, cenę, podatki, model dostępu i centralny backendowy model entitlementów. Przed reklamami trzeba zdefiniować placementy, zasady wykluczeń, tryb testowy, konfigurację Google i certyfikowany CMP dla właściwej domeny. Żaden identyfikator produkcyjny nie może być wyliczany z `pub-8606963515245446`.

Po spełnieniu tych warunków należy osobno wdrożyć i przetestować natywne UMP dla Androida/iOS oraz webowy CMP przed załadowaniem skryptów Google. Do czasu spełnienia warunków aplikacja pozostaje bez reklam i bez sprzedaży, co jest stanem zgodnym z faktyczną funkcjonalnością.

Szczegółowe raporty:

- [audyt płatności](payments/01-payment-audit.md) i [raport płatności](payments/99-implementation-report.md),
- [audyt reklam](advertising/01-advertising-audit.md) i [raport reklam](advertising/99-implementation-report.md),
- [audyt AI Relay](video/01-existing-architecture.md) i [raport AI Relay](video/99-progress-report.md),
- [karta systemu AI](legal/AI_SYSTEM_CARD.md) oraz [szkic DPIA](legal/DPIA-DRAFT.md).

## Zgodność prawna wdrożona w projekcie

Dodano publiczne strony:

- `/privacy` — polityka prywatności,
- `/terms` — regulamin,
- `/cookies` — informacje o cookies.

Dokumenty są oznaczone jako robocze i nie deklarują nieistniejących płatności, reklam ani trackerów. Przed produkcją wymagają zatwierdzenia przez administratora oraz weryfikacji urzędowego odpisu KRS. Aktualne dane identyfikacyjne przekazane do audytu: GBCOM Sp. z o.o., KRS 0000238955, NIP 7792261894, REGON 300069407, ul. Pogorzelska 2/8, 60-162 Poznań.

## Weryfikacja

Wykonano wyszukiwanie całego repozytorium pod kątem `Premium`, `subscription`, `payment`, `checkout`, `billing`, `AdMob`, `AdSense`, `consent` i `TCF`. Wynik: brak aktywnych integracji monetyzacyjnych i reklamowych. Build Web przechodzi; testy: 284 unit, 5 integration, 76/76 E2E.

Formalne opublikowanie dokumentów prawnych wymaga zatwierdzenia treści przez administratora i — gdy zakres usługi tego wymaga — profesjonalnego prawnika.

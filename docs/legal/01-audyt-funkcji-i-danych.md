# Audyt funkcji i danych — GASTRO-SPOT

Data audytu: 24 sierpnia 2026 r.  
Status: techniczny audyt repozytorium; kwalifikacje prawne wymagają zatwierdzenia.

## Model usługi

GASTRO-SPOT jest panelem B2B dla operatorów restauracji. Kod zawiera moduły kont i ról, restauracji, menu, zamówień, raportów oraz preferencji. Nie znaleziono katalogu planów, checkoutu, płatności, reklam ani publikowania treści przez użytkowników.

Rola GBCOM, administrator danych dla danych organizacji oraz ewentualny model procesora wymagają decyzji biznesowo-prawnej dla konkretnego wdrożenia tenantowego. Konfiguracja produkcyjna domyślnie oznacza tę kwestię jako `WYMAGA_DECYZJI_PRAWNEJ`.

## Zidentyfikowane operacje

| Obszar | Stan faktyczny | Dane / mechanizm |
|---|---|---|
| Dostęp bez konta | Landing, strony prawne i health są publiczne | brak danych konta |
| Konto | Logowanie Identity; rejestracja jest flagowana i domyślnie wyłączona w produkcji | e-mail, nazwa użytkownika, role, hash hasła, sesja cookie |
| Moduły biznesowe | Restauracje, menu, zamówienia i raporty | dane wprowadzane przez uprawnionych użytkowników |
| Kontakt/newsletter | brak formularza kontaktowego i newslettera | nie dotyczy |
| E-mail/SMS/push | brak aktywnej wysyłki w Web; szablon konfiguracji SMTP istnieje, ale `MAIL_ENABLED=false` | nie aktywować bez sekretu, testu wysyłki i rejestru dostawców |
| Płatności/subskrypcje | brak | nie dotyczy w obecnym zakresie |
| Reklamy/CMP | brak AdSense, AdMob, trackerów i skryptów marketingowych | tylko cookies niezbędne do sesji/Blazor/anty-CSRF |
| Analityka/profilowanie | brak zewnętrznej analityki i profilowania | logi aplikacyjne wymagają ograniczonej retencji |
| AI/media | brak funkcji AI, generowania treści, kamery, mikrofonu i galerii | prompt AI Relay pozostaje poza zakresem repozytorium |
| Treści użytkownika | brak publicznych komentarzy, ocen i hostingu treści | dane operacyjne tenantów nie są UGC platformowym |
| Dostawcy | hosting/VPS, Docker, PostgreSQL i SMTP tylko gdy skonfigurowane | do uzupełnienia w rejestrze procesorów |

## Automatyczny zakres wyszukiwania

Wykonano wyszukiwanie repozytorium pod kątem płatności, reklam, trackerów, CMP/TCF, zewnętrznych domen, cookies, local storage, secure storage, SQLite/PostgreSQL, tokenów, IP, telemetryki, eksportu i usuwania kont. Wyniki wraz z decyzjami są utrzymywane w `docs/COMPLIANCE_AND_MONETIZATION_AUDIT.md` oraz `docs/legal/02-macierz-zastosowania-prawa.md`.

## Blokery publikacji

Produkcja jest blokowana przez `LegalComplianceSettings`, dopóki nie zostaną uzupełnione wymagane dane kontaktowe i nie zostanie zatwierdzona rola GBCOM. Puste wartości są intencjonalne — nie wolno zastępować ich fikcyjnym telefonem, adresem reklamacji ani kontaktem DSA.

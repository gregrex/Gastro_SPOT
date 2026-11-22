# Raport końcowy — GASTRO-SPOT

**Data audytu:** 25 sierpnia 2026 r.

## Wynik

Kod aplikacji i lokalna dokumentacja zostały uzupełnione. Wykonano izolowane wdrożenie stagingowe na VPS. Publikacji produkcyjnej nie wykonano, ponieważ wymagane dane prawne i sekrety produkcyjne nie są zatwierdzone.

## Weryfikacja

- Web build Debug: 0 ostrzeżeń, 0 błędów;
- pełny build rozwiązania Release (Web, Shared, Infrastructure, MAUI i testy): 0 ostrzeżeń, 0 błędów;
- testy jednostkowe: 284/284;
- testy integracyjne: 5/5;
- lokalna bramka `tools/verify.ps1 -UsePublish`: 284/284 testów jednostkowych, 5/5 integracyjnych i 76/76 E2E;
- publiczny staging E2E po ostatnim redeployu: 7/7 wybranych scenariuszy krytycznych oraz 1/1 publicznych stron prawnych (logowanie, nawigacja, szczegóły zamówienia, menu restauracji, raporty, menu globalne, centrum prywatności, strony prawne);
- paginacja serwisowa: `PagedResult<T>` w mock/EF/API oraz gridach restauracji, menu i zamówień;
- eksport raportu PDF: zakończony i objęty testem;
- usunięcie konta: dostępne w ustawieniach, z potwierdzeniem i wylogowaniem;
- centrum prywatności, eksport danych oraz wersjonowany rejestr akceptacji dokumentów;
- retencja automatyczna zakończonych żądań i wygasłych akceptacji, z testem jednostkowym;
- składnia skryptów deploymentu Bash: poprawna;
- konfiguracja Docker Compose: poprawna;
- obraz produkcyjny `gastro_spot-web`: zbudowany lokalnie przez Docker;
- izolowany lokalny smoke Docker: PostgreSQL healthy, `/health` Web 200 i landing 200; kontenery oraz testowy wolumen usunięte po teście;
- migracje PostgreSQL: snapshot providera i typy seedów zweryfikowane na świeżej bazie;
- staging VPS `/opt/apps/gastrospot-staging-20260824`: świeży obraz, PostgreSQL, landing, `/health` i `/api/health` zweryfikowane przez SSH; usługi są izolowane na localhostowych portach 58103/58104;
- po ostatnim redeployu publiczne `/health`, `/api/health`, `/` i `/app/login` zwróciły HTTP 200; logi nie zawierały błędów aplikacji, pozostało techniczne ostrzeżenie o HTTPS redirect przy bezpośrednim probe wewnętrznego portu HTTP;
- po konfiguracji forwarded headers staging generuje canonical HTTPS `https://…/app/login` oraz `<base href="/app/">`; ponowny test E2E logowania i pełnej nawigacji przeszedł 2/2, a logi nie zawierają ostrzeżenia o nieustalonym porcie HTTPS;
- aktualny staging po forwarded headers nie emituje ostrzeżeń o HTTPS redirect ani o nieustalonym porcie; wcześniejsza wzmianka o probe dotyczyła stanu sprzed tej konfiguracji;
- backup i restore stagingu wykonane rzeczywiście: backup utworzony, wolumen bazy odtworzony od zera, następnie restore zakończony poprawnie i health wrócił do `Healthy`;
- rollback stagingu wykonany rzeczywiście: celowy błąd obrazu wywołał automatyczny powrót do poprzedniego commita (`b114dc6c9f1e98ac7bf39c3b4536317e8d6676ae`) i ponowny zdrowy start;
- szablony środowiskowe rozdzielone dla backendu, web, landing i MAUI;
- `restore.sh` wymaga jawnego potwierdzenia destrukcyjnego restore, a `deploy-update.sh` wykonuje automatyczny rollback po błędzie; skrypty obsługują opcjonalny Compose override dla izolowanych środowisk;
- Compose przekazuje kontakty prawne z `.env`, a skrypty deploymentu zatrzymują się przed startem przy wartościach pustych/przykładowych;
- produkcyjny gate prawny: aktywny i odrzuca brakujące kontakty;
- pełny test E2E przeszedł po rozdzieleniu migracji PostgreSQL od lokalnego fallbacku SQLite.

## Otwarte decyzje

- finalne dane kontaktowe i zatwierdzenie dokumentów prawnych;
- publikacja commita/snapshotu na zdalnym repozytorium;
- sekrety produkcyjne i wykonanie wdrożenia produkcyjnego;
- rotacja ujawnionego wcześniej hasła VPS; w `Dane serwera.txt` pozostawiono wyłącznie wartości nierozstrzygające;
- ewentualne przyszłe uruchomienie płatności, reklam lub AI Relay.

## Rzeczywiste blokery

- brak zatwierdzonego adresu obsługi klienta i reklamacji;
- nierozstrzygnięta rola GBCOM w modelu administrator/procesor;
- brak zatwierdzonych sekretów produkcyjnych i konieczność ich rotacji;

## Grafiki i treści

Landing wykorzystuje lekki CSS/HTML, bez niezweryfikowanych zdjęć stockowych. Brakujące materiały zostały opisane wraz z formatem, stylem, promptem, ALT-em i kryterium akceptacji w [content-guidelines.md](content-guidelines.md).

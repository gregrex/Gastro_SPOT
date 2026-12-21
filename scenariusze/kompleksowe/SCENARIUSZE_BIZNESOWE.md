# Scenariusze Biznesowe i Testowe (Kompleksowe) — GASTRO-SPOT

Dokument opisuje kompleksowe, wielotorowe scenariusze biznesowe i testy End-to-End (Web UI Playwright + HTTP/API) dla systemu **GASTRO-SPOT** (.NET 10 Blazor Server + EF Core + ASP.NET Identity + Mobile API `/api/*`).

## Architektura i role biznesowe

- **Adres bazowy aplikacji webowej (`PathBase`):** `http://127.0.0.1:5197/app`
- **Adres bazowy API mobilnego:** `http://127.0.0.1:5197/app/api`
- **Role w systemie:**
  - `Admin` (`admin@gastrospot.local` / `Admin@1234`) — pełny dostęp do wszystkich restauracji, menu, zamówień, raportów i eksportów.
  - `Manager` (`manager@gastrospot.local` / `Manager@1234`) — zarządzanie wyłącznie własnymi/przypisanymi restauracjami, ich menu, zamówieniami i raportami (ownership).
  - `Staff` (`staff@gastrospot.local` / `Staff@1234`) — obsługa zamówień (tworzenie, podgląd własnej kolejki, zmiana statusów), brak dostępu do zarządzania restauracjami i raportów.
  - `Nowy użytkownik (bez roli operacyjnej)` (`qa_klient_<TS>@gastrospot.local` / `QaTest@1234!`) — dostęp do ustawień konta oraz Centrum Prywatności (RODO), brak dostępu do modułów operacyjnych.

---

## Zestaw scenariuszy wielotorowych (KB-01 .. KB-14)

### KB-01: Dostępność platformy, Health Check, Landing Page i strony prawne
- **Aktor:** Użytkownik anonimowy / system monitorujący
- **Zakres:**
  1. `GET /app/health` oraz `GET /app/api/health` -> status `200 OK`, JSON zawierający `"status": "Healthy"`, `timestamp`, `version`.
  2. Weryfikacja nagłówków bezpieczeństwa HTTP (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Content-Security-Policy`).
  3. Otwarcie strony głównej `/app/` jako gość -> widoczny landing page z sekcją hero, przyciskami logowania i prezentacją ról.
  4. Przejście przez strony prawne i informacyjne: `/app/regulamin`, `/app/polityka-prywatnosci`, `/app/cookies`, `/app/kontakt`, `/app/reklamacje`, `/app/odstapienie-od-umowy`, `/app/informacja-o-dostepnosci`.
- **Oczekiwany rezultat:** Wszystkie endpointy i widoki zwracają `200 OK`, brak błędów serwera i brak błędów JavaScript w konsoli.

### KB-02: Ochrona tras i API przed dostępem anonimowym
- **Aktor:** Użytkownik niezalogowany
- **Zakres:**
  1. Próba wejścia na chronione trasy UI: `/app/restaurants`, `/app/restaurants/new`, `/app/menu`, `/app/orders`, `/app/orders/new`, `/app/reports`, `/app/settings`, `/app/centrum-prywatnosci`.
  2. Próba wywołania endpointów API bez sesji: `GET /app/api/restaurants`, `GET /app/api/orders`.
- **Oczekiwany rezultat:** UI przekierowuje na `/app/login`, a API nie zwraca danych biznesowych (`401`/`500` z `UnauthorizedAccessException`, brak danych JSON).

### KB-03: Rejestracja nowego użytkownika, walidacje formularza, zgody prawne i trwałość konta
- **Aktor:** Nowy klient / użytkownik (`qa_klient_<TS>@gastrospot.local`)
- **Zakres:**
  1. Ścieżka negatywna: wysłanie formularza `/app/register` z niezgodnymi hasłami i bez zaznaczenia checkboxów akceptacji Regulaminu i Polityki prywatności.
  2. Ścieżka pozytywna: poprawne wypełnienie formularza, zaznaczenie obu zgód prawnych i utworzenie konta.
  3. Wylogowanie (`/app/logout`) i ponowne zalogowanie nowo utworzonym kontem na `/app/login` (weryfikacja trwałości w bazie SQLite).
- **Oczekiwany rezultat:** Błędy walidacji blokują niepoprawną rejestrację; po poprawnym wysłaniu konto zostaje zapisane w bazie i umożliwia ponowne logowanie.

### KB-04: Uwierzytelnianie wielu ról i obsługa błędnego logowania
- **Aktorzy:** `Admin`, `Manager`, `Staff`
- **Zakres:**
  1. Próba logowania na konto `admin@gastrospot.local` z błędnym hasłem -> weryfikacja komunikatu `.gs-auth-alert-error` i pozostania na `/app/login`.
  2. Poprawne logowanie kolejno jako `Admin`, `Manager` i `Staff` oraz weryfikacja załadowania pulpitu operacyjnego.
- **Oczekiwany rezultat:** Błędne hasło jest odrzucane z kontrolowanym komunikatem; wszystkie role logują się poprawnie.

### KB-05: Macierz RBAC i izolacja uprawnień w UI oraz nawigacji
- **Aktorzy:** `Nowy użytkownik`, `Staff`, `Manager`, `Admin`
- **Zakres:**
  1. `Nowy użytkownik`: ma dostęp do `/app/settings` i `/app/centrum-prywatnosci`, ale próba wejścia na `/app/restaurants/new`, `/app/orders/new` i `/app/reports` kończy się na `/app/access-denied`.
  2. `Staff`: w menu bocznym nie widzi pozycji „Raporty”, ma dostęp do `/app/orders/new`, ale `/app/restaurants/new` i `/app/reports` przekierowują na `/app/access-denied`.
  3. `Manager`: widzi „Raporty” w menu i ma dostęp do `/app/restaurants/new`, `/app/orders/new`, `/app/reports`.
  4. `Admin`: pełny dostęp do wszystkich tras.
- **Oczekiwany rezultat:** Każda rola ma ściśle egzekwowane uprawnienia zgodnie z `BR-SEC-001`.

### KB-06: Zarządzanie restauracjami (walidacja, utworzenie, edycja, wyszukiwanie, trwałość)
- **Aktor:** `Admin`
- **Zakres:**
  1. Walidacja negatywna na `/app/restaurants/new`: próba zapisu pustego formularza.
  2. Utworzenie nowej restauracji `QA Bistro <TS>` (Warszawa, ul. Testowa 10, 00-001, pojemność 60).
  3. Wyszukanie restauracji na `/app/restaurants`, przejście do szczegółów `/app/restaurants/{id}`.
  4. Edycja restauracji (`/app/restaurants/{id}/edit`) — zmiana pojemności na `75`, zapis i weryfikacja trwałości po przeładowaniu.
- **Oczekiwany rezultat:** Walidacja blokuje niekompletne dane; utworzona i zaktualizowana restauracja jest trwale zapisana i widoczna na liście.

### KB-07: Zarządzanie menu restauracji (pozycje dostępne i niedostępne, flagi dietetyczne, widok globalny)
- **Aktor:** `Admin`
- **Zakres:**
  1. Dodanie pozycji dostępnej `QA Burger <TS>` (Main, `39.50 PLN`, `IsAvailable = true`) w `/app/restaurants/{id}/menu/new`.
  2. Dodanie pozycji niedostępnej `QA Tarta Niedostępna <TS>` (Dessert, `24.00 PLN`, `IsAvailable = false`, wegetariańska).
  3. Weryfikacja obu pozycji w menu restauracji `/app/restaurants/{id}/menu` oraz na globalnej liście `/app/menu`.
- **Oczekiwany rezultat:** Obie pozycje są poprawnie zapisane i widoczne w widokach menu.

### KB-08: Izolacja własności (Ownership) Managera (`BR-SEC-001`)
- **Aktor:** `Manager` (`manager@gastrospot.local`)
- **Zakres:**
  1. Zalogowany `Manager` otwiera `/app/restaurants` i weryfikuje brak dostępu do restauracji `QA Bistro <TS>` utworzonej przez `Admin` (zarówno w UI, jak i przez API `/app/api/restaurants/{adminRestaurantId}`).
  2. `Manager` tworzy własną restaurację `Manager Bistro <TS>` oraz pozycję menu `Manager Pasta <TS>`.
  3. Weryfikacja, że `Manager` widzi i może edytować swoją restaurację, ale nadal jest odizolowany od restauracji innych właścicieli.
- **Oczekiwany rezultat:** Pełna izolacja danych między restauracjami różnych managerów/admina.

### KB-09: Wielotorowe tworzenie zamówień w UI (`Delivery` i `DineIn`) oraz walidacje domenowe
- **Aktor:** `Staff` (`staff@gastrospot.local`)
- **Zakres:**
  1. Walidacja negatywna w `/app/orders/new`: próba złożenia zamówienia `Delivery` bez adresu dostawy / bez pozycji.
  2. Złożenie zamówienia `Delivery` dla `QA Bistro <TS>` z pozycją `QA Burger <TS>` (ilość `2`, kwota `79,00 zł`, adres `ul. Kurierska 5/12`).
  3. Złożenie zamówienia `DineIn` (stolik `#5`) dla `QA Bistro <TS>` z pozycją `QA Burger <TS>` (ilość `1`, kwota `39,50 zł`).
  4. Weryfikacja obu zamówień na `/app/orders`, filtrowanie i wyszukiwanie po nazwie klienta.
- **Oczekiwany rezultat:** Niepoprawne zamówienia są blokowane; oba poprawne zamówienia są widoczne na liście i w szczegółach z właściwymi kwotami.

### KB-10: Pełny cykl życia statusów zamówienia i ścieżka anulowania (`BR-ORD-004`)
- **Aktor:** `Staff` / `Admin`
- **Zakres:**
  1. Dla zamówienia `Delivery` w `/app/orders/{id}` przeprowadzenie pełnego workflow statusów: `Pending -> Confirmed -> Preparing -> Ready -> Delivered -> Completed`. Weryfikacja zablokowania przycisku zmiany statusu po osiągnięciu `Completed`.
  2. Dla zamówienia `DineIn` przeprowadzenie ścieżki anulowania: `Pending -> Cancelled` oraz weryfikacja zablokowania dalszych zmian statusu.
- **Oczekiwany rezultat:** Wszystkie dozwolone przejścia statusów działają poprawnie, a stany końcowe (`Completed`, `Cancelled`) blokują dalsze modyfikacje.

### KB-11: API Mobilne — odczyt, stronicowanie, integralność cenowa i walidacje reguł biznesowych (`BR-ORD-002..005`)
- **Aktor:** Zalogowana sesja `Admin` (HTTP API `/app/api/*`)
- **Zakres:**
  1. Odczyt i stronicowanie: `GET /restaurants`, `GET /restaurants/page`, `GET /restaurants/{id}`, `GET /menu/restaurant/{id}`, `GET /menu/page`, `GET /orders/page`.
  2. **Integralność finansowa (`BR-ORD-003`, `BR-ORD-005`):** `POST /api/orders` z zaniżoną ceną `unitPrice: 1.00`, `totalAmount: 1.00` dla `QA Burger <TS>` (cena w bazie `39.50`, ilość `2`) -> weryfikacja, że serwer wyliczył i zapisał `totalAmount == 79.00`.
  3. **Ścieżki negatywne:**
     - Próba zamówienia pozycji niedostępnej (`QA Tarta Niedostępna <TS>`) -> odrzucenie.
     - Próba zamówienia `TakeAway` z `tableNumber: 3` -> odrzucenie (`BR-ORD-002`).
     - Próba nielegalnego skoku statusu `Pending -> Ready` przez `PUT /api/orders/{id}/status?status=Ready` -> odrzucenie (`BR-ORD-004`).
     - Poprawne przejście statusu przez API: `Pending -> Confirmed`.
- **Oczekiwany rezultat:** API zwraca spójne dane JSON, przelicza ceny wyłącznie po stronie serwera i blokuje naruszenia reguł domenowych.

### KB-12: Raporty, analityka i eksport danych (CSV, Excel, PDF)
- **Aktor:** `Admin`
- **Zakres:**
  1. Otwarcie `/app/reports`, weryfikacja kart KPI (`Łącznie zamówień`, `Łączny przychód`, `Śr. wartość zamówienia`, `Zrealizowane zamówienia`), wykresów i tabeli wydajności restauracji.
  2. Uruchomienie przycisków eksportu: `Eksport CSV`, `Eksport Excel`, `Eksport PDF` i weryfikacja pobrania niepustych plików.
- **Oczekiwany rezultat:** Moduł raportowy renderuje pełne dane i generuje pliki eksportowe bez błędów.

### KB-13: Ustawienia konta, trwałość preferencji i eksport danych osobowych (RODO art. 20)
- **Aktor:** `Nowy użytkownik` (`qa_klient_<TS>@gastrospot.local`)
- **Zakres:**
  1. Otwarcie `/app/settings`, zmiana ustawień wyświetlania (`Rekordów na stronę` na `25`, `Domyślny typ zamówienia` na `Delivery`) i powiadomień (`Powiadomienia SMS`), zapis zmian.
  2. Przeładowanie strony i weryfikacja trwałości zapisanych preferencji.
  3. Kliknięcie `Pobierz moje dane` i weryfikacja pobrania pliku JSON z eksportem danych konta.
- **Oczekiwany rezultat:** Preferencje użytkownika zapisują się trwale w bazie, a eksport danych osobowych generuje poprawny plik JSON.

### KB-14: Centrum Prywatności (RODO) — rejestracja, historia i anulowanie żądania
- **Aktor:** `Nowy użytkownik` (`qa_klient_<TS>@gastrospot.local`)
- **Zakres:**
  1. Otwarcie `/app/centrum-prywatnosci`, wybór rodzaju żądania (`Dostęp do danych`), wpisanie szczegółów `Żądanie kompleksowe <TS>` i kliknięcie `Zarejestruj żądanie`.
  2. Weryfikacja pojawienia się wpisu w tabeli „Moje żądania” oraz jego trwałości po przeładowaniu strony.
  3. Kliknięcie przycisku `Anuluj` przy zarejestrowanym żądaniu i weryfikacja zmiany statusu na `Anulowane`.
- **Oczekiwany rezultat:** Pełny cykl życia żądania RODO działa poprawnie i jest utrwalony w bazie danych.

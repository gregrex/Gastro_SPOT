# Scenariusze testowe E2E (Ręczne) — GASTRO-SPOT

Dokument zawiera kompleksowy zestaw scenariuszy testowych End-to-End dla aplikacji **GASTRO-SPOT** (Blazor Server .NET 10 + Mobile API `/api/*`), ułożonych od najprostszych (health, landing, auth) do najbardziej złożonych (wielokontowość, RBAC, pełny cykl biznesowy restauracja → menu → zamówienie, RODO/Prywatność, API mobilne).

## Wymagania wstępne i konta testowe

- Domyślny adres aplikacji webowej (z `PathBase("/app")`): `http://localhost:5103/app`
- Domyślny adres bazowy API mobilnego: `http://localhost:5103/app/api`
- Konta seedowane w środowisku nieprodukcyjnym:
  - **Admin**: `admin@gastrospot.local` / `Admin@1234`
  - **Manager**: `manager@gastrospot.local` / `Manager@1234`
  - **Staff**: `staff@gastrospot.local` / `Staff@1234`
- Konto zakładane dynamicznie podczas testów (z unikalnym znacznikiem czasu `<TS>`):
  - **Nowy użytkownik (bez roli operacyjnej)**: `qa_user_<TS>@gastrospot.local` / `QaTest@1234!`

---

## Poziom 1 — Podstawy: Health, Landing, Strony prawne i Ochrona tras

### S01: Health Check & Dostępność usług
- **Cel**: Weryfikacja gotowości serwera oraz endpointów monitorujących.
- **Kroki**:
  1. Wyślij `GET {BASE_URL}/health`.
  2. Wyślij `GET {API_URL}/health`.
- **Oczekiwany efekt**: Status `200 OK`, odpowiedź JSON z `"status": "Healthy"` i aktualnym `timestamp`.

### S02: Landing Page i strony prawne (użytkownik anonimowy)
- **Cel**: Weryfikacja publicznej strony powitalnej oraz dokumentów prawnych.
- **Kroki**:
  1. Otwórz `{BASE_URL}/` w nowej sesji (bez logowania).
  2. Sprawdź widoczność nawigacji do logowania (`/login`) i rejestracji (`/register`).
  3. Otwórz kolejno: `{BASE_URL}/regulamin`, `{BASE_URL}/polityka-prywatnosci`, `{BASE_URL}/cookies`, `{BASE_URL}/kontakt`.
- **Oczekiwany efekt**: Każda strona ładuje się ze statusem `200`, bez błędów konsoli/serwera, wyświetla właściwą treść.

### S03: Ochrona tras chronionych przed dostępem anonimowym
- **Cel**: Upewnienie się, że moduły operacyjne wymagają uwierzytelnienia.
- **Kroki**:
  1. Jako użytkownik niezalogowany wejdź bezpośrednio na `{BASE_URL}/restaurants`, `{BASE_URL}/orders`, `{BASE_URL}/reports`, `{BASE_URL}/settings`, `{BASE_URL}/centrum-prywatnosci`.
- **Oczekiwany efekt**: Przekierowanie na `{BASE_URL}/login`.

---

## Poziom 2 — Uwierzytelnianie, Rejestracja i Walidacja formularzy

### S04: Rejestracja nowego konta z walidacją błędów
- **Cel**: Przetestowanie walidacji formularza `/register` oraz poprawnego utworzenia nowego konta z unikalnym znacznikiem czasu.
- **Kroki**:
  1. Przejdź do `{BASE_URL}/register`.
  2. Spróbuj wysłać formularz z niezgodnymi hasłami i bez zaznaczenia zgód (`AcceptTerms`, `AcceptPrivacy`).
  3. Popraw dane: wpisz `qa_user_<TS>@gastrospot.local`, hasło `QaTest@1234!`, potwierdź hasło, zaznacz oba checkboxy regulaminu i polityki prywatności, wyślij formularz.
- **Oczekiwany efekt**:
  - Krok 2: Wyświetlone komunikaty walidacji, brak utworzenia konta.
  - Krok 3: Konto utworzone, użytkownik zalogowany i przekierowany na pulpit (`{BASE_URL}/`).

### S05: Logowanie (błędne dane + wylogowanie + poprawne logowanie)
- **Cel**: Weryfikacja obsługi błędnego hasła, wylogowania oraz logowania na konta o różnych rolach.
- **Kroki**:
  1. Wyloguj się przez `{BASE_URL}/logout`.
  2. Na `{BASE_URL}/login` wpisz `admin@gastrospot.local` i błędne hasło `ZleHaslo123`.
  3. Wpisz poprawne dane `admin@gastrospot.local` / `Admin@1234` i kliknij „Zaloguj się”.
- **Oczekiwany efekt**:
  - Krok 2: Komunikat błędu logowania (`.gs-auth-alert-error`), pozostanie na `/login`.
  - Krok 3: Zalogowanie i przejście na pulpit z menu nawigacyjnym.

---

## Poziom 3 — RBAC i Wielokontowość (Admin, Manager, Staff, Nowy Użytkownik)

### S06: Izolacja uprawnień dla nowo zarejestrowanego użytkownika (brak roli operacyjnej)
- **Kroki**:
  1. Zaloguj się jako `qa_user_<TS>@gastrospot.local`.
  2. Otwórz `/settings` oraz `/centrum-prywatnosci`.
  3. Spróbuj wejść na `/restaurants/new`, `/orders/new` oraz `/reports`.
- **Oczekiwany efekt**:
  - `/settings` i `/centrum-prywatnosci` są dostępne.
  - `/restaurants/new`, `/orders/new`, `/reports` blokują dostęp (przekierowanie na `/access-denied` lub brak dostępu).

### S07: Uprawnienia roli Staff (`staff@gastrospot.local`)
- **Kroki**:
  1. Zaloguj się jako `staff@gastrospot.local` / `Staff@1234`.
  2. Sprawdź menu boczne — brak pozycji „Raporty”.
  3. Otwórz `/orders/new` (dozwolone dla Staff).
  4. Spróbuj wejść bezpośrednio na `/restaurants/new` i `/reports`.
- **Oczekiwany efekt**:
  - `/orders/new` działa poprawnie.
  - `/restaurants/new` i `/reports` zwracają brak uprawnień (`/access-denied`).

### S08: Uprawnienia roli Manager (`manager@gastrospot.local`)
- **Kroki**:
  1. Zaloguj się jako `manager@gastrospot.local` / `Manager@1234`.
  2. Sprawdź dostępność `/restaurants/new`, `/orders/new` oraz `/reports`.
- **Oczekiwany efekt**: Wszystkie trzy moduły są dostępne i renderują się poprawnie.

---

## Poziom 4 — Pełne przepływy biznesowe (E2E Web UI)

### S09: Zarządzanie restauracją (walidacja + utworzenie + weryfikacja na liście i szczegółach)
- **Aktor**: `Admin` (`admin@gastrospot.local`)
- **Kroki**:
  1. Przejdź do `/restaurants/new`.
  2. Kliknij „Zapisz” bez wypełniania pól (test walidacji).
  3. Wypełnij: Nazwa `QA Bistro <TS>`, Opis `Testowa restauracja E2E`, Adres `ul. Testowa 10`, Miasto `Warszawa`, Kod `00-001`, Telefon `+48 22 100 20 30`, E-mail `bistro_<TS>@gastrospot.local`, Pojemność `60`.
  4. Zapisz formularz, przejdź na `/restaurants`, wyszukaj `QA Bistro <TS>`, otwórz szczegóły restauracji.
- **Oczekiwany efekt**: Walidacja blokuje pusty formularz; po zapisie restauracja pojawia się na liście i jej szczegóły są poprawne.

### S10: Zarządzanie menu restauracji (dodanie pozycji + globalna lista menu)
- **Aktor**: `Admin`
- **Kroki**:
  1. Z poziomu szczegółów `QA Bistro <TS>` przejdź do `/restaurants/{id}/menu/new`.
  2. Wypełnij: Nazwa `QA Burger <TS>`, Opis `Wołowina 200g`, Cena `39.50`, Kategoria `Main`, Czas przygotowania `15`, zaznacz `Dostępna`.
  3. Zapisz, sprawdź `/restaurants/{id}/menu` oraz globalny widok `/menu`.
- **Oczekiwany efekt**: Pozycja `QA Burger <TS>` jest widoczna w menu restauracji i na liście globalnej.

### S11: Pełny cykl zamówienia (Staff tworzy zamówienie → zmiana statusu)
- **Aktor**: `Staff` (`staff@gastrospot.local`)
- **Kroki**:
  1. Przejdź do `/orders/new`.
  2. Wybierz restaurację `QA Bistro <TS>`, wpisz klienta `Klient QA <TS>`, telefon `+48 500 600 700`, e-mail `klient_<TS>@example.com`.
  3. Wybierz typ zamówienia `Delivery` i podaj adres dostawy `ul. Kurierska 5/12`.
  4. Dodaj pozycję `QA Burger <TS>` (ilość `2`) i złóż zamówienie.
  5. Otwórz szczegóły utworzonego zamówienia `/orders/{orderId}` i zweryfikuj dane oraz kwotę (`79,00`).
- **Oczekiwany efekt**: Zamówienie zostaje utworzone, zapisane i widoczne na liście `/orders` oraz w `/orders/{orderId}`.

### S12: Raporty, Ustawienia konta i Centrum Prywatności (RODO)
- **Aktorzy**: `Admin` (Raporty) + `qa_user_<TS>@gastrospot.local` (Ustawienia i Centrum prywatności)
- **Kroki**:
  1. Jako `Admin` otwórz `/reports`, zweryfikuj załadowanie metryk oraz przycisków eksportu (CSV, Excel, PDF).
  2. Jako `qa_user_<TS>@gastrospot.local` otwórz `/settings` i zweryfikuj sekcje preferencji.
  3. Otwórz `/centrum-prywatnosci`, wybierz rodzaj żądania, wpisz szczegóły `Żądanie QA <TS>` i kliknij „Zarejestruj żądanie”.
- **Oczekiwany efekt**: Raporty ładują się bez błędów; żądanie RODO pojawia się w tabeli „Moje żądania”.

---

## Poziom 5 — API Mobilne (MAUI / Mobile Client Endpoints)

### S13: Weryfikacja endpointów odczytu dla aplikacji mobilnej
- **Kroki**:
  1. `GET {API_URL}/restaurants` — sprawdź obecność `QA Bistro <TS>`.
  2. `GET {API_URL}/restaurants/page?pageNumber=1&pageSize=5` — sprawdź strukturę stronicowania.
  3. `GET {API_URL}/restaurants/{id}` — sprawdź szczegóły `QA Bistro <TS>`.
  4. `GET {API_URL}/menu/restaurant/{id}` — sprawdź obecność `QA Burger <TS>`.
  5. `GET {API_URL}/orders/page?pageNumber=1&pageSize=5` — sprawdź listę zamówień.
- **Oczekiwany efekt**: Wszystkie zapytania zwracają `200 OK` oraz spójne dane JSON.

### S14: Tworzenie i aktualizacja statusu zamówienia przez API mobilne + przypadek brzegowy
- **Kroki**:
  1. `POST {API_URL}/orders` z payloadem JSON dla `QA Bistro <TS>` i pozycji `QA Burger <TS>`.
  2. `GET {API_URL}/orders/{mobileOrderId}` — weryfikacja zapisanego zamówienia.
  3. `PUT {API_URL}/orders/{mobileOrderId}/status?status=Confirmed` — zmiana statusu zamówienia.
  4. `GET {API_URL}/restaurants/999999` — sprawdzenie obsługi nieistniejącego zasobu.
- **Oczekiwany efekt**:
  - `POST` tworzy zamówienie (`200 OK`), `GET` je zwraca, `PUT` zmienia status na `Confirmed` (`1`).
  - Zapytanie o nieistniejące ID nie powoduje błędu `500`.

# Raport z wykonania testów E2E — GASTRO-SPOT

- **Wynik ogólny:** **NIE PRZESZEDL** (FAIL)
- **Początek wykonania:** `2026-11-25 14:25:14`
- **Koniec wykonania:** `2026-11-25 14:28:23`
- **Czas trwania:** `188.48 s`
- **Adres Web:** `http://localhost:5103/app`
- **Adres API:** `http://localhost:5103/app/api`

## Podsumowanie liczbowe

| Metryka | Wartość |
|---|---|
| Scenariusze ogółem | 14 |
| Scenariusze zaliczone | 6 |
| Scenariusze nieudane | 8 |
| Kroki ogółem | 50 |
| Kroki zaliczone | 29 |
| Kroki nieudane | 21 |

## Użyte konta testowe

- Nowo zarejestrowane konto QA: `qa_user_20261125142514@gastrospot.local`
- Admin: `admin@gastrospot.local`
- Manager: `manager@gastrospot.local`
- Staff: `staff@gastrospot.local`

## Szczegóły scenariuszy i kroków

### S01: Health Check & Dostępność usług — **PRZESZEDL** (Poziom 1 (Podstawy), 47 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Health endpoint aplikacji | - | `GET http://localhost:5103/app/health` | **PASS**: status=Healthy *(oczekiwano: HTTP 200, status=Healthy)* | 200 | - |
| 2 | Health endpoint API | - | `GET http://localhost:5103/app/api/health` | **PASS**: status=Healthy *(oczekiwano: HTTP 200, status=Healthy)* | 200 | - |

### S02: Landing Page i strony prawne (anonimowy) — **PRZESZEDL** (Poziom 1 (Podstawy), 7320 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Otwarcie Landing Page | Sesja anonimowa | `GET http://localhost:5103/app/` | **PASS**: Tytuł='GASTRO-SPOT - platforma operacyjna dla gastronomii', przycisk logowania=True *(oczekiwano: HTTP 200, widoczny GASTRO-SPOT i link do logowania)* | 200 | - |
| 2 | Strona prawna: Regulamin | regulamin | `GET http://localhost:5103/app/regulamin` | **PASS**: Długość treści=1804 zn., URL=http://localhost:5103/app/regulamin *(oczekiwano: HTTP 200 i wyrenderowana treść)* | 200 | - |
| 3 | Strona prawna: Polityka prywatności | polityka-prywatnosci | `GET http://localhost:5103/app/polityka-prywatnosci` | **PASS**: Długość treści=2171 zn., URL=http://localhost:5103/app/polityka-prywatnosci *(oczekiwano: HTTP 200 i wyrenderowana treść)* | 200 | - |
| 4 | Strona prawna: Polityka cookies | cookies | `GET http://localhost:5103/app/cookies` | **PASS**: Długość treści=1264 zn., URL=http://localhost:5103/app/cookies *(oczekiwano: HTTP 200 i wyrenderowana treść)* | 200 | - |
| 5 | Strona prawna: Kontakt | kontakt | `GET http://localhost:5103/app/kontakt` | **PASS**: Długość treści=643 zn., URL=http://localhost:5103/app/kontakt *(oczekiwano: HTTP 200 i wyrenderowana treść)* | 200 | - |

### S03: Ochrona tras przed dostępem anonimowym — **PRZESZEDL** (Poziom 1 (Podstawy), 421 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Blokada /restaurants dla anonimowego | /restaurants | `GET http://localhost:5103/app/restaurants` | **PASS**: Przekierowano do http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Frestaurants *(oczekiwano: Przekierowanie do /login)* | 200 | - |
| 2 | Blokada /orders dla anonimowego | /orders | `GET http://localhost:5103/app/orders` | **PASS**: Przekierowano do http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Forders *(oczekiwano: Przekierowanie do /login)* | 200 | - |
| 3 | Blokada /reports dla anonimowego | /reports | `GET http://localhost:5103/app/reports` | **PASS**: Przekierowano do http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Freports *(oczekiwano: Przekierowanie do /login)* | 200 | - |
| 4 | Blokada /settings dla anonimowego | /settings | `GET http://localhost:5103/app/settings` | **PASS**: Przekierowano do http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Fsettings *(oczekiwano: Przekierowanie do /login)* | 200 | - |
| 5 | Blokada /centrum-prywatnosci dla anonimowego | /centrum-prywatnosci | `GET http://localhost:5103/app/centrum-prywatnosci` | **PASS**: Przekierowano do http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Fcentrum-prywatnosci *(oczekiwano: Przekierowanie do /login)* | 200 | - |

### S04: Rejestracja nowego konta i walidacja błędów — **NIE PRZESZEDL** (Poziom 2 (Auth & Walidacja), 14937 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Walidacja błędnej rejestracji | Niezgodne hasła, brak zgód | `Wysłanie formularza /register` | **FAIL**: Pozostało na /register, komunikaty walidacji=0 *(oczekiwano: Pozostanie na /register z błędem walidacji)* | 200 | `screenshots/err_S04_step1_20261125142514.png` |
| 2 | Poprawna rejestracja konta QA | qa_user_20261125142514@gastrospot.local / QaTest@1234! | `Wypełnienie /register + zgody + Submit` | **FAIL**: Zarejestrowano qa_user_20261125142514@gastrospot.local, URL=http://localhost:5103/app/register *(oczekiwano: Utworzenie konta i przekierowanie na pulpit)* | 200/302 | `screenshots/err_S04_step2_20261125142514.png` |

### S05: Logowanie: błędne hasło, wylogowanie i poprawne logowanie Admin — **PRZESZEDL** (Poziom 2 (Auth & Walidacja), 8111 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie z błędnym hasłem | admin@gastrospot.local / ZleHaslo999! | `POST /login` | **PASS**: Komunikat: Nieprawidłowy e-mail lub hasło. *(oczekiwano: Komunikat błędu, pozostanie na /login)* | 200 | - |
| 2 | Poprawne logowanie Admin | admin@gastrospot.local | `POST /login` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie i przejście na pulpit)* | 200/302 | - |

### S06: RBAC: Nowy użytkownik (bez roli operacyjnej) — **NIE PRZESZEDL** (Poziom 3 (RBAC & Wielokontowość), 21049 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie jako nowy użytkownik | qa_user_20261125142514@gastrospot.local | `Login UI` | **FAIL**: Nie zalogowano (brak pulpitu), title='GASTRO-SPOT - platforma operacyjna dla gastronomii', URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | `screenshots/err_S06_step1_20261125142514.png` |
| 2 | Dostęp do /settings | qa_user_20261125142514@gastrospot.local | `GET http://localhost:5103/app/settings` | **FAIL**: URL=http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Fsettings *(oczekiwano: Dostęp przyznany)* | 200 | `screenshots/err_S06_step2_20261125142514.png` |
| 3 | Blokada /restaurants/new | qa_user_20261125142514@gastrospot.local | `GET http://localhost:5103/app/restaurants/new` | **FAIL**: URL=http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Frestaurants%2Fnew *(oczekiwano: Odmowa dostępu (/access-denied))* | 200 | `screenshots/err_S06_step3_20261125142514.png` |
| 4 | Blokada /orders/new | qa_user_20261125142514@gastrospot.local | `GET http://localhost:5103/app/orders/new` | **FAIL**: URL=http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Forders%2Fnew *(oczekiwano: Odmowa dostępu (/access-denied))* | 200 | `screenshots/err_S06_step4_20261125142514.png` |
| 5 | Blokada /reports | qa_user_20261125142514@gastrospot.local | `GET http://localhost:5103/app/reports` | **FAIL**: URL=http://localhost:5103/app/login?ReturnUrl=%2Fapp%2Freports *(oczekiwano: Odmowa dostępu (/access-denied))* | 200 | `screenshots/err_S06_step5_20261125142514.png` |

### S07: RBAC: Rola Staff (operacyjny) — **PRZESZEDL** (Poziom 3 (RBAC & Wielokontowość), 14373 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie jako Staff | staff@gastrospot.local | `Login UI` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | - |
| 2 | Dostęp Staff do /orders/new | staff@gastrospot.local | `GET http://localhost:5103/app/orders/new` | **PASS**: URL=http://localhost:5103/app/orders/new *(oczekiwano: Formularz zamówienia dostępny)* | 200 | - |
| 3 | Blokada /reports dla Staff | staff@gastrospot.local | `GET http://localhost:5103/app/reports` | **PASS**: URL=http://localhost:5103/app/access-denied?ReturnUrl=%2Fapp%2Freports *(oczekiwano: Odmowa dostępu)* | 200 | - |
| 4 | Blokada /restaurants/new dla Staff | staff@gastrospot.local | `GET http://localhost:5103/app/restaurants/new` | **PASS**: URL=http://localhost:5103/app/access-denied?ReturnUrl=%2Fapp%2Frestaurants%2Fnew *(oczekiwano: Odmowa dostępu)* | 200 | - |

### S08: RBAC: Rola Manager — **PRZESZEDL** (Poziom 3 (RBAC & Wielokontowość), 28148 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie jako Manager | manager@gastrospot.local | `Login UI` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | - |
| 2 | Dostęp Manager do /restaurants/new | manager@gastrospot.local | `GET http://localhost:5103/app/restaurants/new` | **PASS**: URL=http://localhost:5103/app/restaurants/new *(oczekiwano: Strona załadowana poprawnie)* | 200 | - |
| 3 | Dostęp Manager do /orders/new | manager@gastrospot.local | `GET http://localhost:5103/app/orders/new` | **PASS**: URL=http://localhost:5103/app/orders/new *(oczekiwano: Strona załadowana poprawnie)* | 200 | - |
| 4 | Dostęp Manager do /reports | manager@gastrospot.local | `GET http://localhost:5103/app/reports` | **PASS**: URL=http://localhost:5103/app/reports *(oczekiwano: Strona załadowana poprawnie)* | 200 | - |

### S09: Zarządzanie restauracją (walidacja + utworzenie + weryfikacja) — **NIE PRZESZEDL** (Poziom 4 (Przepływ biznesowy), 28871 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie jako Admin | admin@gastrospot.local | `Login UI` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | - |
| 2 | Walidacja pustego formularza restauracji | Puste pola wymagane | `Kliknięcie Zapisz na /restaurants/new` | **PASS**: Komunikaty walidacji=10 *(oczekiwano: Zablokowanie zapisu + błędy walidacji)* | 200 | - |
| 3 | Utworzenie nowej restauracji | QA Bistro 20261125142514 | `Wypełnienie formularza + Zapisz` | **FAIL**: Utworzono 'QA Bistro 20261125142514' (ID=None) *(oczekiwano: Zapis w bazie i przekierowanie)* | 200 | `screenshots/err_S09_step3_20261125142514.png` |
| 4 | Weryfikacja strony szczegółów restauracji | ID=None | `GET /restaurants/None` | **FAIL**: Brak restaurant_id *(oczekiwano: Widoczna nazwa nowej restauracji)* | - | `screenshots/err_S09_step4_20261125142514.png` |

### S10: Zarządzanie menu restauracji (dodanie pozycji + globalne menu) — **NIE PRZESZEDL** (Poziom 4 (Przepływ biznesowy), 14642 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie jako Admin | admin@gastrospot.local | `Login UI` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | - |
| 2 | Dodanie pozycji menu | QA Burger 20261125142514, 39.50 PLN | `Formularz /restaurants/None/menu/new` | **FAIL**: Brak restaurant_id z S09 *(oczekiwano: Pozycja zapisana w menu restauracji)* | - | `screenshots/err_S10_step2_20261125142514.png` |
| 3 | Weryfikacja na globalnym /menu | QA Burger 20261125142514 | `GET http://localhost:5103/app/menu` | **FAIL**: Pozycja 'QA Burger 20261125142514' widoczna na /menu *(oczekiwano: Pozycja widoczna na liście globalnej)* | 200 | `screenshots/err_S10_step3_20261125142514.png` |

### S11: Pełny cykl zamówienia w UI (Staff) — **NIE PRZESZEDL** (Poziom 4 (Przepływ biznesowy), 7787 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie jako Staff | staff@gastrospot.local | `Login UI` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | - |
| 2 | Złożenie zamówienia przez Staff | Klient QA 20261125142514, QA Burger 20261125142514 | `Wypełnienie /orders/new + Dodaj + Zapisz` | **FAIL**: Brak restaurant_id *(oczekiwano: Utworzenie zamówienia w bazie)* | - | `screenshots/err_S11_step2_20261125142514.png` |
| 3 | Weryfikacja szczegółów zamówienia | Order #None | `GET /orders/None` | **FAIL**: Brak ui_order_id *(oczekiwano: Widoczne dane klienta i pozycja menu)* | - | `screenshots/err_S11_step3_20261125142514.png` |

### S12: Raporty (Admin), Ustawienia i Centrum Prywatności RODO (Nowy user) — **NIE PRZESZEDL** (Poziom 4 (Przepływ biznesowy), 42427 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Logowanie jako Admin | admin@gastrospot.local | `Login UI` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | - |
| 2 | Widok raportów i przycisków eksportu | admin@gastrospot.local | `GET http://localhost:5103/app/reports` | **PASS**: Raporty załadowane, przyciski eksportu=True *(oczekiwano: Widoczne dane i przyciski CSV/Excel/PDF)* | 200 | - |
| 3 | Przełączenie na użytkownika operacyjnego/QA | qa_user lub user@gastrospot.local | `Login UI` | **PASS**: Zalogowano pomyślnie, URL=http://localhost:5103/app/ *(oczekiwano: Zalogowanie)* | 200 | - |
| 4 | Złożenie żądania RODO w Centrum prywatności | Żądanie QA 20261125142514 | `Wypełnienie #privacy-request-details + Submit` | **FAIL**: Zarejestrowano żądanie RODO 'Żądanie QA 20261125142514' *(oczekiwano: Żądanie widoczne na liście Moje żądania)* | 200 | `screenshots/err_S12_step4_20261125142514.png` |

### S13: API Mobilne (MAUI): Odczyt restauracji, menu i zamówień — **NIE PRZESZEDL** (Poziom 5 (API Mobilne), 24 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Lista restauracji API | - | `GET http://localhost:5103/app/api/restaurants` | **FAIL**: Liczba restauracji=0, znaleziono QA=False *(oczekiwano: 200 OK + zawiera QA Bistro)* | 500 | - |
| 2 | Stronicowanie restauracji API | pageNumber=1, pageSize=5 | `GET http://localhost:5103/app/api/restaurants/page` | **FAIL**: totalCount=err *(oczekiwano: 200 OK + struktura paginacji)* | 500 | - |
| 3 | Menu restauracji API | restaurantId=None | `GET http://localhost:5103/app/api/menu/restaurant/None` | **FAIL**: Pozycji=0, znaleziono QA=False *(oczekiwano: 200 OK + zawiera QA Burger)* | 400 | - |
| 4 | Stronicowanie zamówień API | pageNumber=1, pageSize=5 | `GET http://localhost:5103/app/api/orders/page` | **FAIL**: totalCount=err *(oczekiwano: 200 OK + struktura paginacji)* | 500 | - |

### S14: API Mobilne (MAUI): Złożenie zamówienia, zmiana statusu i przypadki brzegowe — **NIE PRZESZEDL** (Poziom 5 (API Mobilne), 1 ms)

| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |
|---|---|---|---|---|---|---|
| 1 | Utworzenie zamówienia przez API mobilne | restaurantId=None, item=None | `POST http://localhost:5103/app/api/orders` | **FAIL**: Brak restaurant_id lub menu_item_id *(oczekiwano: 200 OK + zwrócone ID zamówienia)* | - | - |
| 2 | Zmiana statusu zamówienia przez API | id=None, status=Confirmed | `PUT http://localhost:5103/app/api/orders/None/status?status=Confirmed` | **FAIL**: Brak mobile_order_id *(oczekiwano: 200 OK + status=1 (Confirmed))* | - | - |
| 3 | Przypadek brzegowy: nieistniejące ID | id=999999 | `GET http://localhost:5103/app/api/restaurants/999999` | **FAIL**: Obsłużono brak zasobu (code=500, data=None) *(oczekiwano: Brak błędu 500 (200/204/404, null))* | 500 | - |

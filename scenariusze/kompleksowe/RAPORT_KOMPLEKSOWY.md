# Raport z wykonania testów kompleksowych — GASTRO_SPOT

- **Data wykonania:** 2026-11-26 18:41:26
- **Adres aplikacji:** `http://127.0.0.1:5197/app`
- **Wynik zbiorczy:** **9/14 PASS** (5 FAIL)

| # | Nazwa testu | Start | Koniec | Wynik | Przyczyna błędu |
|---|---|---|---|---|---|
| 1 | KB-01 Dostępność platformy, Health Check i strony prawne | 2026-11-26 18:39:44 | 2026-11-26 18:39:49 | **PASS** | - |
| 2 | KB-02 Ochrona tras UI i API przed dostępem anonimowym | 2026-11-26 18:39:49 | 2026-11-26 18:39:54 | **PASS** | - |
| 3 | KB-03 Rejestracja nowego konta, walidacje i trwałość | 2026-11-26 18:39:54 | 2026-11-26 18:40:04 | **FAIL** | Page.wait_for_function: Timeout 8000ms exceeded. |
| 4 | KB-04 Logowanie wielu ról i obsługa błędnego hasła | 2026-11-26 18:40:04 | 2026-11-26 18:40:13 | **PASS** | - |
| 5 | KB-05 Macierz RBAC i izolacja uprawnień w UI | 2026-11-26 18:40:13 | 2026-11-26 18:40:22 | **PASS** | - |
| 6 | KB-06 Zarządzanie restauracjami (CRUD i walidacja) | 2026-11-26 18:40:22 | 2026-11-26 18:40:32 | **PASS** | - |
| 7 | KB-07 Zarządzanie menu restauracji i widok globalny | 2026-11-26 18:40:32 | 2026-11-26 18:40:41 | **PASS** | - |
| 8 | KB-08 Izolacja własności (Ownership) Managera | 2026-11-26 18:40:41 | 2026-11-26 18:40:48 | **PASS** | - |
| 9 | KB-09 Wielotorowe tworzenie zamówień (Delivery i DineIn) | 2026-11-26 18:40:48 | 2026-11-26 18:40:57 | **FAIL** | Błędna kwota zamówienia Delivery |
| 10 | KB-10 Cykl życia statusów zamówienia i anulowanie | 2026-11-26 18:40:57 | 2026-11-26 18:40:57 | **FAIL** | Brak ID zamówień z KB-09 |
| 11 | KB-11 API Mobilne: odczyt, integralność cen i reguły domenowe | 2026-11-26 18:40:57 | 2026-11-26 18:41:00 | **FAIL** | Brak restauracji w /api/restaurants |
| 12 | KB-12 Raporty, analityka i eksport CSV/Excel/PDF | 2026-11-26 18:41:00 | 2026-11-26 18:41:14 | **FAIL** | Timeout 10000ms exceeded while waiting for event "download" =========================== logs =========================== waiting for event "download" ============================================================ |
| 13 | KB-13 Ustawienia konta, trwałość preferencji i eksport RODO | 2026-11-26 18:41:14 | 2026-11-26 18:41:20 | **PASS** | - |
| 14 | KB-14 Centrum Prywatności (RODO): rejestracja i anulowanie | 2026-11-26 18:41:20 | 2026-11-26 18:41:26 | **PASS** | - |

## Opisy scenariuszy

- **KB-01 Dostępność platformy, Health Check i strony prawne** (`PASS`): Weryfikuje endpointy /health i /api/health, nagłówki bezpieczeństwa HTTP, landing page oraz wszystkie publiczne strony prawne.
- **KB-02 Ochrona tras UI i API przed dostępem anonimowym** (`PASS`): Sprawdza czy niezalogowany użytkownik jest przekierowywany na /login ze wszystkich tras operacyjnych oraz czy API blokuje dostęp anonimowy.
- **KB-03 Rejestracja nowego konta, walidacje i trwałość** (`FAIL`): Testuje walidację niezgodnych haseł i zgód na /register, rejestrację unikalnego konta oraz ponowne logowanie po wylogowaniu.
- **KB-04 Logowanie wielu ról i obsługa błędnego hasła** (`PASS`): Weryfikuje odrzucenie błędnego hasła z komunikatem błędu oraz poprawne logowanie ról Admin, Manager i Staff.
- **KB-05 Macierz RBAC i izolacja uprawnień w UI** (`PASS`): Sprawdza egzekwowanie uprawnień ról Nowy Użytkownik, Staff i Manager na trasach chronionych oraz w menu nawigacyjnym.
- **KB-06 Zarządzanie restauracjami (CRUD i walidacja)** (`PASS`): Waliduje pusty formularz restauracji, tworzy nową restaurację, wyszukuje ją na liście, otwiera szczegóły i weryfikuje edycję.
- **KB-07 Zarządzanie menu restauracji i widok globalny** (`PASS`): Dodaje dostępną i niedostępną pozycję menu w restauracji oraz weryfikuje ich obecność na liście restauracji i globalnej /menu.
- **KB-08 Izolacja własności (Ownership) Managera** (`PASS`): Weryfikuje, że Manager nie widzi restauracji Admina ani w UI ani w API, a może tworzyć i zarządzać własnymi restauracjami.
- **KB-09 Wielotorowe tworzenie zamówień (Delivery i DineIn)** (`FAIL`): Waliduje brak adresu/pozycji w /orders/new oraz tworzy w UI zamówienia Delivery i DineIn, weryfikując kwotę i obecność na liście.
- **KB-10 Cykl życia statusów zamówienia i anulowanie** (`FAIL`): Przeprowadza zamówienie Delivery przez pełny workflow do Completed oraz zamówienie DineIn do Cancelled, sprawdzając blokadę stanów końcowych.
- **KB-11 API Mobilne: odczyt, integralność cen i reguły domenowe** (`FAIL`): Testuje endpointy /api/restaurants, /api/menu, /api/orders, nadpisywanie cen po stronie serwera oraz odrzucanie naruszeń BR-ORD-002..005.
- **KB-12 Raporty, analityka i eksport CSV/Excel/PDF** (`FAIL`): Weryfikuje karty KPI, tabelę wydajności restauracji oraz faktyczne pobranie plików eksportowych CSV, Excel i PDF jako Admin.
- **KB-13 Ustawienia konta, trwałość preferencji i eksport RODO** (`PASS`): Zapisuje preferencje użytkownika, weryfikuje ich trwałość po przeładowaniu strony oraz pobiera eksport danych osobowych JSON.
- **KB-14 Centrum Prywatności (RODO): rejestracja i anulowanie** (`PASS`): Rejestruje żądanie RODO, weryfikuje jego trwałość w tabeli historii po przeładowaniu strony i testuje anulowanie żądania.

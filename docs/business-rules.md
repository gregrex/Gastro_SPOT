# Reguły biznesowe — GASTRO-SPOT

## BR-ORD-001 — Zamówienie musi mieć pozycje
- **Cel biznesowy:** blokada pustych zamówień i danych bez wartości operacyjnej.
- **Warunki wejściowe:** tworzenie zamówienia.
- **Warunki poprawności:** `Items.Count >= 1`.
- **Przypadki brzegowe:** pojedyncza pozycja z ilością `1`.
- **Wyjątki:** brak.
- **Wpływ na dane:** brak zapisu `Order` i `OrderItem` przy naruszeniu.
- **Scenariusz poprawny:** 1+ pozycji menu, zamówienie zapisane.
- **Scenariusz błędny:** brak pozycji, błąd domenowy.

## BR-ORD-002 — Spójność pól względem typu zamówienia
- **Cel biznesowy:** eliminacja niespójnych danych operacyjnych.
- **Warunki wejściowe:** tworzenie/edycja zamówienia.
- **Warunki poprawności:**
  - `DineIn` -> `TableNumber > 0`, `DeliveryAddress` puste,
  - `TakeAway` -> `TableNumber == 0`, `DeliveryAddress` puste,
  - `Delivery` -> `DeliveryAddress` wymagane, `TableNumber == 0`.
- **Przypadki brzegowe:** `TableNumber = 1` dla `DineIn`; minimalny niepusty adres dla `Delivery`.
- **Wyjątki:** brak.
- **Wpływ na dane:** odrzucenie zapisu niespójnego zamówienia.
- **Scenariusz poprawny:** `Delivery` z adresem i bez stolika.
- **Scenariusz błędny:** `TakeAway` ze stolikiem.

## BR-ORD-003 — Kwota zamówienia liczona po stronie serwera
- **Cel biznesowy:** integralność finansowa.
- **Warunki wejściowe:** tworzenie i aktualizacja zamówienia.
- **Warunki poprawności:** `TotalAmount = SUM(UnitPrice * Quantity)`.
- **Przypadki brzegowe:** pozycja z ilością > 1.
- **Wyjątki:** brak.
- **Wpływ na dane:** nadpisanie wartości przesłanych z klienta.
- **Scenariusz poprawny:** klient wysyła poprawne wartości, suma zgodna.
- **Scenariusz błędny:** klient manipuluje `TotalPrice`, serwer wylicza poprawną kwotę.

## BR-ORD-004 — Dozwolone przejścia statusów zamówienia
- **Cel biznesowy:** spójny workflow operacyjny kuchnia -> wydanie -> finalizacja.
- **Warunki wejściowe:** zmiana statusu.
- **Warunki poprawności:** tylko:
  - `Pending -> Confirmed|Cancelled`
  - `Confirmed -> Preparing|Cancelled`
  - `Preparing -> Ready`
  - `Ready -> Delivered`
  - `Delivered -> Completed`
- **Przypadki brzegowe:** próba ustawienia tego samego statusu.
- **Wyjątki:** brak.
- **Wpływ na dane:** blokada nielegalnych skoków i regresji statusu.
- **Scenariusz poprawny:** `Preparing -> Ready`.
- **Scenariusz błędny:** `Pending -> Ready`.

## BR-ORD-005 — Ceny pozycji i dostępność menu są ustalane przez serwer
- **Cel biznesowy:** ochrona przed manipulacją cen i spójność oferty restauracji.
- **Warunki wejściowe:** tworzenie zamówienia z listą `OrderItem`.
- **Warunki poprawności:** każda pozycja musi odnosić się do `MenuItem` dostępnego (`IsAvailable=true`) w tej samej restauracji; `UnitPrice` i `TotalPrice` są nadpisywane z cennika po stronie serwera.
- **Przypadki brzegowe:** klient wysyła poprawne ID i błędną cenę (serwer koryguje bez błędu).
- **Wyjątki:** brak.
- **Wpływ na dane:** odrzucenie zamówienia dla pozycji spoza restauracji lub niedostępnych.
- **Scenariusz poprawny:** `RestaurantId=1`, `MenuItemId=1`, cena z payloadu 1.00 -> zapis z ceną 32.00.
- **Scenariusz błędny:** `RestaurantId=1`, `MenuItemId=4` (pozycja z innej restauracji).

## BR-SEC-001 — Dostęp do operacji zależny od roli i właściciela
- **Cel biznesowy:** ochrona danych między restauracjami.
- **Warunki wejściowe:** operacje CRUD i statusy.
- **Warunki poprawności:** Admin pełny dostęp; Manager tylko własne restauracje; Staff tylko własne zamówienia.
- **Przypadki brzegowe:** manager bez przypisanej restauracji.
- **Wyjątki:** brak.
- **Wpływ na dane:** brak modyfikacji przy naruszeniu autoryzacji.
- **Scenariusz poprawny:** manager modyfikuje swoją restaurację.
- **Scenariusz błędny:** manager modyfikuje obcą restaurację.

## BR-RES-001 — Minimalne dane restauracji
- **Cel biznesowy:** użyteczność danych katalogowych.
- **Warunki wejściowe:** tworzenie/edycja restauracji.
- **Warunki poprawności:** wymagane `Name`, `Address`, `City`; formaty Email/URL/PostalCode zgodne z walidacją.
- **Przypadki brzegowe:** nazwa długości 2.
- **Wyjątki:** brak.
- **Wpływ na dane:** odrzucenie niepoprawnych rekordów.
- **Scenariusz poprawny:** pełne dane kontaktowe.
- **Scenariusz błędny:** pusty `Address`.

## BR-MENU-001 — Zakres cen i czasu przygotowania
- **Cel biznesowy:** realistyczne dane menu.
- **Warunki wejściowe:** tworzenie/edycja pozycji menu.
- **Warunki poprawności:** `Price` 0.01-10000, `PreparationTime` 0-999.
- **Przypadki brzegowe:** 0.01 PLN; 999 minut.
- **Wyjątki:** brak.
- **Wpływ na dane:** odrzucenie błędnych wartości.
- **Scenariusz poprawny:** `Price=25.99`, `PreparationTime=15`.
- **Scenariusz błędny:** `Price=-1`.

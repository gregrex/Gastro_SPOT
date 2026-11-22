# Przegląd i uporządkowanie modeli

## 1. Entity (Domain + persistence)

| Model | Wymagane pola | Ograniczenia | Relacje | Znaczenie biznesowe | Walidacje |
|---|---|---|---|---|---|
| `Restaurant` | `Name`, `Address`, `City` | `Name` 2-100, `Address` <=200, `PostalCode` regex `XX-XXX`, `Capacity` 0-9999 | 1..N `MenuItem` | Jednostka operacyjna restauracji | DataAnnotations + testy modelu |
| `MenuItem` | `Name`, `Price`, `RestaurantId` | `Price` 0.01-10000, `PreparationTime` 0-999 | N..1 `Restaurant` | Pozycja oferty sprzedażowej | DataAnnotations + testy modelu |
| `Order` | `RestaurantId`, `CustomerName` | `CustomerName` 2-100, `TableNumber` 0-999, `DeliveryAddress` <=500 | N..1 `Restaurant`, 1..N `OrderItem` | Zamówienie klienta z workflow statusu | DataAnnotations + reguły domenowe |
| `OrderItem` | `OrderId`, `MenuItemId`, `Quantity` | `Quantity` 1-999 | N..1 `Order`, N..1 `MenuItem` | Pozycja rozliczeniowa zamówienia | Walidacja domenowa i integralność kwoty |
| `ApplicationUser` | `Email`, pola preferencji domyślnych | limity długości preferencji i domyślne wartości | Identity | Użytkownik i kontekst RBAC | Identity + walidacja serwisu |

## 2. Enum

| Enum | Wartości | Znaczenie |
|---|---|---|
| `OrderStatus` | Pending, Confirmed, Preparing, Ready, Delivered, Completed, Cancelled | Steruje lifecycle zamówienia |
| `OrderType` | DineIn, TakeAway, Delivery | Wpływa na wymagane pola i proces realizacji |
| `RestaurantStatus` | Active, Inactive, UnderMaintenance, Closed | Dostępność restauracji |
| `MenuCategory` | Starter, Main, Dessert, Beverage, Side, Special | Klasyfikacja pozycji menu |

## 3. Value Object / Domain helper

| Typ | Rola |
|---|---|
| `CurrentUserInfo` | Niemutowalna reprezentacja tożsamości i ról użytkownika |
| `OrderBusinessRules` | Centralizacja reguł domenowych zamówień |

## 4. DTO / Request / Response / ViewModel

- **Stan obecny:** brak osobnych klas DTO/Request/Response/ViewModel.
- **Konsekwencja:** UI operuje bezpośrednio na encjach domenowych.
- **Założenie na kolejny etap:** wydzielenie kontraktów (`Contracts`) przy pierwszym publicznym API lub dedykowanej synchronizacji mobile.

## 5. Decyzje porządkujące

1. Reguły krytyczne (workflow statusów, spójność typu zamówienia) są egzekwowane w `Shared.Domain`.
2. Serwisy EF odpowiadają za autoryzację, zapis i audit log.
3. Encje pozostają osobne od przyszłych modeli API; brak mieszania nie został wprowadzony.

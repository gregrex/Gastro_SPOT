# Standardy walidacji — GASTRO-SPOT

---

## 1. Zasada podstawowa

Walidacja ma działać **na dwóch poziomach**:

1. w formularzu / UI
2. w serwisie / modelu po stronie serwera

Frontend poprawia UX. Backend egzekwuje bezpieczeństwo i integralność.

---

## 2. Walidacja modeli

Do prostych reguł używamy Data Annotations:

- `[Required]`
- `[StringLength]`
- `[Range]`
- `[EmailAddress]`
- `[Phone]`
- `[Url]`
- `[RegularExpression]`

Każdy komunikat użytkownika powinien być po polsku.

---

## 3. Walidacja biznesowa

Reguły, których nie da się wyrazić samym atrybutem modelu, muszą być sprawdzane w serwisie. Przykłady:

- zamówienie musi zawierać co najmniej jedną pozycję
- `TotalAmount` nie może ufać danym z klienta i jest przeliczane po stronie serwera
- zmiana statusu z terminalnego stanu jest zablokowana
- manager nie może modyfikować zasobów spoza własnej restauracji

---

## 4. Walidacja formularzy

- `EditForm` + `DataAnnotationsValidator`
- komunikaty blisko pola
- blokada wielokliku w trakcie zapisu
- czytelny błąd globalny, jeśli zapis się nie powiedzie

---

## 5. Walidacja bezpieczeństwa

- nie ufać polom typu `Id`, `RestaurantId`, `TotalAmount` przesłanym z UI
- decyzje autoryzacyjne opierać na rekordzie z bazy, nie na payloadzie
- wszystkie wyszukiwania i zapytania realizować przez EF Core / parametryzację

---

## 6. Reguły dla błędów

- nie zwracać użytkownikowi szczegółów technicznych
- logować wyjątek po stronie serwera
- użytkownikowi pokazywać komunikat zadaniowy, np. „Nie udało się zapisać zmian”

---

## 7. Checklist dla nowych pól

Przy dodawaniu nowego pola sprawdzić:

- czy jest wymagane
- jaki ma limit długości
- czy potrzebuje regexu / walidacji formatu
- czy wpływa na logikę biznesową
- czy wymaga walidacji backendowej niezależnej od UI
- czy ma test pozytywny i negatywny

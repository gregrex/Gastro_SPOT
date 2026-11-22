# ADR-0002 - Reguły zamówień w warstwie domenowej

## Status

Accepted

## Kontekst

Reguły zamówień były częściowo rozproszone pomiędzy UI i serwisami, a część (np. pełna macierz przejść statusów) nie była egzekwowana po stronie serwera.

## Decyzja

Wprowadzamy `GastroSpot.Shared.Domain.OrderBusinessRules`, które centralizuje:
- walidację spójności `OrderType` vs `TableNumber/DeliveryAddress`,
- walidację pozycji zamówienia,
- wyliczanie `TotalAmount`,
- walidację przejść `OrderStatus`.

## Alternatywy

1. Pozostawienie walidacji wyłącznie w UI.
2. Duplikacja reguł w każdym serwisie osobno.
3. FluentValidation tylko na poziomie formularzy.

## Konsekwencje

**Plusy:** pojedyncze źródło prawdy, łatwiejsze testowanie i utrzymanie.  
**Minusy:** dodatkowa warstwa kodu domenowego.  
**Ryzyka:** konieczność synchronizacji komunikatów błędów z UX.

# ADR-0007 - Przechowywanie reguł biznesowych w kodzie domenowym

## Status

Accepted

## Kontekst

Reguły biznesowe były wcześniej rozproszone i częściowo ukryte w UI oraz testach, co utrudniało kontrolę regresji.

## Decyzja

Reguły krytyczne przechowujemy jako kod w `GastroSpot.Shared.Domain` (np. `OrderBusinessRules`), a ich opis i źródło prawdy dokumentujemy w `docs/business-rules.md`.

## Alternatywy

1. Reguły wyłącznie w bazie danych (constraints/procedury).
2. Reguły wyłącznie w UI.
3. Silnik reguł zewnętrzny (rules engine).

## Konsekwencje

**Plusy:** wersjonowanie reguł razem z kodem, testowalność i łatwiejsze code review.  
**Minusy:** zmiana reguły wymaga wdrożenia aplikacji.  
**Ryzyka:** brak synchronizacji dokumentacji z kodem, jeśli nie będzie aktualizowana przy zmianach.

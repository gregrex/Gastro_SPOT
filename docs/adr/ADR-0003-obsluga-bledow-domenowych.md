# ADR-0003 - Obsługa błędów domenowych przez DomainValidationException

## Status

Accepted

## Kontekst

Walidacje biznesowe używały ogólnych wyjątków (`InvalidOperationException`), co utrudniało rozróżnianie błędów domenowych od awarii technicznych.

## Decyzja

Wprowadzamy dedykowany wyjątek `DomainValidationException` z kodem reguły (`RuleCode`). Serwisy rzucają ten wyjątek dla naruszeń reguł biznesowych, bez ukrywania błędów w pustych `catch`.

## Alternatywy

1. Pozostawienie ogólnych wyjątków systemowych.
2. Wyniki typu `Result<T, Error>` zamiast wyjątków.
3. Tylko logowanie błędu i kontynuacja przepływu.

## Konsekwencje

**Plusy:** lepsza klasyfikacja błędów i testowalność reguł.  
**Minusy:** konieczność mapowania wyjątków do komunikatów UI/API.  
**Ryzyka:** część starszego kodu może nadal rzucać wyjątki ogólne.

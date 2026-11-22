# Lokalizacja i języki

## Stan obecny

Podstawowym językiem interfejsu jest polski. Aplikacja ma skonfigurowany fallback `pl` oraz zasoby `pl` i `en` w `GastroSpot.Web/Resources`. Wspólne elementy layoutu korzystają z `IStringLocalizer`; lista języków ustawień pozostaje ograniczona do `pl`, dopóki pełne tłumaczenie całego UI i dokumentów prawnych nie zostanie zatwierdzone.

## Decyzja architektoniczna

Nie dodano pozornego przełącznika języka bez pełnego tłumaczenia treści i dokumentów prawnych. Przyszła lokalizacja powinna używać zasobów .NET (`IStringLocalizer`/`.resx`) dla UI oraz osobnych wersji treści marketingowych i prawnych.

## Kryteria kolejnego etapu

- fallback `pl` dla brakującego klucza;
- osobne zasoby `pl` i `en`, bez tekstów zależnych od długości jednego języka (wspólny layout jest już objęty zasobami);
- ta sama wersja dokumentu prawnego widoczna w każdej wersji językowej;
- testy routingu, formularzy, komunikatów i layoutu na mobile dla każdego języka;
- `lang`, title, description i canonical zgodne z wybranym językiem.

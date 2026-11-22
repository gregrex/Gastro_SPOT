# ADR-0006 - Separacja modeli domenowych od kontraktów DTO

## Status

Proposed

## Kontekst

Aktualnie UI korzysta bezpośrednio z encji domenowych. To działa dla Blazor Server, ale utrudnia kontrolę kontraktów przy przyszłym API/mobile-first.

## Decyzja

Docelowo wprowadzamy osobne kontrakty:
- `Request/Response` dla transportu,
- `ViewModel` dla UI,
- mapowanie między kontraktami i encjami w warstwie aplikacyjnej.

W bieżącym etapie decyzja pozostaje **Proposed** i nie wymusza migracji istniejących ekranów.

## Alternatywy

1. Pozostanie przy encjach domenowych w całym stacku.
2. Ręczne mapowanie ad-hoc tylko tam, gdzie pojawi się API.

## Konsekwencje

**Plusy:** mniejsze sprzężenie UI z persystencją, lepsza ewolucja kontraktów.  
**Minusy:** dodatkowy koszt implementacji mapowania.  
**Ryzyka:** częściowa migracja może tymczasowo zwiększyć złożoność.

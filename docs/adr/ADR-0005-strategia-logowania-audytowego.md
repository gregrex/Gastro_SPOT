# ADR-0005 - Strategia logowania audytowego w serwisach

## Status

Accepted

## Kontekst

Operacje krytyczne (tworzenie, zmiana statusu, usuwanie) wymagają śladu audytowego z minimalnym kontekstem biznesowym.

## Decyzja

Utrzymujemy logowanie audytowe w serwisach EF w formacie:
- prefiks `AUDIT`,
- identyfikatory encji i użytkownika pośrednio przez kontekst operacji,
- jawne logi dla sukcesu i odrzuceń reguł/autoryzacji.

## Alternatywy

1. Centralny middleware audytowy bez logów w serwisach.
2. Brak standardu prefiksu i swobodne komunikaty.

## Konsekwencje

**Plusy:** spójna analiza zdarzeń i łatwiejsze śledzenie incydentów.  
**Minusy:** większa objętość logów przy dużym ruchu.  
**Ryzyka:** bez rotacji/retencji logi mogą rosnąć zbyt szybko.

# Skrypt demonstracyjny — GASTRO-SPOT

## Informacje o demo

**Czas trwania:** 10-15 minut  
**Cel:** Prezentacja kluczowych funkcji systemu zarządzania restauracjami  
**Odbiorcy:** Klient, stakeholderzy, zespół produktowy  
**Wymagania:** Uruchomiona aplikacja pod adresem http://localhost:5103

---

## Przygotowanie do demonstracji

### Krok 0: Uruchomienie aplikacji

```bash
# Terminal 1 — uruchom aplikację
cd GastroSpot.Web
dotnet run
```

Poczekaj na komunikat:
```
Now listening on: http://localhost:5103
Application started. Press Ctrl+C to shut down.
```

Otwórz przeglądarkę w trybie pełnoekranowym (F11) i przejdź do: **http://localhost:5103**

### Wskazówki dla prezentera

- Mów głośno i wyraźnie opisując każdą akcję
- Przed demo wyczyść historię przeglądarki, aby widok był świeży
- Aplikacja używa danych mock — wszystkie zmiany są bezpieczne
- Jeśli coś pójdzie nie tak — zrestartuj aplikację (`Ctrl+C` + `dotnet run`)

---

## CZĘŚĆ 1 — Dashboard (2-3 minuty)

### Scena 1.1 — Pierwsze wrażenie

> *„Przed wami GASTRO-SPOT — nowoczesny system zarządzania restauracjami. Zacznijmy od Dashboard'u, który jest centrum informacyjnym całego systemu."*

**Akcja:** Wskaż panel KPI w górnej części ekranu.

> *„Na górze widzimy cztery kluczowe wskaźniki biznesowe — KPI. Po lewej mamy łączną liczbę zamówień, obok przychód dzienny, następnie liczbę aktywnych restauracji w systemie, a po prawej — zamówienia aktualnie w toku."*

**Akcja:** Przewiń stronę w dół.

> *„Poniżej — wykres trendów zamówień z ostatnich dni. Pozwala szybko ocenić, czy biznes rośnie. Na dole ranking restauracji według aktywności."*

### Scena 1.2 — Odświeżanie danych

**Akcja:** Kliknij przycisk odświeżania (jeśli dostępny).

> *„Dashboard odświeża dane automatycznie. Możemy też wymusić odświeżenie ręcznie — przydatne podczas intensywnej pracy operacyjnej."*

---

## CZĘŚĆ 2 — Restauracje (3-4 minuty)

### Scena 2.1 — Lista restauracji

**Akcja:** Kliknij „Restauracje" w menu bocznym.

> *„Przechodzimy do zarządzania restauracjami. W systemie mamy już trzy przykładowe restauracje — Bella Italia w Warszawie, Sushi Sakura na Nowym Świecie i Burger House w Krakowie."*

**Akcja:** Wskaż kolumny tabeli.

> *„Tabela pokazuje nazwę, typ kuchni, adres i status. Możemy filtrować i sortować po każdej kolumnie — bardzo przydatne gdy zarządzamy siecią wielu lokali."*

### Scena 2.2 — Dodawanie nowej restauracji

**Akcja:** Kliknij przycisk „+ Dodaj restaurację".

> *„Pokażę teraz jak dodać nową restaurację do systemu."*

**Akcja:** Wypełnij formularz:
- Nazwa: `Pizza Roma`
- Typ kuchni: `Włoska`
- Adres: `ul. Długa 15, Gdańsk`
- Opis: `Autentyczna pizza neapolitańska`

**Akcja:** Kliknij „Zapisz".

> *„Gotowe — Pizza Roma pojawia się natychmiast na liście. Cały proces zajął kilkanaście sekund."*

### Scena 2.3 — Edycja restauracji

**Akcja:** Kliknij ikonę edycji przy „Pizza Roma".

> *„Zmiana danych jest równie prosta. Edytujemy i zapisujemy."*

**Akcja:** Zmień opis i zapisz.

---

## CZĘŚĆ 3 — Menu (2-3 minuty)

### Scena 3.1 — Przeglądanie menu

**Akcja:** Kliknij „Menu" w nawigacji.

> *„Menu to serce każdej restauracji. W module Menu zarządzamy kartą dań dla każdego lokalu osobno."*

**Akcja:** Wybierz „Bella Italia" z listy restauracji.

> *„Wybieramy Bella Italia i widzimy pełną kartę menu podzieloną na kategorie — Przystawki, Dania główne, Desery."*

### Scena 3.2 — Dodawanie pozycji menu

**Akcja:** Kliknij „+ Dodaj pozycję".

> *„Dodajemy nowe danie. Wypełniamy nazwę, opis, cenę i kategorię."*

**Akcja:** Wypełnij:
- Nazwa: `Tiramisu`
- Opis: `Klasyczny włoski deser z mascarpone`
- Cena: `18.00`
- Kategoria: `Desery`

**Akcja:** Kliknij „Zapisz".

> *„Tiramisu pojawia się w kategorii Desery. System jest gotowy do obsługi zamówień na to danie."*

---

## CZĘŚĆ 4 — Zamówienia (3-4 minuty)

### Scena 4.1 — Lista zamówień

**Akcja:** Kliknij „Zamówienia" w nawigacji.

> *„To najważniejszy moduł operacyjny — centrum zarządzania zamówieniami. Widzimy wszystkie aktualne zamówienia z kolorowym oznaczeniem statusów."*

**Akcja:** Wskaż różne kolory statusów.

> *„Niebieski — nowe zamówienie, żółty — w przygotowaniu, zielony — gotowe do wydania, szary — dostarczone, czerwony — anulowane. Jeden rzut oka i wiemy co dzieje się w kuchni."*

### Scena 4.2 — Szczegóły zamówienia

**Akcja:** Kliknij w pierwsze zamówienie na liście.

> *„Otwieramy szczegóły zamówienia. Widzimy pozycje, ceny, sumę oraz historię zmian statusu."*

### Scena 4.3 — Zmiana statusu zamówienia

**Akcja:** Znajdź zamówienie ze statusem „Nowe". Kliknij przycisk „W trakcie".

> *„Kucharz potwierdza przyjęcie zamówienia — zmieniamy status na 'W trakcie'. Kolor natychmiast się zmienia."*

**Akcja:** Kliknij „Gotowe".

> *„Danie gotowe — status 'Gotowe'. Kelner może teraz odebrać zamówienie."*

**Akcja:** Kliknij „Dostarczone".

> *„Zamówienie dostarczone do klienta. Cały cykl zamówienia zamknięty. Wszystkie zmiany statusów są rejestrowane z czasem."*

### Scena 4.4 — Filtrowanie zamówień

**Akcja:** Użyj filtrów — wybierz konkretną restaurację.

> *„W sieci restauracji filtrowanie jest kluczowe. Możemy ograniczyć widok do konkretnego lokalu lub zakresu dat."*

---

## CZĘŚĆ 5 — Raporty (2-3 minuty)

### Scena 5.1 — Przegląd raportów

**Akcja:** Kliknij „Raporty" w nawigacji.

> *„Moduł raportów dostarcza analiz biznesowych. Wykresy prezentują dane agregowane z wszystkich restauracji."*

### Scena 5.2 — Wykres przychodów

**Akcja:** Wskaż wykres przychodów.

> *„Wykres słupkowy pokazuje przychody dzień po dniu. Szybko widać które dni są najlepsze dla biznesu."*

### Scena 5.3 — Popularność dań

**Akcja:** Wskaż wykres kołowy popularności dań.

> *„Ten wykres kołowy pokazuje które dania zamawiają klienci najchętniej. Idealne do planowania menu i zakupów."*

### Scena 5.4 — Filtry raportów

**Akcja:** Zmień zakres dat w filtrze.

> *„Możemy analizować dowolny przedział czasowy — ostatni tydzień, miesiąc, kwartał. W kolejnej wersji dodamy eksport do PDF i Excel."*

---

## Podsumowanie demonstracji

> *„To był szybki przegląd GASTRO-SPOT. W ciągu kilku minut zobaczyliście pełny cykl pracy: od Dashboard'u przez dodawanie restauracji i menu, zarządzanie zamówieniami w czasie rzeczywistym, aż po analizę wyników w raportach.*

> *System zbudowany jest na .NET 10 i Blazor — najnowszych technologiach Microsoft. Działa przez przeglądarkę, bez instalacji. Wszystkie komponenty UI to Radzen.Blazor z motywem Material3 Dark — nowoczesny wygląd i bogata funkcjonalność.*

> *Co ważne — to wersja 1.0 demonstracyjna. W kolejnych wersjach planujemy logowanie użytkowników, bazę danych, eksport raportów i aplikację mobilną MAUI.*

> *Mam dla Was czas na pytania."*

---

## Pytania i odpowiedzi — przygotowanie

**P: Czy dane są bezpieczne?**  
O: Wersja v1.0 jest demonstracyjna z danymi mock. Produkcyjna wersja będzie miała uwierzytelnianie, autoryzację i szyfrowaną bazę danych.

**P: Czy obsługuje wiele restauracji?**  
O: Tak — system zaprojektowany jest dla sieci restauracji. Każda restauracja ma swoje menu i zamówienia, Dashboard agreguje dane całej sieci.

**P: Jak długo trwa wdrożenie?**  
O: Aplikacja działa przez Docker — wdrożenie na serwer to kwestia minut. Instrukcja w `docs/DEPLOY.md`.

**P: Czy działa na telefonie?**  
O: Interfejs webowy jest responsywny. Dedykowana aplikacja mobilna (MAUI) jest w planie na v1.2.

---

## Awaryjny plan B

Jeśli aplikacja przestanie odpowiadać podczas demo:

```bash
# Terminal — restart aplikacji (10 sekund)
Ctrl+C
dotnet run

# Po uruchomieniu odśwież przeglądarkę
F5
```

Dane demonstracyjne wracają automatycznie po restarcie — żadnych dodatkowych kroków nie wymaga.

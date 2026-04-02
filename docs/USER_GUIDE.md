# Podręcznik użytkownika — GASTRO-SPOT

## Wprowadzenie

GASTRO-SPOT to system zarządzania restauracjami dostępny przez przeglądarkę internetową. Umożliwia zarządzanie restauracjami, menu, zamówieniami oraz generowanie raportów. Aplikacja działa w trybie demonstracyjnym z przykładowymi danymi — wszelkie zmiany są tracone po restarcie systemu.

### Dostęp do aplikacji

Otwórz przeglądarkę i wejdź pod adres: **http://localhost:5103** (środowisko lokalne)

Zalecane przeglądarki:
- Google Chrome 120+
- Mozilla Firefox 120+
- Microsoft Edge 120+
- Safari 17+

---

## Interfejs użytkownika

### Układ ekranu

```
┌─────────────────────────────────────────────────────────┐
│  ☰  GASTRO-SPOT                              [Nagłówek] │
├──────────────┬──────────────────────────────────────────┤
│              │                                           │
│  Dashboard   │                                           │
│  Restauracje │           OBSZAR TREŚCI                   │
│  Menu        │                                           │
│  Zamówienia  │                                           │
│  Raporty     │                                           │
│  Ustawienia  │                                           │
│              │                                           │
│  [Nawigacja] │                                           │
└──────────────┴──────────────────────────────────────────┘
```

### Motyw wizualny

Aplikacja używa ciemnego motywu Material3 (Material Design 3 Dark). Jeśli preferujesz inne ustawienia, możesz je zmienić w sekcji **Ustawienia** (zmiany są aktywne tylko do restartu).

---

## Dashboard (`/`)

Dashboard to strona główna wyświetlana po wejściu do aplikacji. Prezentuje kluczowe wskaźniki KPI (Key Performance Indicators) dla wszystkich restauracji.

### Dostępne widżety

| Widżet | Opis |
|--------|------|
| **Łączna liczba zamówień** | Suma wszystkich zamówień we wszystkich restauracjach |
| **Przychód dzienny** | Szacowany przychód z bieżącego dnia |
| **Aktywne restauracje** | Liczba restauracji aktualnie przyjmujących zamówienia |
| **Zamówienia w toku** | Zamówienia o statusie "Nowe" lub "W trakcie" |
| **Wykres zamówień** | Trend zamówień w czasie (ostatnie 7 dni) |
| **Top restauracje** | Ranking restauracji według liczby zamówień |

### Odświeżanie danych

Dashboard odświeża dane automatycznie. Można też kliknąć przycisk **Odśwież** w prawym górnym rogu.

---

## Restauracje (`/restaurants`)

Moduł zarządzania restauracjami.

### Lista restauracji

Na stronie głównej modułu widoczna jest lista wszystkich restauracji z podstawowymi informacjami:
- Nazwa restauracji
- Typ kuchni
- Adres
- Status (aktywna/nieaktywna)
- Liczba pozycji menu

### Dodawanie restauracji

1. Kliknij przycisk **+ Dodaj restaurację**
2. Wypełnij formularz:
   - **Nazwa** (wymagane)
   - **Typ kuchni** (np. włoska, japońska, polska)
   - **Adres** (wymagane)
   - **Opis** (opcjonalne)
   - **Godziny otwarcia**
3. Kliknij **Zapisz**

### Edycja restauracji

1. Znajdź restaurację na liście
2. Kliknij ikonę ołówka (✏️) lub przycisk **Edytuj**
3. Zmodyfikuj dane w formularzu
4. Kliknij **Zapisz**

### Usuwanie restauracji

1. Kliknij ikonę kosza (🗑️) przy restauracji
2. Potwierdź operację w oknie dialogowym

> ⚠️ Usunięcie restauracji usuwa też powiązane pozycje menu. Tej operacji nie można cofnąć (do momentu restartu).

### Przykładowe restauracje (dane demonstracyjne)

| Restauracja | Kuchnia | Adres |
|-------------|---------|-------|
| Bella Italia | Włoska | ul. Marszałkowska 12, Warszawa |
| Sushi Sakura | Japońska | ul. Nowy Świat 45, Warszawa |
| Burger House | Amerykańska | ul. Krakowska 7, Kraków |

---

## Menu (`/menu`)

Moduł zarządzania kartą menu dla każdej restauracji.

### Wybór restauracji

Na górze strony wybierz restaurację z listy rozwijanej, aby wyświetlić jej menu.

### Struktura menu

Menu podzielone jest na **kategorie** (np. Przystawki, Dania główne, Desery, Napoje). Każda pozycja menu zawiera:
- Nazwę dania
- Opis
- Cenę
- Kategorię
- Status dostępności

### Dodawanie pozycji menu

1. Wybierz restaurację z listy
2. Kliknij **+ Dodaj pozycję**
3. Wypełnij formularz:
   - **Nazwa** (wymagane)
   - **Opis**
   - **Cena** (wymagane, w PLN)
   - **Kategoria** (wybierz istniejącą lub utwórz nową)
   - **Dostępność** (czy pozycja jest aktualnie dostępna)
4. Kliknij **Zapisz**

### Zarządzanie kategoriami

Kategorie można tworzyć, edytować i usuwać przez przycisk **Zarządzaj kategoriami** na stronie menu.

---

## Zamówienia (`/orders`)

Moduł obsługi zamówień restauracyjnych.

### Lista zamówień

Wyświetla wszystkie zamówienia ze wszystkich restauracji. Można filtrować według:
- Restauracji
- Statusu zamówienia
- Daty

### Statusy zamówień

| Status | Opis | Kolor |
|--------|------|-------|
| **Nowe** | Zamówienie złożone, oczekuje na akceptację | 🔵 Niebieski |
| **W trakcie** | Zamówienie w przygotowaniu | 🟡 Żółty |
| **Gotowe** | Zamówienie gotowe do odbioru/dostawy | 🟢 Zielony |
| **Dostarczone** | Zamówienie dostarczone do klienta | ✅ Szary |
| **Anulowane** | Zamówienie anulowane | 🔴 Czerwony |

### Zmiana statusu zamówienia

1. Kliknij w zamówienie na liście
2. W widoku szczegółów kliknij przycisk odpowiadający nowemu statusowi
3. Status zaktualizuje się natychmiast

### Szczegóły zamówienia

Kliknięcie w zamówienie otwiera panel szczegółów zawierający:
- Numer zamówienia
- Datę i godzinę złożenia
- Pozycje zamówienia z cenami
- Łączną kwotę
- Dane klienta (jeśli dostępne)
- Historię zmian statusu

### Tworzenie nowego zamówienia

1. Kliknij **+ Nowe zamówienie**
2. Wybierz restaurację
3. Dodaj pozycje menu (przycisk **+ Dodaj pozycję**)
4. Uzupełnij dane opcjonalne (numer stołu, uwagi)
5. Kliknij **Złóż zamówienie**

---

## Raporty (`/reports`)

Moduł analityczny z wykresami i zestawieniami.

### Dostępne raporty

| Raport | Opis |
|--------|------|
| **Przychody** | Wykresy przychodów w czasie (dzień/tydzień/miesiąc) |
| **Zamówienia** | Liczba zamówień wg restauracji i czasu |
| **Popularność dań** | Ranking najczęściej zamawianych pozycji |
| **Statusy zamówień** | Rozkład zamówień wg statusu (wykres kołowy) |

### Filtry raportów

- **Zakres dat** — wybierz przedział czasowy
- **Restauracja** — filtruj dane dla konkretnej restauracji lub wyświetl wszystkie
- **Grupowanie** — dzień / tydzień / miesiąc

### Eksport danych

> Funkcja eksportu do PDF/Excel planowana w v1.1.0.

---

## Ustawienia (`/settings`)

Panel ustawień aplikacji.

> ⚠️ **Ważne:** Ustawienia są przechowywane wyłącznie w pamięci przeglądarki i nie są zapisywane trwale. Po odświeżeniu strony lub restarcie aplikacji powracają do wartości domyślnych.

### Dostępne ustawienia

| Ustawienie | Opcje | Domyślnie |
|------------|-------|-----------|
| Motyw | Ciemny / Jasny | Ciemny (Material3 Dark) |
| Język interfejsu | Polski / English | Polski |
| Waluta | PLN / EUR / USD | PLN |
| Format daty | DD.MM.YYYY / YYYY-MM-DD | DD.MM.YYYY |
| Strefa czasowa | Europa/Warszawa | Europa/Warszawa |

---

## Często zadawane pytania (FAQ)

**P: Czy mogę się zalogować?**
O: Aplikacja w wersji v1.0.0 nie wymaga logowania. System uwierzytelniania planowany jest w kolejnych wersjach.

**P: Czy moje zmiany są zapisywane?**
O: Zmiany (dodawanie restauracji, zamówień itp.) są aktywne do momentu restartu aplikacji. Dane nie są trwale zapisywane w bazie danych.

**P: Jak przywrócić dane demonstracyjne?**
O: Wystarczy zrestartować aplikację — dane seed są automatycznie ładowane przy każdym uruchomieniu.

**P: Czy aplikacja działa na telefonie?**
O: Interfejs webowy jest responsywny. Dla urządzeń mobilnych planowana jest dedykowana aplikacja MAUI.

**P: Co oznacza błąd "Połączenie utracone"?**
O: Blazor Server wymaga stałego połączenia WebSocket. Sprawdź połączenie internetowe i odśwież stronę.

# Standardy UI/UX — GASTRO-SPOT

---

## 1. Zasady ogólne

- język UI: **polski**
- styl: nowoczesny, prosty, operacyjny
- priorytet: czytelność, przewidywalność, mała liczba decyzji dla użytkownika
- układ: nagłówek strony + krótki opis + główne akcje + treść

---

## 2. Komponenty

### 2.1 Preferowane komponenty

- `RadzenButton`
- `RadzenDataGrid`
- `RadzenCard`
- `RadzenChart`
- `RadzenDropDown`
- `RadzenTextBox`

### 2.2 Stany ekranów

Na stronach ładujących dane należy używać wspólnego zestawu:

- `GSLoadingState`
- `GSEmptyState`
- `GSErrorState`

Nie należy mieszać lokalnych alertów Bootstrap i niestandardowych pustych ekranów, jeśli można użyć komponentów bazowych.

---

## 3. Formularze

- etykiety i komunikaty walidacyjne po polsku
- akcja główna po prawej lub na końcu formularza
- błędy walidacyjne blisko pola
- brak „martwych” przycisków i akcji bez implementacji
- podczas zapisu blokada wielokliku i czytelny stan `_saving`

---

## 4. Tabele i listy

- domyślnie wspierać sortowanie i paginację dla większych list
- filtry i wyszukiwarki umieszczać nad listą
- akcje destrukcyjne zawsze z potwierdzeniem
- statusy pokazywać jako badge, nie surowy enum

---

## 5. Empty / loading / error

### Loading

- jeden czytelny komunikat
- bez migotania UI i bez pustych dziur w layoucie

### Empty

- krótki tytuł
- jednozdaniowe wyjaśnienie
- opcjonalna akcja, jeśli użytkownik ma uprawnienia

### Error

- komunikat zrozumiały dla użytkownika
- bez stack trace
- przycisk retry tam, gdzie ma sens

---

## 6. Dostępność

- nagłówki w logicznej kolejności
- sensowne etykiety przycisków i pól
- wystarczający kontrast
- brak polegania wyłącznie na kolorze dla statusów
- kluczowe akcje muszą być osiągalne klawiaturą

---

## 7. Responsywność

- mobile-first tam, gdzie to praktyczne
- listy i KPI muszą składać się bez poziomego scrolla na małych ekranach
- akcje ważne utrzymywać w górnej części ekranu

---

## 8. Antywzorce

- mieszanie PL i EN w jednym widoku
- surowe enumy w UI
- różne wzorce empty/error state dla podobnych ekranów
- ukryte błędy tylko w toastach bez stanu na stronie
- lokalne style inline, jeśli istnieje już wspólny styl systemowy

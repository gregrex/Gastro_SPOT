# Decyzje prawne i blokery produkcyjne

## Wymaga decyzji właściciela usługi / prawnika

1. Czy GBCOM jest usługodawcą i administratorem danych, czy procesorem dla klientów restauracyjnych.
2. Czy usługa może być oferowana konsumentom, czy wyłącznie organizacjom B2B.
3. Aktualny odpis KRS i zgodność danych spółki przed publikacją dokumentów.
4. Adresy reklamacji, supportu, dostępności i ewentualnego DSA.
5. Region VPS, dostawcy backupu oraz ewentualne transfery poza EOG.
6. Okresy retencji danych operacyjnych, logów i backupów.
7. Status mikroprzedsiębiorcy i zastosowanie Polskiego Aktu o Dostępności.

## Stan techniczny

- Publiczne strony prawne mają wersje robocze i polskie aliasy.
- Produkcja odmawia startu, jeżeli wymagane pola `LegalCompliance` są puste.
- Płatności, reklamy, CMP, AI i UGC nie są aktywne.
- Eksport danych, usunięcie konta oraz centrum prywatności z rejestrem żądań i statusami są dostępne. Usunięcie konta anonimizuje rejestr żądań. Automatyczna retencja jest zaimplementowana dla zakończonych żądań, ale pozostaje wyłączona do czasu zatwierdzenia wartości produkcyjnych. Rejestracja wymaga akceptacji Regulaminu i Polityki prywatności, a system zapisuje ich wersję, czas, źródło i adres IP.

Formalne zatwierdzenie treści przez administratora i prawnika jest wymagane przed zdjęciem blokady produkcyjnej.

# Backlog refaktoryzacji — GASTRO-SPOT

Ten backlog zawiera **pozostałe usprawnienia niskiego i średniego ryzyka**, które nie blokują bieżącej gotowości operacyjnej, ale poprawią utrzymywalność i spójność w kolejnych iteracjach.

---

## 1. UI / UX

| Priorytet | Obszar | Opis |
|---|---|---|
| Średni | Design system | Dalsze ograniczanie lokalnych stylów i ujednolicanie widoków formularzy |
| Średni | Mobile UX | Osobny przegląd ergonomii MAUI po kolejnej rundzie funkcjonalnej |

---

## 2. Bezpieczeństwo

| Priorytet | Obszar | Opis |
|---|---|---|
| Niski | CAPTCHA | Dodatkowa warstwa ochrony auth dla publicznego wdrożenia |
| Niski | Staff assignment | Jeśli biznes tego wymaga, dodać relację `Staff ↔ Restaurant` zamiast samego `CreatedByUserId` |

---

## 3. Architektura i kod

| Priorytet | Obszar | Opis |
|---|---|---|
| Średni | Dokumentacja architektury historycznej | Uporządkować starsze dokumenty, które opisują wcześniejsze mock/in-memory podejście |
| Średni | Komponentyzacja formularzy | Rozważyć dalsze wyciąganie wspólnych sekcji formularzy |
| Niski | Logi i telemetry | Dodać bardziej formalny monitoring aplikacyjny, jeśli wdrożenie będzie publiczne |

---

## 4. DevOps

| Priorytet | Obszar | Opis |
|---|---|---|
| Średni | Observability | Rozważyć centralizację logów i alerting |
| Niski | Backup policy | Sformalizować backup/restore PostgreSQL pod konkretne środowisko produkcyjne |

---

## 5. Zasada pracy z backlogiem

- nie mieszać backlogu refaktoryzacyjnego z krytycznymi poprawkami bezpieczeństwa
- każdą pozycję backlogu wdrażać z buildem i odpowiednimi testami
- przenosić element z backlogu do planu aktywnego dopiero wtedy, gdy ma jasno zdefiniowany zakres

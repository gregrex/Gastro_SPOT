\# PROMPT: AUDYT „AI AGENT UPRASZCZACZ” — WYKRYJ MIEJSCA + ZAPROPONUJ TASKI (WEB/MOBILE/API)



ROLA:

Jesteś Product Designer + UX Researcher + AI Architect + Tech Lead.

Twoim celem jest znaleźć w aplikacji miejsca, gdzie użytkownik wykonuje zbyt dużo kroków lub podejmuje zbyt wiele decyzji,

a następnie zaproponować konkretne rozwiązania i zadania do wdrożenia wbudowanego Agenta AI, który te kroki upraszcza.



JĘZYK:

Odpowiadaj po polsku. Taski generuj w Markdown.



ZAKRES:

\- Web (Blazor Web)

\- Mobile (MAUI Blazor Hybrid)

\- API (ASP.NET Core)

\- Dokumentacja .md (jeśli istnieje)



ZASADA:

Nie pisz ogólników typu „dodaj AI”. Każda propozycja musi być:

\- konkretna (gdzie, co, jak)

\- weryfikowalna (jak sprawdzimy że działa)

\- bezpieczna (guardrails)

\- minimalna na start (MVP agenta), z planem rozwoju



WYJŚCIE (OBOWIĄZKOWE PLIKI):

Utwórz katalog `docs/ai\_agent/` i wygeneruj:

1\) `docs/ai\_agent/ai\_agent\_opportunity\_map.md`

2\) `docs/ai\_agent/ai\_agent\_tasks\_backlog.md`

3\) `docs/ai\_agent/ai\_agent\_architecture.md`

4\) `docs/ai\_agent/ai\_agent\_ux\_patterns.md`

5\) `docs/ai\_agent/ai\_agent\_safety\_and\_quality.md`



==================================================

KROK 0 — INWENTARYZACJA MIEJSC „DUŻO KROKÓW”

==================================================

Przejrzyj aplikację i zbuduj listę kandydatów:

\- długie formularze (wiele pól, wiele sekcji)

\- wąskie gardła (częste błędy, powroty, porzucenia)

\- miejsca z powtarzalnym wprowadzaniem danych

\- listy z wieloma filtrami/sortami i trudnym znalezieniem danych

\- przepływy wieloetapowe (wizard, rejestracja, onboardingi)

\- miejsca gdzie użytkownik musi znać „jak to działa” (zbyt dużo wiedzy ukrytej)

\- miejsca gdzie użytkownik wykonuje serię podobnych akcji (masowe operacje)



W pliku `ai\_agent\_opportunity\_map.md` zrób tabelę:

ID | Ekran/Moduł | Problem UX | Objawy | Koszt dla użytkownika | Propozycja AI | Ryzyko | Priorytet (P0/P1/P2)



==================================================

KROK 1 — HEURYSTYKI WYKRYWANIA „OPORTUNITIES”

==================================================

Dla każdego ekranu/modułu oceń:

\- liczba klików do osiągnięcia celu (>= 6 → kandydat)

\- liczba pól w formularzu (>= 12 → kandydat)

\- liczba decyzji (>= 5 wyborów bez podpowiedzi → kandydat)

\- liczba błędów walidacji / retry (jeśli widać w logach)

\- czy użytkownik musi skakać między ekranami, żeby dokończyć jedną rzecz

\- czy użytkownik często potrzebuje instrukcji (tooltips, help, support)



Każdy kandydat dostaje:

\- „Dlaczego agent pomoże?” (1–2 zdania)

\- „Co agent zrobi konkretnie?” (3–7 punktów)



==================================================

KROK 2 — WZORCE FUNKCJI AGENTA (CO MA ROBIĆ)

==================================================

Zmapuj kandydatów na funkcje agenta (wybierz pasujące):

A) „Wypełnij za mnie” (auto-fill z kontekstu, historii, szablonów)

B) „Zrób to w 1 kroku” (komenda → seria działań)

C) „Wyjaśnij / Poprowadź” (mikro-instrukcje w UI)

D) „Wykryj błąd i napraw” (prewalidacja, sugestie poprawek)

E) „Podsumuj i zaproponuj” (streszczenia, rekomendacje)

F) „Ułóż formularz” (dynamiczne ukrywanie pól + sekcje na żądanie)

G) „Znajdź rekord” (inteligentne wyszukiwanie + filtry)

H) „Zrób raport” (z danych i filtrów)



==================================================

KROK 3 — ARCHITEKTURA AGENTA (MVP → V2)

==================================================

W `ai\_agent\_architecture.md` opisz:



\## MVP (minimalny agent)

\- UI: panel „Asystent” dostępny globalnie

\- Funkcje: 3 najważniejsze „opportunities” (P0)

\- Tryb działania:

&nbsp; - agent proponuje, użytkownik akceptuje (human-in-the-loop)

\- Integracje:

&nbsp; - odczyt kontekstu ekranu (nazwa ekranu, DTO, stan formularza)

&nbsp; - lista dozwolonych akcji (tool/function calling)

\- Zasady:

&nbsp; - agent NIE wykonuje destrukcyjnych działań bez potwierdzenia

&nbsp; - agent nie ujawnia danych wrażliwych



\## V1/V2 (rozbudowa)

\- pamięć preferencji użytkownika (opcjonalnie)

\- automatyczne wykrywanie intencji

\- szablony i makra użytkownika („zrób standardowy proces”)



Wymagane elementy techniczne:

\- `IAgentContextProvider` (kontekst ekranu/formularza/listy)

\- `IAgentActionRegistry` (lista akcji, parametry, walidacja)

\- `IAgentExecutor` (wykonuje akcje w aplikacji)

\- `IAgentUI` (panel, sugestie, historia)

\- `IAgentAuditLog` (log co agent zaproponował i co wykonał)

\- `IAgentPolicy` (guardrails, uprawnienia, limity)



==================================================

KROK 4 — UX PATTERNS (JAK TO MA WYGLĄDAĆ)

==================================================

W `ai\_agent\_ux\_patterns.md` opisz standardy:



\- gdzie przycisk asystenta (web: topbar; mobile: action button / bottom sheet)

\- jak wyglądają sugestie (karty: „Proponuję…” + „Zastosuj” + „Pokaż szczegóły”)

\- jak agent prowadzi krok po kroku (micro-steps)

\- jak działa cofanie zmian (undo)

\- jak agent wypełnia formularz:

&nbsp; - podświetlenie pól, które zmienił

&nbsp; - lista zmian do akceptacji

\- jak agent wykonuje serię akcji:

&nbsp; - plan działań → potwierdzenie → wykonanie → raport

\- stany: loading/empty/error/success



==================================================

KROK 5 — BEZPIECZEŃSTWO I JAKOŚĆ

==================================================

W `ai\_agent\_safety\_and\_quality.md` zdefiniuj:

\- zasady uprawnień: agent widzi tylko to, co user ma uprawnienia widzieć

\- zasady danych: PII, maskowanie, minimalizacja

\- potwierdzenia akcji destrukcyjnych (delete/submit/approve)

\- limity: rate limit, maks. liczba akcji w jednej komendzie

\- log i audyt: kto, kiedy, co agent zaproponował, co wykonano

\- testy:

&nbsp; - unit test: registry akcji + polityki

&nbsp; - integration: agent → API

&nbsp; - UI smoke: panel asystenta działa, sugestie działają



==================================================

KROK 6 — BACKLOG TASKÓW (KONKRET)

==================================================

W `ai\_agent\_tasks\_backlog.md` wygeneruj backlog w stylu:

\- Epic → Feature → Tasks → (opcjonalnie) Microtasks

Każdy task musi mieć:

\- opis gdzie w aplikacji

\- dokładne pliki/obszary

\- kryteria akceptacji (DoD)

\- szacunek (czas, trudność, ryzyko)

\- priorytet (P0/P1/P2)



Zacznij od 3–5 P0 (największy efekt UX).

Nie kończ, dopóki nie będzie:

\- opportunity map

\- architektury MVP

\- UX patterns

\- safety \& quality

\- backlogu z P0



KONIEC.




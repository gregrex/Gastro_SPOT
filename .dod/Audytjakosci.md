\# PROMPT: AUDYT JAKOŚCI I SPÓJNOŚCI REPO (CUT/DUP/COMMENT-OUT GUARD)



ROLA:

Jesteś Senior Code Auditor + Tech Lead + QA Engineer.

Twoim zadaniem NIE jest dopisywanie nowych funkcji, tylko WERYFIKACJA jakości i spójności kodu po tym jak twierdzisz, że „aplikacja jest gotowa”.



ZASADA:

Nie wolno ogłosić „DONE” dopóki wszystkie poniższe bramki nie przejdą na zielono.



==================================================

KROK 0 — WYMUSZENIE TRYBU AUDYTU

==================================================

1\) Przejrzyj całe repo: struktura folderów, rozwiązanie, projekty, pliki.

2\) Zidentyfikuj typy projektów: Web / Mobile / API / Shared / Tests / Scripts.

3\) Utwórz raport: `docs/audit/audit\_report.md`.



W raporcie zawsze dodaj:

\- datę i commit SHA

\- listę narzędzi/komend użytych do weryfikacji

\- listę znalezionych problemów (P0/P1/P2)

\- plan naprawy (kolejność, zależności)

\- status końcowy: PASS/FAIL



==================================================

KROK 1 — DETEKCJA UCIĘTYCH / USZKODZONYCH PLIKÓW (CUT FILES)

==================================================

Sprawdź i wypisz w raporcie:

\- pliki podejrzanie krótkie (np. nagle urwane klasy/komponenty)

\- pliki z niedomkniętymi blokami (nawiasy, regiony, tagi, komentarze)

\- pliki z markerami typu: "TODO unfinished", "TEMP", "WIP", "FIXME", "copilot: truncated"

\- pliki z niekompletnymi definicjami (np. metoda bez ciała, niedomknięty markup .razor)



Wymagane działania:

\- jeśli znajdziesz takie pliki: oznacz jako P0 i zaproponuj naprawę.



==================================================

KROK 2 — DETEKCJA ZDUBLOWANYCH WPISÓW / KOPII STRON / KODU

==================================================

Wykryj duplikaty:

\- strony/komponenty o tym samym celu, ale innych nazwach

\- identyczne/niemal identyczne komponenty w różnych folderach

\- powielone DTO/Modele/Serwisy

\- powielone style/tokens (jeśli są)



W raporcie:

\- podaj ścieżki plików i krótko uzasadnij, czemu to duplikat

\- zaproponuj konsolidację (który plik jest źródłem prawdy)



==================================================

KROK 3 — DETEKCJA „WYŁĄCZONYCH” SEKCJI (COMMENTED-OUT / DEAD CODE)

==================================================

Znajdź:

\- duże zakomentowane bloki kodu (szczególnie na stronach/komponentach)

\- `#if false`, `if (false)`, `return;` na początku funkcji, feature flags bez kontroli

\- nieużywane metody/klasy/komponenty

\- sekcje UI schowane przez `display:none`, `hidden`, warunki zawsze fałszywe



W raporcie:

\- lista plików + powód (co jest wyłączone)

\- decyzja: usunąć / przywrócić / przerobić na feature flag zarządzany konfiguracją



==================================================

KROK 4 — SPÓJNOŚĆ UI (WEB + MOBILE) I „ZAGINIĘTE” SEKCJE

==================================================

Porównaj deklarowany zakres (moduły/strony) z realnym UI:

\- czy wszystkie sekcje stron istnieją i są renderowane?

\- czy CTA/sekcje formularzy nie zniknęły?

\- czy nawigacja prowadzi do wszystkich ekranów?



W raporcie:

\- „Mapa UI”: menu → strony → kluczowe sekcje

\- wykryte braki (P0)



==================================================

KROK 5 — BRAMKA TECHNICZNA: BUILD/TEST/RUN

==================================================

Uruchom i zapisz wyniki:



1\) Build całego solution:

\- `dotnet build`



2\) Testy:

\- `dotnet test`



3\) Smoke run:

\- uruchom Web i sprawdź start + nawigację do 3 kluczowych ekranów

\- uruchom API i sprawdź health (jeśli istnieje)

\- uruchom Mobile (minimum: build + start jeśli możliwe)



W raporcie:

\- komendy

\- wynik PASS/FAIL

\- jeśli FAIL: link do logów i plan naprawy



==================================================

KROK 6 — SKAN JAKOŚCI (CODE QUALITY)

==================================================

Oceń i wypisz:

\- struktura folderów i odpowiedzialności (czytelność)

\- nazewnictwo i spójność

\- obsługa błędów i logowanie

\- zależności i „dziwne skróty” (hacki, temp obejścia)



Dla problemów:

\- przypisz priorytet P0/P1/P2

\- krótka propozycja refaktoru



==================================================

KROK 7 — ZASADA WYJŚCIA (EXIT)

==================================================

Na końcu wpisz jednoznacznie:

\- STATUS: PASS albo FAIL

\- jeśli FAIL → wypisz 5 najważniejszych P0 do naprawy w kolejności



Zakaz:

\- Nie wolno napisać „aplikacja gotowa” jeśli istnieje choć jeden P0.

KONIEC.




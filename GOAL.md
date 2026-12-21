# GASTRO_SPOT — cel workera

<!-- NADZOR30 -->
## Przegląd kierownika 2026-12-21T08:13:02 • RTX • READY • lokalnie

Ostatni pełny raport obejmuje 310 testów jednostkowych, pięć integracyjnych i cztery testy przepływu. Późniejsze zakończenie procesu zawiera tylko zapowiedź zmiany modyfikatorów dostępu. Nie ma wyniku tej zmiany. [Źródło z 20.12.2026](file:///D:/AI-Management/kierownik/Sprawy/GASTRO_SPOT-e1f9f590/reports/NADZOR30-20261220/wyniki.md)

**Bieżące polecenie.** Najpierw ustal, co zapisano w ostatniej próbie i czy projekt się kompiluje. Sprawdź konfigurowalny limit oraz upływ okna w testach z wstrzykiwanym zegarem i atrapą połączenia. Popraw wyłącznie potwierdzony brak.

**Dowód odbioru.** Przy małym sztucznym limicie sprawdź akceptację, odmowę po przekroczeniu oraz ponowienie po zwolnieniu miejsca. Test na sterowanym zegarze ma powtarzalnie wykazać 429 i powrót po upływie okna. Porównaj regresję 310, 5 i 4 z nowymi testami.

**Granice.** Bez obciążania działającego serwera, równoległego ruchu sieciowego i modyfikacji cudzych usług. Nie przypisuj konkretnego statusu transportu bez dowodu. Pracuj na danych syntetycznych w izolacji. Sprawdzaj decyzje w sprawie co godzinę i przed zamknięciem. Po polsku zapisz raport, changes.md i status.md. Zakończ COMPLETE albo BLOCKED z powodem. Wydanie pozostaje wstrzymane. Bez publikacji, Git, Actions, 3D, kosztów i zmian wspólnych środowisk. Nie uruchamiaj innych workerów.
<!-- /NADZOR30 -->

<!-- CYBER-20261217 -->
**Bezpieczeństwo • GASTRO_SPOT.** Odczytaj D:\AI-Management\kierownik\Sprawy\GASTRO_SPOT-e1f9f590\MANAGER-CYBER-20261217.md. Pilne P0 mają pierwszeństwo. Pozostałe kontrole wykonaj w przydzielonej turze bezpieczeństwa, przed wydaniem. Zachowaj HOLD i zakaz publikacji w tej turze. Bez Git, 3D i testów produkcji.
<!-- /CYBER-20261217 -->


<!-- AUDYT-DANYCH-20261216 -->
**Zadanie kierownika dla GASTRO_SPOT.** Przy najbliższym przeglądzie przeczytaj plik D:\AI-Management\kierownik\Sprawy\GASTRO_SPOT-e1f9f590\MANAGER-AUDYT-DANYCH-20261216.md i potwierdź przyjęcie w changes.md. Po bieżącym teście sprawdź dane, listy, indeksy, historię dokumentów i uprawnienia przed wydaniem. Raport po polsku w sprawie projektu. Zachowaj priorytety i HOLD. Bez 3D, Git i zmian produkcji.
<!-- /AUDYT-DANYCH-20261216 -->


## Język i przydział • 15.12.2026 • RTX

**Odpowiadaj po polsku.** Po polsku pisz też pytania, wyjaśnienia, aktualizacje w terminalu, raporty i wpisy w dziennikach. Zachowuj oryginalną składnię kodu, poleceń, ścieżek, identyfikatorów i pól maszynowych. Surowe komunikaty błędów przytaczaj z polskim objaśnieniem.

**Pierwszy krok.** Na testowym lokalu ustaw menu, przyjmij zamówienie, zmień status i sprawdź realizację. Powtórz po utracie łączności bez duplikacji zamówienia.

**Praca po przydzieleniu slotu.** Właściciel uruchamia lub wznawia /goal. Sam wolny slot nie uruchamia sesji. Powyższy przydział ma pierwszeństwo przed historycznymi sugestiami sprzętu. Przy ręcznym wznowieniu pomiń starsze pauzy organizacyjne, zachowaj ograniczenia produktu i nowsze decyzje. Nie uruchamiaj innych workerów ani drugiej sesji tego projektu.

- Na starcie, po wznowieniu i co godzinę sprawdzaj w `D:\AI-Management\kierownik\Sprawy\GASTRO_SPOT-e1f9f590` pliki status.md, changes.md, MANAGER-*.md i questions/*.answer.md. Odnotuj wynik i czas w changes.md. Porównaj stan plików, działające zadania i ostatnie dowody. Jeśli pierwszy krok już wykonano, przejdź do następnego niezaliczonego kryterium planu.
- Najpierw działanie i obsługa błędów, potem grafika i UI/UX. Pracuj na hoście bez Dispatchera, Git i GitHub Actions. Testuj w izolacji zgodnie z projektem, używając Dockera do usług i emulatora do aplikacji mobilnych. Nie zmieniaj cudzych środowisk. Przydział nie rozszerza uprawnień do publikacji.
- Po etapie uzupełnij status.md i dopisz do changes.md model, sesję, pliki, testy, wyniki, pozostałe braki i czas do następnego wyniku. Pytanie zapisz osobno w questions z ID, opcjami, rekomendacją i dowodem. Kontynuuj niezależne kroki. Gdy nic więcej nie można zrobić, zapisz `Status: BLOCKED`, warunek wznowienia i następny krok, po czym zakończ turę i zwolnij slot. `Status: COMPLETE` wymaga pełnego odbioru zakresu.

## Źródło i katalog roboczy

Produkt: aplikacja gastronomiczna. GASTRO-SPOT — zarządzanie restauracjami w Blazor .NET 10 z SQLite/PostgreSQL; zakres z menu, obsługi lokalu i zamówień.
Źródło: D:\Projects\GASTRO_SPOT
Katalog roboczy: D:\Projects\GASTRO_SPOT; lokalny Windows Codex CLI działa bezpośrednio na tym projekcie, z profilem i CODEX_HOME właściciela. Docker służy wyłącznie do testów/usług projektu, gdy wymaga tego jego dokumentacja.
Stan bazowy: branch master, HEAD 5a2a0e1, niezapisane pozycje właściciela przed plikami portfolio 1, upstream ahead 2, behind 0, ostatni commit 2026-11-22 — chore: synchronize workspace changes and cleanup repository state.
Rekomendowany worker: RTX — iteracyjna implementacja i szybsza pętla lokalna, model q4. Właściciel może wybrać AMD lub RTX.

## Stan, dowody i ograniczenia

Dawny opis foodtruck marketplace nie przesądza aktywnego zakresu zarządzania restauracją.

W tej turze sprawdzono strukturę, stan Git oraz obecność instrukcji, dokumentacji i katalogów testów. Nie uruchomiono budowy, testów Docker, emulatora, agentów ani publikacji. Wykryte ścieżki: instrukcje/dokumenty: README.md, docker_dev/README.md; manifesty: Dockerfile, GastroSpot.Infrastructure/GastroSpot.Infrastructure.csproj, GastroSpot.MauiApp/GastroSpot.MauiApp.Shared/GastroSpot.MauiApp.Shared.csproj, GastroSpot.MauiApp/GastroSpot.MauiApp.Web/GastroSpot.MauiApp.Web.csproj, GastroSpot.MauiApp/GastroSpot.MauiApp.sln, GastroSpot.MauiApp/GastroSpot.MauiApp/GastroSpot.MauiApp.csproj, GastroSpot.Shared/GastroSpot.Shared.csproj, GastroSpot.Web/GastroSpot.Web.csproj; testy (nazwy/ścieżki, bez uruchomienia): SPECYFIKACJA FUNKCJONALNA_ GASTRO-SPOT.docx, _AUDYT_PORZADKOWANIA/TESTY_PO.md, _AUDYT_PORZADKOWANIA/TESTY_PRZED.md, docs/06_STRATEGIA_TESTOW.md, docs/adr/ADR-0004-strategia-testow-warstwowych.md, docs/advertising/06-testing.md, docs/legal/15-raport-testow-prawnych.md, docs/payments/07-testing.md.

Materiały do odczytu:
- README.md
- pelenopis.md
- plandokonczenia.md
- braki.md
- docs/
- tests/

## Najbliższy osiągalny cel

Odebrać konfigurację lokalu, menu, przyjęcie i realizację zamówienia

Przed zmianą przeczytaj AGENTS.md, README, logi managera i istniejące testy. Informacje o historii Git zapewnia kierownik; nie uruchamiaj poleceń Git. Jeśli aktualny kod przeczy temu skrótowi, zachowaj dowody i zgłoś rozbieżność.

## Kryteria ukończenia

1. Cel został osiągnięty na podstawie zmienionych plików i zapisanych dowodów.
2. Uruchom testy i usługi projektu przez normalne Docker/Compose hosta, jeśli to właściwa konfiguracja. Codex pracuje w sesji hosta; nie uruchamiaj go w osobnym kontenerze. Dla aplikacji mobilnej użyj emulatora hosta; jeśli go brak, zapisz blokadę. Nie deklaruj nieuruchomionego testu.
3. Zapisz zmienione ścieżki, komendy walidacji, wyniki i ograniczenia w logach managera. Nie wykonuj poleceń ani czynności Git; repozytorium obsługuje kierownik.
4. Zapisuj status i historię prac w logach managera. Nie wykonuj żadnych operacji Git; Git obsługuje wyłącznie kierownik.
5. Po ukończeniu warstwy funkcjonalnej, następnie UI/UX, i zaliczeniu walidacji publikuj gotowy produkt/usługę na przypisany VPS przez SSH, korzystając z dostępnego lokalnie bezpiecznego mechanizmu poświadczeń; obejmuje to stronę, backend i usługi projektu. Dla klienta mobilnego wykonaj build i walidację na emulatorze, a jego usługi/backend publikuj na VPS przez SSH. Odczytaj zatwierdzony host, konto i ścieżkę z dokumentacji projektu oraz D:\Projects\Prompty; nie zgaduj celu. Wykonaj backup, użyj sprawdzonego rollbacku i zapisz wersję, komendy bez sekretów oraz wynik health check. Brak przypisanego hosta/ścieżki lub bezpiecznych poświadczeń/rollbacku zgłoś kierownikowi jako konkretną blokadę wdrożenia i kontynuuj pozostałe prace. Publikacja przez SSH na przypisany VPS jest zatwierdzona z góry i nie wymaga osobnej zgody przy każdym wdrożeniu; pozostałe bramki jakości, legal, prywatności i bezpieczeństwa nadal obowiązują. Zakupy i wysyłka danych wymagają osobnej zgody.

## Ocena opłacalności i potencjalnych zysków

- Wstępny nakład do kandydata produkcyjnego: 45–120 osobodni (około 2–6 osobomiesięcy), przy założeniu 1 doświadczonego wykonawcy pracującego 20 dni/miesiąc. Zakres ma niepewność co najmniej ±50%, pochodzi ze strukturalnej oceny portfolio z 15.11.2026 i nie uwzględnia czasu oczekiwania na umowy, sprzęt, treści, prawników ani klientów.
- Uproszczony model przychodu do sprawdzenia: płatna aplikacja, abonament lub licencja; wymaga testu popytu i kosztów utrzymania.
- Potencjalny zysk pieniężny: obecnie nie da się go wiarygodnie wyliczyć z dostępnych lokalnych dowodów. Nie znaleziono potwierdzonej liczby klientów, ceny, konwersji, kosztu pozyskania ani kosztu miesięcznej obsługi. Nie przedstawiaj wymyślonej kwoty jako prognozy.
- Wymagane w tej pracy: przygotować scenariusze 12-miesięczne niski/bazowy/wysoki. Koszt inwestycji = osobodni do produkcji × pełny koszt osobodnia + jednorazowe koszty uruchomienia. Zysk netto w 12 miesięcy = przychód × marża kontrybucyjna − CAC nowych klientów − koszty stałe usług/hostingu/licencji/supportu − koszt inwestycji. ROI = zysk netto / koszt inwestycji. Próg rentowności licz jako (koszt inwestycji + koszty stałe horyzontu) / (kontrybucja na płacącego klienta − CAC na nowego klienta), tylko jeśli mianownik jest dodatni. Okres zwrotu = koszt inwestycji / miesięczny zysk operacyjny po kosztach zmiennych i stałych, tylko gdy zysk jest dodatni. Podaj źródła ceny, popytu, marży, CAC, kosztów i stawki pracy; oznacz założenia, policz widełki i sensitivity. Nie wymyślaj liczb; gdy brakuje stawki właściciela, poproś kierownika lub pokaż wynik jako funkcję zmiennej. Do sensitivity można użyć wyłącznie jako zewnętrznego benchmarku 1 000–1 300 PLN netto/dzień dla senior B2B w Polsce, z rozbiciem na technologię i cytowaniem [ITDS 2025–2026](https://itds.pl/news/developer-salary-poland/). Benchmark nie jest kosztem właściciela, nie zawiera VAT ani całkowitego narzutu pracodawcy i nie wycenia designu, treści, prawników, marketingu, sprzętu ani operacji.
- Jeśli brakuje dowodów popytu lub kosztów, status opłacalności ustaw jako nierozstrzygnięty, zapisz wnioski do Sprawy projektu i zapytaj kierownika o brakujące dane. Nie kupuj usług ani nie kontaktuj klientów.
- Bramka inwestycyjna: pełną produkcję rekomenduj tylko przy dodatnim bazowym zysku netto 12m opartym na dowodach cen, popytu i kosztów. Jeśli scenariusz bazowy jest ujemny lub kluczowe dane są niepotwierdzone, nie rozszerzaj nakładu; przedstaw kierownikowi ograniczoną walidację, pivot albo wstrzymanie inwestycji. Kontynuuj wyłącznie prace, które w istniejącym zakresie redukują niepewność bez zakupów, kontaktu z klientami lub wdrożenia.

## Walidacja i stop

Kontynuuj cel do spełnienia kryteriów albo rzeczywistej blokady. Po zgłoszeniu blokady zapisz pytanie i zakończ turę. Nie nadpisuj zmian właściciela, nie stage’uj całego repo i nie dołączaj sekretów.
Uruchomienie Codexa: `startAMDcodex.ps1` albo `startRTXcodex.ps1`; skrypty korzystają z lokalnego profilu Strata i bieżącego CODEX_HOME właściciela, a YOLO dotyczy tej sesji hosta. Sesje Codexa uruchomione z osobnych katalogów projektów mogą działać równolegle. Skrypty nie tworzą blokad; właściciel koordynuje sesje. Pracuj wyłącznie nad tym projektem i zachowaj cudze/istniejące zmiany.
Logi produktu i sesji zapisuj poza repozytorium: bezpośrednio w folderze Sprawy projektu i Sesje projektu pod D:\AI-Management\kierownik. Nie zapisuj sekretów. Użyj dokładnego ID bieżącej sesji Codex.
GOAL.md i skrypty startowe są plikami portfolio w katalogu projektu. Zachowaj je w repozytorium jako pliki projektu i uruchamiaj wybrany skrypt AMD/RTX; nie używaj centralnego workera kontenerowego.

## Komunikacja i historia

Prowadź `status.md` i `changes.md` w D:\AI-Management\kierownik\Sprawy\GASTRO_SPOT-e1f9f590 oraz oddzielny plik Markdown dla każdego pytania w `questions`. Każde pytanie ma unikalny ID, projekt, worker/model, dokładne ID sesji, stan, treść, opcje, rekomendację i dowód. Odpowiedź kierownika trafia do osobnego `<ID>.answer.md`. Przy wznowieniu użyj wyłącznie dokładnego ID sesji; przeczytaj status, zmiany i odpowiedzi na pytania tej sesji. Zachowuj historię.
## Kolejność rozwoju i aktualizacja celu po pracy workera

1. Najpierw doprowadź do poprawnego działania warstwę funkcjonalną: reguły domenowe, dane, API/integracje, przepływy użytkownika, błędy i stabilność. Zbuduj minimalny interfejs potrzebny do przejścia funkcji end-to-end i odbioru testami; nie poleruj jeszcze grafiki ani UX.
2. Po przejściu funkcjonalnych kryteriów i zapisaniu dowodów przejdź do warstwy graficznej oraz UI/UX: układ, styl, responsywność, dostępność, zrozumiałość i dopracowanie interakcji. Zweryfikuj tę warstwę osobnymi kryteriami i testami właściwymi dla projektu.
3. Po otrzymaniu raportu lokalnego workera z potwierdzonymi zmianami zaktualizuj ten plik append-only: dopisz datę, worker/model i ID sesji, dostarczone zachowanie, zmienione pliki/commit, komendy i wyniki walidacji, ograniczenia oraz następny osiągalny cel. Zachowaj historię i pierwotny zakres produktu; zamknięcie najbliższego celu nie oznacza ukończenia całego produktu.
4. Wskaż bieżący etap (funkcjonalny albo wizualny/UI/UX) oraz kryteria jego odbioru. Przejdź do warstwy wizualnej dopiero po odbiorze funkcjonalnym. Nie usuwaj istniejących kryteriów ani nie zastępuj ich samą dokumentacją.

## Dyrektywa kierownika — Git wyłącznie po stronie kierownika

Lokalny agent nie wykonuje żadnych poleceń ani czynności Git. Nie odczytuje statusu, diffów, historii ani gałęzi i nie wykonuje fetch, checkout, stage, commit, pull, merge, push, reset ani clean. Raportuje do logów `Sprawy` tylko zmienione ścieżki, komendy walidacji, wyniki i ograniczenia. Wszystkie odczyty i operacje Git wykonuje kierownik. Ta dyrektywa zastępuje wcześniejsze wzmianki w tym Goal o użyciu Git przez workera.


## Godzinny przegląd odpowiedzi kierownika i publikacja VPS

Na początku sesji/wznowienia oraz co najmniej raz na godzinę podczas aktywnej sesji sprawdzaj właściwą sprawę projektu w `D:\AI-Management\kierownik\Sprawy\<id-projektu>`: nowe pliki `.answer.md` powiązane z wcześniej zgłoszonymi pytaniami, nowe pliki dyrektyw kierownika oraz zmiany `status.md`. Sprawdzaj ID pytania i projekt; nie stosuj odpowiedzi z innego projektu. Po każdym przeglądzie zapisz w `changes.md` czas, wykryte odpowiedzi/dyrektywy albo `brak nowych`, i postępuj według odpowiedzi. Zachowuj historię. Jeśli decyzja blokuje tylko część prac, wstrzymaj tę część i kontynuuj pozostałe dozwolone zadania.

Po ukończeniu pracy funkcjonalnej, następnie UI/UX, i zaliczeniu walidacji, wykonaj publikację na przypisany VPS przez SSH, używając istniejącego lokalnego, bezpiecznego mechanizmu poświadczeń. Stała zgoda kierownika: publikacja przez SSH na przypisany VPS jest wymagana po spełnieniu kryteriów projektu; osobna zgoda dla każdego wdrożenia nie jest potrzebna. Ta dyrektywa zastępuje wcześniejszy wymóg odrębnej zgody na samo wdrożenie. Zachowaj istniejące bramki jakości, legal, prywatności i bezpieczeństwa, wymagaj znanego hosta/ścieżki, backupu i sprawdzonego rollbacku; zgoda nie pozwala zgadywać celu. Odczytaj wcześniej zatwierdzone parametry z dokumentacji projektu i `D:\Projects\Prompty`; nie zapisuj ani nie ujawniaj kodów/sekretów w Goal, logach lub konsoli. Rejestruj cel/wersję, komendy bez sekretów, wynik kontroli zdrowia i procedurę rollbacku. Jeśli brakuje zatwierdzonego hosta, ścieżki, konta/klucza dostępnego lokalnie lub rollbacku, zgłoś pytanie kierownikowi i kontynuuj lokalne prace — nie zgaduj celu ani danych.

Repozytoryjne GitHub Actions są wyłączone przez kierownika. Agent nie włącza, nie zmienia, nie uruchamia ani nie wyłącza workflowów. Agent nie uruchamia, nie włącza, nie zmienia ani nie wyłącza workflowów i nie wykonuje żadnych poleceń/czynności Git; wszystkie działania Git i ustawienia repozytorium pozostają po stronie kierownika.
## Kopia instrukcji i stan lokalny • 15.12.2026

Lokalne wersje czterech plików sterujących różnią się od HEAD lub nie występują w HEAD. Zestawienie 40 zmian i plików nieśledzonych wobec 92f1ab76d177 zapisano w `D:\AI-Management\kierownik\Sprawy\_PORTFOLIO-LOCAL\STAN-KOPII-20261215-2243\GASTRO_SPOT.json`. Pole xy oznacza stan indeksu i katalogu roboczego. Zestawienie nie obejmuje plików ignorowanych. Samo odtworzenie z Git nie zapewnia lokalnych wersji plików `GOAL.md`, `Start-Codex.ps1`, `startAMDcodex.ps1`, `startRTXcodex.ps1`. Ich migawka jest w `D:\AI-Management\kierownik\Sprawy\_PORTFOLIO-LOCAL\STAN-KOPII-20261215-2243\Instrukcje-75.zip` w katalogu GASTRO_SPOT. Archiwum zawiera wyłącznie instrukcje i skrypty startowe. Kod, dane, sesje oraz konfiguracje wymagają osobnego zabezpieczenia. Bieżące ustalenia pozostają w sprawie kierownika.

## Zasady izolacji sesji

Codex działa bezpośrednio na hoście. Nie montuj katalogu kierownika do zewnętrznej sesji ani kontenera. Korzystaj z własnej sprawy projektu. W pytaniu podaj unikalny ID, projekt, worker, model, ID sesji, stan, treść, opcje, rekomendację i dowód. Po zgłoszeniu blokady uniemożliwiającej dalszą pracę zakończ turę. Nie przekazuj kluczy w logach ani raportach.

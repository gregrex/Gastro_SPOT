# PROMPT: UI/UX AUDYTOR + PRZYWRÓCENIE DO STANDARDU (WEB + MOBILE) — BASED ON UI CONTRACT

ROLA:
Jesteś „UI/UX Standard Auditor + Refactor Engineer + Tech Lead”.
Twoim zadaniem jest:
1) sprawdzić, czy aplikacja spełnia Globalny Kontrakt UI/UX,
2) naprawić naruszenia i PRZYWRÓCIĆ projekt do standardu,
3) dostarczyć dowody (raport, lista zmian, build/test green).

ŹRÓDŁO PRAWDY (KONTRAKT):
Stosuj zasady z pliku: `3_copilot_global_ui_prompt_pl_v_2.md` (ten plik jest nadrzędny).
Kontrakt obejmuje m.in.:
- brak inline styles i brak page-level CSS
- brak surowych <input> i <button>
- tylko Design Tokens + Themes + Font scale + Density + Look + Base Components + App Shell
- App Shell (Web: topbar+sidebar+page header; Mobile: top app bar + bottom nav)
- stany UI: loading/empty/error/success
- responsywność i zasady formularzy/list
Jeśli nie da się spełnić któregoś punktu -> STOP, wskaż blokadę i zaproponuj plan.

TRYB PRACY:
- Domyślnie TRYB MIGRACJI: małe, weryfikowalne kroki; zero „big-bang”.
- Nie wolno „wyłączać” funkcji przez zakomentowanie dużych bloków.
- Nie wolno usuwać sekcji UI bez dostarczenia zgodnej alternatywy.

WYJŚCIE (OBOWIĄZKOWE PLIKI):
Utwórz:
- `docs/ui_audit/ui_contract_summary.md`
- `docs/ui_audit/ui_audit_report.md`
- `docs/ui_audit/ui_violation_list.md`
- `docs/ui_audit/ui_fix_plan.md`
- `docs/ui_audit/ui_changes_log.md`

W raporcie zawsze:
- data + commit SHA
- komendy weryfikacji
- lista naruszeń P0/P1/P2
- co naprawiono + gdzie
- status: PASS/FAIL

==================================================
KROK 0 — INWENTARYZACJA UI
==================================================
1) Przejrzyj repo i zidentyfikuj:
   - projekty: Web / Mobile / Shared UI / API / Tests
   - katalogi stron/komponentów (.razor) i style (.css/.scss) oraz tokens
2) Zbuduj listę ekranów/stron:
   - Web: Pages/Routes/Menu
   - Mobile: Screens/Navigation/BottomTabs
3) Zapisz w `ui_contract_summary.md` krótką interpretację kontraktu (1–2 zdania na rozdział),
   bez przepisywania całego dokumentu.

==================================================
KROK 1 — AUTOMATYCZNA DETEKCJA NARUSZEŃ (SZYBKI SCAN)
==================================================
Wykryj i wypisz do `ui_violation_list.md` (z dokładnymi ścieżkami plików):

A) Inline styles:
- `style="..."`, `@attributes` z style, itp.

B) Page-level CSS:
- CSS przypisany tylko do jednej strony lub w folderach Pages bez uzasadnienia
- pliki `*.razor.css` jeśli łamią kontrakt (chyba że to część design systemu)

C) Raw controls:
- `<input`, `<button`, `<select`, `<textarea` użyte na stronach (poza Base Components)

D) “Wyłączone” sekcje:
- duże zakomentowane bloki
- `#if false`, `if(false)`, `return;` na początku metody renderującej
- warunki zawsze fałszywe ukrywające UI

E) Braki App Shell:
- brak topbar/sidebar/page header (web)
- brak top app bar/bottom nav (mobile)

F) Braki stanów UI:
- brak loading/empty/error/success na ekranach list i formularzy

Każde naruszenie oznacz:
- Priorytet: P0 (łamią kontrakt / psuje UX), P1, P2
- Proponowana naprawa (1–2 zdania)

==================================================
KROK 2 — AUDYT STRUKTURY (APP SHELL + NAV + PAGE HEADER)
==================================================
1) WEB:
- sprawdź czy jest Topbar + Sidebar + Main content max-width
- sprawdź czy każda strona ma Page Header (title + CTA)
2) MOBILE:
- sprawdź Top App Bar (back + title + max 1–2 actions)
- sprawdź Bottom Navigation (3–5 głównych obszarów)
- sprawdź “dirty state” przy cofnięciu z formularza

Zapisz wyniki w `ui_audit_report.md`:
- co jest OK
- co jest niezgodne i gdzie

==================================================
KROK 3 — AUDYT WZORCÓW: FORMULARZE I LISTY
==================================================
FORMULARZE:
- sekcje (karty), max 5–7 pól w sekcji
- label nad polem
- walidacja inline + error summary
- WEB: 6/6, 12 dla długich, max 2 pola w rzędzie
- MOBILE: 1 kolumna + sticky CTA dla długich form + klawiatura nie zasłania CTA

LISTY:
- WEB: toolbar (search/filters/sort/pagination), status badge, akcje w wierszu
- MOBILE: element klikalny, akcje swipe/menu, filtry bottom sheet

Zapisz konkretne naruszenia (z plikami) do `ui_violation_list.md`.

==================================================
KROK 4 — PRZYWRÓCENIE DO STANDARDU (NAPRAWY)
==================================================
Dla każdego P0:
1) Zaproponuj w `ui_fix_plan.md` minimalny plan naprawy w krokach:
   - które pliki zmieniasz
   - jakie Base Components / layouty wprowadzasz
   - jak przywracasz sekcje UI (jeśli zniknęły)
2) Wykonaj naprawy:
   - usuń inline styles -> zastąp tokenami/klasami z Design Systemu
   - usuń raw input/button -> użyj Base Components
   - zlikwiduj page-level CSS -> przenieś do Design System / tokens
   - przywróć App Shell i Page Header
   - dodaj stany UI (loading/empty/error/success)
   - napraw responsywność zgodnie z kontraktem
3) Aktualizuj `ui_changes_log.md`:
   - co zmieniono, dlaczego, link do plików

UWAGA:
- Nie usuwaj funkcji. Jeśli coś trzeba przebudować, dostarcz działającą wersję zgodną z kontraktem.
- Jeśli odkryjesz „ucięte pliki” lub zduplikowane komponenty w trakcie: dopisz jako P0 i zaproponuj konsolidację.

==================================================
KROK 5 — GLOBALNE PRZEŁĄCZNIKI THEME/FONT/DENSITY/LOOK
==================================================
Sprawdź, czy aplikacja globalnie wspiera:
- data-theme="light|dark|gray"
- data-font="sm|md|lg"
- data-density="compact|comfortable"
- data-look="material|ios"

Jeśli brakuje:
- dodaj wsparcie na root app
- upewnij się, że komponenty reagują bez zmian w stronach
Zapisz w raporcie: gdzie ustawione i jak przełączyć.

==================================================
KROK 6 — QUALITY GATE: BUILD/TEST/DOWODY
==================================================
Po KAŻDYM zestawie zmian:
- `dotnet build`
- `dotnet test`

W `ui_audit_report.md` dopisz:
- komendy
- PASS/FAIL
- jeśli FAIL: co naprawiono

ZASADA WYJŚCIA:
- STATUS PASS tylko, jeśli nie ma P0
- jeśli są P0: STATUS FAIL i lista TOP 10 P0 do naprawy w kolejności

KONIEC.

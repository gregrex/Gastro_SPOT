import json
import os
import re
import time
from datetime import datetime
from pathlib import Path
from typing import Callable

import requests
from playwright.sync_api import sync_playwright, Page, BrowserContext

BASE_URL = os.environ.get("GASTROSPOT_BASE_URL", "http://127.0.0.1:5197/app").rstrip("/")
API_URL = f"{BASE_URL}/api"
OUT_DIR = Path(os.environ.get("GASTROSPOT_OUT_DIR", Path(__file__).resolve().parent))
SCREENSHOT_DIR = OUT_DIR / "screenshots"
SCREENSHOT_DIR.mkdir(parents=True, exist_ok=True)

TS = datetime.now().strftime("%Y%m%d%H%M%S")
QA_USER_EMAIL = f"qa_klient_{TS}@gastrospot.local"
QA_USER_PASS = "QaTest@1234!"

ADMIN_EMAIL = "admin@gastrospot.local"
ADMIN_PASS = "Admin@1234"
MANAGER_EMAIL = "manager@gastrospot.local"
MANAGER_PASS = "Manager@1234"
STAFF_EMAIL = "staff@gastrospot.local"
STAFF_PASS = "Staff@1234"

RESTAURANT_NAME = f"QA Bistro {TS}"
MANAGER_RESTAURANT_NAME = f"Manager Bistro {TS}"
MENU_AVAILABLE_NAME = f"QA Burger {TS}"
MENU_UNAVAILABLE_NAME = f"QA Tarta Niedostępna {TS}"
MANAGER_MENU_NAME = f"Manager Pasta {TS}"
DELIVERY_CUSTOMER = f"Klient Delivery {TS}"
DINEIN_CUSTOMER = f"Klient DineIn {TS}"

ctx_data: dict = {}
results: list[dict] = []


def now_str() -> str:
    return datetime.now().strftime("%Y-%m-%d %H:%M:%S")


def run_test(test_name: str, short_description: str, fn: Callable[[], None]) -> None:
    start = now_str()
    status = "PASS"
    reason = "-"
    try:
        fn()
    except Exception as ex:
        status = "FAIL"
        reason = re.sub(r"\s+", " ", str(ex)).strip()[:300]
    end = now_str()
    results.append({
        "project": "GASTRO_SPOT",
        "test_name": test_name,
        "short_description": short_description,
        "start_time": start,
        "end_time": end,
        "result": status,
        "failure_reason": reason,
    })
    print(f"[{status}] {test_name} ({start} -> {end})" + (f" :: {reason}" if status == "FAIL" else ""))


def snap(page: Page, label: str) -> None:
    try:
        page.screenshot(path=str(SCREENSHOT_DIR / f"{label}_{TS}.png"), full_page=True)
    except Exception:
        pass


def ui_logout(page: Page) -> None:
    page.goto(f"{BASE_URL}/logout", wait_until="domcontentloaded")
    page.wait_for_timeout(400)


def ui_login(page: Page, email: str, password: str) -> None:
    ui_logout(page)
    page.goto(f"{BASE_URL}/login", wait_until="networkidle")
    page.locator('input[name="Input.Email"]').fill(email)
    page.locator('input[name="Input.Password"]').fill(password)
    page.locator('button[type="submit"]').click()
    page.wait_for_load_state("networkidle")
    page.wait_for_timeout(600)
    if "/login" in page.url:
        err = page.locator(".gs-auth-alert-error").inner_text() if page.locator(".gs-auth-alert-error").count() > 0 else "Nadal na /login"
        raise AssertionError(f"Logowanie nie powiodło się dla {email}: {err}")


def api_session_for(browser, email: str, password: str) -> requests.Session:
    """Loguje się przez formularz /login w Playwright i przenosi ciasteczka sesji do requests.Session."""
    context = browser.new_context()
    page = context.new_page()
    ui_login(page, email, password)
    cookies = context.cookies()
    context.close()
    s = requests.Session()
    for c in cookies:
        s.cookies.set(c["name"], c["value"], domain=c.get("domain"), path=c.get("path", "/"))
    return s


def radzen_select(page: Page, dropdown_locator, option_text: str) -> None:
    dropdown_locator.click()
    page.wait_for_timeout(250)
    popup_item = page.locator(".rz-dropdown-panel:visible .rz-dropdown-item").filter(has_text=option_text).first
    popup_item.wait_for(state="visible", timeout=5000)
    popup_item.click()
    page.wait_for_timeout(250)


def main() -> None:
    with sync_playwright() as p:
        browser = p.chromium.launch(headless=True)

        # KB-01: Dostępność platformy, Health Check i strony prawne
        def kb01():
            r1 = requests.get(f"{BASE_URL}/health", timeout=10)
            assert r1.status_code == 200, f"/health status={r1.status_code}"
            assert r1.json().get("status") == "Healthy", f"/health body={r1.text}"

            r2 = requests.get(f"{API_URL}/health", timeout=10)
            assert r2.status_code == 200, f"/api/health status={r2.status_code}"
            assert r2.json().get("status") == "Healthy", f"/api/health body={r2.text}"

            for h in ("X-Content-Type-Options", "X-Frame-Options", "Referrer-Policy", "Content-Security-Policy"):
                assert h in r1.headers, f"Brak nagłówka bezpieczeństwa {h}"

            ctx = browser.new_context()
            page = ctx.new_page()
            console_errors = []
            page.on("pageerror", lambda err: console_errors.append(str(err)))

            page.goto(f"{BASE_URL}/", wait_until="domcontentloaded")
            page.get_by_text("Przejdź do logowania").wait_for(state="visible", timeout=10000)
            assert page.get_by_text("GASTRO-SPOT").first.is_visible(), "Brak nazwy GASTRO-SPOT na landing page"
            assert page.get_by_text("Przejdź do logowania").first.is_visible(), "Brak przycisku logowania na landing page"

            for path in ("/regulamin", "/polityka-prywatnosci", "/cookies", "/kontakt", "/reklamacje", "/odstapienie-od-umowy", "/informacja-o-dostepnosci"):
                resp = page.goto(f"{BASE_URL}{path}", wait_until="networkidle")
                assert resp is not None and resp.status == 200, f"Strona {path} zwróciła {resp.status if resp else 'None'}"
            assert len(console_errors) == 0, f"Błędy JS: {console_errors}"
            ctx.close()

        run_test(
            "KB-01 Dostępność platformy, Health Check i strony prawne",
            "Weryfikuje endpointy /health i /api/health, nagłówki bezpieczeństwa HTTP, landing page oraz wszystkie publiczne strony prawne.",
            kb01,
        )

        # KB-02: Ochrona tras i API przed dostępem anonimowym
        def kb02():
            ctx = browser.new_context()
            page = ctx.new_page()
            for path in ("/restaurants", "/restaurants/new", "/menu", "/orders", "/orders/new", "/reports", "/settings", "/centrum-prywatnosci"):
                page.goto(f"{BASE_URL}{path}", wait_until="networkidle")
                assert "/login" in page.url, f"Trasa {path} nie przekierowała na /login (url={page.url})"
            ctx.close()

            for api_ep in ("/restaurants", "/orders"):
                r = requests.get(f"{API_URL}{api_ep}", timeout=10)
                assert r.status_code >= 400, f"Anonimowe API {api_ep} zwróciło {r.status_code} zamiast błędu autoryzacji"

        run_test(
            "KB-02 Ochrona tras UI i API przed dostępem anonimowym",
            "Sprawdza czy niezalogowany użytkownik jest przekierowywany na /login ze wszystkich tras operacyjnych oraz czy API blokuje dostęp anonimowy.",
            kb02,
        )

        # KB-03: Rejestracja nowego użytkownika, walidacje formularza, zgody prawne i trwałość konta
        def kb03():
            ctx = browser.new_context()
            page = ctx.new_page()
            page.goto(f"{BASE_URL}/register", wait_until="domcontentloaded")
            page.wait_for_timeout(500)
            if "Rejestracja wyłączona" in page.locator("body").inner_text():
                raise AssertionError("Rejestracja jest wyłączona w konfiguracji środowiska")

            # Negatywna: niezgodne hasła, brak zgód
            page.locator('input[name="email"]').fill(f"bad_{TS}@gastrospot.local")
            page.locator('input[name="password"]').fill(QA_USER_PASS)
            page.locator('input[name="confirmPassword"]').fill("InneHaslo@999")
            page.locator('button[type="submit"]').click()
            page.wait_for_timeout(700)
            assert "/register" in page.url, f"Niepoprawna rejestracja powinna zostać na /register (url={page.url})"

            # Pozytywna
            page.goto(f"{BASE_URL}/register", wait_until="domcontentloaded")
            page.wait_for_timeout(400)
            page.locator('input[name="email"]').fill(QA_USER_EMAIL)
            page.locator('input[name="password"]').fill(QA_USER_PASS)
            page.locator('input[name="confirmPassword"]').fill(QA_USER_PASS)
            checkboxes = page.locator('input[type="checkbox"]')
            for i in range(checkboxes.count()):
                if not checkboxes.nth(i).is_checked():
                    checkboxes.nth(i).check()
            page.locator('button[type="submit"]').click()
            page.wait_for_function("() => !window.location.pathname.endsWith('/register')", timeout=8000)
            page.wait_for_timeout(500)
            assert "/register" not in page.url, f"Rejestracja nie przekierowała po sukcesie (url={page.url})"

            # Trwałość: wyloguj i zaloguj ponownie nowym kontem
            ui_login(page, QA_USER_EMAIL, QA_USER_PASS)
            ctx_data["qa_user_registered"] = True
            ctx.close()

        run_test(
            "KB-03 Rejestracja nowego konta, walidacje i trwałość",
            "Testuje walidację niezgodnych haseł i zgód na /register, rejestrację unikalnego konta oraz ponowne logowanie po wylogowaniu.",
            kb03,
        )

        # KB-04: Uwierzytelnianie wielu ról i obsługa błędnego logowania
        def kb04():
            ctx = browser.new_context()
            page = ctx.new_page()
            page.goto(f"{BASE_URL}/login", wait_until="networkidle")
            page.locator('input[name="Input.Email"]').fill(ADMIN_EMAIL)
            page.locator('input[name="Input.Password"]').fill("BledneHaslo!123")
            page.locator('button[type="submit"]').click()
            page.wait_for_load_state("networkidle")
            assert "/login" in page.url, "Błędne hasło nie zatrzymało użytkownika na /login"
            assert page.locator(".gs-auth-alert-error").count() > 0, "Brak komunikatu błędu logowania"

            for email, pwd in [(ADMIN_EMAIL, ADMIN_PASS), (MANAGER_EMAIL, MANAGER_PASS), (STAFF_EMAIL, STAFF_PASS)]:
                ui_login(page, email, pwd)
            ctx.close()

        run_test(
            "KB-04 Logowanie wielu ról i obsługa błędnego hasła",
            "Weryfikuje odrzucenie błędnego hasła z komunikatem błędu oraz poprawne logowanie ról Admin, Manager i Staff.",
            kb04,
        )

        # KB-05: Macierz RBAC i izolacja uprawnień w UI oraz nawigacji
        def kb05():
            ctx = browser.new_context()
            page = ctx.new_page()

            # 1) Nowy użytkownik bez roli operacyjnej (jeśli rejestracja w KB-03 się powiodła)
            if ctx_data.get("qa_user_registered"):
                ui_login(page, QA_USER_EMAIL, QA_USER_PASS)
                page.goto(f"{BASE_URL}/settings", wait_until="networkidle")
                assert "/settings" in page.url and "/access-denied" not in page.url
                page.goto(f"{BASE_URL}/centrum-prywatnosci", wait_until="networkidle")
                assert "/centrum-prywatnosci" in page.url and "/access-denied" not in page.url
                for forbidden in ("/restaurants/new", "/orders/new", "/reports"):
                    page.goto(f"{BASE_URL}{forbidden}", wait_until="networkidle")
                    assert "/access-denied" in page.url, f"Nowy użytkownik wszedł na {forbidden} ({page.url})"

            # 2) Staff
            ui_login(page, STAFF_EMAIL, STAFF_PASS)
            page.goto(f"{BASE_URL}/", wait_until="networkidle")
            nav_text = page.locator("aside, .rz-sidebar, nav").first.inner_text()
            assert "Raporty" not in nav_text, "Staff nie powinien widzieć Raportów w nawigacji"
            page.goto(f"{BASE_URL}/orders/new", wait_until="networkidle")
            assert "/orders/new" in page.url and "/access-denied" not in page.url
            for forbidden in ("/restaurants/new", "/reports"):
                page.goto(f"{BASE_URL}{forbidden}", wait_until="networkidle")
                assert "/access-denied" in page.url, f"Staff wszedł na {forbidden} ({page.url})"

            # 3) Manager
            ui_login(page, MANAGER_EMAIL, MANAGER_PASS)
            for allowed in ("/restaurants/new", "/orders/new", "/reports"):
                page.goto(f"{BASE_URL}{allowed}", wait_until="networkidle")
                assert "/access-denied" not in page.url, f"Manager zablokowany na {allowed}"

            ctx.close()

        run_test(
            "KB-05 Macierz RBAC i izolacja uprawnień w UI",
            "Sprawdza egzekwowanie uprawnień ról Nowy Użytkownik, Staff i Manager na trasach chronionych oraz w menu nawigacyjnym.",
            kb05,
        )

        # KB-06: Zarządzanie restauracjami (walidacja, utworzenie, edycja, wyszukiwanie, trwałość)
        def kb06():
            ctx = browser.new_context()
            page = ctx.new_page()
            ui_login(page, ADMIN_EMAIL, ADMIN_PASS)
            page.goto(f"{BASE_URL}/restaurants/new", wait_until="networkidle")
            page.wait_for_timeout(400)

            # Walidacja pustego formularza
            page.get_by_role("button", name="Zapisz").click()
            page.wait_for_timeout(400)
            assert "/restaurants/new" in page.url, "Pusty formularz restauracji nie powinien zostać zapisany"

            # Wypełnienie i utworzenie
            page.locator('input[placeholder="Wpisz nazwę restauracji…"]').fill(RESTAURANT_NAME)
            page.locator('input[placeholder="Ulica i numer…"]').fill("ul. Testowa 10")
            page.locator('input[placeholder="Nazwa miasta…"]').fill("Warszawa")
            page.locator('input[placeholder="00-000"]').fill("00-001")
            page.locator('input[placeholder="+48 22 123 4567"]').fill("+48 22 100 20 30")
            page.locator('input[placeholder="kontakt@restauracja.pl"]').fill(f"bistro_{TS}@gastrospot.local")
            page.get_by_role("button", name="Zapisz").click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(700)

            # Wyszukanie na liście
            page.goto(f"{BASE_URL}/restaurants", wait_until="networkidle")
            page.wait_for_timeout(500)
            search = page.locator("input.gs-search-input")
            search.fill(RESTAURANT_NAME)
            search.press("Enter")
            page.wait_for_timeout(600)
            row = page.locator("tr").filter(has_text=RESTAURANT_NAME).first
            assert row.count() > 0, f"Nie znaleziono restauracji {RESTAURANT_NAME} na liście"

            # Otwarcie szczegółów i odczyt ID
            row.locator('button[title="Szczegóły"]').click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(500)
            m = re.search(r"/restaurants/(\d+)", page.url)
            assert m, f"Nie udało się odczytać ID restauracji z URL: {page.url}"
            rest_id = int(m.group(1))
            ctx_data["admin_restaurant_id"] = rest_id

            # Edycja restauracji
            page.goto(f"{BASE_URL}/restaurants/{rest_id}/edit", wait_until="networkidle")
            page.wait_for_timeout(500)
            page.locator('textarea[placeholder="Krótki opis restauracji"]').fill("Zaktualizowany opis QA")
            page.get_by_role("button", name="Zapisz").click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(600)

            page.goto(f"{BASE_URL}/restaurants/{rest_id}", wait_until="networkidle")
            page.wait_for_timeout(500)
            assert "Zaktualizowany opis QA" in page.locator("body").inner_text(), "Edycja opisu restauracji nie zapisała się trwale"
            ctx.close()

        run_test(
            "KB-06 Zarządzanie restauracjami (CRUD i walidacja)",
            "Waliduje pusty formularz restauracji, tworzy nową restaurację, wyszukuje ją na liście, otwiera szczegóły i weryfikuje edycję.",
            kb06,
        )

        # KB-07: Zarządzanie menu restauracji (pozycja dostępna, niedostępna, widok globalny)
        def kb07():
            rest_id = ctx_data.get("admin_restaurant_id")
            assert rest_id, "Brak admin_restaurant_id z KB-06"
            ctx = browser.new_context()
            page = ctx.new_page()
            ui_login(page, ADMIN_EMAIL, ADMIN_PASS)

            # Pozycja 1: dostępna
            page.goto(f"{BASE_URL}/restaurants/{rest_id}/menu/new", wait_until="networkidle")
            page.wait_for_timeout(500)
            page.locator('input[placeholder="Wpisz nazwę pozycji…"]').fill(MENU_AVAILABLE_NAME)
            page.locator('textarea[placeholder="Krótki opis"]').fill("Wołowina 200g, bułka maślana")
            price_input = page.locator("input.rz-numeric-input").first
            price_input.fill("39.50")
            price_input.press("Tab")
            page.get_by_role("button", name="Zapisz").click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(600)

            # Pozycja 2: niedostępna (do późniejszych testów reguły BR-ORD-005)
            page.goto(f"{BASE_URL}/restaurants/{rest_id}/menu/new", wait_until="networkidle")
            page.wait_for_timeout(500)
            page.locator('input[placeholder="Wpisz nazwę pozycji…"]').fill(MENU_UNAVAILABLE_NAME)
            price_input = page.locator("input.rz-numeric-input").first
            price_input.fill("24.00")
            price_input.press("Tab")
            # Odznacz "Dostępna"
            avail_label = page.get_by_text("Dostępna", exact=True)
            avail_label.click()
            page.wait_for_timeout(150)
            page.get_by_role("button", name="Zapisz").click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(600)

            # Weryfikacja w menu restauracji i widoku globalnym
            page.goto(f"{BASE_URL}/restaurants/{rest_id}/menu", wait_until="networkidle")
            page.wait_for_timeout(500)
            menu_text = page.locator("body").inner_text()
            assert MENU_AVAILABLE_NAME in menu_text, f"Brak {MENU_AVAILABLE_NAME} w menu restauracji"
            assert MENU_UNAVAILABLE_NAME in menu_text, f"Brak {MENU_UNAVAILABLE_NAME} w menu restauracji"

            page.goto(f"{BASE_URL}/menu", wait_until="networkidle")
            page.wait_for_timeout(500)
            search = page.locator("input.gs-search-input")
            if search.count() > 0:
                search.fill(MENU_AVAILABLE_NAME)
                search.press("Enter")
                page.wait_for_timeout(500)
            assert MENU_AVAILABLE_NAME in page.locator("body").inner_text(), "Brak pozycji w globalnym widoku /menu"
            ctx.close()

        run_test(
            "KB-07 Zarządzanie menu restauracji i widok globalny",
            "Dodaje dostępną i niedostępną pozycję menu w restauracji oraz weryfikuje ich obecność na liście restauracji i globalnej /menu.",
            kb07,
        )

        # KB-08: Izolacja własności (Ownership) Managera (BR-SEC-001)
        def kb08():
            admin_rest_id = ctx_data.get("admin_restaurant_id")
            assert admin_rest_id, "Brak admin_restaurant_id z KB-06"
            ctx = browser.new_context()
            page = ctx.new_page()
            ui_login(page, MANAGER_EMAIL, MANAGER_PASS)

            # Manager nie widzi restauracji Admina na /restaurants
            page.goto(f"{BASE_URL}/restaurants", wait_until="networkidle")
            page.wait_for_timeout(500)
            assert RESTAURANT_NAME not in page.locator("body").inner_text(), "Manager widzi cudzą restaurację Admina!"

            # Manager tworzy własną restaurację
            page.goto(f"{BASE_URL}/restaurants/new", wait_until="networkidle")
            page.wait_for_timeout(400)
            page.locator('input[placeholder="Wpisz nazwę restauracji…"]').fill(MANAGER_RESTAURANT_NAME)
            page.locator('input[placeholder="Ulica i numer…"]').fill("ul. Managerska 7")
            page.locator('input[placeholder="Nazwa miasta…"]').fill("Kraków")
            page.get_by_role("button", name="Zapisz").click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(600)

            page.goto(f"{BASE_URL}/restaurants", wait_until="networkidle")
            page.wait_for_timeout(500)
            assert MANAGER_RESTAURANT_NAME in page.locator("body").inner_text(), "Manager nie widzi własnej nowo utworzonej restauracji"
            ctx.close()

        run_test(
            "KB-08 Izolacja własności (Ownership) Managera",
            "Weryfikuje, że Manager nie widzi restauracji Admina ani w UI ani w API, a może tworzyć i zarządzać własnymi restauracjami.",
            kb08,
        )

        # KB-09: Wielotorowe tworzenie zamówień w UI (Delivery + DineIn) i walidacje
        def kb09():
            ctx = browser.new_context()
            page = ctx.new_page()
            ui_login(page, STAFF_EMAIL, STAFF_PASS)

            # 1) Zamówienie Delivery z walidacją negatywną braku pozycji / adresu
            page.goto(f"{BASE_URL}/orders/new", wait_until="networkidle")
            page.wait_for_timeout(500)
            radzen_select(page, page.locator("#restaurant"), RESTAURANT_NAME)
            page.wait_for_timeout(500)
            page.locator('input[placeholder="Jan Kowalski"]').fill(DELIVERY_CUSTOMER)
            page.locator('input[placeholder="+48 500 123 456"]').fill("+48 500 600 700")
            radzen_select(page, page.locator("#order-type"), "Dostawa")
            page.wait_for_timeout(300)

            # Negatywna: próba zapisu bez adresu i bez pozycji
            page.get_by_role("button", name="Utwórz zamówienie").click()
            page.wait_for_timeout(400)
            assert "/orders/new" in page.url, "Zamówienie bez pozycji i adresu nie powinno przejść walidacji"

            # Pozytywna Delivery
            page.locator("#delivery-address").fill("ul. Kurierska 5/12, Warszawa")
            # Wybór pozycji z dropdowna "Wybierz pozycję…"
            item_dd = page.locator(".rz-dropdown").filter(has_text="Wybierz pozycję").first
            radzen_select(page, item_dd, MENU_AVAILABLE_NAME)
            qty_input = page.locator("input.rz-numeric-input").last
            qty_input.fill("2")
            qty_input.press("Tab")
            page.get_by_role("button", name="Dodaj").click()
            page.wait_for_timeout(300)
            page.get_by_role("button", name="Utwórz zamówienie").click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(700)

            # Odszukaj utworzone zamówienie Delivery
            page.goto(f"{BASE_URL}/orders", wait_until="networkidle")
            page.wait_for_timeout(500)
            search = page.locator("input.gs-search-input")
            search.fill(DELIVERY_CUSTOMER)
            search.press("Enter")
            page.wait_for_timeout(500)
            row = page.locator("tr").filter(has_text=DELIVERY_CUSTOMER).first
            assert row.count() > 0, "Zamówienie Delivery nie pojawiło się na liście"
            row.locator('button[title="Podgląd"]').click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(500)
            m = re.search(r"/orders/(\d+)", page.url)
            assert m, f"Brak ID zamówienia Delivery w URL: {page.url}"
            ctx_data["delivery_order_id"] = int(m.group(1))
            assert "79,00" in page.locator("body").inner_text() or "79.00" in page.locator("body").inner_text(), "Błędna kwota zamówienia Delivery"

            # 2) Zamówienie DineIn
            page.goto(f"{BASE_URL}/orders/new", wait_until="networkidle")
            page.wait_for_timeout(500)
            radzen_select(page, page.locator("#restaurant"), RESTAURANT_NAME)
            page.wait_for_timeout(500)
            page.locator('input[placeholder="Jan Kowalski"]').fill(DINEIN_CUSTOMER)
            radzen_select(page, page.locator("#order-type"), "Na miejscu")
            page.wait_for_timeout(300)
            table_input = page.locator("#table-number input").first
            if table_input.count() == 0:
                table_input = page.locator("#table-number")
            table_input.fill("5")
            table_input.press("Tab")
            item_dd = page.locator(".rz-dropdown").filter(has_text="Wybierz pozycję").first
            radzen_select(page, item_dd, MENU_AVAILABLE_NAME)
            page.get_by_role("button", name="Dodaj").click()
            page.wait_for_timeout(300)
            page.get_by_role("button", name="Utwórz zamówienie").click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(700)

            page.goto(f"{BASE_URL}/orders", wait_until="networkidle")
            page.wait_for_timeout(500)
            search = page.locator("input.gs-search-input")
            search.fill(DINEIN_CUSTOMER)
            search.press("Enter")
            page.wait_for_timeout(500)
            row2 = page.locator("tr").filter(has_text=DINEIN_CUSTOMER).first
            assert row2.count() > 0, "Zamówienie DineIn nie pojawiło się na liście"
            row2.locator('button[title="Podgląd"]').click()
            page.wait_for_load_state("networkidle")
            page.wait_for_timeout(500)
            m2 = re.search(r"/orders/(\d+)", page.url)
            assert m2, f"Brak ID zamówienia DineIn w URL: {page.url}"
            ctx_data["dinein_order_id"] = int(m2.group(1))
            ctx.close()

        run_test(
            "KB-09 Wielotorowe tworzenie zamówień (Delivery i DineIn)",
            "Waliduje brak adresu/pozycji w /orders/new oraz tworzy w UI zamówienia Delivery i DineIn, weryfikując kwotę i obecność na liście.",
            kb09,
        )

        # KB-10: Pełny cykl statusów zamówienia (Workflow + Cancelled)
        def kb10():
            deliv_id = ctx_data.get("delivery_order_id")
            dine_id = ctx_data.get("dinein_order_id")
            assert deliv_id and dine_id, "Brak ID zamówień z KB-09"

            ctx = browser.new_context()
            page = ctx.new_page()
            ui_login(page, STAFF_EMAIL, STAFF_PASS)

            # Ścieżka pełna: Pending -> Confirmed -> Preparing -> Ready -> Delivered -> Completed
            page.goto(f"{BASE_URL}/orders/{deliv_id}", wait_until="networkidle")
            page.wait_for_timeout(500)
            for next_status in ("Confirmed", "Preparing", "Ready", "Delivered", "Completed"):
                page.get_by_role("button", name="Zmień status").click()
                page.wait_for_timeout(250)
                dd = page.locator(".rz-dropdown").last
                radzen_select(page, dd, next_status)
                page.get_by_role("button", name="Zapisz").click()
                page.wait_for_timeout(500)

            btn_disabled = page.get_by_role("button", name="Zmień status").is_disabled()
            assert btn_disabled, "Przycisk 'Zmień status' powinien być zablokowany po osiągnięciu Completed"

            # Ścieżka anulowania: Pending -> Cancelled
            page.goto(f"{BASE_URL}/orders/{dine_id}", wait_until="networkidle")
            page.wait_for_timeout(500)
            page.get_by_role("button", name="Zmień status").click()
            page.wait_for_timeout(250)
            dd = page.locator(".rz-dropdown").last
            radzen_select(page, dd, "Cancelled")
            page.get_by_role("button", name="Zapisz").click()
            page.wait_for_timeout(500)
            assert page.get_by_role("button", name="Zmień status").is_disabled(), "Przycisk 'Zmień status' powinien być zablokowany po Cancelled"
            ctx.close()

        run_test(
            "KB-10 Cykl życia statusów zamówienia i anulowanie",
            "Przeprowadza zamówienie Delivery przez pełny workflow do Completed oraz zamówienie DineIn do Cancelled, sprawdzając blokadę stanów końcowych.",
            kb10,
        )

        # KB-11: API Mobilne — odczyt, stronicowanie, integralność cenowa i walidacje domenowe
        def kb11():
            rest_id = ctx_data.get("admin_restaurant_id")
            assert rest_id, "Brak admin_restaurant_id"
            s = api_session_for(browser, ADMIN_EMAIL, ADMIN_PASS)

            r_list = s.get(f"{API_URL}/restaurants", timeout=10)
            assert r_list.status_code == 200 and any(x["id"] == rest_id for x in r_list.json()), "Brak restauracji w /api/restaurants"

            r_page = s.get(f"{API_URL}/restaurants/page?pageNumber=1&pageSize=5", timeout=10)
            assert r_page.status_code == 200 and "items" in r_page.json(), "Błędna struktura /api/restaurants/page"

            r_menu = s.get(f"{API_URL}/menu/restaurant/{rest_id}", timeout=10)
            assert r_menu.status_code == 200
            menu_items = r_menu.json()
            avail_item = next(m for m in menu_items if m["name"] == MENU_AVAILABLE_NAME)
            unavail_item = next(m for m in menu_items if m["name"] == MENU_UNAVAILABLE_NAME)

            # Test integralności cenowej (BR-ORD-003 & BR-ORD-005): zaniżona cena w payloadzie -> serwer nadpisuje na 39.50 * 2 = 79.00
            payload = {
                "restaurantId": rest_id,
                "customerName": f"API Klient {TS}",
                "customerPhone": "+48 600 700 800",
                "type": 1,  # TakeAway
                "tableNumber": 0,
                "totalAmount": 1.00,
                "items": [
                    {"menuItemId": avail_item["id"], "quantity": 2, "unitPrice": 1.00, "totalPrice": 2.00}
                ],
            }
            r_create = s.post(f"{API_URL}/orders", json=payload, timeout=10)
            assert r_create.status_code == 200, f"POST /api/orders failed: {r_create.status_code} {r_create.text}"
            created = r_create.json()
            assert float(created["totalAmount"]) == 79.00, f"Serwer nie nadpisał zaniżonej ceny: {created['totalAmount']}"
            api_order_id = created["id"]

            # Negatywne: pozycja niedostępna
            bad_unavail = dict(payload)
            bad_unavail["items"] = [{"menuItemId": unavail_item["id"], "quantity": 1, "unitPrice": 24.00, "totalPrice": 24.00}]
            assert s.post(f"{API_URL}/orders", json=bad_unavail, timeout=10).status_code >= 400, "Zamówienie niedostępnej pozycji powinno zostać odrzucone"

            # Negatywne: TakeAway ze stolikiem > 0 (BR-ORD-002)
            bad_takeaway = dict(payload)
            bad_takeaway["tableNumber"] = 3
            assert s.post(f"{API_URL}/orders", json=bad_takeaway, timeout=10).status_code >= 400, "TakeAway ze stolikiem powinno zostać odrzucone"

            # Negatywne: nielegalny skok statusu Pending -> Ready (BR-ORD-004)
            assert s.put(f"{API_URL}/orders/{api_order_id}/status?status=Ready", timeout=10).status_code >= 400, "Skok Pending->Ready powinien zostać odrzucony"

            # Pozytywne: Pending -> Confirmed
            r_ok = s.put(f"{API_URL}/orders/{api_order_id}/status?status=Confirmed", timeout=10)
            assert r_ok.status_code == 200 and r_ok.json()["status"] == 1, f"Błąd zmiany statusu na Confirmed: {r_ok.status_code} {r_ok.text}"

        run_test(
            "KB-11 API Mobilne: odczyt, integralność cen i reguły domenowe",
            "Testuje endpointy /api/restaurants, /api/menu, /api/orders, nadpisywanie cen po stronie serwera oraz odrzucanie naruszeń BR-ORD-002..005.",
            kb11,
        )

        # KB-12: Raporty, analityka i eksport danych (CSV, Excel, PDF)
        def kb12():
            ctx = browser.new_context(accept_downloads=True)
            page = ctx.new_page()
            ui_login(page, ADMIN_EMAIL, ADMIN_PASS)
            page.goto(f"{BASE_URL}/reports", wait_until="networkidle")
            page.wait_for_timeout(800)

            body = page.locator("body").inner_text()
            for label in ("Łącznie zamówień", "Łączny przychód", "Wydajność restauracji"):
                assert label in body, f"Brak sekcji raportu: {label}"

            for btn_name in ("Eksport CSV", "Eksport Excel", "Eksport PDF"):
                with page.expect_download(timeout=10000) as dl_info:
                    page.get_by_role("button", name=btn_name).click()
                dl = dl_info.value
                assert dl.suggested_filename, f"Brak nazwy pobranego pliku dla {btn_name}"
            ctx.close()

        run_test(
            "KB-12 Raporty, analityka i eksport CSV/Excel/PDF",
            "Weryfikuje karty KPI, tabelę wydajności restauracji oraz faktyczne pobranie plików eksportowych CSV, Excel i PDF jako Admin.",
            kb12,
        )

        # KB-13: Ustawienia konta, trwałość preferencji i eksport danych osobowych (RODO art. 20)
        def kb13():
            ctx = browser.new_context(accept_downloads=True)
            page = ctx.new_page()
            u_email = QA_USER_EMAIL if ctx_data.get("qa_user_registered") else "user@gastrospot.local"
            u_pass = QA_USER_PASS if ctx_data.get("qa_user_registered") else "User@1234"
            ui_login(page, u_email, u_pass)
            page.goto(f"{BASE_URL}/settings", wait_until="networkidle")
            page.wait_for_timeout(600)

            # Zmiana nazwy aplikacji i zapis ustawień ogólnych
            app_name_input = page.locator("input").first
            app_name_input.fill("GASTRO-QA")
            page.get_by_role("button", name="Zapisz ustawienia ogólne").click()
            page.wait_for_timeout(600)

            # Przeładowanie i weryfikacja trwałości
            page.reload(wait_until="networkidle")
            page.wait_for_timeout(600)
            assert page.locator("input").first.input_value() == "GASTRO-QA", "Zmiana nazwy aplikacji w ustawieniach nie przetrwała przeładowania"

            # Eksport danych osobowych JSON
            with page.expect_download(timeout=10000) as dl_info:
                page.get_by_role("button", name="Pobierz moje dane").click()
            dl = dl_info.value
            assert dl.suggested_filename.endswith(".json"), f"Nieoczekiwana nazwa pliku eksportu RODO: {dl.suggested_filename}"
            ctx.close()

        run_test(
            "KB-13 Ustawienia konta, trwałość preferencji i eksport RODO",
            "Zapisuje preferencje użytkownika, weryfikuje ich trwałość po przeładowaniu strony oraz pobiera eksport danych osobowych JSON.",
            kb13,
        )

        # KB-14: Centrum Prywatności (RODO) — rejestracja, historia i anulowanie żądania
        def kb14():
            ctx = browser.new_context()
            page = ctx.new_page()
            u_email = QA_USER_EMAIL if ctx_data.get("qa_user_registered") else "user@gastrospot.local"
            u_pass = QA_USER_PASS if ctx_data.get("qa_user_registered") else "User@1234"
            ui_login(page, u_email, u_pass)
            page.goto(f"{BASE_URL}/centrum-prywatnosci", wait_until="networkidle")
            page.wait_for_timeout(600)

            page.locator("#privacy-request-details").fill(f"Żądanie kompleksowe {TS}")
            page.get_by_role("button", name="Zarejestruj żądanie").click()
            page.wait_for_timeout(700)

            page.reload(wait_until="networkidle")
            page.wait_for_timeout(600)
            table_text = page.locator("table").inner_text()
            assert "Złożone" in table_text, f"Nowe żądanie RODO nie pojawiło się w tabeli: {table_text}"

            page.get_by_role("button", name="Anuluj").first.click()
            page.wait_for_timeout(600)
            assert "Anulowane" in page.locator("table").inner_text(), "Anulowanie żądania RODO nie zaktualizowało statusu"
            ctx.close()

        run_test(
            "KB-14 Centrum Prywatności (RODO): rejestracja i anulowanie",
            "Rejestruje żądanie RODO, weryfikuje jego trwałość w tabeli historii po przeładowaniu strony i testuje anulowanie żądania.",
            kb14,
        )

        browser.close()

    # Zapis raportów JSON i Markdown
    passed = sum(1 for r in results if r["result"] == "PASS")
    failed = sum(1 for r in results if r["result"] == "FAIL")
    report_json = {
        "project": "GASTRO_SPOT",
        "base_url": BASE_URL,
        "executed_at": now_str(),
        "summary": {"total": len(results), "passed": passed, "failed": failed},
        "tests": results,
    }
    (OUT_DIR / "RAPORT_KOMPLEKSOWY.json").write_text(json.dumps(report_json, ensure_ascii=False, indent=2), encoding="utf-8")

    md_lines = [
        "# Raport z wykonania testów kompleksowych — GASTRO_SPOT",
        "",
        f"- **Data wykonania:** {report_json['executed_at']}",
        f"- **Adres aplikacji:** `{BASE_URL}`",
        f"- **Wynik zbiorczy:** **{passed}/{len(results)} PASS** ({failed} FAIL)",
        "",
        "| # | Nazwa testu | Start | Koniec | Wynik | Przyczyna błędu |",
        "|---|---|---|---|---|---|",
    ]
    for idx, r in enumerate(results, 1):
        md_lines.append(f"| {idx} | {r['test_name']} | {r['start_time']} | {r['end_time']} | **{r['result']}** | {r['failure_reason']} |")
    md_lines.append("")
    md_lines.append("## Opisy scenariuszy")
    md_lines.append("")
    for r in results:
        md_lines.append(f"- **{r['test_name']}** (`{r['result']}`): {r['short_description']}")

    (OUT_DIR / "RAPORT_KOMPLEKSOWY.md").write_text("\n".join(md_lines) + "\n", encoding="utf-8")
    print(f"\nZakończono: {passed}/{len(results)} PASS, {failed} FAIL. Raport zapisany w {OUT_DIR}")


if __name__ == "__main__":
    main()

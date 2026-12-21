#!/usr/bin/env python3
"""
Uniwersalny skrypt testów E2E (Playwright Chromium + API) dla projektu GASTRO-SPOT.
Zakłada świeże konta testowe z unikalnym znacznikiem czasu, weryfikuje RBAC,
przepływy biznesowe w przeglądarce oraz endpointy API mobilnego, a następnie
generuje szczegółowy raport RAPORT_E2E.md i RAPORT_E2E.json.
"""

from __future__ import annotations

import argparse
import json
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from dataclasses import dataclass, field, asdict
from datetime import datetime, timezone
from pathlib import Path
from typing import Any, Callable

from playwright.sync_api import Browser, BrowserContext, Page, sync_playwright


@dataclass
class StepRecord:
    step_no: int
    name: str
    test_data: str
    input_action: str
    expected: str
    actual: str
    passed: bool
    http_status: str = "-"
    screenshot: str = "-"
    duration_ms: int = 0


@dataclass
class ScenarioRecord:
    id: str
    title: str
    level: str
    passed: bool = True
    steps: list[StepRecord] = field(default_factory=list)
    duration_ms: int = 0


def now_iso() -> str:
    return datetime.now().strftime("%Y-%m-%d %H:%M:%S")


def http_json(
    method: str,
    url: str,
    payload: dict[str, Any] | None = None,
    timeout: int = 15,
) -> tuple[int, Any, str]:
    headers = {"Accept": "application/json"}
    data = None
    if payload is not None:
        data = json.dumps(payload).encode("utf-8")
        headers["Content-Type"] = "application/json"

    req = urllib.request.Request(url, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            raw = resp.read().decode("utf-8", errors="replace")
            try:
                parsed = json.loads(raw) if raw.strip() else None
            except json.JSONDecodeError:
                parsed = raw
            return resp.status, parsed, raw
    except urllib.error.HTTPError as err:
        raw = err.read().decode("utf-8", errors="replace")
        return err.code, None, raw
    except Exception as exc:
        return 0, None, str(exc)


class E2ERunner:
    def __init__(
        self,
        base_url: str,
        api_url: str,
        headless: bool,
        report_dir: Path,
    ) -> None:
        self.base_url = base_url.rstrip("/")
        self.api_url = api_url.rstrip("/")
        self.headless = headless
        self.report_dir = report_dir
        self.screenshots_dir = report_dir / "screenshots"
        self.screenshots_dir.mkdir(parents=True, exist_ok=True)

        self.ts = datetime.now().strftime("%Y%m%d%H%M%S")
        self.qa_user_email = f"qa_user_{self.ts}@gastrospot.local"
        self.qa_user_pass = "QaTest@1234!"
        self.admin_email = os.environ.get("GASTROSPOT_E2E_ADMIN_EMAIL", "admin@gastrospot.local")
        self.admin_pass = os.environ.get("GASTROSPOT_E2E_ADMIN_PASSWORD", "Admin@1234")
        self.manager_email = "manager@gastrospot.local"
        self.manager_pass = "Manager@1234"
        self.staff_email = "staff@gastrospot.local"
        self.staff_pass = "Staff@1234"

        self.restaurant_name = f"QA Bistro {self.ts}"
        self.restaurant_id: int | None = None
        self.menu_item_name = f"QA Burger {self.ts}"
        self.menu_item_id: int | None = None
        self.ui_order_id: int | None = None
        self.mobile_order_id: int | None = None

        self.scenarios: list[ScenarioRecord] = []

    def take_error_screenshot(self, page: Page | None, label: str) -> str:
        if page is None:
            return "-"
        safe_label = "".join(c if c.isalnum() or c in "-_" else "_" for c in label)
        path = self.screenshots_dir / f"err_{safe_label}_{self.ts}.png"
        try:
            page.screenshot(path=str(path), full_page=True)
            return str(path.relative_to(self.report_dir)).replace("\\", "/")
        except Exception:
            return "-"

    def run_step(
        self,
        scenario: ScenarioRecord,
        name: str,
        test_data: str,
        input_action: str,
        expected: str,
        fn: Callable[[], tuple[bool, str, str]],
        page: Page | None = None,
    ) -> bool:
        step_no = len(scenario.steps) + 1
        t0 = time.perf_counter()
        shot = "-"
        try:
            ok, actual, status = fn()
        except Exception as exc:
            ok = False
            actual = f"Wyjątek: {exc}"
            status = "ERR"
        dur_ms = int((time.perf_counter() - t0) * 1000)
        if not ok:
            shot = self.take_error_screenshot(page, f"{scenario.id}_step{step_no}")
            scenario.passed = False

        scenario.steps.append(
            StepRecord(
                step_no=step_no,
                name=name,
                test_data=test_data,
                input_action=input_action,
                expected=expected,
                actual=actual,
                passed=ok,
                http_status=status,
                screenshot=shot,
                duration_ms=dur_ms,
            )
        )
        return ok

    # --- Helpers Playwright ---

    @staticmethod
    def wait_blazor(page: Page) -> None:
        page.wait_for_load_state("domcontentloaded")
        try:
            page.wait_for_selector("#blazor-circuit-ready", state="attached", timeout=6000)
        except Exception:
            page.wait_for_timeout(600)
        page.wait_for_timeout(250)

    def login_ui(self, page: Page, email: str, password: str) -> tuple[bool, str]:
        page.goto(f"{self.base_url}/logout", wait_until="domcontentloaded")
        page.goto(f"{self.base_url}/login", wait_until="domcontentloaded")
        page.fill("input[name='Input.Email'], input[autocomplete='email']", email)
        page.fill("input[name='Input.Password'], input[type='password']", password)
        page.click("button[type='submit']")
        try:
            page.wait_for_function("() => !window.location.pathname.endsWith('/login')", timeout=6000)
        except Exception:
            page.goto(f"{self.base_url}/", wait_until="domcontentloaded")
        if "/login" in page.url.lower():
            err = page.locator(".gs-auth-alert-error")
            msg = err.first.inner_text().strip() if err.count() > 0 else "Brak komunikatu błędu"
            return False, f"Pozostało na /login: {msg}"
        self.wait_blazor(page)
        is_dash = "Dashboard" in page.title() or page.locator("a[href='restaurants'], a[href='./restaurants']").count() > 0
        if not is_dash:
            return False, f"Nie zalogowano (brak pulpitu), title='{page.title()}', URL={page.url}"
        return True, f"Zalogowano pomyślnie, URL={page.url}"

    # --- Scenariusze ---

    def run_all(self) -> None:
        with sync_playwright() as p:
            browser: Browser = p.chromium.launch(headless=self.headless)
            try:
                self.s01_health()
                self.s02_landing_and_legal(browser)
                self.s03_anonymous_protection(browser)
                self.s04_register_and_validation(browser)
                self.s05_login_validation_and_roles(browser)
                self.s06_rbac_new_user(browser)
                self.s07_rbac_staff(browser)
                self.s08_rbac_manager(browser)
                self.s09_create_restaurant(browser)
                self.s10_create_menu_item(browser)
                self.s11_order_lifecycle_staff(browser)
                self.s12_reports_settings_privacy(browser)
                self.s13_mobile_api_read()
                self.s14_mobile_api_write_and_edge()
            finally:
                browser.close()

    def s01_health(self) -> None:
        sc = ScenarioRecord(id="S01", title="Health Check & Dostępność usług", level="Poziom 1 (Podstawy)")
        t0 = time.perf_counter()

        def check_health():
            code, data, raw = http_json("GET", f"{self.base_url}/health")
            ok = code == 200 and isinstance(data, dict) and data.get("status") == "Healthy"
            return ok, f"status={data.get('status') if isinstance(data, dict) else raw[:120]}", str(code)

        def check_api_health():
            code, data, raw = http_json("GET", f"{self.api_url}/health")
            ok = code == 200 and isinstance(data, dict) and data.get("status") == "Healthy"
            return ok, f"status={data.get('status') if isinstance(data, dict) else raw[:120]}", str(code)

        self.run_step(sc, "Health endpoint aplikacji", "-", f"GET {self.base_url}/health", "HTTP 200, status=Healthy", check_health)
        self.run_step(sc, "Health endpoint API", "-", f"GET {self.api_url}/health", "HTTP 200, status=Healthy", check_api_health)
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s02_landing_and_legal(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S02", title="Landing Page i strony prawne (anonimowy)", level="Poziom 1 (Podstawy)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL")
        page = ctx.new_page()
        try:
            def open_landing():
                resp = page.goto(f"{self.base_url}/", wait_until="domcontentloaded")
                self.wait_blazor(page)
                status = str(resp.status) if resp else "0"
                content = page.content()
                has_brand = "GASTRO-SPOT" in content
                has_login = "Przejdź do logowania" in content or page.locator("a[href*='login']").count() > 0
                ok = resp is not None and resp.status == 200 and has_brand and has_login
                return ok, f"Tytuł='{page.title()}', przycisk logowania={has_login}", status

            self.run_step(sc, "Otwarcie Landing Page", "Sesja anonimowa", f"GET {self.base_url}/", "HTTP 200, widoczny GASTRO-SPOT i link do logowania", open_landing, page)

            for slug, label in [
                ("regulamin", "Regulamin"),
                ("polityka-prywatnosci", "Polityka prywatności"),
                ("cookies", "Polityka cookies"),
                ("kontakt", "Kontakt"),
            ]:
                def check_legal(s=slug):
                    resp = page.goto(f"{self.base_url}/{s}", wait_until="domcontentloaded")
                    status = str(resp.status) if resp else "0"
                    text_len = len(page.locator("body").inner_text().strip())
                    ok = resp is not None and resp.status == 200 and text_len > 50
                    return ok, f"Długość treści={text_len} zn., URL={page.url}", status

                self.run_step(sc, f"Strona prawna: {label}", slug, f"GET {self.base_url}/{slug}", "HTTP 200 i wyrenderowana treść", check_legal, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s03_anonymous_protection(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S03", title="Ochrona tras przed dostępem anonimowym", level="Poziom 1 (Podstawy)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL")
        page = ctx.new_page()
        try:
            for route in ["restaurants", "orders", "reports", "settings", "centrum-prywatnosci"]:
                def check_redirect(r=route):
                    resp = page.goto(f"{self.base_url}/{r}", wait_until="domcontentloaded")
                    status = str(resp.status) if resp else "0"
                    ok = "/login" in page.url.lower()
                    return ok, f"Przekierowano do {page.url}", status

                self.run_step(sc, f"Blokada /{route} dla anonimowego", f"/{route}", f"GET {self.base_url}/{route}", "Przekierowanie do /login", check_redirect, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s04_register_and_validation(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S04", title="Rejestracja nowego konta i walidacja błędów", level="Poziom 2 (Auth & Walidacja)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL")
        page = ctx.new_page()
        try:
            def invalid_register():
                page.goto(f"{self.base_url}/register", wait_until="domcontentloaded")
                page.fill("input[name='email'], input[autocomplete='email']", f"bad_{self.ts}@gastrospot.local")
                page.fill("input[name='password'], input[autocomplete='new-password']", self.qa_user_pass)
                page.fill("input[name='confirmPassword']", "InneHaslo123!")
                page.click("button[type='submit']")
                page.wait_for_timeout(400)
                ok = "/register" in page.url.lower()
                val_count = page.locator(".gs-validation-message, .validation-message, .gs-auth-alert-error").count()
                return ok and val_count > 0, f"Pozostało na /register, komunikaty walidacji={val_count}", "200"

            def valid_register():
                page.goto(f"{self.base_url}/register", wait_until="domcontentloaded")
                page.fill("input[name='email'], input[autocomplete='email']", self.qa_user_email)
                page.fill("input[name='password'], input[autocomplete='new-password']", self.qa_user_pass)
                page.fill("input[name='confirmPassword']", self.qa_user_pass)
                checkboxes = page.locator("input[type='checkbox']")
                for i in range(checkboxes.count()):
                    if not checkboxes.nth(i).is_checked():
                        checkboxes.nth(i).check()
                page.click("button[type='submit']")
                try:
                    page.wait_for_function("() => !window.location.pathname.endsWith('/register')", timeout=7000)
                except Exception:
                    pass
                self.wait_blazor(page)
                ok = "/register" not in page.url.lower()
                return ok, f"Zarejestrowano {self.qa_user_email}, URL={page.url}", "200/302"

            self.run_step(sc, "Walidacja błędnej rejestracji", "Niezgodne hasła, brak zgód", "Wysłanie formularza /register", "Pozostanie na /register z błędem walidacji", invalid_register, page)
            self.run_step(sc, "Poprawna rejestracja konta QA", f"{self.qa_user_email} / {self.qa_user_pass}", "Wypełnienie /register + zgody + Submit", "Utworzenie konta i przekierowanie na pulpit", valid_register, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s05_login_validation_and_roles(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S05", title="Logowanie: błędne hasło, wylogowanie i poprawne logowanie Admin", level="Poziom 2 (Auth & Walidacja)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL")
        page = ctx.new_page()
        try:
            def bad_login():
                page.goto(f"{self.base_url}/login", wait_until="domcontentloaded")
                page.fill("input[name='Input.Email'], input[autocomplete='email']", self.admin_email)
                page.fill("input[name='Input.Password'], input[type='password']", "ZleHaslo999!")
                page.click("button[type='submit']")
                page.wait_for_timeout(500)
                err = page.locator(".gs-auth-alert-error")
                has_err = err.count() > 0
                msg = err.first.inner_text().strip() if has_err else "brak"
                return "/login" in page.url.lower() and has_err, f"Komunikat: {msg}", "200"

            def good_login():
                ok, msg = self.login_ui(page, self.admin_email, self.admin_pass)
                return ok, msg, "200/302"

            self.run_step(sc, "Logowanie z błędnym hasłem", f"{self.admin_email} / ZleHaslo999!", "POST /login", "Komunikat błędu, pozostanie na /login", bad_login, page)
            self.run_step(sc, "Poprawne logowanie Admin", f"{self.admin_email}", "POST /login", "Zalogowanie i przejście na pulpit", good_login, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s06_rbac_new_user(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S06", title="RBAC: Nowy użytkownik (bez roli operacyjnej)", level="Poziom 3 (RBAC & Wielokontowość)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL")
        page = ctx.new_page()
        try:
            self.run_step(sc, "Logowanie jako nowy użytkownik", self.qa_user_email, "Login UI", "Zalogowanie", lambda: (*self.login_ui(page, self.qa_user_email, self.qa_user_pass), "200"), page)

            def check_settings():
                resp = page.goto(f"{self.base_url}/settings", wait_until="domcontentloaded")
                self.wait_blazor(page)
                ok = "/settings" in page.url.lower() and "Ustawienia" in page.content()
                return ok, f"URL={page.url}", str(resp.status if resp else 0)

            self.run_step(sc, "Dostęp do /settings", self.qa_user_email, f"GET {self.base_url}/settings", "Dostęp przyznany", check_settings, page)

            for restricted in ["restaurants/new", "orders/new", "reports"]:
                def check_denied(r=restricted):
                    resp = page.goto(f"{self.base_url}/{r}", wait_until="domcontentloaded")
                    ok = "access-denied" in page.url.lower() or "odmowa" in page.content().lower() or "brak uprawnień" in page.content().lower()
                    return ok, f"URL={page.url}", str(resp.status if resp else 0)

                self.run_step(sc, f"Blokada /{restricted}", self.qa_user_email, f"GET {self.base_url}/{restricted}", "Odmowa dostępu (/access-denied)", check_denied, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s07_rbac_staff(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S07", title="RBAC: Rola Staff (operacyjny)", level="Poziom 3 (RBAC & Wielokontowość)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL")
        page = ctx.new_page()
        try:
            self.run_step(sc, "Logowanie jako Staff", self.staff_email, "Login UI", "Zalogowanie", lambda: (*self.login_ui(page, self.staff_email, self.staff_pass), "200"), page)

            def check_orders_new():
                resp = page.goto(f"{self.base_url}/orders/new", wait_until="domcontentloaded")
                self.wait_blazor(page)
                ok = "/orders/new" in page.url.lower() and "Nowe zamówienie" in page.content()
                return ok, f"URL={page.url}", str(resp.status if resp else 0)

            def check_reports_denied():
                resp = page.goto(f"{self.base_url}/reports", wait_until="domcontentloaded")
                ok = "access-denied" in page.url.lower() or "odmowa" in page.content().lower()
                return ok, f"URL={page.url}", str(resp.status if resp else 0)

            def check_rest_new_denied():
                resp = page.goto(f"{self.base_url}/restaurants/new", wait_until="domcontentloaded")
                ok = "access-denied" in page.url.lower() or "odmowa" in page.content().lower()
                return ok, f"URL={page.url}", str(resp.status if resp else 0)

            self.run_step(sc, "Dostęp Staff do /orders/new", self.staff_email, f"GET {self.base_url}/orders/new", "Formularz zamówienia dostępny", check_orders_new, page)
            self.run_step(sc, "Blokada /reports dla Staff", self.staff_email, f"GET {self.base_url}/reports", "Odmowa dostępu", check_reports_denied, page)
            self.run_step(sc, "Blokada /restaurants/new dla Staff", self.staff_email, f"GET {self.base_url}/restaurants/new", "Odmowa dostępu", check_rest_new_denied, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s08_rbac_manager(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S08", title="RBAC: Rola Manager", level="Poziom 3 (RBAC & Wielokontowość)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL")
        page = ctx.new_page()
        try:
            self.run_step(sc, "Logowanie jako Manager", self.manager_email, "Login UI", "Zalogowanie", lambda: (*self.login_ui(page, self.manager_email, self.manager_pass), "200"), page)

            for allowed in ["restaurants/new", "orders/new", "reports"]:
                def check_allowed(r=allowed):
                    resp = page.goto(f"{self.base_url}/{r}", wait_until="domcontentloaded")
                    self.wait_blazor(page)
                    ok = f"/{r}" in page.url.lower() and "access-denied" not in page.url.lower()
                    return ok, f"URL={page.url}", str(resp.status if resp else 0)

                self.run_step(sc, f"Dostęp Manager do /{allowed}", self.manager_email, f"GET {self.base_url}/{allowed}", "Strona załadowana poprawnie", check_allowed, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s09_create_restaurant(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S09", title="Zarządzanie restauracją (walidacja + utworzenie + weryfikacja)", level="Poziom 4 (Przepływ biznesowy)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL", viewport={"width": 1280, "height": 800})
        page = ctx.new_page()
        try:
            self.run_step(sc, "Logowanie jako Admin", self.admin_email, "Login UI", "Zalogowanie", lambda: (*self.login_ui(page, self.admin_email, self.admin_pass), "200"), page)

            def validate_empty():
                page.goto(f"{self.base_url}/restaurants/new", wait_until="domcontentloaded")
                self.wait_blazor(page)
                page.click("button[type='submit']")
                page.wait_for_timeout(400)
                val = page.locator(".validation-errors, .validation-message, .text-danger").count()
                ok = "/restaurants/new" in page.url.lower() and val > 0
                return ok, f"Komunikaty walidacji={val}", "200"

            def create_rest():
                page.fill("#name", self.restaurant_name)
                page.fill("textarea", f"Restauracja QA utworzona {self.ts}")
                page.fill("input[placeholder*='Ulica']", "ul. Testowa 10")
                page.fill("input[placeholder*='Nazwa miasta']", "Warszawa")
                page.fill("input[placeholder='00-000']", "00-001")
                page.fill("input[placeholder*='+48']", "+48 22 100 20 30")
                page.fill("input[placeholder*='kontakt@']", f"bistro_{self.ts}@gastrospot.local")
                page.click("button[type='submit']")
                page.wait_for_function("() => !window.location.pathname.endsWith('/restaurants/new')", timeout=8000)
                self.wait_blazor(page)
                # Odczyt ID z listy /restaurants w UI
                page.goto(f"{self.base_url}/restaurants", wait_until="domcontentloaded")
                self.wait_blazor(page)
                import re
                link = page.locator("a[href*='restaurants/']", has_text=self.restaurant_name)
                if link.count() > 0:
                    href = link.first.get_attribute("href") or ""
                    m = re.search(r"restaurants/(\d+)", href)
                    if m:
                        self.restaurant_id = int(m.group(1))
                else:
                    # Fallback: kliknij wiersz lub szukaj w HTML
                    m = re.search(r"restaurants/(\d+)[^>]*>[^<]*" + re.escape(self.restaurant_name), page.content())
                    if m:
                        self.restaurant_id = int(m.group(1))
                ok = self.restaurant_id is not None
                return ok, f"Utworzono '{self.restaurant_name}' (ID={self.restaurant_id})", "200"

            def verify_details():
                if self.restaurant_id is None:
                    return False, "Brak restaurant_id", "-"
                resp = page.goto(f"{self.base_url}/restaurants/{self.restaurant_id}", wait_until="domcontentloaded")
                self.wait_blazor(page)
                ok = self.restaurant_name in page.content()
                return ok, f"Szczegóły ID={self.restaurant_id} zawierają nazwę", str(resp.status if resp else 0)

            self.run_step(sc, "Walidacja pustego formularza restauracji", "Puste pola wymagane", "Kliknięcie Zapisz na /restaurants/new", "Zablokowanie zapisu + błędy walidacji", validate_empty, page)
            self.run_step(sc, "Utworzenie nowej restauracji", self.restaurant_name, "Wypełnienie formularza + Zapisz", "Zapis w bazie i przekierowanie", create_rest, page)
            self.run_step(sc, "Weryfikacja strony szczegółów restauracji", f"ID={self.restaurant_id}", f"GET /restaurants/{self.restaurant_id}", "Widoczna nazwa nowej restauracji", verify_details, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s10_create_menu_item(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S10", title="Zarządzanie menu restauracji (dodanie pozycji + globalne menu)", level="Poziom 4 (Przepływ biznesowy)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL", viewport={"width": 1280, "height": 800})
        page = ctx.new_page()
        try:
            self.run_step(sc, "Logowanie jako Admin", self.admin_email, "Login UI", "Zalogowanie", lambda: (*self.login_ui(page, self.admin_email, self.admin_pass), "200"), page)

            def add_menu():
                if self.restaurant_id is None:
                    return False, "Brak restaurant_id z S09", "-"
                page.goto(f"{self.base_url}/restaurants/{self.restaurant_id}/menu/new", wait_until="domcontentloaded")
                self.wait_blazor(page)
                page.fill("#name", self.menu_item_name)
                page.fill("textarea", "Wołowina 200g, ser cheddar, sos BBQ")
                price_input = page.locator("input[aria-required='true']").nth(1)
                price_input.fill("39.50")
                page.click("button[type='submit']")
                page.wait_for_function("() => !window.location.pathname.endsWith('/menu/new')", timeout=8000)
                self.wait_blazor(page)
                in_menu = self.menu_item_name in page.content()
                import re
                m = re.search(r"menu/(\d+)/edit", page.content())
                if m:
                    self.menu_item_id = int(m.group(1))
                return in_menu, f"Dodano '{self.menu_item_name}' (ID={self.menu_item_id}, widoczne w menu={in_menu})", "200"

            def check_global_menu():
                resp = page.goto(f"{self.base_url}/menu", wait_until="domcontentloaded")
                self.wait_blazor(page)
                ok = self.menu_item_name in page.content()
                return ok, f"Pozycja '{self.menu_item_name}' widoczna na /menu", str(resp.status if resp else 0)

            self.run_step(sc, "Dodanie pozycji menu", f"{self.menu_item_name}, 39.50 PLN", f"Formularz /restaurants/{self.restaurant_id}/menu/new", "Pozycja zapisana w menu restauracji", add_menu, page)
            self.run_step(sc, "Weryfikacja na globalnym /menu", self.menu_item_name, f"GET {self.base_url}/menu", "Pozycja widoczna na liście globalnej", check_global_menu, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s11_order_lifecycle_staff(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S11", title="Pełny cykl zamówienia w UI (Staff)", level="Poziom 4 (Przepływ biznesowy)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL", viewport={"width": 1280, "height": 800})
        page = ctx.new_page()
        try:
            self.run_step(sc, "Logowanie jako Staff", self.staff_email, "Login UI", "Zalogowanie", lambda: (*self.login_ui(page, self.staff_email, self.staff_pass), "200"), page)

            def create_order_ui():
                if self.restaurant_id is None:
                    return False, "Brak restaurant_id", "-"
                page.goto(f"{self.base_url}/orders/new", wait_until="domcontentloaded")
                self.wait_blazor(page)

                # Wybór restauracji w RadzenDropDown #restaurant
                page.locator("#restaurant").click()
                page.wait_for_timeout(300)
                page.locator(".rz-dropdown-items li", has_text=self.restaurant_name).first.click()
                page.wait_for_timeout(400)

                page.fill("input[placeholder='Jan Kowalski']", f"Klient QA {self.ts}")
                page.fill("input[placeholder*='+48 500']", "+48 500 600 700")
                page.fill("input[placeholder='klient@email.com']", f"klient_{self.ts}@example.com")

                # Dodanie pozycji menu (drugi lub trzeci dropdown na stronie - "Wybierz pozycję...")
                menu_dd = page.locator(".rz-dropdown", has_text="Wybierz pozycję")
                if menu_dd.count() > 0:
                    menu_dd.first.click()
                    page.wait_for_timeout(300)
                    page.locator(".rz-dropdown-items li", has_text=self.menu_item_name).last.click()
                    page.wait_for_timeout(200)
                    page.locator("button:has-text('Dodaj')").click()
                    page.wait_for_timeout(300)

                page.click("button[type='submit']")
                page.wait_for_function("() => !window.location.pathname.endsWith('/orders/new')", timeout=8000)
                self.wait_blazor(page)

                # Odczyt ID utworzonego zamówienia z URL lub listy /orders
                import re
                m_url = re.search(r"orders/(\d+)", page.url)
                if m_url:
                    self.ui_order_id = int(m_url.group(1))
                else:
                    page.goto(f"{self.base_url}/orders", wait_until="domcontentloaded")
                    self.wait_blazor(page)
                    m_html = re.search(r"orders/(\d+)", page.content())
                    if m_html:
                        self.ui_order_id = int(m_html.group(1))
                ok = self.ui_order_id is not None and f"Klient QA {self.ts}" in page.content()
                return ok, f"Utworzono zamówienie UI ID={self.ui_order_id}, URL={page.url}", "200"

            def verify_order_details():
                if self.ui_order_id is None:
                    return False, "Brak ui_order_id", "-"
                resp = page.goto(f"{self.base_url}/orders/{self.ui_order_id}", wait_until="domcontentloaded")
                self.wait_blazor(page)
                content = page.content()
                ok = f"Klient QA {self.ts}" in content and self.menu_item_name in content
                return ok, f"Szczegóły zamówienia #{self.ui_order_id} poprawne", str(resp.status if resp else 0)

            self.run_step(sc, "Złożenie zamówienia przez Staff", f"Klient QA {self.ts}, {self.menu_item_name}", "Wypełnienie /orders/new + Dodaj + Zapisz", "Utworzenie zamówienia w bazie", create_order_ui, page)
            self.run_step(sc, "Weryfikacja szczegółów zamówienia", f"Order #{self.ui_order_id}", f"GET /orders/{self.ui_order_id}", "Widoczne dane klienta i pozycja menu", verify_order_details, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s12_reports_settings_privacy(self, browser: Browser) -> None:
        sc = ScenarioRecord(id="S12", title="Raporty (Admin), Ustawienia i Centrum Prywatności RODO (Nowy user)", level="Poziom 4 (Przepływ biznesowy)")
        t0 = time.perf_counter()
        ctx = browser.new_context(locale="pl-PL", viewport={"width": 1280, "height": 800})
        page = ctx.new_page()
        try:
            self.run_step(sc, "Logowanie jako Admin", self.admin_email, "Login UI", "Zalogowanie", lambda: (*self.login_ui(page, self.admin_email, self.admin_pass), "200"), page)

            def check_reports():
                resp = page.goto(f"{self.base_url}/reports", wait_until="domcontentloaded")
                self.wait_blazor(page)
                content = page.content()
                has_exports = "Eksport CSV" in content and "Eksport Excel" in content and "Eksport PDF" in content
                return has_exports, f"Raporty załadowane, przyciski eksportu={has_exports}", str(resp.status if resp else 0)

            self.run_step(sc, "Widok raportów i przycisków eksportu", self.admin_email, f"GET {self.base_url}/reports", "Widoczne dane i przyciski CSV/Excel/PDF", check_reports, page)

            def login_privacy_user():
                ok, msg = self.login_ui(page, self.qa_user_email, self.qa_user_pass)
                if not ok:
                    ok, msg = self.login_ui(page, "user@gastrospot.local", "User@1234")
                return ok, msg, "200"

            self.run_step(sc, "Przełączenie na użytkownika operacyjnego/QA", "qa_user lub user@gastrospot.local", "Login UI", "Zalogowanie", login_privacy_user, page)

            def submit_privacy():
                resp = page.goto(f"{self.base_url}/centrum-prywatnosci", wait_until="domcontentloaded")
                self.wait_blazor(page)
                detail_text = f"Żądanie QA {self.ts}"
                page.fill("#privacy-request-details", detail_text)
                page.click("button:has-text('Zarejestruj żądanie')")
                page.wait_for_timeout(800)
                ok = detail_text in page.content()
                return ok, f"Zarejestrowano żądanie RODO '{detail_text}'", str(resp.status if resp else 0)

            self.run_step(sc, "Złożenie żądania RODO w Centrum prywatności", f"Żądanie QA {self.ts}", "Wypełnienie #privacy-request-details + Submit", "Żądanie widoczne na liście Moje żądania", submit_privacy, page)
        finally:
            ctx.close()
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s13_mobile_api_read(self) -> None:
        sc = ScenarioRecord(id="S13", title="API Mobilne (MAUI): Odczyt restauracji, menu i zamówień", level="Poziom 5 (API Mobilne)")
        t0 = time.perf_counter()

        def get_rests():
            code, data, _ = http_json("GET", f"{self.api_url}/restaurants")
            found = isinstance(data, list) and any(r.get("name") == self.restaurant_name for r in data)
            return code == 200 and found, f"Liczba restauracji={len(data) if isinstance(data, list) else 0}, znaleziono QA={found}", str(code)

        def get_rest_page():
            code, data, _ = http_json("GET", f"{self.api_url}/restaurants/page?pageNumber=1&pageSize=5")
            ok = code == 200 and isinstance(data, dict) and "items" in data
            return ok, f"totalCount={data.get('totalCount') if isinstance(data, dict) else 'err'}", str(code)

        def get_menu_by_rest():
            code, data, _ = http_json("GET", f"{self.api_url}/menu/restaurant/{self.restaurant_id}")
            found = isinstance(data, list) and any(m.get("name") == self.menu_item_name for m in data)
            return code == 200 and found, f"Pozycji={len(data) if isinstance(data, list) else 0}, znaleziono QA={found}", str(code)

        def get_orders_page():
            code, data, _ = http_json("GET", f"{self.api_url}/orders/page?pageNumber=1&pageSize=5")
            ok = code == 200 and isinstance(data, dict) and "items" in data
            return ok, f"totalCount={data.get('totalCount') if isinstance(data, dict) else 'err'}", str(code)

        self.run_step(sc, "Lista restauracji API", "-", f"GET {self.api_url}/restaurants", "200 OK + zawiera QA Bistro", get_rests)
        self.run_step(sc, "Stronicowanie restauracji API", "pageNumber=1, pageSize=5", f"GET {self.api_url}/restaurants/page", "200 OK + struktura paginacji", get_rest_page)
        self.run_step(sc, "Menu restauracji API", f"restaurantId={self.restaurant_id}", f"GET {self.api_url}/menu/restaurant/{self.restaurant_id}", "200 OK + zawiera QA Burger", get_menu_by_rest)
        self.run_step(sc, "Stronicowanie zamówień API", "pageNumber=1, pageSize=5", f"GET {self.api_url}/orders/page", "200 OK + struktura paginacji", get_orders_page)
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    def s14_mobile_api_write_and_edge(self) -> None:
        sc = ScenarioRecord(id="S14", title="API Mobilne (MAUI): Złożenie zamówienia, zmiana statusu i przypadki brzegowe", level="Poziom 5 (API Mobilne)")
        t0 = time.perf_counter()

        def post_order():
            if self.restaurant_id is None or self.menu_item_id is None:
                return False, "Brak restaurant_id lub menu_item_id", "-"
            payload = {
                "restaurantId": self.restaurant_id,
                "customerName": f"Mobile Klient {self.ts}",
                "customerPhone": "+48 600 700 800",
                "customerEmail": f"mobile_{self.ts}@example.com",
                "type": 1,  # TakeAway
                "status": 0,  # Pending
                "notes": "Zamówienie z testu API mobilnego",
                "items": [
                    {
                        "menuItemId": self.menu_item_id,
                        "quantity": 1,
                        "unitPrice": 39.50,
                        "totalPrice": 39.50,
                    }
                ],
            }
            code, data, raw = http_json("POST", f"{self.api_url}/orders", payload)
            if code in (200, 201) and isinstance(data, dict) and data.get("id"):
                self.mobile_order_id = data["id"]
                return True, f"Utworzono mobile_order_id={self.mobile_order_id}", str(code)
            return False, f"Błąd tworzenia: {raw[:200]}", str(code)

        def put_status():
            if self.mobile_order_id is None:
                return False, "Brak mobile_order_id", "-"
            code, data, raw = http_json("PUT", f"{self.api_url}/orders/{self.mobile_order_id}/status?status=Confirmed")
            ok = code == 200 and isinstance(data, dict) and data.get("status") == 1
            return ok, f"Nowy status={data.get('status') if isinstance(data, dict) else raw[:120]}", str(code)

        def get_nonexistent():
            code, data, _ = http_json("GET", f"{self.api_url}/restaurants/999999")
            ok = code in (200, 204, 404) and data is None
            return ok, f"Obsłużono brak zasobu (code={code}, data={data})", str(code)

        self.run_step(sc, "Utworzenie zamówienia przez API mobilne", f"restaurantId={self.restaurant_id}, item={self.menu_item_id}", f"POST {self.api_url}/orders", "200 OK + zwrócone ID zamówienia", post_order)
        self.run_step(sc, "Zmiana statusu zamówienia przez API", f"id={self.mobile_order_id}, status=Confirmed", f"PUT {self.api_url}/orders/{self.mobile_order_id}/status?status=Confirmed", "200 OK + status=1 (Confirmed)", put_status)
        self.run_step(sc, "Przypadek brzegowy: nieistniejące ID", "id=999999", f"GET {self.api_url}/restaurants/999999", "Brak błędu 500 (200/204/404, null)", get_nonexistent)
        sc.duration_ms = int((time.perf_counter() - t0) * 1000)
        self.scenarios.append(sc)

    # --- Raportowanie ---

    def generate_reports(self, start_time: str, end_time: str, total_duration_s: float) -> bool:
        total_scenarios = len(self.scenarios)
        passed_scenarios = sum(1 for s in self.scenarios if s.passed)
        failed_scenarios = total_scenarios - passed_scenarios
        overall_pass = failed_scenarios == 0
        overall_label = "PRZESZEDL" if overall_pass else "NIE PRZESZEDL"

        total_steps = sum(len(s.steps) for s in self.scenarios)
        passed_steps = sum(1 for s in self.scenarios for st in s.steps if st.passed)
        failed_steps = total_steps - passed_steps

        # JSON report
        json_data = {
            "project": "GASTRO_SPOT",
            "base_url": self.base_url,
            "api_url": self.api_url,
            "start_time": start_time,
            "end_time": end_time,
            "duration_seconds": round(total_duration_s, 2),
            "overall_result": overall_label,
            "passed": overall_pass,
            "summary": {
                "scenarios_total": total_scenarios,
                "scenarios_passed": passed_scenarios,
                "scenarios_failed": failed_scenarios,
                "steps_total": total_steps,
                "steps_passed": passed_steps,
                "steps_failed": failed_steps,
            },
            "test_accounts": {
                "qa_registered_user": self.qa_user_email,
                "admin": self.admin_email,
                "manager": self.manager_email,
                "staff": self.staff_email,
            },
            "scenarios": [asdict(s) for s in self.scenarios],
        }
        (self.report_dir / "RAPORT_E2E.json").write_text(
            json.dumps(json_data, indent=2, ensure_ascii=False), encoding="utf-8"
        )

        # Markdown report
        lines: list[str] = [
            "# Raport z wykonania testów E2E — GASTRO-SPOT",
            "",
            f"- **Wynik ogólny:** **{overall_label}** ({'PASS' if overall_pass else 'FAIL'})",
            f"- **Początek wykonania:** `{start_time}`",
            f"- **Koniec wykonania:** `{end_time}`",
            f"- **Czas trwania:** `{total_duration_s:.2f} s`",
            f"- **Adres Web:** `{self.base_url}`",
            f"- **Adres API:** `{self.api_url}`",
            "",
            "## Podsumowanie liczbowe",
            "",
            "| Metryka | Wartość |",
            "|---|---|",
            f"| Scenariusze ogółem | {total_scenarios} |",
            f"| Scenariusze zaliczone | {passed_scenarios} |",
            f"| Scenariusze nieudane | {failed_scenarios} |",
            f"| Kroki ogółem | {total_steps} |",
            f"| Kroki zaliczone | {passed_steps} |",
            f"| Kroki nieudane | {failed_steps} |",
            "",
            "## Użyte konta testowe",
            "",
            f"- Nowo zarejestrowane konto QA: `{self.qa_user_email}`",
            f"- Admin: `{self.admin_email}`",
            f"- Manager: `{self.manager_email}`",
            f"- Staff: `{self.staff_email}`",
            "",
            "## Szczegóły scenariuszy i kroków",
            "",
        ]

        for sc in self.scenarios:
            badge = "PRZESZEDL" if sc.passed else "NIE PRZESZEDL"
            lines.append(f"### {sc.id}: {sc.title} — **{badge}** ({sc.level}, {sc.duration_ms} ms)")
            lines.append("")
            lines.append("| # | Krok | Dane testowe | Wejście (akcja/request) | Efekt (oczekiwany vs faktyczny) | HTTP | Screenshot |")
            lines.append("|---|---|---|---|---|---|---|")
            for st in sc.steps:
                st_badge = "PASS" if st.passed else "FAIL"
                efekt = f"**{st_badge}**: {st.actual} *(oczekiwano: {st.expected})*"
                shot = f"`{st.screenshot}`" if st.screenshot != "-" else "-"
                lines.append(
                    f"| {st.step_no} | {st.name} | {st.test_data} | `{st.input_action}` | {efekt} | {st.http_status} | {shot} |"
                )
            lines.append("")

        (self.report_dir / "RAPORT_E2E.md").write_text("\n".join(lines), encoding="utf-8")
        return overall_pass


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Runner testów E2E (Playwright + API) dla GASTRO-SPOT")
    parser.add_argument("--base-url", default="http://localhost:5103/app", help="Bazowy URL aplikacji web")
    parser.add_argument("--api-url", default="http://localhost:5103/app/api", help="Bazowy URL API mobilnego")
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--headless", action="store_true", default=True, help="Uruchom przeglądarkę w trybie headless (domyślnie)")
    group.add_argument("--headed", action="store_true", help="Uruchom przeglądarkę z oknem (headed)")
    parser.add_argument("--report-dir", default=str(Path(__file__).resolve().parent), help="Katalog zapisu raportów")
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    headless = not args.headed
    report_dir = Path(args.report_dir).resolve()
    report_dir.mkdir(parents=True, exist_ok=True)

    start_dt = now_iso()
    t0 = time.perf_counter()

    runner = E2ERunner(
        base_url=args.base_url,
        api_url=args.api_url,
        headless=headless,
        report_dir=report_dir,
    )
    runner.run_all()

    total_s = time.perf_counter() - t0
    end_dt = now_iso()
    passed = runner.generate_reports(start_dt, end_dt, total_s)

    print(f"[GASTRO-SPOT E2E] Wynik: {'PRZESZEDL' if passed else 'NIE PRZESZEDL'} | Czas: {total_s:.2f}s | Raport: {report_dir / 'RAPORT_E2E.md'}")
    return 0 if passed else 1


if __name__ == "__main__":
    sys.exit(main())

# Plan dokończenia GASTRO-SPOT

## Stan wejściowy

GASTRO-SPOT jest aplikacją B2B dla gastronomii: ASP.NET Core Blazor Server, EF Core, Identity, PostgreSQL/SQLite oraz .NET MAUI Blazor Hybrid. Repozytorium nie zawiera AI Relay, systemu płatności, subskrypcji ani reklam.

## Zakres wykonany

- ujednolicenie polskich tekstów UI i landing page one-page;
- ochrona tras, walidacja danych domenowych i serwerowe reguły zamówień;
- trwałe preferencje użytkownika, eksport CSV/Excel i health check;
- testy jednostkowe, integracyjne i E2E;
- dokumentacja prawna, konfiguracja produkcyjna Docker/Caddy i backup;
- rozdzielone szablony `.env` dla backendu, web, landing i MAUI oraz jawny skrypt `restore.sh`;
- aktualizacja produkcyjna ma automatyczną próbę rollbacku do poprzedniego commita po błędzie build/start/smoke (`ROLLBACK_ON_FAILURE=1` domyślnie);
- jawne decyzje o niewdrażaniu płatności, reklam i AI Relay bez wymaganych danych oraz produktu.

## Warunki przed publikacją

1. Uzupełnić zatwierdzone dane kontaktowe w `LegalCompliance`.
2. Zatwierdzić treści prawne i rolę GBCOM: administrator, procesor albo model mieszany.
3. Uzupełnić sekrety `.env` poza repozytorium.
4. Zacommitować i opublikować uzgodniony snapshot zmian.
5. Wykonać `deploy-first.sh`, konfigurację współdzielonego Caddy i smoke testy.

Płatności, reklamy i AI Relay pozostają wyłączone do czasu spełnienia warunków opisanych w odpowiednich audytach.

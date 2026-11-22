# Architektura aktualna — GASTRO-SPOT

**Stan:** aktualny po wdrożonych poprawkach bezpieczeństwa, ownership i stabilizacji testów.

---

## 1. Stos technologiczny

| Obszar | Technologia |
|---|---|
| Web | Blazor Server / ASP.NET Core (.NET 10) |
| UI | Radzen.Blazor + własne komponenty bazowe |
| Dane | EF Core + ASP.NET Identity |
| Baza dev | SQLite fallback |
| Baza prod | PostgreSQL |
| Mobile | .NET MAUI |
| Testy unit | xUnit |
| Testy E2E | Playwright + NUnit |
| Reverse proxy | Caddy |
| Kontenery | Docker / Docker Compose |

---

## 2. Warstwy rozwiązania

| Projekt | Odpowiedzialność |
|---|---|
| `GastroSpot.Web` | UI Blazor, routing, auth UI, DI, middleware, health |
| `GastroSpot.Infrastructure` | `ApplicationDbContext`, Identity, migracje, serwisy EF |
| `GastroSpot.Shared` | modele domenowe, interfejsy serwisów, komponenty bazowe |
| `GastroSpot.MauiApp` | aplikacja mobilna oparta o współdzielone modele/usługi |
| `tests/GastroSpot.Tests.Unit` | testy jednostkowe modeli i serwisów |
| `tests/GastroSpot.Tests.E2E` | testy end-to-end UI |

---

## 3. Przepływ żądania i danych

1. Użytkownik wchodzi na stronę Blazor.
2. Komponent UI wstrzykuje `I*Service`.
3. Implementacja EF w `GastroSpot.Infrastructure` pobiera `ApplicationDbContext` z `IDbContextFactory`.
4. Dane są odczytywane/zapisywane przez EF Core.
5. Wynik wraca do komponentu, który renderuje stan UI.

W aplikacji nie ma klasycznego REST API dla logiki biznesowej. Interakcje przechodzą przez Blazor Server / SignalR; proste endpointy operacyjne obejmują `/health` i kompatybilny alias `/api/health`, a endpointy mobilne są zgrupowane pod `/api`.

---

## 4. Bezpieczeństwo architektoniczne

### 4.1 Uwierzytelnianie i role

- ASP.NET Identity + cookie auth
- role: `Admin`, `Manager`, `Staff`
- fallback policy wymusza autoryzację stron domyślnie

### 4.2 Ownership model

Aktualny model dostępu do zasobów:

| Rola | Zakres |
|---|---|
| `Admin` | pełny dostęp |
| `Manager` | tylko własne restauracje/menu/zamówienia przez `Restaurant.ManagerUserId` |
| `Staff` | tylko własne zamówienia przez `Order.CreatedByUserId` |

### 4.3 Defense in depth

- auth i role checks na poziomie stron
- auth i ownership checks także na poziomie serwisów EF
- audit-style logowanie operacji biznesowych i odrzuconych prób
- walidacja serwerowa danych wejściowych

---

## 5. Model danych

### Główne encje

- `Restaurant`
- `MenuItem`
- `Order`
- `OrderItem`
- `ApplicationUser`

### Pola audytowe i ownership

| Encja | Pola |
|---|---|
| `Restaurant` | `CreatedByUserId`, `UpdatedByUserId`, `ManagerUserId` |
| `MenuItem` | `CreatedByUserId`, `UpdatedByUserId` |
| `Order` | `CreatedByUserId`, `UpdatedByUserId` |

---

## 6. UI i komponenty bazowe

Dla głównych ekranów stosowany jest wspólny wzorzec stanów:

- `GSLoadingState`
- `GSEmptyState`
- `GSErrorState`

To daje spójny loading, retry i komunikaty pustych wyników na ekranach list, raportów i dashboardu.

---

## 7. Operacyjność

- automatyczne migracje przy starcie
- endpoint `/health`
- CI/CD z build + test + smoke
- skrypt `tools\verify.ps1` do lokalnej weryfikacji build/unit/integration/E2E

---

## 8. Powiązane dokumenty

- `docs/00_AUDYT_STARTOWY.md`
- `docs/02_RYZYKA_BEZPIECZENSTWA.md`
- `docs/03_PLAN_NAPRAWCZY.md`
- `docs/06_STRATEGIA_TESTOW.md`
- `docs/08_PIPELINE_I_DEPLOY.md`

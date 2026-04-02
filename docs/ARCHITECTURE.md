# Architektura systemu — GASTRO-SPOT

## Przegląd technologiczny

| Składnik | Technologia | Wersja |
|----------|------------|--------|
| Framework webowy | ASP.NET Core / Blazor Server (Interactive) | .NET 10 |
| Biblioteka UI | Radzen.Blazor (Material3 Dark) | 8.6.2 |
| Biblioteka współdzielona | GastroSpot.Shared (.NET 10 Class Library) | — |
| Aplikacja mobilna | .NET MAUI | .NET 10 |
| Testy jednostkowe | xUnit | 2.9.x |
| Testy E2E | Playwright + NUnit | 1.48.x |
| Reverse proxy | Caddy | 2.x |
| Konteneryzacja | Docker + Docker Compose | 24.x |

---

## Diagram architektury wysokiego poziomu

```
┌──────────────────────────────────────────────────────────────────┐
│                        KLIENCI                                    │
│                                                                   │
│   [Przeglądarka Web]        [Aplikacja MAUI (mobile)]            │
│         │                           │                             │
└─────────┼───────────────────────────┼─────────────────────────────┘
          │ HTTPS/WSS                 │ (bezpośrednie wywołania)
          ▼
┌─────────────────────────────┐
│   Caddy Reverse Proxy       │
│   (TLS termination, gzip)   │
└──────────────┬──────────────┘
               │ HTTP (wewnętrzna sieć Docker)
               ▼
┌──────────────────────────────────────────────────────────────────┐
│                    GastroSpot.Web (ASP.NET Core)                  │
│                                                                   │
│  ┌─────────────────┐   ┌───────────────────┐                     │
│  │  Blazor Server  │   │  ASP.NET Endpoints │                     │
│  │  Components     │   │  /health           │                     │
│  │  (Razor pages)  │   │                    │                     │
│  └────────┬────────┘   └───────────────────┘                     │
│           │ SignalR (WebSocket)                                   │
│           │ Dependency Injection                                  │
│           ▼                                                       │
│  ┌─────────────────────────────────────────────────────────┐     │
│  │               GastroSpot.Shared (Class Library)          │     │
│  │                                                          │     │
│  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐  │     │
│  │  │  Mock        │  │  Models /    │  │  Shared      │  │     │
│  │  │  Services    │  │  DTOs        │  │  Components  │  │     │
│  │  │  (in-memory) │  │              │  │  (Razor)     │  │     │
│  │  └──────────────┘  └──────────────┘  └──────────────┘  │     │
│  └─────────────────────────────────────────────────────────┘     │
└──────────────────────────────────────────────────────────────────┘
```

---

## Moduły aplikacji

### GastroSpot.Web

Główna aplikacja Blazor Server (Interactive Server rendering).

```
GastroSpot.Web/
├── Components/
│   ├── App.razor              # Główny komponent aplikacji
│   ├── Routes.razor           # Konfiguracja routingu
│   ├── Layout/
│   │   ├── MainLayout.razor   # Układ strony (sidebar + content)
│   │   └── NavMenu.razor      # Menu nawigacyjne
│   └── Pages/
│       ├── Dashboard.razor    # Strona główna / KPI
│       ├── Restaurants.razor  # Zarządzanie restauracjami
│       ├── Menu.razor         # Zarządzanie menu
│       ├── Orders.razor       # Obsługa zamówień
│       ├── Reports.razor      # Raporty i wykresy
│       └── Settings.razor     # Ustawienia aplikacji
├── wwwroot/
│   ├── css/
│   │   ├── app.css            # Style globalne
│   │   └── tokens.css         # CSS Variables (design tokens)
│   └── js/
│       └── app.js             # JavaScript helpers
└── Program.cs                 # Konfiguracja DI, middleware
```

### GastroSpot.Shared

Biblioteka współdzielona między Web i MAUI.

```
GastroSpot.Shared/
├── Models/
│   ├── Restaurant.cs          # Model restauracji
│   ├── MenuItem.cs            # Model pozycji menu
│   ├── MenuCategory.cs        # Kategoria menu
│   ├── Order.cs               # Model zamówienia
│   ├── OrderItem.cs           # Pozycja zamówienia
│   └── OrderStatus.cs         # Enum statusów zamówień
├── Services/
│   ├── Interfaces/
│   │   ├── IRestaurantService.cs
│   │   ├── IMenuService.cs
│   │   └── IOrderService.cs
│   └── Mock/
│       ├── MockRestaurantService.cs   # In-memory CRUD restauracji
│       ├── MockMenuService.cs         # In-memory CRUD menu
│       └── MockOrderService.cs        # In-memory CRUD zamówień
└── Components/                # Współdzielone komponenty Razor
```

---

## Design System

### Radzen.Blazor 8.6.2

Wszystkie komponenty UI pochodzą z biblioteki Radzen.Blazor (licencja bezpłatna). Użyte komponenty:

| Komponent Radzen | Zastosowanie |
|-----------------|-------------|
| `RadzenDataGrid` | Tabele danych (restauracje, zamówienia) |
| `RadzenChart` | Wykresy w Raportach i Dashboard |
| `RadzenDialog` | Okna dialogowe (potwierdzenia, formularze) |
| `RadzenNotification` | Powiadomienia toast |
| `RadzenButton` | Przyciski akcji |
| `RadzenTextBox`, `RadzenDropDown` | Pola formularzy |
| `RadzenCard` | Karty widżetów Dashboard |
| `RadzenBadge` | Statusy zamówień |
| `RadzenSidebar` | Nawigacja boczna |

### Material3 Dark Theme

Motyw skonfigurowany w `Program.cs`:

```csharp
builder.Services.AddRadzenComponents();
// Temat: Material3 Dark
```

### CSS Design Tokens

Plik `wwwroot/css/tokens.css` definiuje zmienne CSS systemu projektowego:

```css
:root {
  /* Kolory podstawowe */
  --color-primary: #BB86FC;
  --color-secondary: #03DAC6;
  --color-surface: #1E1E1E;
  --color-background: #121212;
  --color-error: #CF6679;
  --color-on-primary: #000000;
  --color-on-surface: #E1E1E1;

  /* Typografia */
  --font-size-base: 14px;
  --font-size-h1: 24px;
  --font-size-h2: 20px;

  /* Spacing */
  --spacing-xs: 4px;
  --spacing-sm: 8px;
  --spacing-md: 16px;
  --spacing-lg: 24px;
  --spacing-xl: 32px;

  /* Zaokrąglenia */
  --border-radius-sm: 4px;
  --border-radius-md: 8px;
  --border-radius-lg: 16px;
}
```

---

## Przepływy danych

### Przepływ CRUD (Dodawanie restauracji)

```
[Użytkownik klika "+ Dodaj"]
         │
         ▼
[Restaurants.razor — otwiera RadzenDialog]
         │
         ▼
[Użytkownik wypełnia formularz → klika "Zapisz"]
         │
         ▼
[Restaurants.razor → MockRestaurantService.CreateAsync(dto)]
         │
         ▼
[MockRestaurantService — dodaje do List<Restaurant> in-memory]
         │
         ▼
[Zwraca Restaurant z nowym Id]
         │
         ▼
[Blazor StateHasChanged() → odświeżenie RadzenDataGrid]
         │
         ▼
[Użytkownik widzi nową restaurację na liście]
```

### Przepływ zmiany statusu zamówienia

```
[Użytkownik klika przycisk statusu]
         │
         ▼
[Orders.razor → MockOrderService.UpdateStatusAsync(id, status)]
         │
         ▼
[MockOrderService — aktualizuje Order.Status in-memory]
         │
         ▼
[Blazor re-render — kolor statusu zmienia się natychmiast]
```

---

## Rejestracja serwisów (Dependency Injection)

`GastroSpot.Web/Program.cs`:

```csharp
// Rejestracja serwisów mock jako Singleton
// (dane współdzielone przez wszystkie sesje Blazor)
builder.Services.AddSingleton<IRestaurantService, MockRestaurantService>();
builder.Services.AddSingleton<IMenuService, MockMenuService>();
builder.Services.AddSingleton<IOrderService, MockOrderService>();

// Radzen UI
builder.Services.AddRadzenComponents();

// Blazor Server
builder.Services.AddServerSideBlazor();
```

> **Uwaga projektowa:** Serwisy zarejestrowane jako `Singleton` oznaczają, że dane są współdzielone między wszystkimi użytkownikami. Dla środowiska produkcyjnego z bazą danych zostaną zmienione na `Scoped`.

---

## Aplikacja MAUI (GastroSpot.MauiApp)

Aplikacja mobilna MAUI **nie jest częścią głównego pliku `.sln`** ze względu na konflikt przestrzeni nazw z `GastroSpot.Shared`.

### Budowanie osobne

```bash
cd GastroSpot.MauiApp
dotnet build GastroSpot.MauiApp/GastroSpot.MauiApp.csproj
```

### Współdzielenie kodu

MAUI współdzieli modele i interfejsy serwisów z `GastroSpot.Shared`. Implementacje serwisów (docelowo REST API calls) będą osobne.

---

## Bezpieczeństwo i ograniczenia obecnej wersji

| Obszar | Stan | Planowane |
|--------|------|-----------|
| Uwierzytelnianie | ❌ Brak | v1.1.0 |
| Autoryzacja / RBAC | ❌ Brak | v1.2.0 |
| Persystencja danych | ❌ In-memory | v1.1.0 (EF Core + SQLite/PostgreSQL) |
| Audit log | ❌ Brak | v1.2.0 |
| Rate limiting | ❌ Brak | v1.1.0 |
| HTTPS (lokalnie) | ❌ HTTP | Produkcja przez Caddy |

---

## Decyzje architektoniczne (ADR)

### ADR-001: Blazor Server zamiast Blazor WebAssembly

**Decyzja:** Interactive Server (SignalR)
**Uzasadnienie:** Niższa złożoność, brak potrzeby API REST, szybszy czas do gotowości MVP. Dane wrażliwe pozostają na serwerze.

### ADR-002: Serwisy mock in-memory zamiast bazy danych

**Decyzja:** Mock services z `List<T>` in-memory
**Uzasadnienie:** Zero zależności zewnętrznych, łatwe resetowanie stanu, idealne dla demo i testów.

### ADR-003: Radzen.Blazor zamiast MudBlazor/AntDesign

**Decyzja:** Radzen.Blazor 8.6.2 (bezpłatna licencja)
**Uzasadnienie:** Bogate komponenty wyspecjalizowane dla aplikacji biznesowych (DataGrid, Chart), Material3 Dark theme out-of-the-box.

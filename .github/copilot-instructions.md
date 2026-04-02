# Copilot Instructions — GASTRO-SPOT

## Project Overview

GASTRO-SPOT is a restaurant management system built with **Blazor Server (.NET 10)**, **Radzen.Blazor** UI components, **Entity Framework Core**, and **ASP.NET Identity**. It is structured as a multi-project .NET solution with separate layers for web, infrastructure, shared models/services, and a cross-platform mobile app.

**Communication language:** Polish (for comments in `.md` files, user-facing messages, and commit messages). Code identifiers and filenames use ASCII/English.

---

## Build & Run

```powershell
# Local development — app runs on http://localhost:5103
cd GastroSpot.Web && dotnet run

# Build (web only — recommended; MAUI project has a namespace conflict)
dotnet build GastroSpot.Web\GastroSpot.Web.csproj

# Build full solution (note: MauiApp may need to be built separately)
dotnet build GastroSpot.sln

# Publish
dotnet publish GastroSpot.Web\GastroSpot.Web.csproj -c Release -o ./publish

# Docker (full stack: PostgreSQL + Caddy + web)
docker compose up -d --build
# App at http://localhost (via Caddy) or http://localhost:8080 (direct)
```

Default credentials: `admin@gastrospot.local / Admin@1234`

---

## Tests

```powershell
# Unit tests (113 tests, xUnit)
dotnet test tests\GastroSpot.Tests.Unit\

# Single test or filtered suite
dotnet test tests\GastroSpot.Tests.Unit\ --filter "FullyQualifiedName~RestaurantService"

# E2E tests (51 tests, Playwright + NUnit) — requires the app running on :5103
dotnet test tests\GastroSpot.Tests.E2E\

# All tests via helper script
.\scripts\test_all.ps1
```

Quality gate: both `dotnet build` and `dotnet test` must be green before marking any task done.

---

## Architecture

### Project responsibilities

| Project | Role |
|---|---|
| `GastroSpot.Web` | Blazor Server app — pages, layout, auth UI, `Program.cs` |
| `GastroSpot.Infrastructure` | EF Core `ApplicationDbContext`, migrations, Identity, `Ef*Service` implementations |
| `GastroSpot.Shared` | Domain models, service interfaces, mock implementations, base Blazor components |
| `GastroSpot.MauiApp` | Hybrid Blazor+MAUI mobile app — build separately due to namespace conflict |
| `tests/GastroSpot.Tests.Unit` | xUnit unit tests (mock service tests, model validation, DbContext tests) |
| `tests/GastroSpot.Tests.E2E` | Playwright + NUnit end-to-end tests using Page Object Model |

### Data flow

Blazor pages → inject `I*Service` interfaces → resolved to `Ef*Service` (production) or `Mock*Service` (dev/testing) → `IDbContextFactory<ApplicationDbContext>` → SQLite (dev auto-fallback) or PostgreSQL (production).

There are **no REST API endpoints** for business logic. All UI interactions go through Blazor Server SignalR. The only HTTP endpoint is `/health`.

### Database

- **Development:** SQLite, created automatically in the temp folder. No setup required.
- **Production:** PostgreSQL 16 (configured via `ConnectionStrings__DefaultConnection`).
- Migrations are applied automatically on startup via `app.Services.InitializeDatabaseAsync()`.
- Seed data includes 3 restaurants, 7 menu items, 5 orders, and an admin user.

`DbContextFactory` pattern is used in all services — always `await using var db = await _factory.CreateDbContextAsync();`.

### Authentication & authorization

- ASP.NET Identity with cookie-based auth (8-hour sliding expiration).
- Roles: `Admin`, `Manager`, `Staff`.
- Blazor cascading `AuthenticationState` used in components. All pages require authorization by default.

---

## Key Conventions

### Service pattern

Interfaces live in `GastroSpot.Shared/Services/`, EF implementations in `GastroSpot.Infrastructure/Services/`, mock implementations in `GastroSpot.Shared/Services/`.

```csharp
// Interface (Shared)
public interface IRestaurantService
{
    Task<List<Restaurant>> GetAllAsync();
    Task<Restaurant?> GetByIdAsync(int id);
    Task<Restaurant> CreateAsync(Restaurant restaurant);
    Task<Restaurant> UpdateAsync(Restaurant restaurant);
    Task DeleteAsync(int id);
}

// EF implementation (Infrastructure) — always uses DbContextFactory
public class EfRestaurantService : IRestaurantService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;
    // ...
    public async Task<List<Restaurant>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.Restaurants.ToListAsync();
    }
}
```

DI is registered in `GastroSpot.Infrastructure/Extensions/ServiceCollectionExtensions.cs` via `AddInfrastructure(IConfiguration)`.

### Blazor page pattern

```razor
@page "/restaurants"
@rendermode InteractiveServer
@inject IRestaurantService RestaurantService

@code {
    private List<Restaurant> restaurants = new();
    private bool loading = true;

    protected override async Task OnInitializedAsync()
    {
        restaurants = await RestaurantService.GetAllAsync();
        loading = false;
    }
}
```

Always use `@rendermode InteractiveServer` on pages. Always handle `loading`, `empty`, and `error` UI states.

### UI components — strict rules

- **Never** use raw `<input>`, `<button>`, `<select>`, or inline `style=""` attributes.
- Use only **Base Components** (`GSButton`, `GSTextField`, `GSCard`) and **Radzen** components.
- All styling goes through CSS custom properties defined in `wwwroot/css/tokens.css`.
- Theme: Material3 Dark (`wwwroot/css/theme-dark.css`). Do not override Radzen styles outside `theme-dark.css`.
- Do not add page-level `<style>` blocks.

### Naming

| Element | Convention | Example |
|---|---|---|
| Namespaces | `GastroSpot.<Layer>` | `GastroSpot.Infrastructure.Services` |
| EF service classes | `Ef<Entity>Service` | `EfRestaurantService` |
| Interfaces | `I<Name>Service` | `IRestaurantService` |
| Private fields | `_camelCase` | `_factory` |
| Routes | kebab-case | `/menu/form`, `/orders` |
| Migrations | Auto-named by EF tooling; never hand-edit |

### No dead code

No large commented-out blocks, no `#if false`, no hidden-by-condition-always-false UI. Remove code when it is no longer used.

---

## Helper Scripts

Located in `tools/`:

```powershell
.\tools\check-prerequisites.ps1   # Verify .NET, Docker, etc.
.\tools\run-local.ps1              # Start app locally
.\tools\run-docker.ps1             # Start full Docker stack
.\tools\db-reset.ps1               # Drop and re-seed database
.\tools\verify.ps1                 # Smoke-test a running instance
.\tools\verify-running.ps1         # Health check
```

---

## Documentation

Authoritative project documentation is in `docs/`. Key files:

- `docs/ARCHITECTURE.md` — system architecture
- `docs/BUILD.md` — build details
- `docs/RUN_LOCAL.md`, `docs/RUN_DOCKER.md` — environment setup
- `docs/ENV_REFERENCE.md` — all environment variables
- `docs/TROUBLESHOOTING.md` — common issues

When adding features, update the relevant `docs/` files and `docs/audit/traceability_matrix.md` (document → implementation paths → tests).

---

## Quality Gates (from `.copilot/MASTER QUALITY CONTRACT.md`)

Before marking any change done:

1. `dotnet build` — green.
2. `dotnet test` — green (or explicitly explain why a test is skipped).
3. No new inline styles, raw HTML form elements, or dead code.
4. Every new page/endpoint/entity has a traceability entry linking: requirements doc → implementation file(s) → test(s).
5. UI components handle all four states: `loading`, `empty`, `error`, `success`.

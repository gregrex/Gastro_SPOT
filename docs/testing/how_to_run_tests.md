# How to Run Tests — GASTRO-SPOT

## Prerequisites

1. .NET 10 SDK installed (`dotnet --version`)
2. Playwright browsers installed:
   ```powershell
   cd tests/GastroSpot.Tests.E2E
   dotnet build
   pwsh bin/Debug/net10.0/playwright.ps1 install chromium
   ```

---

## Option A: All-in-one script

```powershell
cd C:\projekty\GASTRO_SPOT
.\scripts\test_all.ps1
```

The script:
1. Runs 64 unit tests
2. Starts the app (or detects if already running at `:5103`)
3. Runs 35 E2E tests with video recording
4. Reports pass/fail count and video directory

---

## Option B: Manual

### Step 1 — Start the app

```powershell
cd C:\projekty\GASTRO_SPOT\publish
$env:ASPNETCORE_ENVIRONMENT = "Testing"
$env:ASPNETCORE_URLS = "http://0.0.0.0:5103"
dotnet GastroSpot.Web.dll
```

Verify: `curl http://localhost:5103/health`

### Step 2 — Unit tests (no app needed)

```powershell
cd C:\projekty\GASTRO_SPOT
dotnet test tests/GastroSpot.Tests.Unit/
# Expected: 64 passed, 0 failed
```

### Step 3 — E2E tests (app must be running)

```powershell
cd C:\projekty\GASTRO_SPOT
$env:GASTROSPOT_BASE_URL = "http://localhost:5103"
dotnet test tests/GastroSpot.Tests.E2E/
# Expected: 35 passed, 0 failed
```

### Step 4 — View video recordings

Videos are recorded to:
```
tests/GastroSpot.Tests.E2E/bin/Debug/net10.0/videos/
```

Each test run creates a `.webm` file. Open with VLC or any modern browser.

---

## Filter/Run specific tests

```powershell
# Run only smoke tests
dotnet test tests/GastroSpot.Tests.E2E/ --filter "Category=Smoke"

# Run specific test by name
dotnet test tests/GastroSpot.Tests.E2E/ --filter "RestaurantForm_Create"

# Run specific test class
dotnet test tests/GastroSpot.Tests.E2E/ --filter "FullyQualifiedName~RestaurantTests"
```

---

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| E2E tests hang/timeout | App not running | Start app first (Step 1) |
| `window.DotNet` timeout | Blazor circuit not connecting | Check app logs for errors |
| Video directory empty | First run (browser not cached) | Run once, then check |
| Form test fails | App not updated | Stop app → `dotnet publish` → restart |
| Unit test build error | Missing package | `dotnet restore tests/GastroSpot.Tests.Unit/` |
| Playwright browser missing | Not installed | `pwsh playwright.ps1 install chromium` |

---

## Test Architecture

```
tests/
├── GastroSpot.Tests.Unit/
│   ├── Services/
│   │   ├── RestaurantServiceTests.cs   (11 tests)
│   │   ├── MenuItemServiceTests.cs     (13 tests)
│   │   └── OrderServiceTests.cs        (14 tests)
│   └── Models/
│       └── ModelValidationTests.cs     (26 tests)
└── GastroSpot.Tests.E2E/
    ├── GastroSpotTestBase.cs           (base class, video config)
    └── Tests/
        ├── DashboardTests.cs           (5 tests)
        ├── RestaurantTests.cs          (9 tests)
        ├── OrderTests.cs              (9 tests)
        ├── NavigationTests.cs          (6 tests)
        └── ReportsTests.cs            (4 tests + 2 shared)
```

### Key Configuration

- **E2E workers:** `NUnit.NumberOfTestWorkers=1` (sequential — Blazor circuit requirement)
- **App URL:** `http://localhost:5103` (configurable via `GASTROSPOT_BASE_URL` env var)
- **Video size:** 1280×720
- **Blazor wait:** `WaitForFunctionAsync(() => window.DotNet !== undefined, timeout: 20s)`
- **SPA navigation:** Use `Expect(Page).ToHaveURLAsync(...)` not `WaitForURLAsync`
- **Form fill:** Use `PressSequentiallyAsync` + `requestSubmit()` for Blazor forms

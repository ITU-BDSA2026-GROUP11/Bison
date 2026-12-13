Bison uses **NUnit** for unit testing and **Playwright** for end-to-end (E2E) testing. Unit tests verify individual components, while E2E tests simulate user interactions in a real browser.

### Prerequisites

Before running the tests, make sure the following software is installed:

- .NET 8 SDK
- PowerShell 7 (`pwsh`)
- Git

The repository should already be cloned. All commands must be executed from the **Bison project root**, unless stated otherwise.

### 1. Build the Project (All Operating Systems)

```sh
dotnet build
```

This compiles the application and test projects.

### 2. Run Unit Tests (All Operating Systems)

```sh
dotnet test tests/Bison.Tests
```

These tests verify individual components of Bison without requiring the application to be running.

---

### For MacOS/Linux

### 3. Install Playwright Browser

```sh
pwsh tests/Bison.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium
```

This installs Chromium, which Playwright uses for browser testing.

### 4. Start the E2E Application

Open a terminal in the project root and run:

```sh
export BISON_E2E_DB="$PWD/bison-e2e.db"
export BISON_E2E_CONNECTION="Data Source=$BISON_E2E_DB"

ASPNETCORE_ENVIRONMENT=E2E dotnet run --no-launch-profile \
  --project src/Bison.Razor \
  --urls http://127.0.0.1:5005
```

This starts Bison in the E2E environment using a separate SQLite test database.

Keep this terminal running while executing the E2E tests.

### 5. Run E2E Tests

Open a second terminal in the project root and run:

```sh
dotnet test tests/Bison.E2ETests
```

---

### For Windows (PowerShell)

### 3. Install Playwright Browser

Open PowerShell in the Bison project root and run:

```powershell
pwsh .\tests\Bison.E2ETests\bin\Debug\net8.0\playwright.ps1 install chromium
```

This installs Chromium for the E2E tests.

### 4. Start the E2E Application

Open a PowerShell terminal in the project root and run:

```powershell
$env:BISON_E2E_DB = Join-Path (Get-Location) "bison-e2e.db"
$env:BISON_E2E_CONNECTION = "Data Source=$env:BISON_E2E_DB"
$env:ASPNETCORE_ENVIRONMENT = "E2E"

dotnet run --no-launch-profile --project src/Bison.Razor --urls http://127.0.0.1:5005
```

This starts Bison using a separate SQLite test database.

Keep this terminal running while executing the E2E tests.

### 5. Run E2E Tests

Open a second PowerShell terminal in the project root and run:

```powershell
dotnet test tests/Bison.E2ETests
```

---

### 6. Test Results

After running the tests, the terminal displays the number of passed, failed, and skipped tests.

A successful run displays:

```text
Passed! - Failed: 0, Passed: ..., Skipped: 0
```

The E2E tests cover functionality such as:

- User registration and authentication
- Creating observations and comments
- Access restrictions for unauthenticated users
- Image uploads and Creative Commons license validation
- Accessibility checks using axe
- Protection against XSS and SQL injection

The E2E tests use a separate `bison-e2e.db` database to avoid modifying the normal application database.

To stop the E2E application, press `Ctrl+C` in the terminal running the server.

---

### Run all Tests

Alternatively, to run all tests, then:

1. Start the E2E Application in terminal 1
2. In terminal 2 run:

```sh
dotnet test
```

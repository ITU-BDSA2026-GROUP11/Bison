---
title: "Bison Project Report"
subtitle: "ITU BDSA 2026 Group 11"
author:
- "Samuel Bech Gayne, sgay@itu.dk, github: SamBGCode"
- "Oliver Riis Schytt, olrs@itu.dk, github: Oliver327e"
- "Torkil á Torkilsheyggi, toat@itu.dk, github: toat42"
numbersections: true
---

:::warning
**Before you start / before hand-in**

**Fill out the front page (the block at the very top between `---`):**
- Replace `<no>` with our group number from LearnIT.
- Fill in **name, ITU ID and GitHub handle for every member**. This is REQUIRED.

**HackMD does not show everything that ends up in the PDF.** The PDF is built with pandoc, so don't be confused if:
- The front page (title, names) is not shown here, but it **will** be in the PDF.
- Section numbers (1, 1.1, 1.2 …) are not shown here, but they **will** be in the PDF.
- Diagrams/images are not shown here, because they live in the repo (`docs/diagrams`, `docs/images`). They **will** be in the PDF.
- HackMD may complain about unknown fields in the top block (e.g. `subtitle`, `numbersections`). Ignore it; pandoc uses them.
- Grey `<!-- ... -->` notes are only visible in the editor, **not** in the PDF. They describe what each section must contain; delete them when the section is written.

**Delete this box before building the PDF.**
:::

# Design and Architecture of Bison

## Domain model

<!-- Illustration of the domain model. Must be correct and complete. If ASP.NET Identity is used, show it in the model. -->

<!-- Example of including a diagram (exported from Visual Paradigm as PDF, stored in docs/diagrams):
![Domain model](diagrams/domain_model.pdf)
-->

![Bison Domain Model.pdf](docs/diagrams/Bison Domain Model.pdf){ width=100% }

**(To be deleted) Note: Image exist in the repository and will show up when moved to Github**

Bison's domain model shows how authors, posts, observations, comments, proposals and taxa are connected.

Observation, Comment and Proposal inherit from Post, while Author inherits from ASP\.NET Core IdentityUser\<int>, which handles user accounts and authentication.



## Architecture — In the small

<!-- Illustrate the layers of the (onion) architecture and which parts of the code reside in which layer. -->


![Onion Architecture in Bison.pdf](docs/diagrams/Onion Architecture in Bison.pdf){ width=140%}

**(To be deleted) Note: Image exist in the repository and will show up when moved to Github**

Bison is split into three main projects following Onion Architecture:

**Bison.Core** contains the domain models, such as observations, authors, comments and taxa.

**Bison.Infrastructure** handles the application logic and database operations. The services handle the functionality, while the repositories use Entity Framework Core to communicate with the SQLite database.

**Bison.Razor** handles the user interface using ASP\.NET Core Razor Pages. The diagram shows which parts of the code belong to each project and how the projects depend on each other.


## Architecture of deployed application

<!-- Illustrate the server component and where it is deployed, a client component, and how they communicate. -->

![Bison - Architecture of Deployed Application.pdf](docs/diagrams/Bison - Architecture of Deployed Application.pdf){ width=100% }

Bison is deployed as an ASP.NET Core application on Azure App Service. Users access the application through a web browser
over HTTPS. The server handles requests and uses Entity Framework Core to access the SQLite database, while uploaded
images are stored as files and shown on the website.

## User activities

<!-- Typical user journeys: first page for a non-authorized user, what a non-authorized user can do, what a user can do after authentication. Must match the actual app behaviour. -->
**Non-authorised user**


**After authentication**


## Sequence of functionality/calls trough Bison

<!-- UML sequence diagram: from an HTTP request by an unauthorized user to the root endpoint, to the fully rendered page returned. Must be complete: HTTP calls, C# calls, and anything else involved. -->
**GET**

**POST**



## Own Feature

<!-- Which feature was implemented in week 13 and how. Focus on interactions with other features; use it to show the development process and CI/CD scripts. -->

# Process

## Build, test, release, and deployment

<!-- UML activity diagram of the GitHub Actions workflows (build, test, release, deploy) + a brief description. -->

## Team work

<!-- Screenshot of the project board right before hand-in (put image in docs/images).
Briefly describe unresolved tasks / missing or incomplete functionality.
Describe and illustrate the flow from creating an issue, through development, until merged into main. -->



## How to make Bison work locally

<!-- Precise steps from cloning to a running system: clone command, commands to run in order, and what the examiner should see. -->

<!--(Oliver) can you guys add for windows?-->

## How to Run Bison Locally

### Prerequisites

Before running Bison, make sure the following software is installed:

- Git
- .NET 8 SDK

The following instructions are for **macOS/Linux**. All commands should be executed from the Bison project root unless stated otherwise.

### 1. Clone the Repository

```sh
git clone https://github.com/ITU-BDSA2026-GROUP11/Bison.git
```

### 2. Navigate to the Project Root

```sh
cd Bison
```

### 3. Restore Dependencies

```sh
dotnet restore
```

This downloads the required NuGet packages.

### 4. Build the Project

```sh
dotnet build
```

This compiles the solution and checks for build errors.

### 5. Run Bison

```sh
dotnet run --project src/Bison.Razor
```

When starting, Bison automatically checks for pending Entity Framework migrations and initializes the SQLite database.

The terminal displays the application startup logs, including database initialization and the address where the application is running.

A successful startup displays:

```text
DATABASE INITIALIZED
Now listening on: http://localhost:5273
Application started. Press Ctrl+C to shut down.
```

### 6. Open the Application

Open a browser and navigate to the URL displayed in the terminal after `Now listening on:`.

The default URL is:

```text
http://localhost:5273
```

The public observation page should now be accessible.

### 7. Stop the Application

To stop Bison, press `Ctrl+C` in the terminal running the application.


## How to run test suite locally

<!-- All steps to run the test suites (assume repo is already cloned). Briefly describe the kinds of tests and what they test. -->

## How to Run the Test Suite Locally

Bison uses **NUnit** for unit testing and **Playwright** for end-to-end (E2E) testing. Unit tests verify individual components, while E2E tests simulate user interactions in a real browser.

### Prerequisites

Before running the tests, make sure the following software is installed:

- .NET 8 SDK
- Git
- PowerShell 7 (`pwsh`)

Powershell 7 can be installed with this command:
```sh
winget install --id Microsoft.PowerShell --source winget
```


All commands must be executed from the **Bison project root**, unless stated otherwise.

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

```sh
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

# Ethics

## License

<!-- State the chosen software license. -->

## LLMs, ChatGPT, CoPilot, and others



**Examples of LLM use**
We used ChatGPT to investigate an Azure database error through SSH. By checking the deployed files, connection string, and migration history using Linux and Python commands - provided by ChatGPT - we discovered that an Entity Framework migration was missing. ChatGPT helped us identify the issue and suggest a solution, which we implemented and verified ourselves.

<!--(Oliver) i had one more example, but forget it. Will write it later.-->


<!-- Which LLM(s) were used (or state none). When and how they were used, how generated code was validated, how helpful the responses were, and whether it sped up or slowed down development. -->


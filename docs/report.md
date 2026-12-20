---
title: "Bison Project Report"
subtitle: "ITU BDSA 2026 Group 11"
author:
- "Samuel Bech Gayne, sgay@itu.dk, github: SamBGCode"
- "Oliver Riis Schytt, olrs@itu.dk, github: Oliver327e"
- "Torkil á Torkilsheyggi, toat@itu.dk, github: toat42"
numbersections: true
header-includes:
  - \usepackage{float}
  - \floatplacement{figure}{H}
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
# Special Note:


Our group consist of only 3 members, instead of the normal 4 or 5.
This was approved by Eduard Kamburjan.

Addationally, there has been smaller conflicts about communication and workload. This has been communicated with Eduard Kamburjan, and we recieved this acknowledgement from Eduard Kamburjan at 05/12:
"That I perceive the workload distribution today as not critical enough for intervention."


# Design and Architecture of Bison

## Domain model

<!-- Illustration of the domain model. Must be correct and complete. If ASP.NET Identity is used, show it in the model. -->

<!-- Example of including a diagram (exported from Visual Paradigm as PDF, stored in docs/diagrams):
![Domain model](diagrams/domain_model.pdf)
-->

![Bison Domain Model](docs/diagrams/Bison Domain Model.pdf){ width=95% }

Bison's domain model shows how authors, posts, observations, comments, proposals and taxa are connected.

Observation, Comment and Proposal inherit from Post, while Author inherits from ASP\.NET Core IdentityUser\<int>, which handles user accounts and authentication.



## Architecture — In the small

<!-- Illustrate the layers of the (onion) architecture and which parts of the code reside in which layer. -->


![Onion Architecture in Bison](docs/diagrams/Onion Architecture in Bison.pdf){ width=140%}

Bison is split into three main projects following Onion Architecture:

**Bison.Core** contains the domain models, such as observations, authors, comments and taxa.

**Bison.Infrastructure** handles the application logic and database operations. The services handle the functionality, while the repositories use Entity Framework Core to communicate with the SQLite database.

**Bison.Razor** handles the user interface using ASP\.NET Core Razor Pages. The diagram shows which parts of the code belong to each project and how the projects depend on each other.


## Architecture of deployed application

<!-- Illustrate the server component and where it is deployed, a client component, and how they communicate. -->

![Bison - Architecture of Deployed Application](docs/diagrams/Bison - Architecture of Deployed Application.pdf){ width=100% }

Bison is deployed as an ASP\.NET Core application on Azure App Service. Users access the application through a web browser over HTTPS. 

The server handles requests and uses Entity Framework Core to access the SQLite database, while uploaded images are stored as files and shown on the website.

## User activities

<!-- Typical user journeys: first page for a non-authorized user, what a non-authorized user can do, what a user can do after authentication. Must match the actual app behaviour. -->

**Non-authorised user**

A user who is not logged in lands on the public timeline at `/`. It shows all observations, newest first, with a taxon filter and Previous/Next buttons for paging. The navigation bar contains *Public Observations*, *Register* and *Login*. The diagram below shows the typical journeys from this page.

![User activities - not logged in](docs/diagrams/User activities - not logged in.pdf){ width=100% }

A non-authorised user can filter the timeline by taxon, page through observations, open an author's timeline by clicking their name, and open an observation's details page by clicking its timestamp. The details page shows the observation's text, location, picture and license, together with its proposals and comments. The user cannot share observations, comment or make proposals: the form for new observations is not shown, and the details page shows "Log in to add a comment" and "Log in to propose another animal" links instead. After logging in through one of these links, the user is returned to the same observation.

There are three ways to authenticate:
1. A user can register with a name, email and password, and is then logged in right away. 
2. A user can log in with email and password, where a wrong combination shows "Invalid login attempt". 
3. Finally, a user can log in with GitHub. The first time, the user is asked to enter an email to associate the GitHub account with Bison. Afterwards, GitHub login goes straight through. In all cases, the user ends up logged in on the public timeline.

**After authentication**

Once logged in, the public timeline shows a "What did you see?" form above the observations. The navigation bar now contains *My Observations*, *Public Observations*, *About me* and a *Logout* button showing the user's name. The diagram below shows what an authenticated user can do.

![User activities - logged in](docs/diagrams/User activities - logged in.pdf){ width=100% }

To share an observation, the user writes a description, selects a taxon, and can optionally add a location and a picture. A taxon is required, the text must be shorter than 200 characters, and a picture requires a Creative Commons license. If the input is invalid, an error message is shown and the user stays on the form. Otherwise, the observation appears as the newest on the public timeline. On an observation's details page, the user can add comments and propose another taxon. An empty comment shows "A comment cannot be empty.", and a proposal without a taxon shows "Please choose a valid taxon.". Valid comments and proposals appear on the page right away.

*My Observations* shows the user's own observations. *About me* shows the user's account information, linked accounts (e.g. GitHub), and all their observations, comments and proposals. From here, the user can use *Forget me!* to delete their account. They can either keep their observations, which are then shown as written by "deleted user", or delete them as well. Comments and proposals are deleted in both cases. After confirming, the user is logged out and redirected to the public timeline, just as when clicking *Logout*. Browsing, filtering and viewing authors' timelines work the same way as for a non-authorised user.


## Sequence of functionality/calls trough Bison

![Bison - Sequence of Calls.pdf](docs/diagrams/Bison - Sequence of Calls.pdf){ width=100% }

The sequence diagram shows what happens when an unauthorized user opens the root endpoint `/` of Bison on Azure App Service.

The browser sends an HTTPS GET request, which Kestrel passes to the ASP\.NET Core middleware pipeline. The pipeline checks HTTPS, looks for a static file, and routes `/` to the Public page. Authentication finds no login cookie, so the user is anonymous. The Public page has no `[Authorize]` attribute, so authorization lets the request through, and no redirect to the login page happens.

ASP\.NET Core then creates `PublicModel` with its dependencies through dependency injection and calls `OnGet()`. `PublicModel` asks `ObservationService` for all taxa (for the taxon filter) and the first page of 32 observations. The service calls `PostRepository`, which uses Entity Framework Core (`BisonDBContext`) to query the SQLite database and maps the results to DTOs. Afterwards, `PublicModel` loads the image licenses for the observations directly through the DbContext.

The Razor view engine renders `Public.cshtml` and `_Layout.cshtml`. Because the user is not logged in, the observation form is skipped and the menu shows Register and Login. The HTML is returned with `200 OK`. The browser then requests the CSS file, icons and uploaded pictures, which are served directly by the static files middleware without touching Razor or the database. After that, the page is fully rendered.



## Own Feature

<!-- Which feature was implemented in week 13 and how. Focus on interactions with other features; use it to show the development process and CI/CD scripts. -->

In week 13 we chose our own feature (task 13.1.a): authenticated users can add an optional location to an observation, so that other users can see where the animal was seen. It was written as a GitHub issue with a user story, acceptance criteria and alternative scenarios. The location is optional. When given, it is saved with the observation and shown on the observation details page. Leaving it empty still creates the observation. An invalid location shows a validation message.

**Design choice.** We kept the location as free text (for example "Amager Fælled") of at most 100 characters, not coordinates or a map. This met every acceptance criterion with the fewest changes. It also needed no external map service, which would have added a new dependency and new privacy questions.

**Implementation through the onion architecture.** The feature was built from the inside out, one layer per commit:

1. *Core:* `Observation` got a nullable `Location` property with a maximum length of 100. An EF Core migration (`AddObservationLocation`) adds one nullable `TEXT` column to the `posts` table. Existing observations get `NULL`, so no data had to be converted.
2. *Infrastructure:* `PostDTO`, `IPostRepository` and `PostRepository` store the location and return it when one observation is fetched. `ObservationService.addObservation` trims the input, stores empty input as `null` and rejects locations over 100 characters. It returns a `PostResult` (success, or failure with an error message), the same pattern we already used for comments and proposals.
3. *Razor:* the create form on the public timeline (`Public.cshtml`) got an optional "Where? (optional)" field. If the service rejects the location, the error is shown under the form and nothing is saved.
4. *Razor:* `ObservationDetails.cshtml` shows "Location: …" only when the observation has one. Otherwise the page looks exactly as before.

**Interaction with other features.**

- *Making observations:* the location builds on the create form and `addObservation` from the "Making observations" feature, so we started the branch from main only after that feature had been merged.
- *Comments and proposals:* the location is shown on the same details page as comments and proposals, and its validation uses the same `PostResult` type.
- *Timelines:* we deliberately left the public and private timelines unchanged, because the acceptance criteria only ask for the details page. That way we did not touch the timeline queries the other features depend on.
- *Forget me:* the location is a column in the observation itself, so if a user deletes their observations, the locations go with them. If they keep them, the observations stay with their locations under the anonymous "Deleted User".
- *Deployment:* `Program.cs` calls `Database.Migrate()` at startup, so the new column was added to the database on Azure the first time the new version started. No manual database step was needed.

**Development process and CI/CD.** The feature followed our usual flow:

1. **Issue:** the user story and acceptance criteria were written as an issue on the project board.
2. **Branch:** `feature/13.1.a_observation_location`, created from an up-to-date main and named after the task number.
3. **Commits:** four small commits, one per layer: "Add optional Location to Observation with migration", "Store and validate observation location in repository and service", "Add optional location field to the observation form" and "Show observation location on the details page". Each one was built and tested by hand locally before committing.
4. **Pull request:** PR #65 lists the changes, ticks off each acceptance criterion and says how to test it. The "Forget me" feature (PR #64) was merged into main in the meantime, so main was merged into the feature branch before merging.
5. **CI:** the test workflow (`github-actions.yml`) runs on every push and pull request. It verifies and compiles the Dafny code, builds the solution, installs Playwright, starts Bison against an E2E database and runs all unit and end-to-end tests with `dotnet test`. Because the PR changed the create form that the E2E tests use, these tests checked that creating observations still worked.
6. **Merge and deploy:** after review, PR #65 was merged into main on 4 December. The push to main triggered the Azure deployment workflow, which builds, publishes and deploys Bison to Azure App Service.

No new automated tests were added for the location. The feature was tested by hand against each acceptance criterion: no location, a short location, and one over 100 characters. Unit tests for the validation in `ObservationService` would be an obvious improvement.

# Process

## Build, test, release, and deployment

<!-- UML activity diagram of the GitHub Actions workflows (build, test, release, deploy) + a brief description. -->

![Release workflow diagram](docs/diagrams/Release workflow_cropped.pdf){ height=12cm }

This activity diagram shows our release workflow, where the application is first built, and the test suite run. 
Should both of these steps succed, the workflow attempts to publish the application into executable files for Windows, Linux, and MacOs.
When that step concludes, the workflow will then compress the published files into zip files, before creating a release with said zip files.

![Azure deployment](docs/diagrams/main_bdsagroup11bison_cropped.pdf){ height=12cm }

This activity diagram displays the pushing to main trigger being followed by the build and deployment jobs, each shown zoomed in.
The build job is shown to consist of building and publishing the project, followed by an artifact being uploaded to be used in the deployment step.
The deployment job is shown here to consist of downloading the result of the build job, followed by logging in and deploying to Azure

![Testing workflow diagram](docs/diagrams/Test_cropped.pdf){ height=12cm }

This activity diagram shows the progression of the test workflow as triggered on git push and pull requests, with the first 3 steps being dedicated to setup, with the following 2 being the verification of the Dafny code and it's compilation into C#. 
The immediate following step involves the restoration of dependencies before building in the next step.
Folling the build step, the workflow installs Playwright and initiates a Bison server before finally running the test suite.

## Team work

<!-- Screenshot of the project board right before hand-in (put image in docs/images).
Briefly describe unresolved tasks / missing or incomplete functionality.

Describe and illustrate the flow from creating an issue, through development, until merged into main. -->



#### Unresolved tasks?
There are no outstanding unresolved tasks listed on our project board. 

There were plans to add additional functionality to observation location data, in the form of a map page. Had this page been created, the idea was also to be able to filter and sort observations through said map. This idea was not completed due to time constraints.

#### From issue to main

![Development flow](docs/diagrams/Task_Group_flowFinal_cropped.pdf){ width=100% }

When a task was released, it would be added to the project board, along with the requirements for it's completion. 
The tasks would then be divided amongst the group, either through volunteering or assignment by other group members. 
Whichever group member was assigned to a given task would then create a branch in git for the task(If code was required), working on that task for a period of time, and if the task was still incomplete after some amount of time, the member would then reach out to other group member(s) for help. 
Hovever it was completed, the member would then create a pull request to the main branch of the repository, at which point the workflows would be run.

If any of the workflows failed at some point, it would typically mean the group member would have to go back to their code and fix the problem, potentially bringing in another group member.
But if all of the building, testing in the workflows pass smothly, the branch would then be up for review.
If the reviewer couldn't see any problems or conflicts that couldn't be resolved without issue, the branch would be merged into main, at which point the Azure deployment workflow is run. Once that workflow completes, the issue would be marked as complete.



## How to make Bison work locally

<!-- Precise steps from cloning to a running system: clone command, commands to run in order, and what the examiner should see. -->

**can you guys add for windows?**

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

Bison uses xUnit for unit and integration testing, and NUnit with Playwright for end-to-end (E2E) testing. Unit tests verify individual components, while E2E tests simulate user interactions in a real browser.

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

### Unit tests

The unit tests cover functionality such as:
 - The addition of an observation to the database
 - The observation service returning data
 - 

### Integration tests
The integration tests cover functionality such as:

 - Users being able to get redirected successfully
 - Non-authorized users being unable to see the post form
 - Authorized users being able to upload images of a valid file type
 - Users being unable to upload an invalid file type that has been renamed to contain the extension for a valid file type 
(.txt renamed to .png for example)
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
The MIT license template as listed on GitHub

## LLMs, ChatGPT, CoPilot, and others


<!-- Which LLM(s) were used (or state none). When and how they were used, how generated code was validated, how helpful the responses were, and whether it sped up or slowed down development. -->


We used ChatGPT to investigate an Azure database error through SSH. We did it by checking the deployed files, connection string, and migration history using Linux and Python commands, provided by ChatGPT. We discovered that an Entity Framework migration was missing. ChatGPT helped us identify the issue and suggested a solution, which we implemented and verified that solution worked correctly. The use of ChatGPT definitely speed up the time it took to troubleshoot the problem. And is a great help when you have no idea where to start looking.

Copilot was additionally used for troubleshooting HTML status codes during the development of the post creation field, allowing us to more quickly narrow down where the errors were ocurring.
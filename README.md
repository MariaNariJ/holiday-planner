# Holiday Planner
Business Esbjerg: Absence Resource Planning. 3rd semester exam project at SEA (Syddansk Erhvervsakademi)

## Team

| Name   | GitHub |
|--------|--------|
| Valeri | [@val-krebs](https://github.com/val-krebs) |
| Jakub  | [@hlacis](https://github.com/hlacis) |
| Maria  | [@MariaNariJ](https://github.com/MariaNariJ) |

## Introduction
Holiday Planner is a web application for managing holiday at Business Esbjerg. Employees can apply for holiday, and the accounting department can approve or deny requests and have an overview of everyone's holiday. 

### The case
Business Esbjerg is a business development council for the Esbjerg area. Like all Danish companies, it must follow the Danish Holiday Act (ferieloven). It also gives its employees a 6th holiday week.

**The problem:** Business Esbjerg used to have its own holiday system. But the new Holiday Act from 1 September 2020 made their system outdated. Since then, holiday has been handled with spreadsheets and emails. This is easy to get wrong, and it takes time for both employees and accounting.

**Our solution:** Holiday Planner gives Business Esbjerg one place to handle holiday:

- The holiday balance is calculated automatically, so no one has to count days in a spreadsheet.
- Requests and approvals happen in the app instead of by email.
- The rules follow the current Holiday Act and the 6th holiday week.
- Everyone can see who is away, so it's easier to plan.

## Links
| What | Link |
|------|----|
| Client (web application) | [holiday-planner-client.onrender.com](https://holiday-planner-client.onrender.com/login) |
| API documentation (Swagger) | [Swagger](https://holiday-planner-ab6b.onrender.com/swagger/index.html) |

The system runs on Render's free plan. If no one has used it for a while, it goes to sleep. The first request can then take up to a minute. After that it works without any issues. 
### Test users

| Role         | Username | Password |
|--------------|----------|----------|
| Employee     | ...      | ...      |
| Accounting   | ...      | ...      |
| System owner | ...      | ...      |

## Tech stack and architecture

### Backend

| Area | Technology | What it does |
|---|---|---|
| API | ASP.NET Core Web API on .NET 10 | The server application |
| API documentation | Swagger (NSwag) | Living documentation of every endpoint |
| Database | PostgreSQL 17 | Stores everything. The schema lives in `db/schema.sql` |
| Data access | linq2db and Npgsql | Talks to the database |
| Login | JWT | Controllers use `[Authorize]`. Restricted endpoints are limited to accounting and system owner |

### How the solution is structured

The server is four projects:

| Project | Responsibility |
|---|---|
| `Api` | Controllers, DTOs and services. Takes requests, checks who is calling and returns responses. |
| `Core` | The holiday rules as plain calculation code. It knows nothing about the database or the web. |
| `Infrastructure` | Database entities and database access. |
| `Tests` | Unit tests for `Core` and endpoint tests for `Api`. |

We kept the rules in `Core` on purpose. They are the hardest and most important part of the app, so they should be easy to read and easy to test without a database. A service in `Api` loads what a calculation needs and hands it to `Core`. Because every screen uses the same calculation, the balance, the ledger and the liability overview always agree.

```mermaid
flowchart LR
    Client[React client] --> Api
    Api --> Core
    Api --> Infrastructure
    Infrastructure --> DB[(PostgreSQL)]
```

### Running and hosting

| Where | How |
|---|---|
| Development | PostgreSQL runs in Docker Compose. The schema is applied the first time the database volume is created. |
| Production | The API and client are deployed on Render, which redeploys when something is merged into `main`. The database is on Neon. |
| Schema changes | Run manually on Neon before the pull request is merged. |
| CI | GitHub Actions runs the client, end-to-end and server checks on every pull request. |

## How to run the project

**You need:** Docker Desktop, the .NET 10 SDK and Bun.

**1. Start the database**

Copy `.env.example` to `.env` in the root and choose a database password. Then:

```shell
docker compose up -d
```

The first time, Docker runs `db/schema.sql` and `db/seed.sql`, so the database starts with the holiday rules and the test users.

**2. Set the secrets for the API**

The secrets are not in the repository (see [Secrets](#secrets)). From the root, run:

```shell
cd server/Api
dotnet user-secrets set "Jwt:Key" "<a random text of at least 32 characters>"
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=holiday;Username=holiday;Password=<the password from .env>"
```

**3. Start the API**

```shell
dotnet run
```

The API runs on `http://localhost:5228`, and Swagger is at `http://localhost:5228/swagger`.

**4. Start the client**

In a new terminal, from the root:

```shell
cd client
bun install
bun run dev
```

Open `http://localhost:5173` and log in with one of the test users.

**5. Import the public holidays**

After the first start, log in as the system owner and import the public holidays on the **Days off** page. Until then, public holidays count as normal working days.

**Reset the database**

The seed data only runs on an empty database. To start over:

```shell
docker compose down -v
docker compose up -d
```

`-v` deletes the database volume, so all local data is lost.

## Holiday rules
Explain the holiday rules from the Danish Holiday Act and the 6th holiday week and how our app follows them

## Authentication and authorization

### Logging in
Users log in with their work email and password on the login page. The client sends them to `POST /api/auth/login`. Then the server looks up the user and checks the password against the stored hash (passwords are never stored in plain text). If the password matches, the server returns a **JWT** (JSON Web Token). Passwords are hashed with ASP.NET Core's `PasswordHasher`, which uses PBKDF2 with HMAC-SHA512, 100,000 iterations and a random salt for each password. Because of the salt, two users with the same password still get different hashes.
The token is signed with a secret key (HMAC SHA-256) and is valid for 30 minutes. 
It contains:

| Claim | Used for |
|---|---|
| `sub` | The user's id, so the server knows who is calling |
| `role` | `employee`, `accounting` or `system_owner` |
| `name` | The full name shown in the sidebar |
| `email` | Shown if there is no name |
| `must_change_password` | Only on new accounts, see below |

The client keeps the token in `sessionStorage` and sends it as `Authorization: Bearer <token>` with every request. When the user opens a page after the token has expired, the client removes the token and sends the user back to the login page. `sessionStorage` is cleared when the browser tab is closed, so closing the tab also logs the user out.

**Why `sessionStorage`?** The client sends the JWT in the `Authorization` header instead of using cookies. That has one big advantage: the browser never sends the token by itself, so CSRF attacks are not possible. The downside is that JavaScript can read the token, so an XSS bug could steal it. We limit this risk because React escapes everything it shows (we never use `dangerouslySetInnerHTML`), the token only lives for 30 minutes, and `sessionStorage` is cleared when the tab is closed (unlike `localStorage`). 


### Roles
| Role | Can do |
|---|---|
| **Employee** | See their own balance and month-by-month ledger, request holiday (whole or part of a day), cancel pending requests, ask to cancel approved holiday, ask to transfer unused holiday, see their work schedule and the team calendar |
| **Accounting** | Approve or deny holiday, cancellation and transfer requests, see all employees, their schedules and ledgers, add work schedule periods, and see the holiday liability and the team calendar |
| **System owner** | Create user accounts, see all employees and add work schedule periods, manage company days off and change the holiday rules |

There can only be **one accountant and one system owner**. A unique index in the database enforces this. If the system owner tries to create a second accountant, the API returns a clear 409 error instead of crashing. The system owner account is created automatically when the server starts, and the API cannot create another one.

### How access is checked
Access is checked **on the server**. Every endpoint except logging in and the database health check (`/api/health/db`) requires a token, and most also check the role with `[Authorize(Roles = "...")]`:

- No token or an expired token -> **401 Unauthorized**
- A valid token but the wrong role -> **403 Forbidden**

The client also hides links and pages that a role cannot use (`RequireRole` sends the user to their own start page), this is there only for a nicer experience. Even if someone calls the API directly, the server refuses.

**Users only see their own data.** The `/api/me/...` endpoints and the employee's own requests never take a user id from the URL. They use the id (`sub`) from the token. So an employee cannot fetch or change another person's data by changing an id (IDOR). If an employee tries to cancel someone else's holiday, the server answers 404.

### Choosing your own password at first login
The system owner creates new accounts with a **temporary password**. After a user's first log in, the user must replace it with their own password before they can use the app.

1. New accounts are saved with `must_change_password = true`.
2. When that user logs in, the token gets a `must_change_password` claim.
3. The client then sends them to a **Choose your password** page instead of their start page.
4. On the server, a middleware in `Program.cs` refuses **every request except `/api/auth`** with 403 while the claim is there, so the lock cannot be skipped by calling the API directly.
5. `POST /api/auth/change-password` checks the current password, that the new one has at least 12 characters and that it is different from the temporary one. It then saves the new password, sets the flag to false and returns a **new token without the claim**, so that the user is let in straight away.

Existing users and the system owner are not affected, because the column defaults to `false`.

### Secrets
The JWT key, the database connection string and the system owner's start password are never in the code or in `appsettings.json`.

- **On Render** they are environment variables (`Jwt__Key`, `ConnectionStrings__Default`, `SeedOwner__Email` and so on). ASP.NET Core reads `__` as `:`, so `Jwt__Key` becomes `Jwt:Key`.
- **Locally** they are in .NET user secrets, which are stored outside the project folder. The database password for Docker is in `.env`. `.env` and `http-client.env.json` are in `.gitignore`, and `.env.example` shows which values are needed.
- **In CI** the workflow uses dummy values that only work with the test database.

The server refuses to start if the JWT key or the connection string is missing.

### Tests for access control
- `AuthorizationTests`: the approvals endpoint with each kind of caller: no token gives 401, an employee and the system owner get 403, and accounting gets 200. This shows the difference between "not logged in" and "logged in with the wrong role".
- `AuthTests`: logging in with a right and wrong password, the name in the token, that new users are blocked everywhere except `/api/auth`, the three ways a new password can be refused, and that changing it unlocks the user and the old password stops working.
- `UsersEndpointTests`: only the system owner can create users (401 without a token, 403 for other roles), an account created by the system owner must change its password, a second accountant gives 409, and a system owner cannot be created through the API.
- Own data only: `BalanceEndpointTests` and `LedgerEndpointTests` check that an employee cannot see someone else's balance or ledger, `CancellationRequestTests` that another employee's holiday gives 404, and `WorkSchedulesEndpointTests` that `/me` never returns another user's periods.
- `auth.test.ts` (client): reading the role, name and `must_change_password` from the token, and that an expired or broken token logs the user out.

## Current state

### Scope descisions
- **No money amounts** The clarifications from 16 Novemeber says that the system should only handle hours. Therefore salery, payouts and holiday supplements are handled by the payroll system. This is why holiday liability is shown in hours instead of DKK.
- **Hourly-paid staff are left out**, because they get their holiday pay through Feriekonto.
- **Part of a day.** The orignal case only mentioned full days, but at our meeting with Business Esbjerg, we agreed that it should be possible for employees to also request part of a day.


### What works
- Login with different roles (employee, accounting, system owner). New users choose their own password the first time they log in.
- **Employees:** Can see their balance week 1-5 and the 6th week at any date, a month by month ledger and own work schedule (but not change it), request full or partial days off with an optional comment, cancel pending requests, ask to cancel approved holiday, and ask to transfer unused holiday.

- **Team calendar:** Everyone can see who is away, month by month.
- **Accounting:** Can manage all requests with a filter for holiday, cancellations and transfers, and also see which ones are still pending and handled. Can also view each employee's ledger on any date, their work schedule periods including possible to add a new period, the holiday liability for each employee and the whole company, and the team calendar.
- **System owner:** Can create employees and set their work schedule, manage public holidays and company days off, and change the holiday rules with a start date, either one at a time or by applying a ready-made preset.
- The client and API are deployed on Render, and the database on Neon
- **Work schedule changes:** When an employee's schedule changes, the remaining holiday keeps the same number of days, and only the hours are calculated again with the new day length.
### Not done
These parts of the case are not handled yet:

- Illness before or during a holiday
- Leaving the company (there is no end date for an employee)
- Warnings for holiday that is about to expire. The next expiry date is shown on each balance card, but the system does not flag balances that must be taken, transferred or paid out.

### Known bugs
- In the team calendar, a part-day absence is shown as a whole day. It could be shown as a half-filled square with the times on hover.
- When requesting part of a day, the form does not check the times against the working hours. It shows green checks, and the server then rejects the request with the reason.

## Testing strategy
In our project we mostly used a test-last **(TL)** approach. This means that we built the features first and wrote tests afterwards to make sure they worked correctly as part of the same pull request. 

One of the reasons we did this was because we knew is was possible there could be made changes in the requirements. At our meeting with Business Esbjerg on 16 November, some rules changed **for example** the working hours were not fixed at 37 hours per week, but each employee should get their own working schedule that can change over time (full time to part time), and holiday liability should be shown in hours instead of money. Employees should also be able to request part of a day, which came up in our meeting itself, but is not in the clarifications. 
So for us it made most sense to build the features first and write the tests once we fully knew how they would work. 

The other reason is that we also made changes ourselves when testing features and reviewing each other's work. We often found better ways to do things and changed both code and design, so because of this, writing tests first would mean changing them lots of times. 

When we ran into a bug, we also added a test to make sure it wouldn't happen again. For example we added `DanishDateTests` after figuring out that "today" was calculated in UTC instead of Danish time. It didn't matter until we built the transfer feature, where the date determines whether a request is accepted.

### Backend

The server has automated tests (xUnit). They run on every pull request in CI, and we only merge when all checks are green.

| Kind of test | What it covers | How it works |
|---|---|---|
| Unit tests | The holiday rules: earned days, the 6th week, expiry, part-day requests and the ledger | The rules are plain functions in the `Core` project, so they are tested without a database. Each rule has its own tests with fixed dates and small, checkable numbers, for example one month of full-time work earns 2.08 days, which is 15.39 hours |
| Integration tests | Every endpoint | Tested through the real API against a real PostgreSQL database, started automatically with Testcontainers from the same `schema.sql` we use in development. Every test class gets its own database, so tests cannot affect each other |
| Authorization tests | Restricted endpoints | Tested with a logged-in employee, the accountant and the system owner. We check that an employee gets 403 and a missing token gets 401 |
| Stable dates | All tests that depend on dates | Tests use fixed or far-future dates, or insert data straight into the database, so they do not break when the calendar moves on or when the notice rules in "create request" change |

The tests for login, roles and "own data only" are listed under [Authentication and authorization](#authentication-and-authorization).

**Why we chose this approach.** The holiday rules are the part of the app most likely to contain mistakes. So we put them in plain functions in `Core`. That way, they can be tested quickly without a database. The endpoints are different. Most of what can break there is outside the C# code: the SQL queries, the database constraints, and the login and permissions. A mock database would only repeat what we expected, so it could not catch those mistakes. That is why the endpoint tests run against a real PostgreSQL database with the same schema as in development.

### Frontend
The client's unit tests (`bun test`) test the helper functions in `utils`, for example the team calendar, the balance checks, reading the token and filtering requests. We chose to move the logic out of the components to make it easier to test without a browser. The server still has the final say, while the client checks just give the user quick feedback before sending a request. 

### End-to-end tests
We use Playwright to test the client, API, and database together in a browser. The tests cover the main flows, such as logging in, accounting denying a request and the employee seeing the reason, the team calendar, holiday liability and transfers. The tests both work locally and in CI, where the database starts with only the seed data. 

### Continuous integration
GitHub Actions was set up in the beginning of the project, where we then added more to it along the way. It now automatically runs the server tests, client tests, lint, production build and E2E tests every time we push changes or create a pull request to main. 

### Testing during code review 
Before approving a pull request, the reviewer tests the changes in the browser by pulling the branch to see if everything works as it should. This helped us to test things, that the author might not have thought of initially and also find things that we missed or small things that could have been done better, even when all automated tests passed.

### How to run the tests

| What | Command | Run from | Needs |
|---|---|---|---|
| Server tests | `dotnet test` | the root | Docker running (Testcontainers) |
| Client tests | `bun run test` | `client` | Nothing |
| Lint | `bun run lint` | `client` | Nothing |
| Type check and build | `bun run build` | `client` | Nothing |
| E2E tests | `bun run test:e2e` | `client` | The database and API running, and `E2E_PASSWORD` set |

## Way of working
For mangaging this exam project we planned and tracked it on a GitHub Project board, it's linked to the repository's issues and pull requests. 
This approach helped us to see the overall progress and who was working on what.

### From userstory to merged code
1. **User story**: Each feature from the case starts as a user story issue, with acceptance criteria.
2. **Sub-issues**: The story is split into smaller tasks (for example backend and frontend). The story card shows how many sub-issues are done as a progress bar.
3. **Branch**: Each task gets its own branch from `main`.
4. **Pull request**: The pull request links to the issue with "Closes #n", "Part of #n" or "Related to #n".
5. **Review**: Another team member tests the branch locally and reviews the code. If everything works, the reviewer approves the pull request. If not, they leave comments, and the author fixes them before merging. Our team rule was that no pull request is merged without approval from at least one teammate.
6. **Checks**: GitHub Actions runs the server, client and E2E tests. We only merge when all checks are green.
7. **Merge**: The issue closes automatically and the card moves to Done.

We decided to keep all the branches after merging instead of deleting them. Together with the pull requests, they show how the project was built and which work belong to which issue. 
### The board

| Column | Meaning |
|---|---|
| Backlog | Not started yet |
| Ready | Planned and ready to be picked up |
| In progress | Someone is working on it |
| In review | A pull request is waiting for review |
| Done | Merged into `main` |
| Future work | Good ideas we chose not to build now (see [Further work](#further-work)) |

The board mixes user stories and their sub-issues, which at times made it hard to read. We therefore also used a **Stories** view that shows only the user stories and their progress bars, so we could quickly see how far each feature was.
Workflows moved cards automatically, for example to Done when an issue was closed. This only worked for items that were added to the project, so we had to remember to add each pull request to the board. When we forgot, we moved the card by hand.

### Communication

We used Discord for day-to-day communication: agreeing on who takes which task, asking questions about the case and the holiday rules, and telling each other when a pull request was ready for review.
In the beginning, much of the review feedback was also given on Discord. Later we moved it into the pull requests on GitHub, so the comments are kept together with the code and can easier be found again. 

### GitHub Project board halfway: 
(23 November 2026)

![Project board halfway](docs/images/board-halfway.png)
The **Stories** view on the same day shows how far each user story was:

![Stories view halfway](docs/images/stories-halfway.png)

### GitHub Project board final:
screenshot (todo)

### Progress over time

We did not use this chart to plan, but it shows that the total kept growing as we split stories into new sub-issues.

Todo: Screenshort burn-up chart from Insights (take it on hand-in day)

## Sustainability 
We improved our website's performance by making it faster and reducing the amount of data it uses, which also helps reduce energy use. We used Lighthouse to compare the website before and after our improvements. 

### Lighthouse before:
(23 November 2026)

We measured the scores on the deployed client, desktop, for both pages 'My holiday'
and 'Requets', both pages gave the same scores. 

![Lighthouse before, My holiday](docs/images/lighthouse-before-my-holiday.png)

What kept the scores below 100:

- **Render-blocking fonts.** Google Fonts was loaded from another server and blocked the first render for about 290 ms.
- **No meta description and no robots.txt.** Search engines had no short text about the page, and `/robots.txt` returned our HTML page instead of a valid file, so SEO was 90.
- **Best practices 96** came from an error logged by a browser extension, not our website.

### Lighthouse after:
(13 December 2026)

Measured on the deployed client, desktop, in an incognito window (no browser extensions).

![Lighthouse after, My holiday](docs/images/lighthouse-after-my-holiday.png)

### What we changed
- **Fonts**: We moved the fonts into our own project using Fontsource. This means that they no longer need to load from another server. We also included the characters we need such as æ, ø, å to keep the files smaller.
- **SEO**: We added meta discription, a page title and a robots.txt file.

## Further work
List of things we did not build, but would add or improve if there was more time

### Features
- **Audit log (#63)**: Every important action should be logged in the system with a date and a timestamp, so it's possible to have a record and go back if a decision, balance or request is questioned. 
- **Export for payroll (#64)**: Accounting could download a CSV file per employee for a chosen period, with schedule periods and earned, used and transferred hours (no money amounts). The payroll system could then calculate the pay. 
- **Notifications**: A bell for employees when any request is approved or denied. 
- **Forgot password**: The user should be able contact system owner, who then sets a new temporary password at the next login, like the new accounts do. Later, a "Forgot password" link could send a one-time reset link by e-mail. 
- **Safer work schedule periods**: Only the first period of an employee can start in the past, so we can add their real history. Later periods must start after today, like the holiday rules, so holiday that is already earned or approved is never changed.
- **Expiry warnings**: Show a warning when a holiday is about to expire.
- **Reason for cancelling**: The employee can write why they want to cancel an approved holiday, for example illness, so accounting can see why a new request comes after a denied one.

### Usability
- **A large clickable calendar**: For a holiday/absence request choose dates in a big calendar instead of two date fields.
- **Part of a day in team calendar**: Today when an employee is off for part of a day, it shows they are away the whole day. A half filled square or hover, would show they are only away for some of the day with time from and time to.
- **Danish/English language**: It should be possible to switch the language, in our version it's all in English, but we know majority of the useres would potentially be Danish.
- **Collapsible sidebar**: The sidebar could be made collapsible, so that users can choose to expand og minimize it when needed. It could also open automatically when hovering over it.  

### Way of working
- **Branch protection on 'main'**: So that GitHub enforces our rule of one approval before merging.
- **Auto-add to project**: A workflow that adds every new issue and pull request to the board automatically, so that we didn't have to remember it. 

## AI disclosure 

During this project, all three of us used AI. No suggestion was used without being reviewed first, both individually and as a group. Each one was kept, changed or dropped depending on whether it fit the project requirements and the overall structure, and every final decision was ours.

### AI-generated files

We used AI for code setup and structure. We did not copy and paste code blindly. We used its suggestions as a reference, or used some or all of them where it made sense for the project.

### AI for feedback

We used AI to bounce ideas off. We came with our own work and ideas and asked for input, for example on setting up Git branches. We also used it to explain things we did not understand.

### AI for brainstorming

We used AI to work through the following and to turn them into guidelines and restrictions for the project:

- **Project instructions:** what the course required of us.
- **Stakeholder feedback:** the feedback from the stakeholder meeting.
- **Teacher's clarifications:** the clarifications we received on the project.

### AI for generating text

We used AI for ideas and for advice on wording, language and structure, to improve this README and the project as a whole.






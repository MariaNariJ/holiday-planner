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
| Client (web application) | [https://holiday-planner-client.onrender.com/login) |
| API documentation (Swagger) | [https://holiday-planner-ab6b.onrender.com/swagger/index.html#/) |

The system runs on Render's free plan. If no one has used it for a while, it goes to sleep. The first request can then take up to a minute. After that it works without any issues. 
### Test users

| Role         | Username | Password |
|--------------|----------|----------|
| Employee     | ...      | ...      |
| Accounting   | ...      | ...      |
| System owner | ...      | ...      |

## Tech stack and architecture
Describe the technologies we used and how the project is structed

## How to run the project
How to run the app step by step 

## Holiday rules
Explain the holiday rules from the Danish Holiday Act and the 6th holiday week and how our app follows them

## Authentication and authorization
How users log in and what each role is allowed to do 

## Current state
What works in the app right now and which bug we know about

### What works:
### Known bugs:

## Testing strategy
How we tested and why we chose this approach

## Way of working
How we worked and why we chose this approach
### GitHub Project board halfway: 
(23 November 2026)

![Project board halfway](docs/images/board-halfway.png)
### GitHub Project Board final:
screenshot

## Sustainability 
How we measured and improved the performance of our application with Lighthouse
### Lighthouse before:
(23 November 2026)

Measured on the deployed client, desktop.

| Page | Performance | Accessibility | Best practices | SEO |
|---|---|---|---|---|
| My holiday | 100 | 100 | 96 | 90 |
| Absence requests | 100 | 100 | 96 | 90 |

![Lighthouse before, My holiday](docs/images/lighthouse-before-my-holiday.png)

Two things kept the scores below 100:

- **Render-blocking fonts.** Google Fonts was loaded from another server and blocked the first render for about 290 ms.
- **No meta description.** Search engines had no short text about the page, so SEO was 90.

### Lighthouse after:
screenshot

## Further work
Lists what we would add or improve if we had more time/continue with the project

## AI disclosure 
How each member used AI during the project 
### Valeri:
### Jakub:
### Maria:








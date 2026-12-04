# Getinge Translation Planner

A web application for planning and ordering document translations, built as the group project in the DTU course **02369 Software Processes and Patterns**. The project is based on a brief from Getinge Digital Health Solutions.

Sales and service units (SSUs) order translations of documentation into their local language. The translation system can only process a limited number of words per period, so the planner:

- shows how much is already scheduled on each date,
- rejects orders that would exceed the quota,
- suggests the nearest date with free capacity.

Each finished translation has a review window. Translations that are not reviewed in time are deleted.

> **Note:** No Getinge systems, documents or logins are used. All integrations run against the group's own accounts (Crowdin, a test mailbox) or against mocks.

## Tech stack

- C# / ASP.NET Core on **.NET 10**
- Blazor (interactive server components)
- PostgreSQL via Entity Framework Core (Npgsql)
- [Crowdin API](https://developer.crowdin.com/api/v2/) via [crowdin-api-client-dotnet](https://github.com/crowdin/crowdin-api-client-dotnet) (`Crowdin.Api`)
- MailKit for email notifications

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL
- A Crowdin account and a personal access token

### 1. Set up the database

Install the database **before** you build the app. The installation guide is pinned in the group's Discord. If you run into problems, contact Magnus.

### 2. Configure the app

The app reads these settings:

| Key | Purpose |
|---|---|
| `ConnectionStrings:Default` | PostgreSQL connection string |
| `Crowdin:AccessToken` | Crowdin personal access token |

Set them with user secrets from the project folder:

```bash
cd Getinge-Translation-Planner
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=<db>;Username=<user>;Password=<password>"
dotnet user-secrets set "Crowdin:AccessToken" "<your-token>"
```

Login details for the test mailbox are in `appsettings.Development.json`.

**Do not commit tokens or passwords to the repository.**

### 3. Build and run

```bash
cd Getinge-Translation-Planner
dotnet restore
dotnet run
```

The app runs on <http://localhost:5095>. Use `dotnet run --launch-profile https` to also serve <https://localhost:7054>.

## Crowdin integration

The planner sends source documents to Crowdin, checks when translations are ready, fetches the results and deletes them once the review window expires. A background worker (`TranslationSyncWorker`) keeps order status in sync with Crowdin.

All Crowdin calls go through the open-source .NET client: <https://github.com/crowdin/crowdin-api-client-dotnet>.

## Roles and permissions

Users log in with their username. A user can have one or more roles.

| Role | Can do |
|---|---|
| **Requester** (SSU user) | Order a translation (pick a catalogue document or upload one), choose target language and review date, see the load per date, review and approve their own translations |
| **Coordinator** | See all orders, the load per date and the quota; adjust the word quota and the length of the review window |
| **Admin** | Can do everything including creating new profile |


## Contributors

- Toke Torrild - Tokemeister
- Kasper Melsing Bjørnholdt - KaspeDKK
- Magnus Friis - Friisma
- Selin Güzel Kirkan - sgk-26
- Julian Christoffer Nordbred - Julian33
- Rasmus Thomsen Nevad - ungeRas
- Simon Jordan Andersen - SimoXSwagger


## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).


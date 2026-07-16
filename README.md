# Agent Support Tracker

A full-stack request-tracking application for insurance agent support requests —
built as a portfolio piece targeting a C#/.NET + SQL + JavaScript full-stack role.
The scenario mirrors an internal tool a statewide insurer's IT team might build to
track support requests from field agents against a "Salesforce-style" agent platform:
access issues, policy exceptions, claims support, hardware requests, and training
requests, filed from county offices and triaged by an internal support team.

## Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 8 Web API (C#), Entity Framework Core |
| Database | SQL Server / Azure SQL in production, SQLite for local development |
| Frontend | Vanilla JavaScript, HTML, CSS (no framework) — served as static files from the API |
| Testing | xUnit + `WebApplicationFactory` integration tests against an in-memory SQLite database |
| CI/CD | GitHub Actions — build & test on every push/PR, deploy to Azure App Service on `main` |

## Architecture

```
src/AgentRequestTracker.Api/
  Controllers/RequestsController.cs   REST API: CRUD + filtering + stats
  Models/SupportRequest.cs            Domain entity + enums (Category, Priority, Status)
  Data/AppDbContext.cs                EF Core DbContext
  Data/SeedData.cs                    Sample data for a fresh database
  Data/Migrations/                    EF Core migrations (SQL Server-targeted)
  DTOs/                               Request/response DTOs, kept separate from the entity
  wwwroot/                            Static frontend (index.html, styles.css, app.js)
  Program.cs                         App startup: DI, JSON config, migrations, seeding

tests/AgentRequestTracker.Api.Tests/
  CustomWebApplicationFactory.cs       Spins up the app against an in-memory SQLite DB
  RequestsApiTests.cs                  Integration tests over the real HTTP pipeline
```

The frontend talks to the API exclusively through the REST endpoints below — there's
no server-rendered HTML beyond the single `index.html` shell, so the API is a first-class,
independently testable surface (matching how the Web API would be consumed by other
internal clients in a real deployment).

## REST API

| Method | Route | Description |
|---|---|---|
| GET | `/api/requests` | List requests. Query params: `status`, `category`, `priority`, `search` |
| GET | `/api/requests/{id}` | Get a single request |
| GET | `/api/requests/stats` | Counts by status / category / priority |
| POST | `/api/requests` | Create a request |
| PUT | `/api/requests/{id}` | Full update |
| PATCH | `/api/requests/{id}/status` | Update just the status + resolution notes |
| DELETE | `/api/requests/{id}` | Delete a request |

Enums (`Category`, `Priority`, `Status`) are serialized as strings, e.g. `"category": "SalesforceAccess"`.
Swagger UI is available at `/swagger` when running in the `Development` environment.

## Running locally

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
cd src/AgentRequestTracker.Api
dotnet run
```

The app runs on `http://localhost:5299` (or whatever `ASPNETCORE_URLS` you set) and uses a
local SQLite database file (`agentrequesttracker.dev.db`) that's created and seeded
automatically on first run. Swagger is at `/swagger`, the dashboard is at `/`.

## Running the tests

```bash
dotnet test
```

Tests spin up the full ASP.NET Core pipeline (via `WebApplicationFactory`) against an
in-memory SQLite database, so they exercise the real controllers, model binding, and
EF Core mapping rather than mocking them out.

## Deploying to Azure

The app is designed to deploy as a single Azure App Service (Linux, .NET 8) backed by
an Azure SQL Database. Nothing here has been provisioned yet — these are the commands to
run yourself (via the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli)
or Azure Cloud Shell) to stand up the infrastructure once you have an Azure account:

```bash
# 1. Resource group
az group create --name ncfb-tracker-rg --location eastus

# 2. SQL logical server + database (use the free offer if available on your subscription;
#    otherwise drop --use-free-limit and pick a Basic/S0 tier)
az sql server create \
  --name ncfb-tracker-sql-<unique-suffix> \
  --resource-group ncfb-tracker-rg \
  --location eastus \
  --admin-user sqladmin \
  --admin-password '<choose-a-strong-password>'

az sql db create \
  --resource-group ncfb-tracker-rg \
  --server ncfb-tracker-sql-<unique-suffix> \
  --name AgentRequestTrackerDb \
  --use-free-limit \
  --free-limit-exhaustion-behavior AutoPause

az sql server firewall-rule create \
  --resource-group ncfb-tracker-rg \
  --server ncfb-tracker-sql-<unique-suffix> \
  --name AllowAzureServices \
  --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0

# 3. App Service (Linux, free tier)
az appservice plan create \
  --name ncfb-tracker-plan \
  --resource-group ncfb-tracker-rg \
  --sku F1 --is-linux

az webapp create \
  --name ncfb-agent-tracker-<unique-suffix> \
  --resource-group ncfb-tracker-rg \
  --plan ncfb-tracker-plan \
  --runtime "DOTNETCORE:8.0"

# 4. Point the app at the database
az webapp config connection-string set \
  --name ncfb-agent-tracker-<unique-suffix> \
  --resource-group ncfb-tracker-rg \
  --connection-string-type SQLAzure \
  --settings DefaultConnection="Server=tcp:ncfb-tracker-sql-<unique-suffix>.database.windows.net,1433;Database=AgentRequestTrackerDb;User ID=sqladmin;Password=<same-password-as-above>;Encrypt=true;Connection Timeout=30;"

# 5. Get the publish profile for GitHub Actions
az webapp deployment list-publishing-profiles \
  --name ncfb-agent-tracker-<unique-suffix> \
  --resource-group ncfb-tracker-rg \
  --xml > publish-profile.xml
```

Then, in the GitHub repo settings:

- **Settings → Secrets and variables → Actions → Variables**: add `AZURE_WEBAPP_NAME` = the
  webapp name you chose above.
- **Settings → Secrets and variables → Actions → Secrets**: add `AZURE_WEBAPP_PUBLISH_PROFILE`
  = the full contents of `publish-profile.xml` (then delete that file locally — it's a credential).

Once both are set, pushes to `main` trigger [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml),
which builds, tests, and deploys to the App Service. `Program.cs` applies EF Core migrations
and seeds sample data automatically on startup, so no manual migration step is needed after deploy.

## Why this project

Built to demonstrate the specific stack a NC Farm Bureau Insurance-style full-stack role
asks for: a C# backend, a relational SQL database, a JavaScript frontend consuming a REST
API, version control, and a CI/CD pipeline with automated tests — end to end, from a support
request being filed by an agent in the field to it being triaged and resolved.

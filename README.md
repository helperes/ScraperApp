# InfoTrack — Solicitor Finder

A .NET 10 Web API + React/TypeScript SPA that scrapes conveyancing solicitor
contact details by location from [solicitors.com](https://www.solicitors.com/),
then turns the listings into a sales-ready insight report for the CEO.

The HTML is parsed **by hand** (no HtmlAgilityPack or other 3rd-party scraping
libraries) to demonstrate the extraction logic explicitly.

---

## What it does

- **Scrapes** solicitor listings per location (name, address, phone, website,
  profile link, rating, review count, accreditations).
- **Lets the user adjust the locations list** in the UI (add / remove / reset to
  the CEO's defaults: London, Birmingham, Leeds, Manchester, Sheffield,
  Bradford, Liverpool, Bristol).
- **Turns data into insight** with a standard report layout:
  - Headline KPIs (total firms, locations, average rating, top firm nationally).
  - Per-location market breakdown (firm density, average rating, % accredited),
    with each location's **top firm linking out to its website**.
  - A **national leaderboard** ranked by a confidence-weighted score, with a
    **multi-select location filter** to focus on one or more locations at once.
  - **History & alerting (bonus):** each search is snapshotted; **newly-appeared
	solicitors** are highlighted if a new location is added to a new search run
	or the next run for the same location detects new solicitors.

### Ranking methodology (turning data into insight)

A naive "sort by rating" is misleading — a 5★ firm with 2 reviews would outrank
a 4.5★ firm with thousands. The leaderboard instead uses a **Bayesian-weighted
score** (the technique behind IMDb's Top 250):

```
score = (v / (v + m)) * R + (m / (v + m)) * C
```

where `R` = firm rating, `v` = firm review count, `C` = global mean rating, and
`m` = a confidence threshold (50 reviews). Firms with many reviews keep their
own rating; firms with few are pulled toward the average. This produces a
defensible "who should sales call first" list.

---

## Prerequisites

- **.NET 10 SDK**
- **Node.js 18+** (LTS recommended) — only needed for the SPA

---

## Running the application

The API and SPA run as two independent apps. Start the API first, then the SPA.

### 1. Backend (Web API)

```powershell
# from the backend project folder 'src/ScraperApi' (contains ScraperApi.csproj)
cd src/ScraperApi
dotnet run
```

The API starts on **http://localhost:5291** (and https://localhost:7219).
Swagger / OpenAPI is available in Development at `/openapi/v1.json`.

> Outbound internet access is required so the scraper can reach solicitors.com.

### 2. Frontend (React + TypeScript SPA)

```powershell
cd src/client
npm install
npm run dev
```

The SPA starts on **http://localhost:5173**. Open it in a browser, adjust the
locations, and click **Search**.

The Vite dev server **proxies `/api` to the backend** on port 5291
(see `src/client/vite.config.ts`), so no CORS juggling is needed in development.

---

## Environment notes (Windows / corporate networks)

These cover issues you may hit on a locked-down Windows machine:

- **PowerShell blocks `npm.ps1`** ("running scripts is disabled on this
  system"). Either use the batch shim:
  ```powershell
  npm.cmd install
  npm.cmd run dev
  ```
  or relax the policy for your user once:
  ```powershell
  Set-ExecutionPolicy -Scope CurrentUser RemoteSigned
  ```

- **npm `UNABLE_TO_GET_ISSUER_CERT_LOCALLY`** (corporate SSL proxy). Tell Node to
  trust the Windows certificate store before installing:
  ```powershell
  $env:NODE_OPTIONS = "--use-system-ca"
  npm install
  ```

---

## Database / persistence

By default the app uses **EF Core's in-memory provider** — there is **nothing to
install or configure**, which keeps "run with minimum configuration" true. The
in-memory store is used for the history/alerting feature and resets when the API
restarts.

- **Where this is configured:** [`Program.cs`](Program.cs), in the
  `AddDbContext<HistoryDbContext>` call.

### Optional: persist across restarts with SQL Server LocalDB

To make history survive restarts (so day-over-day alerting is "real"), switch the
provider — **one line** in `Program.cs`:

```csharp
// Replace:
builder.Services.AddDbContext<HistoryDbContext>(o =>
	o.UseInMemoryDatabase("ScraperHistory"));

// With:
builder.Services.AddDbContext<HistoryDbContext>(o =>
	o.UseSqlServer(builder.Configuration.GetConnectionString("History")));
```

Then add the connection string to [`appsettings.json`](appsettings.json):

```json
"ConnectionStrings": {
  "History": "Server=(localdb)\\MSSQLLocalDB;Database=ScraperHistory;Trusted_Connection=True;TrustServerCertificate=True"
}
```

A schema-creation script is provided at
[`src/ScraperApi/Infrastructure/Persistence/schema.sql`](src/ScraperApi/Infrastructure/Persistence/schema.sql)
for SQL Server / LocalDB. (Switching the
provider also requires adding the `Microsoft.EntityFrameworkCore.SqlServer`
package.)

---

## Project structure

```
ScraperApp/                 repo root (one GitHub link)
├── src/
│   ├── ScraperApi/         .NET 10 Web API (self-contained solution)
│   │   ├── ScraperApi.slnx solution file (API + tests only)
│   │   ├── ScraperApi.csproj
│   │   ├── Program.cs      composition root: DI, typed HttpClient, CORS, EF Core wiring
│   │   ├── Domain/         entities, no dependencies — Solicitor, LocationSearchResult,
│   │   │                   DefaultLocations, report models, NewSolicitorAlert
│   │   ├── Application/    use cases + ports (depends on Domain) —
│   │   │                   ISearchSolicitorsService + SearchSolicitorsService (search
│   │   │                   workflow), IConveyancingScraper + ConveyancingScraper,
│   │   │                   IReportBuilder + ReportBuilder, IHtmlDownloader,
│   │   │                   ISolicitorParser, ISearchHistoryStore
│   │   ├── Infrastructure/ external adapters (depends on Application + Domain) —
│   │   │   │               HtmlDownloader, SolicitorParser (hand-rolled HTML)
│   │   │   └── Persistence/ EF Core: HistoryDbContext, SolicitorSnapshot,
│   │   │                   EfSearchHistoryStore, schema.sql (LocalDB upgrade path)
│   │   ├── WebApi/         presentation — SolicitorsController, SearchModels (DTOs)
│   │   └── tests/
│   │       └── ScraperApi.Tests/   xUnit unit tests
│   └── client/             React + TypeScript SPA (Vite)
│       └── src/
│           ├── api.ts          typed API client
│           ├── types.ts        TS interfaces mirroring the backend DTOs
│           ├── format.ts       phone / date / location display formatting
│           ├── App.tsx         page composition + state
│           └── components/     LocationEditor, ReportView, Stars
```

### Architecture highlights

The backend follows **Clean Architecture**, with dependencies pointing inward
(`WebApi` → `Infrastructure` → `Application` → `Domain`); `Program.cs` is the
composition root and the only place wiring concrete Infrastructure to the
Application ports.

- **Use-case service:** `ISearchSolicitorsService` owns the end-to-end search
  workflow (scrape → detect new firms → snapshot → build report), keeping
  `SolicitorsController` a thin presentation layer and making the workflow
  reusable outside HTTP.
- **Separation of concerns:** downloading (`IHtmlDownloader`) is isolated from
  parsing (`ISolicitorParser`) so the parser is unit-testable against saved HTML
  and the site can be swapped without touching parse logic.
- **Reusable orchestration:** `IConveyancingScraper` scrapes locations
  concurrently and isolates per-location failures.
- **Provider-agnostic history:** `ISearchHistoryStore` hides EF Core so the
  storage backend (in-memory / SQL Server / Postgres) can change freely.

---

## API reference

| Method | Route                        | Description                              |
| ------ | ---------------------------- | ---------------------------------------- |
| GET    | `/api/solicitors/locations`  | The CEO's default locations.             |
| POST   | `/api/solicitors/search`     | Scrape locations, return report + alerts.|

`POST /api/solicitors/search` body:

```json
{ "locations": ["London", "Bristol"] }
```

(An empty/omitted list falls back to the server defaults.)

---

## CORS

The API allows the SPA origin (default `http://localhost:5173`) via the `SpaCors`
policy in `Program.cs`. Override the allowed origins without code changes through
`appsettings.json`:

```json
"Cors": { "AllowedOrigins": [ "http://localhost:5173" ] }
```

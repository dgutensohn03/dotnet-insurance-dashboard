# InsureOps

A production-inspired insurance operations dashboard built with **Blazor WebAssembly**, **ASP.NET Core**, and **C#/.NET 8**.

**Live demo:** https://dgutensohn03.github.io/dotnet-insurance-dashboard/

InsureOps brings policy, customer, claims, and portfolio data into one operations workspace. The project is intentionally fictional and unbranded; it is designed to demonstrate full-stack architecture, domain-aware UX decisions, maintainable component boundaries, testing, and delivery practices rather than imitate any real insurer.

[Engineering case study](https://dgutensohn03.github.io/dg-portfolio/insurance-operations/) · [Technical deep dive](https://dgutensohn03.github.io/dg-portfolio/insurance-operations/technical-deep-dive/) · [Portfolio](https://dgutensohn03.github.io/dg-portfolio/) · [Build and browser checks](https://github.com/dgutensohn03/dotnet-insurance-dashboard/actions)

## Contents

[Capabilities](#what-this-project-demonstrates) · [Product areas](#product-areas) · [Architecture](#architecture) · [API](#api-reference) · [Lifecycle](#domain-decision-archive-instead-of-delete) · [Testing](#testing-and-delivery) · [Setup](#run-locally) · [Tradeoffs](#engineering-tradeoffs)

## Project at a glance

| Area | Implementation |
| --- | --- |
| Purpose | Connect policies, claims and customer workflows to portfolio analytics |
| Scope | Independent fictional engineering prototype |
| Client | Blazor WebAssembly, shared C# domain types |
| Server | ASP.NET Core Minimal API, repository interfaces, SQLite relational storage |
| Delivery | Static public demo and local HTTP/API mode |
| Quality | xUnit tests before publication; Playwright checks after deployment |

## What this project demonstrates

- Blazor WebAssembly component architecture and state management
- ASP.NET Core Minimal APIs and dependency injection
- Shared typed domain models across client and server
- LINQ-based portfolio filtering, summaries, and prioritization
- Customer create/edit workflows with validation
- Recoverable **archive / restore** lifecycles instead of destructive deletion
- Claim intake, prioritization, detail review, and lifecycle management
- Responsive modal and drawer interaction patterns
- Service and repository boundaries that keep UI, HTTP, and persistence concerns separate
- xUnit coverage for portfolio calculations and lifecycle behavior
- GitHub Actions quality gate: tests must pass before Pages deployment
- A static GitHub Pages demo mode plus a full local client/API architecture

## Product areas

### Overview
Portfolio KPIs, policy mix, claims workload, recent activity, high-exposure attention items, and a simplified loss-ratio signal.

### Policies
Search and filter coverage by customer, product, and status. Summary cards surface annualized active premium, active policy count, and average monthly premium.

### Claims
Search and prioritize by status, severity, and lifecycle state. Claim intake uses a focused modal, while a detail drawer preserves table context. Claims are archived and restored rather than destructively deleted so operational history remains recoverable.

### Customers
Search customer relationships, create and edit records, inspect portfolio value, and manage Active / Archived / All lifecycle views. Archiving removes a customer from normal active workflows without erasing retained history.

### Analytics
Lightweight operational analytics built from the same typed portfolio data: product distribution, exposure by status, severity bands, average claim size, and portfolio rates.

## Architecture

```text
Blazor WebAssembly UI
        |
        v
IInsuranceDataService
     /      \
    /        \
Demo mode   HTTP client
(GitHub      |
 Pages)      v
        ASP.NET Core API
               |
               v
          Repositories
               |
               v
         Domain data
```

The client depends on `IInsuranceDataService`, not a concrete transport. On GitHub Pages, `DemoInsuranceDataService` provides deterministic fictional data in-browser. In full-stack local development, `ApiInsuranceDataService` calls the ASP.NET Core API. This keeps hosting constraints from leaking into the UI layer.

## API reference

| Method | Endpoint | Responsibility |
| --- | --- | --- |
| GET | /api/health | API readiness signal |
| GET | /api/policies | List policies |
| GET, PUT | /api/policies/{id} | Inspect or update policy |
| GET, POST | /api/claims | List or create claim |
| GET, PUT | /api/claims/{id} | Inspect or update claim |
| POST | /api/claims/{id}/archive or restore | Recoverable claim lifecycle |
| GET, POST | /api/customers | List or create customer |
| GET, PUT | /api/customers/{id} | Inspect or update customer |
| POST | /api/customers/{id}/archive or restore | Recoverable customer lifecycle |
| GET | /api/summary | Derived portfolio signals |

The API uses integer identifiers and shared domain types. Missing records return 404; successful create operations return 201. Keep this unauthenticated local API local.

## Metric definitions

- Annualized active premium: sum of active policy monthly premiums multiplied by 12.
- Active claim count: non-archived claims in Open or Investigating status.
- Outstanding exposure: sum of amounts for non-archived claims not Closed.
- Loss-ratio signal: non-archived claim amounts divided by annualized active premium (zero when premium is zero). Not an actuarial or earned-premium measure.

See [architecture and lifecycle notes](docs/ARCHITECTURE.md).

## Domain decision: archive instead of delete

A basic CRUD implementation would permanently delete customers or claims. That is deliberately not the default here.

The application models lifecycle state with `IsArchived`, `ArchivedAt`, and `LastUpdatedAt`. Archive and restore operations are exposed through the same service and API boundaries as other domain actions. Active operational summaries exclude archived claims, while archived records remain visible through lifecycle filters and can be restored.

This is a small example of a larger engineering principle: **the domain should determine the interaction model, not the CRUD verbs available in a framework.**

## Testing and delivery

`InsuranceDashboard.Tests` includes xUnit coverage for:

- the stable case-study claim (`CLM-10482`)
- portfolio summary calculations
- customer create/update/archive/restore behavior
- claim archive/restore recovery

The GitHub Actions workflow runs the test project before publishing the Blazor client. A failing test or compile error blocks deployment.

## Repository structure

```text
InsuranceDashboard.Client   Blazor WebAssembly UI
InsuranceDashboard.Api      ASP.NET Core Minimal API
InsuranceDashboard.Shared   Shared domain models
InsuranceDashboard.Tests    xUnit tests
```

## Run locally

Requires the .NET 8 SDK.

```bash
dotnet run --project InsuranceDashboard.Api
```

Then, in another terminal:

```bash
dotnet run --project InsuranceDashboard.Client
```

The development client is configured to use the API. The API defaults to `http://localhost:5159`.

Run the tests:

```bash
dotnet test InsuranceDashboard.Tests/InsuranceDashboard.Tests.csproj
```

Build the solution:

```bash
dotnet build InsuranceDashboard.sln
```

## GitHub Pages demo

GitHub Pages cannot host an ASP.NET Core process, so the deployed site uses the browser-based demo service while retaining the same client interface and UX. Archive/create/edit changes in the Pages demo are session-only and reset on reload; local full-stack mode exercises the HTTP/API path.

The deployment workflow:

```text
push to main
→ restore/build through dotnet test
→ publish Blazor client
→ configure Pages base path
→ upload artifact
→ deploy
```

## Engineering quality review

See [quality review](docs/QUALITY_REVIEW.md) for browser regressions, corrections and architecture findings. Published demo data survives client-side navigation but resets on full reload. Browser tests run after Pages deployment; a passing unit build alone does not establish that browser workflows pass.

## Engineering tradeoffs

The browser demo deliberately remains session-only. The local API now stores normalized relational data in SQLite. A production implementation would typically add durable storage, authentication and authorization, stronger relationship constraints, telemetry, audit persistence, concurrency handling, DTO/entity separation, integration/E2E coverage, and domain-specific financial calculations.

The loss-ratio-style metric is intentionally a portfolio demo signal rather than an actuarial calculation; a production implementation would align incurred losses and earned premium over the same reporting period.

## Case study

The [companion portfolio case study](https://dgutensohn03.github.io/dg-portfolio/insurance-operations/) walks through the same application from user interaction to Blazor state, service boundaries, HTTP, ASP.NET Core, dependency injection, repositories, testing, deployment, and production tradeoffs.

---

Built as a fictional portfolio project. No real customer information is used, and the project is not affiliated with any actual insurer.

## Persistence roadmap
The API now checks incoming claim, policy and customer writes at the server boundary. The proposed normalized database schema and migration strategy are documented in [persistence design](docs/PERSISTENCE_DESIGN.md). The API now uses a migration-managed local SQLite database; the public demo remains in memory. The new persistence tests must pass before this implementation is treated as verified.

Local API persistence uses `InsuranceDashboard.Api/insureops.db` by default (resolved from the API content root). Override `ConnectionStrings__Insurance` for a separate SQLite database. The initial migration creates the schema and seeds fictional records once. Never use real customer data in this unauthenticated prototype.

## Audit and concurrent writes
A second local database migration adds audit events and row revisions. Each repository mutation commits with its audit event; archive/restore is idempotent. The API maps overlapping database-update conflicts to HTTP 409. Claim, customer and policy edit forms now carry the original revision and display a conflict message without discarding the draft. ID-only lifecycle requests and name-based policy reassignment still require further contract hardening. This increment requires CI verification. Audit rows omit personal field values and are not exposed by a public endpoint; authenticated actor attribution and tamper-resistant retention are not implemented. See [persistence design](docs/PERSISTENCE_DESIGN.md).

Archive and restore endpoints now require `?revision=<observed revision>` (claims and customers). Older clients must supply the revision returned by GET. A stale revision returns 409; repeating the action with the current revision does not create another audit event. CI also exercises the actual local API using a disposable SQLite database before Pages publication. These new changes require workflow verification.

Record detail drawers now include a shared activity timeline. `GET /api/history/{entityType}/{id}` returns the newest 30 recorded events for `Claim`, `Customer` or `Policy`, excluding field values. The public demo records only current-session activity; no pre-existing history is fabricated. The local API returns persisted audit events. This read endpoint is for fictional local data only; authentication and authorization are not implemented. New tests and UI changes require CI verification.

# InsureOps architecture

[Live demo](https://dgutensohn03.github.io/dotnet-insurance-dashboard/) · [Case study](https://dgutensohn03.github.io/dg-portfolio/insurance-operations/) · [README](../README.md)

```mermaid
flowchart TD
  UI[Blazor pages and components] --> I[IInsuranceDataService]
  I --> D[DemoInsuranceDataService]
  I --> H[ApiInsuranceDataService]
  H --> API[ASP.NET Core Minimal API]
  API --> R[Repository interfaces]
  R --> M[EF Core / SQLite]
  M --> A[Transactional audit events]
```

Shared models describe customers, policies, claims and dashboard summaries. The local API stores normalized customer-policy-claim relationships with SQL foreign keys; the browser demo remains session-only. Customer records connect to coverage and claims through domain identifiers; archival preserves history rather than deleting records. The client chooses its service through UseDemoData configuration. Pages cannot run the API; browser demo edits reset on reload.

## Verification and boundaries

The deploy workflow runs xUnit before publishing and executes Playwright against the deployed site. See current Actions results rather than assuming every release passes. Durable SQLite persistence is verified. The new transactional audit and row revision migration requires verification. Authentication, actor attribution, client-side stale-edit protection, authorization and actuarial calculations remain outside this increment. No real insurer data or production results are claimed.

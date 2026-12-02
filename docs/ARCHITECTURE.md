# InsureOps architecture

[Live demo](https://dgutensohn03.github.io/dotnet-insurance-dashboard/) · [Case study](https://dgutensohn03.github.io/dg-portfolio/insurance-operations/) · [README](../README.md)

```mermaid
flowchart TD
  UI[Blazor pages and components] --> I[IInsuranceDataService]
  I --> D[DemoInsuranceDataService]
  I --> H[ApiInsuranceDataService]
  H --> API[ASP.NET Core Minimal API]
  API --> R[Repository interfaces]
  R --> M[In-memory domain collections]
```

Shared models describe customers, policies, claims and dashboard summaries. These are conceptual domain relationships, not SQL foreign keys. Customer records connect to coverage and claims through domain identifiers; archival preserves history rather than deleting records. The client chooses its service through UseDemoData configuration. Pages cannot run the API; browser demo edits reset on reload.

## Verification and boundaries

The deploy workflow runs xUnit before publishing and executes Playwright against the deployed site. See current Actions results rather than assuming every release passes. Authentication, durable persistence, transactional audit history, authorization and actuarial calculations are outside this prototype. No real insurer data or production results are claimed.

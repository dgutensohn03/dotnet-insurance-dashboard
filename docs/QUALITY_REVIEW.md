# Engineering quality review

## Verified failure causes
The prior Chromium/WebKit suite reported nine failed cases. Tests navigated with a full document reload even though the demo stores edits only in memory; a seeded policy was outside the first 100 sorted rows; mobile WebKit did not support mouse.wheel; animation durations had equivalent numeric values but different string serialization. Archive also retained an open detail drawer, which blocked interaction on mobile.

## Corrective changes
- Use SPA navigation to prove claim edits propagate to the overview and claims list, then reload to verify the explicitly documented reset boundary.
- Search for the policy before editing, instead of assuming its sort position.
- Close the archived record drawer in both claims and customers; assert the claim disappears from active results and remains recoverable.
- Retain mobile scroll-lock checks without invoking an unsupported wheel command.
- Compare reduced-motion duration numerically across engines.

## Architecture findings
The service interface separates the session-only demo and persistent local SQLite API. Both now use stable customer IDs, and the API includes validation, transactional audit events and optimistic concurrency. Production authorization, authenticated actors, managed storage and broader parity testing remain outstanding. No production-readiness claim is made.

## Remaining checks
Check Actions for the new run, then review screenshots and investigate any remaining failures. Unit and browser tests are not a formal security or accessibility certification.

## Persistence preparation
API writes now validate domain fields before repository calls; create operations reset server-owned archive state and customer aggregate values. Empty policy collections no longer break the overview. See [persistence design](PERSISTENCE_DESIGN.md) for the proposed normalized relational schema, migration order and transaction tests. The subsequent implementation includes local SQLite persistence and revision-based concurrency protection; see the later increments in the persistence design.

## Customer relationship browser regression
The customer-ID increment passed .NET unit tests, real HTTP/SQLite integration, publication and deployment. The post-deployment run [47217497124](https://github.com/dgutensohn03/dotnet-insurance-dashboard/actions/runs/47217497124) reported 24 passed, 2 failed and 2 skipped browser cases. Both failures were in the new customer selector's exact accessible-name lookup. The selector now has an explicit accessible name; native record-detail buttons support keyboard activation. Browser regressions cover keyboard access, initial activity, revision ordering, and reset on reload, with activity screenshots. These changes require a new successful run; screenshot review and accessibility certification are not claimed.

The standalone Browser QA workflow is manual-only to avoid racing new tests against an older hosted build. The deployment workflow continues to run the browser suite after its own publication; manually invoke Browser QA only after confirming the tested revision is deployed.

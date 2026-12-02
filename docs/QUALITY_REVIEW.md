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
The service interface separates the demo and HTTP paths, but both rely on in-memory stores. Customer/policy relationships currently use names rather than immutable foreign keys, and API and demo implementations need parity tests. Production requires durable storage, normalized identifiers, server-side validation, authorization, transactional audit, concurrency protection and error handling. No production-readiness claim is made.

## Remaining checks
Check Actions for the new run, then review screenshots and investigate any remaining failures. Unit and browser tests are not a formal security or accessibility certification.

## Persistence preparation
API writes now validate domain fields before repository calls; create operations reset server-owned archive state and customer aggregate values. Empty policy collections no longer break the overview. See [persistence design](PERSISTENCE_DESIGN.md) for the proposed normalized relational schema, migration order and transaction tests. Durable storage and concurrent-write protection are still outstanding.

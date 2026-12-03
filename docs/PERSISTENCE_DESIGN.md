# Durable persistence design (proposed)

The current API has three static in-memory collections, separate from the browser demo's larger deterministic fixture. Process restarts discard API changes. Concurrent mutation is not synchronized. Neither the current design nor this plan represents production readiness.

## Model and migration sequence

1. Establish server-side write validation and server-owned lifecycle/aggregate fields. Keep API URLs and the browser demo transport stable.
2. Introduce normalized customer, policy and claim entities with immutable integer keys. Policy.CustomerId references Customer.Id; Claim.PolicyId references Policy.Id. Policy number and claim number are unique. Customer display names are not identifiers. Maintain the existing HTTP view models through mapping.
3. Use EF Core with SQLite for reproducible local development and a migration-managed schema. Store money with exact decimal semantics (integer cents where appropriate); do not use floating-point money. Use restrictive foreign keys and recoverable archive operations. Seed fictional rows only into an explicitly empty database.
4. Put changes and an append-only lifecycle audit event in one transaction. Use an optimistic concurrency token with a conflict response rather than last-write-wins. Derive customer aggregate fields from related policies.
5. Exercise migrations on empty and existing databases; test duplicate keys, foreign keys, archive/restore, restart persistence, conflicting writes, and API/demo contract behavior. Add a containerized integration gate before advertising the database implementation.

## Boundaries

Keep browser Pages as an isolated session-only demo; it must not connect to a public database. Hosting, authentication, authorization, backup/restore, secrets management, and supported .NET runtime/dependency selection need separate decisions before public API deployment. The database provider and schema are planned, not implemented in this increment.

## First implementation increment
EF Core SQLite 8.0.34 replaces the API's static lists. The initial migration creates normalized tables, unique numbers, restrictive foreign keys, exact integer-cent amounts and fixed fictional seed rows. Customer totals derive from active policies; renaming customers preserves policy relationships. The existing wire contract maps legacy names to existing uniquely named active customers only for reassignment. The default database is a local file. Tests exercise migration/reopening, exact money, duplicate claims, unknown policies and archive/restore. Migration snapshot/tooling, audit events, optimistic concurrency, HTTP integration, and framework lifecycle upgrade remain outstanding. The existing browser demo remains session-only. Local startup migration is not a production rollout strategy.

## Transaction and revision increment
A second migration adds row revisions and an audit table without deleting existing records. Repository writes commit the row and its audit event in one SQLite transaction. Events contain entity type, ID, revision, action, timestamp and changed field names, not contact details or before/after values. Idempotent archive/restore requests do not emit duplicate events. EF concurrency tokens protect overlapping tracked writes and conflicts map to HTTP 409. Tests cover upgrade, idempotency, conflicting writers and rollback on audit failure. Client-supplied expected revisions, authenticated actors, audit retention/access controls and tamper resistance remain outstanding. This is application-level audit history, not immutable compliance logging.

## Client revision increment
The initial audit build failed because untyped EF EntityEntry does not support the generic Property accessor. The implementation now uses named property entries with explicit typed casts. Revision is exposed in shared record models and mapped by the API. PUT edits for claims, customers and policies must match the current revision; EF's concurrency token still protects the race between the comparison and write. Blazor forms preserve the read revision and show a conflict/error message while retaining the unsaved draft. Archive/restore still uses ID-only requests, and name-based policy reassignment remains a separate contract issue. The independent session-only demo is unchanged in persistence behavior. Tests exercise stale read models across all three record types; CI verification remains required.

## Revision-aware lifecycle increment
Archive and restore now require an explicit expected revision in the local HTTP query string and repository contract. Missing values are rejected by endpoint binding; stale revisions return 409 even when the requested lifecycle state already matches. A repeat using the current revision is idempotent. Blazor submits the observed revision and reports failed lifecycle requests. The session-only demo also checks and advances revisions. A pre-publication HTTP smoke test starts the real API against an isolated migrated SQLite file and checks missing/stale revisions, idempotency, successful restore and stale PUT rejection for claims/customers. Existing Pages browser tests remain separate. Actor identity, audit UI, policy relationship contract and production authorization remain outstanding.

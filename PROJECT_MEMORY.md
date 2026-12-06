# Rockpedia — Persistent Project Memory

**Last updated:** 2026-12-06  
**Canonical location:** repository root, `PROJECT_MEMORY.md`  
**Scope:** repository-wide status across all relevant branches, not a branch-local work log.

## Cross-repository working rule

Before work in either Auth-Gateway or RockPedia, consult the latest `PROJECT_MEMORY.md` from both repositories. Auth-Gateway is actively evolving and its current memory must be checked before any RockPedia authentication/identity/OIDC/BFF/session/logout integration work. Auth-Gateway work affecting consumer contracts must also consult RockPedia's memory. Verify live branches, PRs and exact-SHA CI rather than treating memory statements as proof of current implementation. For shared-contract changes, update both repository memories and relevant docs on their owning branches; reconcile cross-project status at closeout. The root `AGENTS.md` makes this mandatory.

## Governing rule — memory follows the work across branches

This file is the durable project memory. It must be updated from whichever branch is being developed and must describe the state of the repository as a whole.

1. Every substantive architecture, implementation, test, CI, security, product-scope or documentation change updates `PROJECT_MEMORY.md` on the branch where that work occurs, in the same commit where practical or immediately afterward.
2. Record exact branch names and SHAs, ownership, open PR relationships, verified CI evidence, failures, unresolved decisions and next gates.
3. Distinguish work present only on a feature branch from work integrated into the default branch. Never imply a Draft/open PR is merged.
4. Keep a cross-branch map. When several branches are active, preserve each branch's relevant state instead of replacing it with the current branch's perspective.
5. When branches are consolidated, reconcile the memory from all participating branches and preserve the newest verified evidence and unresolved work.
6. The default branch receives the reconciled repository-wide memory through the normal reviewable consolidation path. Do not silently write to `master` by omitting a branch parameter.
7. Before reporting status or ending a work session, re-fetch the branch head and latest relevant CI run. CI evidence applies only to the exact SHA tested; running, cancelled, skipped or failed jobs are not passes.
8. Never store secrets, tokens, private keys or personal data in this file.
9. Keep detailed architecture rationale in the relevant ADR/design documents and link them here.

The root `AGENTS.md` makes these rules mandatory for future work.

## Auth-Gateway dependency snapshot — 2026-12-06

The active Auth-Gateway executable POC branch is `poc/openiddict-dotnet11`. Its latest full successful CI run is workflow [#178](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47651871512), passed on exact commit `c4fec457bf45e18cd4eee56bdc341a82642ce893`. The POC includes the OIDC/BFF and RP-Initiated plus Back-Channel Logout work described in Auth-Gateway's own `PROJECT_MEMORY.md`. This is isolated POC evidence, not a production-ready or integrated RockPedia authentication implementation. Auth-Gateway's architecture branch remains separate and PR #1 remains Draft/open; verify its live state before integration work.

Always consult the current Auth-Gateway `PROJECT_MEMORY.md` and live branches before changing RockPedia identity/authentication integration. The cross-repository rule in root `AGENTS.md` is mandatory.

## Product and responsibility

Rockpedia is an encyclopedia and catalog of rock music. Its baseline product scope includes artists, people, albums/titles, songs, releases, credits and memberships, plus public browsing, ratings, personal collections and administrator-managed catalog data.

- Auth-Gateway is the central authentication/identity authority.
- Rockpedia owns its local user profile, roles, permissions, catalog, ratings, collections and business authorization.
- Rockpedia must not create a parallel local password/login system.
- Stable external identity is mapped using the Auth-Gateway issuer/subject pair `(iss, sub)`, never email equality.
- Preserve the distinction between Artist and Person, and between Title, TitleSong, Release and Track.

## Accepted technical direction

The architecture branch documents the current target:

- .NET 11 / C# 15.
- ASP.NET Core Minimal API.
- PostgreSQL with Entity Framework Core.
- Blazor WebAssembly.
- MudBlazor, subject to the no-custom-JavaScript policy and component-level JS interop review.
- Clean Architecture dependency boundaries and Vertical Slices for use-case organization.
- Modular monolith; no project per feature.
- Lightweight CQRS with direct handler invocation by default; no mandatory MediatR, message bus or Event Sourcing.
- Docker for application/infrastructure workloads and .NET Aspire for local orchestration.
- Each application owns its database, schema and migrations. Integrated local development may share a PostgreSQL server/container with separate databases and least-privilege users.
- HML/PRD topology, hosting, domains and deployment remain deferred to a joint architecture across AI-Gateway, Auth-Gateway and Rockpedia.

## Cross-branch snapshot — 2026-12-06

Live branch refs checked on GitHub:

| Branch | Head (short SHA) | Classification / status |
|---|---|---|
| `master` | `59385ba` | Default branch; legacy .NET 10/Supabase documentation and baseline. Not the current target architecture. |
| `main` | `59385ba` | Same commit as `master`; duplicate default-era ref, not a separate implementation line. |
| `foundation/architecture` | `e883e66` before this memory sync | Active architecture, initial .NET 11 Docker/Aspire scaffold, repository memory and agent instructions. PR [#4](https://github.com/marcosbrandi/Rockpedia/pull/4) is Draft/open against `master`. |
| `copilot/complete-implementation-plan` | `59385ba` | Snapshot equal to current default baseline; no separate open PR identified in the repository PR list. |
| `copilot/featurescaffold-rockpedia` | `38203bf` | Separate Copilot-generated branch; not integrated into the current foundation branch. Inspect its diff before reuse. |
| `copilot/featurescaffold-rockpedia-again` | `fa12253` | Separate Copilot-generated branch; not integrated into the current foundation branch. Inspect its diff before reuse. |

Do not delete or consolidate the Copilot branches based only on their names. Their code and history have not been reconciled here.

## Current implementation and validation

The `foundation/architecture` branch contains an initial development scaffold:

- Aspire AppHost with PostgreSQL, API and Blazor WebAssembly/Nginx container resources.
- API liveness/readiness endpoints and same-origin `/api` reverse proxy direction.
- Development-only access policy for unauthenticated mutation/personal-data endpoints.
- Docker + Aspire development guide and updated .NET 11 SDK/project configuration.
- Build-only GitHub Actions validation.

The latest successful validation is workflow [#21](https://github.com/marcosbrandi/Rockpedia/actions/runs/47652126907) on exact commit `e883e669b8de5cb6b3d105659c377dde02a88be3`; both `dotnet-build` and `docker-build` jobs passed. Workflow #20 also passed both jobs on `a7374ef26012bc6abe5f220942c4975a3563b70a`, #19 passed on `97f809f24d16096a7473752f803b928de04b844c`, and #18 passed on `7cb4ac46f6c11b0f06bd6f3ca27a604b42375b6e`. These runs validate compilation and Docker image builds after adding the repository memory/agent instructions. They do **not** prove a working runtime environment or replace final local validation. Earlier workflow #17 also passed the initial scaffold checks.

Still requiring final local validation:

- Aspire startup and container health/readiness.
- Browser access to Blazor WebAssembly and same-origin API routing.
- PostgreSQL runtime readiness, migrations and persistence across container restarts.
- Authentication integration with Auth-Gateway.
- Per-application PostgreSQL least-privilege user provisioning in the integrated AppHost.
- Real user workflows and end-to-end tests.

No production deployment, domain migration or production database migration has been performed by this scaffold.

## Product and domain decisions still open

The architecture branch and PR #4 review description identify these decisions as unresolved or proposed:

- Whether ratings target canonical `Title` or concrete `Release`.
- Whether personal collection membership targets canonical album Title or concrete Release.
- Rating formula, tie-break, minimum-vote policy and rating history.
- Minimum Person membership/credit scope and whether Recording is needed in the first release.
- Dashboard metric definitions and drill-down dimensions.
- Complete lifecycle for the optional Person-to-individual-Artist relationship (associate existing, unlink, replace, rename and delete).
- Production Auth-Gateway client registration, authorization and browser/session integration.
- Shared Aspire AppHost ownership and the joint DEV/HML/PRD infrastructure decisions.

The ratings/collection proposal recommends Title-level semantics, but that recommendation is not an accepted decision until explicitly approved and recorded in the relevant ADR/design documents.

## Repository architecture references

- [Target architecture](docs/architecture/target-architecture.md)
- [Domain model](docs/architecture/domain-model.md)
- [Artist membership and credits](docs/architecture/artist-membership-and-credits.md)
- [Solution boundaries](docs/architecture/solution-boundaries.md)
- [Vertical slice example](docs/architecture/vertical-slice-example.md)
- [Auth-Gateway integration contract](docs/architecture/auth-gateway-integration-contract.md)
- [Docker + Aspire development guide](docs/development/docker-aspire.md)
- [ADR-001 — Platform and hosting](docs/decisions/ADR-001-platform-and-hosting.md)
- [ADR-002 — Identity boundary](docs/decisions/ADR-002-identity-boundary.md)
- [ADR-003 — UI and JavaScript policy](docs/decisions/ADR-003-ui-and-javascript-policy.md)
- [ADR-004 — Application architecture](docs/decisions/ADR-004-application-architecture.md)
- [ADR-005 — Aspire + Docker development](docs/decisions/ADR-005-aspire-docker-development.md)

## Working protocol

### Start of every task or continuation

1. Identify the repository and task-owning branch from live GitHub refs; never assume `master`.
2. Read this file, root `AGENTS.md`, `README.md`, relevant architecture/ADR documents and any branch-specific plan/status.
3. Fetch the exact current branch head.
4. Inspect relevant open PRs, their base/head relationships and CI for the exact SHA.
5. If the task affects shared architecture or product state, inspect the other relevant branches before deciding.

### During work

- Make all GitHub writes explicitly target the intended branch and use current blob/head SHAs.
- Update this file on the branch where work happens. Keep the repository-wide branch map and cross-branch consequences accurate.
- Update README, ADRs and development docs when their claims become stale.
- Do not merge, rebase, cherry-pick, reset, force-push, retarget, close or delete branches/PRs without explicit authorization.
- Do not claim CI is green except for the exact SHA it tested.
- Defer local execution, external credentials and production validation to their designated final stage when they require the user's environment.

### Closeout

1. Re-fetch branch head and latest relevant CI.
2. Reconcile this memory with all affected branches and update it before handoff.
3. Report exact branch, SHA, changed files, CI evidence and unresolved items.
4. A task is not complete while required memory/status documentation is stale.

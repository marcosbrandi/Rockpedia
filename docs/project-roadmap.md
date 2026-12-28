# Rockpedia — Master Roadmap

> **Project control panel.** Status snapshot updated on 2026-12-28 against canonical `master` at `5f59b46974cbe1455c7ad44d8cb4298558aadf03`. The application inventory was last statically reconciled at `256812754aebb7d72cd7351dd43ef6ee85a4172f` in PR #145; no application-code changes have landed since that audit baseline. Legacy phase and overall percentages are withdrawn pending criterion-by-criterion reconciliation under the adopted Repo-Governance v1.5.0 equal-weight method. Draft PRs do not count as delivered on master.

## Repository language policy

All repository artifacts must be written in English. Conversation language is independent of repository language. Preserve explicitly localized user-facing content and proper names. Historical records must be translated without losing decisions or evidence.

## Project autonomy and README synchronization

This project owns its scope, architecture, priorities, roadmap, acceptance criteria and releases independently. Other projects are integration partners, not governance authorities. Record cross-project dependencies as versioned contracts, risks and integration status; each owner validates its own deliverables with repository evidence. Contract changes require coordination, not unilateral changes to another project's priorities.

After each completed activity, update this roadmap and its tracking issue. Keep the master README's compact progress summary and roadmap link synchronized with this document; do not duplicate task details there. Update the README through a PR, respecting branch protection. Progress percentages must use the adopted equal-weight acceptance-criteria calculation; withhold them whenever the criteria or supporting evidence are insufficient.

## Current architectural decision

### Ecosystem-wide SSE-only live updates — owner accepted (2026-12-25)

**Status: Architecture decision Accepted. Rockpedia's SSE operational maintenance and SignalR retirement are integrated and post-merge validated on `master` (PR #138); the 30-minute soak workflow is integrated and post-merge validated (PR #137). Project-owned ADR adoption is integrated on the default branches of Auth-Gateway, MusicHub, Sentinel and AI-Gateway. AI-Gateway's separate `integration/consolidated` branch adoption remains open in PR #114 because its Build check is blocked by the YamlDotNet 18.1.0 NU1903 security audit finding.**

- SSE is the exclusive approved transport for server-to-browser live updates across Rockpedia, Auth-Gateway, MusicHub, AI-Gateway, Sentinel and future active components. HTTP remains authoritative for client commands and reads.
- SignalR is rejected: it is not a default, exception, fallback or rollback path. Rockpedia's dashboard hub, API registration/mapping, Web client package and SignalR-specific negotiation test have been removed from `master`.
- Rockpedia PR [#138](https://github.com/marcosbrandi/Rockpedia/pull/138) merged as `1b6842dbc6c4f88f820c561649dc6277f981f7f6`. Exact-SHA post-merge validation [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) passed all three jobs; automated cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded and deleted `feat/dashboard-outbox-operations`.
- Rockpedia PR [#137](https://github.com/marcosbrandi/Rockpedia/pull/137) merged as `588dbf382841e3e9fdaae6f9aaf1c3dd8daf8ddd`. Exact-SHA post-merge validation [#51857809620](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857809620) passed all three jobs; automated cleanup [#51858442486](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858442486) succeeded and deleted `test/dashboard-sse-soak-2026-12-25`.
- The 30-minute CI soak [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) passed with 128 streams across two replicas and 30 notification rounds delivered to every client. Resource measurements are GitHub-runner observations, not production sizing guarantees.
- Companion-project ADR adoption was merged and post-merge validated: Auth-Gateway PR #79, MusicHub PR #31, Sentinel PR #23 and AI-Gateway PR #115. AI-Gateway's master ADR adoption is complete; PR #114 separately targets `integration/consolidated` and remains blocked by the existing high-severity YamlDotNet 18.1.0 audit finding.
- No Contabo VPS or SmarterASP validation will be performed in this phase. Provider-specific request-lifetime/proxy checks are deferred until a concrete provider is selected.
- No functional roadmap percentage change is claimed by this architecture decision or documentation work.

## Latest completed delivery

### Catalog query batching and ingestion test diagnostics (2026-12-27)

**Status: Integrated and post-merge validated on `master`.** This is query-efficiency and test-diagnostics work; it does not add user-facing product scope or change functional progress percentages.

- PR [#111](https://github.com/marcosbrandi/Rockpedia/pull/111) batches Title-to-Song display data, removing per-Song HTTP reads from the Title detail/editor flow. Merge: `fdc1ece205db8bb1cb94f1aa1287ec7a9d7ab989`; exact-SHA post-merge validation [#51962343739](https://github.com/marcosbrandi/Rockpedia/actions/runs/51962343739) passed build, tests and Docker.
- PR [#127](https://github.com/marcosbrandi/Rockpedia/pull/127) replaces per-Track database reads with joined/batched Release tracklist projections. Merge: `a7f0bc0613149d383c55c6a02602d429aeda4f16`; exact-SHA post-merge validation [#51962391815](https://github.com/marcosbrandi/Rockpedia/actions/runs/51962391815) passed all three jobs.
- PR [#128](https://github.com/marcosbrandi/Rockpedia/pull/128) batches alias ambiguity counts for Person, Artist, Genre and Role. Merge: `3048298fd189c4c84e1884168448f103d29d2284`; exact-SHA post-merge validation [#51983785443](https://github.com/marcosbrandi/Rockpedia/actions/runs/51983785443) passed all three jobs.
- PR [#129](https://github.com/marcosbrandi/Rockpedia/pull/129) batches Evidence target visibility checks across all five supported target types. Merge: `1c313a6e93ad350af13da43f63fce53e6f550d59`; exact-SHA post-merge validation [#52019577588](https://github.com/marcosbrandi/Rockpedia/actions/runs/52019577588) passed all three jobs.
- PR [#130](https://github.com/marcosbrandi/Rockpedia/pull/130) batches ingestion duplicate-candidate searches by non-empty entity type (Person, Title and Song), preserving raw search semantics, per-term candidate limits and explicit duplicate references. It also splits test execution into independent project jobs and retains TRX/hang diagnostics as artifacts. Final PR head: `769fce34a6e47ab6e9001feb26bf63b53877f493`; squash merge: `a21fec53821ee3dbf0005cd68a68a77c85e3c893`; exact-head PR CI [#52142099657](https://github.com/marcosbrandi/Rockpedia/actions/runs/52142099657) and exact-SHA post-merge validation [#52142919014](https://github.com/marcosbrandi/Rockpedia/actions/runs/52142919014) passed. The post-merge run passed all eight jobs, including the five test partitions, aggregate `dotnet-test`, build and Docker/SSE/browser smoke.
- These tests establish bounded database-command counts for the covered scenarios. They are not representative end-to-end latency/throughput benchmarks; baseline/post-fix runtime performance measurements remain a separate evidence gap.
- Issue [#110](https://github.com/marcosbrandi/Rockpedia/issues/110) is closed. Its closeout does not complete the broader RP-001 domain/CRUD audit; RP-001 remains in progress. No functional roadmap percentage change is claimed.

### Dashboard SSE — navigation lifecycle regression coverage (2026-12-26)

**Status: Integrated and post-merge validated on `master`.**

- PR [#142](https://github.com/marcosbrandi/Rockpedia/pull/142) added a browser smoke regression for Dashboard → Artists → Dashboard navigation, verifying disposal of the first page-owned SSE stream and establishment of a fresh dashboard stream after returning.
- Test-only change; no production behavior changed.
- PR-head CI [#51945003488](https://github.com/marcosbrandi/Rockpedia/actions/runs/51945003488) passed `dotnet-build`, `dotnet-test` and `docker-build`, including the browser navigation/SSE smoke step.
- Squash merge commit: `a8cf478378ca88bc58e966d7febb224dd03b96e4`.
- Exact-SHA post-merge validation [#51948262330](https://github.com/marcosbrandi/Rockpedia/actions/runs/51948262330) passed all three jobs.
- Governed automated branch cleanup [#51948829511](https://github.com/marcosbrandi/Rockpedia/actions/runs/51948829511) succeeded; the source branch was confirmed absent.
- This closes the navigation/disposal scenario added by PR #142, not every possible lifecycle race. No functional roadmap percentage change.

### Dashboard SSE — lifecycle race regression coverage (2026-12-26)

**Status: Integrated and post-merge validated on `master`.**

- PR [#140](https://github.com/marcosbrandi/Rockpedia/pull/140) added deterministic browser lifecycle tests for restart during stop, disposal while an SSE read is pending (rejecting a concurrent restart), and stop during disposal (without opening another stream).
- The PR changed only `tests/Rockpedia.Browser.Tests/DashboardLiveUpdatesLifecycleTests.cs`; no production behavior changed.
- PR-head CI [#51937389722](https://github.com/marcosbrandi/Rockpedia/actions/runs/51937389722) passed all three jobs (`dotnet-build`, `dotnet-test`, `docker-build`).
- Squash merge commit: `f709dd49693fcc42750a48dbb7070b624e53561e`.
- Exact-SHA post-merge validation [#51939085139](https://github.com/marcosbrandi/Rockpedia/actions/runs/51939085139) passed all three jobs. Docker validation included direct SSE handshake, Nginx flush, invalidations across two API replicas, concurrent-connection resource sampling and browser reconnection.
- Automated branch cleanup [#51939713542](https://github.com/marcosbrandi/Rockpedia/actions/runs/51939713542) succeeded; the source branch `test/dashboard-sse-lifecycle-races` was confirmed absent from the repository branch list.
- Broader lifecycle/navigation/disposal race coverage remains open. No functional roadmap percentage change: this is regression-test coverage, not new product scope.

### Dashboard live-update SSE — operational maintenance, SignalR retirement and soak validation (2026-12-25)

**Status: Integrated and post-merge validated on `master`.**

- PR [#134](https://github.com/marcosbrandi/Rockpedia/pull/134) integrated the SSE prototype as `b89cc2a5ff048cd8147f91a303212bd1197f61c4`; post-merge CI [#51804812850](https://github.com/marcosbrandi/Rockpedia/actions/runs/51804812850) and cleanup [#51805401888](https://github.com/marcosbrandi/Rockpedia/actions/runs/51805401888) succeeded.
- PR [#138](https://github.com/marcosbrandi/Rockpedia/pull/138) integrated bounded PostgreSQL outbox retention, per-replica listener health and removal of SignalR from the dashboard path. Merge commit: `1b6842dbc6c4f88f820c561649dc6277f981f7f6`; post-merge CI [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) and automated cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded.
- PR [#137](https://github.com/marcosbrandi/Rockpedia/pull/137) integrated the repeatable 30-minute SSE soak workflow. Merge commit: `588dbf382841e3e9fdaae6f9aaf1c3dd8daf8ddd`; post-merge CI [#51857809620](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857809620) and automated cleanup [#51858442486](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858442486) succeeded.
- The soak run [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) held 128 SSE streams across two API replicas for 30 minutes; all 30 notification rounds reached every client, heartbeats were delivered and no stream errors were reported.
- External monitoring integration and broader navigation/disposal race coverage beyond the scenarios covered by PR #140 remain production-readiness follow-ups. Provider-specific validation remains deferred by owner decision. No functional roadmap percentage change.

### Branch cleanup workflow + new logo (2026-12-23)

**Status: Merged in master — PRs #106, #116, #118, #119, #120.**

- Retroactive cleanup of merged source branches (PR #106), corrected twice after live runs preserved the backlog: a branch is deleted when its tip equals the merged PR head or is contained in master, it has no open PR, and the latest master validation run succeeded (PRs #118, #120). Branch count dropped from 55 to 20; the remaining branches have no merged PR or carry unintegrated work.
- New main logo `assets/Rockpedia-logo2.png` in README and web app (`wwwroot/logo.png`, previously missing — broken app-bar logo), alternate variant in `assets/Rockpedia-logo.png` (PR #116).
- README reconciled with this roadmap and current decisions (PR #119); percentages unchanged.

### Exact merge-SHA validation for branch cleanup — completed (2026-12-23)

**Status: Merged and validated — [PR #125](https://github.com/marcosbrandi/Rockpedia/pull/125).**

- Replaced the generic latest-successful-`master` validation gate with exact merge-SHA validation for each cleanup candidate.
- Automatic cleanup is scoped to the merged PR whose `merge_commit_sha` matches the successful validation run's `head_sha`; the manual retroactive sweep independently verifies a successful `Validate Rockpedia development scaffold` push run for each candidate's exact merge SHA.
- Deletion additionally requires a same-repository PR merged into `master`, no open PR on the source branch, an unprotected source branch, and a current source ref equal to the PR's recorded head SHA. Missing metadata, failed/missing validation, open PRs, or advanced branches are preserved.
- Squash merge commit: `1fa0af094d1501d4eee7fb09d80bac5190c88892`.
- Exact-SHA post-merge validation: [workflow run #51444478909](https://github.com/marcosbrandi/Rockpedia/actions/runs/51444478909) succeeded on the merge commit above.
- Automated cleanup: [workflow run #51444917567](https://github.com/marcosbrandi/Rockpedia/actions/runs/51444917567) succeeded; the `Delete validated merged source branches` job succeeded and a subsequent branch lookup confirmed `fix/exact-merge-sha-branch-cleanup-2026-12-23` is absent.
- No branch was manually deleted. Product scope and phase/global percentages are unchanged. This is workflow/governance delivery, not product functionality or runtime validation.

### RP-001.7 / #81 / #83 closeouts (2026-12-22)

**Status: Merged in master — PRs #96, #97 and decision records; issues #80, #81, #83 closed.**

- PostgreSQL-backed integration coverage for Role/Genre aliases and TitleSong constraints/restoration (PRs #96, #97).
- Issue #81 lifecycle/aliases complete; issue #83 Artist Type decided as code-defined enum (`Band`, `SoloArtist`, `Project`), documentation-only, no persisted property yet.
- RP-001 remains open. Issue #82 tracks tracklist performance, measurement-first. Issue #110 (eliminate collection-shaped N+1 loading) is closed; this does not establish completion of the broader audit or runtime performance measurements. The PR statuses in this dated closeout are historical; #111 has since merged, while #112 is outside the batching PR set.


### RP-001.6 — Issue #79: reusable catalog pagination

**Status: Merged in master — PR #94; issue #79 closed.**

- Added reusable `CatalogPagination` and enabled navigation on Artists, Persons, Titles, Songs and Releases.
- Search starts again at page 1; applied search and genre filters remain stable while navigating; total count comes from the paged API response.
- PR exact-head CI run [50792405312](https://github.com/marcosbrandi/Rockpedia/actions/runs/50792405312) passed. Squash merge `358350c5a825ac493a102fd290c1d80ff7ff6b11`.
- Post-merge master CI run [50793160964](https://github.com/marcosbrandi/Rockpedia/actions/runs/50793160964) is pending. Browser/runtime validation remains pending; RP-001 remains open and phase/global estimates unchanged.

### RP-001.5 — Issue #78: Line-up and member periods

**Status: Merged in master — PR #92; issue #78 closed.**

- Administrative editing of Line-up and member periods delivered, with interval validation and no automatic template propagation.
- PR CI passed; squash merge `086bebfdd7d6bfdddeea452854f5b3df647528f`. Post-merge master CI [50777471522](https://github.com/marcosbrandi/Rockpedia/actions/runs/50777471522) succeeded.
- RP-001 audit remains open; phase and global estimates unchanged. Runtime validation remains pending.

### RP-001.4 — Issue #77: bibliographic references for catalog entities

**Status: Merged in master — PR #90; issue #77 closed.**

- Adds the reusable `CatalogReference` resource linking a bibliographic `Source` to exactly one root catalog entity: Artist, Person, Title or Song. Persistence uses four nullable typed foreign keys with a database check constraint enforcing exactly one target; no persisted polymorphic `EntityType + EntityId` pair.
- Adds optional Note and Locator, soft deletion, optimistic concurrency (`xmin`), administrative CRUD/auditing and reusable MudBlazor References sections on the four entity detail pages.
- Keeps general bibliographic references distinct from `Evidence`, which continues to describe provenance for a specific catalog fact or relationship. References remain optional and do not block catalog CRUD or publication.
- Adds the `CatalogReferences` migration and application/API/infrastructure coverage for all four target types, authorization and visibility, active-link uniqueness, soft delete/reuse behavior, database constraints and audit records.
- PR CI run [50687902813](https://github.com/marcosbrandi/Rockpedia/actions/runs/50687902813): `dotnet-test`, `dotnet-build` and `docker-build` passed. The test suite reported 286 passed, zero failed and zero skipped, including PostgreSQL-backed integration tests.
- Squash-merged to master as `b7a281acc7a9d47e21335a6a32c427dcda8c85f0`; issue #77 closed.
- Post-merge master CI run [50688320835](https://github.com/marcosbrandi/Rockpedia/actions/runs/50688320835): `dotnet-test`, `dotnet-build` and `docker-build` all passed.

Delivery is incorporated in master and post-merge master CI is green. Phase percentages remain unchanged.

### RP-001.3 — Issue #76: administrative recovery and Evidence editing

**Status: Merged in master — PR #88; issue #76 closed.**

- Adds explicit Admin-only `includeDeleted` filters for Genre, Role, TitleType, PersonActivityType, ReleaseFormat, Source and Evidence, including Genre/Role aliases. Default listings continue to hide soft-deleted records.
- Adds deleted-record visibility and restore controls to the corresponding MudBlazor administration editors.
- Exposes Evidence Note/Locator editing and restoration from the Evidence section.
- Validates restore conflicts for canonical names, aliases and catalog codes; Evidence restoration requires its Source and target fact to be live.
- PR CI run [50677809561](https://github.com/marcosbrandi/Rockpedia/actions/runs/50677809561): `dotnet-test`, `dotnet-build` and `docker-build` passed on head `5fcb1732e4a0bb7260ec86500903617a2937dce1`.
- Squash-merged to master as `257d6e2d8c102ef37f55ca54692849f8e3f830a0`; issue #76 closed automatically.
- Post-merge master CI run [50678145310](https://github.com/marcosbrandi/Rockpedia/actions/runs/50678145310): `dotnet-test`, `dotnet-build` and `docker-build` all passed.
- Application, API and infrastructure tests cover deleted-record visibility, authorization boundaries, restore conflicts and Evidence lifecycle. No migration was required.

Delivery is incorporated in master and post-merge master CI is green. Phase percentages remain unchanged.

## 1. Executive summary

Progress percentages are **withheld pending reconciliation**. The legacy estimates do not have an atomic, objectively verifiable active-criteria denominator and were not calculated using the adopted equal-weight method. Each active criterion must be mapped to current implementation and exact-SHA validation evidence before phase and overall percentages can be restored.

The current execution item is the repository documentation and governance remediation tracked by [Issue #149](https://github.com/marcosbrandi/Rockpedia/issues/149). This corrective work does not supersede or reorder the product roadmap.

## 2. Product phases — detailed progress

### Phase 0 — Technical foundation and architecture
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered on master**
- .NET 11 / C# 15, Clean Architecture and Vertical Slices.
- Modular solution with Domain, Application, Infrastructure, API, Contracts/UI and AppHost.
- PostgreSQL + EF Core and migrations.
- Blazor WebAssembly + MudBlazor.
- Dockerfiles for API and Web; Aspire AppHost for development orchestration.
- GitHub Actions for build, tests and Docker build.
- Change-audit and optimistic-concurrency patterns in relevant operations.
- UI standards and visual references documented (PRs #67–#69).
- Codespaces configuration approved/merged as a workspace option, without claiming that runtime has been validated.

**Pending**
- Execute and record the first complete Aspire cycle: healthy PostgreSQL, API, Web, same-origin proxy, browser and persistence after restart.
- Confirm the final PostgreSQL composition and isolated users in accordance with the shared architecture.
- Resolve operational integration points with external services in the security/operations phase.

**100% criterion:** local runtime validated with evidence, persistence and main workflows tested; CI successfully building images is not sufficient.

### Phase 1 — Main catalog and administrative CRUD
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered on master**
- Entities and persistence for Artist, Person, Title, Song, TitleSong, TitleType, Release, ReleaseFormat/Medium, Recording/RecordingVersion and credit/membership/Line-up structures.
- Administrative CRUD and MudBlazor pages/editors for Artist, Person, Title, Song, Release, Recording, Title Types, Release Formats and Sources.
- Publication states and administrative access to Draft/Archived records.
- Person credits on Title and Song, with explicit roles.
- Artist membership and Line-ups, with dates and roles.
- Optional explicit association of a Title with a single Line-up, with compatible-Artist validation.
- Record merging with preview/redirect and reference preservation.
- Domain rules, auditing and integration tests in relevant slices.
- Implementation history includes PRs #10–#18, #20–#21, #25, #45 and #48.

**Verified outstanding RP-001 closure criteria**

The following are concrete gaps confirmed by the focused static reconciliation at `master` `256812754aebb7d72cd7351dd43ef6ee85a4172f`. The comparison to current `master` `5f59b46974cbe1455c7ad44d8cb4298558aadf03` shows only documentation/workflow changes after that audit baseline; no application source changed. See [the full reconciliation and evidence](architecture/catalog-closure-audit-reconciliation.md).

| Criterion | Status | Verifiable closure condition |
|---|---|---|
| RP-001.01 — Artist.Type | Pending — owner approval gate | Confirm the implementation slice and backfill/default policy; then persist the approved `Band`, `SoloArtist`, `Project` values, expose them in contracts/API/editor, and cover existing-row behavior with tests. Never infer type from names or line-ups. |
| RP-001.02 — Artist alias recovery | Pending | Admin can list and restore soft-deleted Artist aliases through an include-deleted read path; public reads continue excluding deleted aliases. |
| RP-001.03 — Person alias recovery | Pending | Admin can list and restore soft-deleted Person aliases through an include-deleted read path; public reads continue excluding deleted aliases. |
| RP-001.04 — Person activity-period editing | Partial | Complete the editor's selection/edit/save flow for dates, activity type, ongoing state and note, using the existing Application/API update path; add focused coverage. |
| RP-001.05 — Artist LineUp member reads | Pending | Replace per-LineUp member requests in Artist detail/editor with a bounded batch/aggregate read; assert request count does not grow with LineUp count. |
| RP-001.06 — Release track reads | Pending | Replace per-ReleaseMedium Track requests in Release detail/editor with a bounded batch/aggregate read; assert request count does not grow with medium count. |
| RP-001.07 — Recording version reads | Pending | Batch RecordingVersion reads in ReleasesEditor; assert request count does not grow with Recording count. |
| RP-001.08 — Artist admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Artist, not only the first 50. |
| RP-001.09 — Person admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Person, not only the first 50. |
| RP-001.10 — Title admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Title, not only the first 50. |
| RP-001.11 — Song admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Song, not only the first 50. |
| RP-001.12 — Release admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Release, not only the first 50. |
| RP-001.13 — Person-credit relational tests | Pending | Add PostgreSQL-backed tests for the remaining Person-credit constraints/transactions not proven by the current EF Core InMemory tests. |
| RP-001.14 — Release/Recording relational tests | Pending | Add PostgreSQL-backed tests for the remaining Release/Recording constraints/transactions not proven by the current EF Core InMemory tests. |

This is the verified open-gap set, **not yet the complete Phase 1 denominator**. The delivered catalog scope above must also be decomposed into atomic Completed criteria with implementation and exact-SHA validation evidence before Phase 1 progress can be calculated. Geographic normalization remains RP-002; the Evidence target/aspect scope decision remains in the Sources/Evidence workstream. Do not duplicate either in RP-001.

**Phase 1 closure condition:** every approved entity, relationship and invariant has an atomic acceptance criterion; all criteria are Completed with integrated implementation and required tests, and the administrative workflows can reach and maintain all applicable records.

### Phase 2 — Sources, evidence and reference data
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered on master**
- Source and Evidence entities, persistence, migration, endpoints and administrative screens.
- Optional references and evidence associated with catalog facts, with reference/evidence sections in the UI.
- Provenance model and criteria documented; manual maintenance is not blocked by missing evidence.
- PR #22 implemented Sources/Evidence.

**Pending**
- Resolve the owner scope decision for Evidence targets/aspects before changing the schema. The current targets are LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod. Decide explicitly whether V1 also requires LineUp existence/dates or direct Artist/Person/Title/Song identity and biographical assertions. General CatalogReference bibliography does not prove an individual fact.
- Review whether current Evidence links cover all approved facts/relationships that require traceability.
- Improve/confirm the Evidence browsing and editing experience for credits, membership and dates.
- Create/normalize Country, Region and City according to the domain decision, especially for birth/death and origin, including migration, API, UI and reference data.
- Define geographic-catalog import/maintenance and the policy for aliases/historical names. Geographic normalization remains RP-002.

**100% criterion:** validated provenance coverage and normalized geographic data in applicable entities.

### Phase 3 — Images and media
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered on master**
- CatalogImage entity, local disk storage keyed by entity identity, metadata and endpoints.
- Primary image for Artist, Person and Title.
- Multi-image gallery, ordering and captions.
- MudBlazor display and editing components.
- Storage/handler validations and tests.
- PRs #24 and #30.

**Pending**
- Validate actual upload/download runtime and persistence in the Aspire environment.
- Confirm backup, retention and operational policy for storage in HML/PRD.
- Confirm the final workflow for images suggested by ingestion/agents and administrative approval, without confusing it with the manual CRUD already delivered.

**100% criterion:** upload, read, ordering, replacement and persistence validated at runtime; operational policy documented.

### Phase 4 — Query, search and navigation
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered on master**
- Lists and details for core entities, with filters and pagination according to each slice.
- Server-side global search for Artist, Person, Title and Song, including aliases and visibility rules — PR #53.
- Artist Discography and Songbook — PR #39.
- Person Discography and Songbook — PR #45.
- Line-up Discography and Songbook — PR #48.
- Independent server-side pagination for the queries above.
- Multi-genre filters on Dashboard and rankings — PR #56.
- Rules for canonical Song, deduplication, explicit credits and context of appearances in Titles.

**Pending**
- Audit consistency among filters, pagination, sorting and navigation links across all screens.
- UX review and visual/runtime validation; CI does not replace browser testing.
- Fix only gaps confirmed by the audit.

**100% criterion:** search and navigation workflows validated in the browser, with acceptance criteria and regression coverage.

### Phase 5 — Collection, ratings and user participation
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered on master**
- Title and Song ratings as independent identities, integer score 1–5.
- Personal Title collection, with a browsing/maintenance page.
- Community comments and interaction components in the product foundation.
- Top 10 for Artist/Title/Song, averages and vote counts.
- Administrative configuration of voting thresholds and ranking preview.
- PRs #19 and #62; ranking and filter capabilities complemented by #56.

**Pending**
- Validate the complete experience with real identity, because Auth-Gateway and per-user authorization are not yet integrated.
- Audit private collection notes and user-ownership rules.
- Validate that User can only modify their own data and never the shared catalog.
- Comments/reports and moderation have additional work in PR #65, but that PR is parked and is not part of master.

**100% criterion:** personal workflows validated with real identity/roles, per-user isolation and tested authorization rules.

### Phase 6 — Dashboard and statistics

**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Integrated on master**
- Dashboard aggregate queries and rankings — PR #23.
- Multi-genre filters and OR/AND/include-subgenres options — PR #56.
- Configurable ranking thresholds and preview — PR #62.
- Dashboard live updates use the accepted SSE-only architecture. The browser receives timestamp-only invalidations through `GET /api/events/dashboard` and refetches authoritative aggregates through HTTP.
- The SSE implementation includes bounded/coalescing subscriber queues, heartbeats, PostgreSQL transactional outbox, per-replica `LISTEN/NOTIFY` fan-out, listener health, Nginx buffering control and Blazor .NET streaming/reconnection.
- SignalR was retired and its hub, API registration/mapping, Web client package and SignalR-specific test were removed by PR [#138](https://github.com/marcosbrandi/Rockpedia/pull/138). Exact-SHA post-merge validation [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) passed; governed branch cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded.
- The 30-minute SSE soak [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) sustained 128 streams across two API replicas and delivered all 30 notification rounds to every client.
- Browser lifecycle regression coverage was integrated by PRs [#140](https://github.com/marcosbrandi/Rockpedia/pull/140) and [#142](https://github.com/marcosbrandi/Rockpedia/pull/142), with exact-SHA post-merge validation runs [#51939085139](https://github.com/marcosbrandi/Rockpedia/actions/runs/51939085139) and [#51948262330](https://github.com/marcosbrandi/Rockpedia/actions/runs/51948262330).

**Remaining**
- Integrate external monitoring for SSE listener/stream health.
- Extend lifecycle, navigation and disposal race coverage beyond the scenarios already tested.
- Complete browser/runtime validation for the remaining dashboard workflows and real catalog data.
- Additional visual redesign, dashboard component and profile work from Issue #66 remains deferred by the project owner's decision; it is not represented as active delivery.

**Architecture constraint:** SSE is the exclusive approved server-to-browser live-update transport. SignalR is rejected and must not be reintroduced as a fallback, optional adapter or rollback path. See [ADR-006](decisions/ADR-006-live-ui-updates-sse.md).

**Important:** the Dashboard's functional foundation is integrated on master. It is incorrect to describe the Dashboard as not yet existing.

### Phase 7 — Intelligent ingestion and agents
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered on master**
- Agent definitions versioned in Markdown in the repository.
- Administrative Agents screen.
- Research files for Artist, Person, Song and Title.
- Initial ingestion button/workflow with return for review.
- Source/Evidence structure that can support proposal provenance.
- PRs #27 and #28.

**Pending**
- Complete the auditable workflow: criteria → research → identity/duplicate resolution → validation → proposal → approval → transactional promotion.
- Ensure evidence per assertion, explicit conflicts, idempotency and concurrency handling.
- Integrate and validate actual execution through AI-Gateway.
- Expand Artist/Person ingestion and then Titles/Songs/credits according to specific criteria.
- Ensure agents never write directly to the catalog without administrative approval.

**Dependency:** advanced implementation should only proceed after conventional CRUD and domain closure, as recorded in the decision. The existence of the screen and button does not mean the RockCatalog-inspired workflow is complete.

### Phase 8 — External integrations
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Auth-Gateway**
- Architectural decision and integration contract documented.
- Runtime integration, token/issuer/subject validation, local mapping and Admin/User/Visitor roles are still pending.

**MusicHub**
- Independent project and approved scope: deterministic provider discovery and external links per Song.
- Rockpedia retains the canonical catalog and displays provider icons/links.
- Consumer contract, external ID association and UI in Rockpedia are still pending.
- Do not include playlists, user OAuth, personal libraries or playback in MusicHub scope.

**AI-Gateway**
- Independent service providing AI capabilities to Rockpedia-specific agents.
- Runtime integration and orchestration still need to be completed.

**Sentinel**
- Future direction documented: monitoring of Title and Release.
- Contract, synchronization, webhooks, UI and integration have not yet been implemented.

### Phase 9 — Security, runtime and production
**Progress: not yet calculated under the adopted acceptance-criteria method.**

**Delivered**
- CI for build, tests and Docker image construction.
- Health endpoints and Docker/Aspire scaffold.
- Change auditing and access logs/administrative screens.
- Documented policy not to use the Development scaffold as production configuration.

**Pending**
- Auth-Gateway integration and real authorization by roles/ownership.
- Complete runtime validated in a local environment.
- Secrets management, durable/shared Data Protection key ring where applicable.
- Joint definition of HML/PRD, domain, TLS, proxy, registry, CI/CD and observability.
- Backup strategy, controlled migrations and recovery.
- E2E/browser tests and operational security review.
- No production deployment is assumed or authorized.

## 3. Prioritized activity backlog

| Order | ID | Activity | Phase | Status | Effort estimate |
|---:|---|---|---:|---|---|
| 1 | RP-001 | Domain/CRUD closure audit: entity × fields × relationships × rules × API × UI × tests matrix | 1 | In progress | Medium |
| 2 | RP-002 | Country/Region/City geographic normalization for Artist/Person and biographical data | 2 | Pending | Medium |
| 3 | RP-003 | Close Sources/Evidence gaps and links to facts/relationships | 2 | Partial | Medium |
| 4 | RP-004 | Runtime validation of images/gallery and storage policy | 3 | Partial | Small/medium |
| 5 | RP-005 | Browser audit of search, filters, details, Discography and Songbook | 4 | Partial | Medium |
| 6 | RP-006 | Collection audit and personal-data isolation | 5 | Partial | Medium |
| 7 | RP-007 | Rockpedia–MusicHub contract: external IDs, lookup and provider links | 8 | Queued | Medium |
| 8 | RP-008 | Complete ingestion workflow and AI-Gateway integration | 7 | Partial / conditional | Large |
| 9 | RP-009 | Auth-Gateway integration and real authorization | 9 | Pending | Large |
| 10 | RP-010 | Integrated runtime and HML/PRD preparation with shared architecture | 9 | Pending | Large |
| 11 | RP-011 | Future Sentinel integration for Title/Release | 8 | Planned | Large |
| 12 | RP-012 | Dashboard visual redesign — Issue #66 | 6 | Deferred | Medium |

The order above is the current proposal. You may reorder by ID, move activities to another phase or add new deliverables.

**RP-001 current-state checkpoint (2026-12-28).** The focused static reconciliation is documented in [catalog-closure-audit-reconciliation.md](architecture/catalog-closure-audit-reconciliation.md). PR [#145](https://github.com/marcosbrandi/Rockpedia/pull/145) merged at `fae1d9324964ae61eaec9c09d0529f8ae2dc65ea`. Exact PR-head validation [run #979](https://github.com/marcosbrandi/Rockpedia/actions/runs/52167211455) passed all eight jobs; exact-SHA post-merge validation [run #980](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024) passed all eight jobs; automated cleanup [run #37](https://github.com/marcosbrandi/Rockpedia/actions/runs/52169061480) succeeded and the source branch was confirmed absent. The audit was static: it changed no application code, schema or migration and did not perform browser/runtime validation. No functional progress percentage changed.

The audit baseline was `master` at `256812754aebb7d72cd7351dd43ef6ee85a4172f`. Current `master` is `db7ed044efba7d173350cd7e86a31d024d865345`; the four intervening commits changed documentation, project memory and GitHub Actions workflows only, with no application-code changes. The findings therefore remain applicable to the current application code.

The RP-001 implementation queue is decomposed into criteria RP-001.01–RP-001.14 in Phase 1 above. Execute in dependency order: first resolve the owner approval gate for Artist.Type; then alias recovery and Person activity editing; then the three bounded-read fixes; then the five administrative reachability fixes; finally the two PostgreSQL relational-test gaps. Each completed criterion requires its own integrated code/test evidence and exact-SHA validation. The Evidence target/aspect decision is tracked under Phase 2, not RP-001.

RP-001 remains **In progress**. PR #145 reconciled the static audit; it did not authorize any implementation work above. RP-002 remains behind RP-001 in the project queue.

## 4. Parked or deferred work — excluded from the active backlog

| Item | Status | Notes |
|---|---|---|
| PR #65 — comments and reports | **Parked / Draft / not merged** | Implementation and CI exist on the PR branch, but they do not count as delivered on master. Do not resume without explicit reprioritization. |
| Issue #71 — moderation completion | **Backlog / no active work** | Related to PR #65. Preserve the pending work; do not move it into the main queue. |
| Issue #66 — Dashboard redesign | **Deferred** | The functional Dashboard already exists; only the additional visual evolution is deferred. |
| Codespaces runtime | **Deferred for targeted validation** | Configuration/documentation exists; do not claim that the environment was successfully executed. |

## 5. Relevant deliveries already merged into master

| PR | Delivery | Status |
|---:|---|---|
| #10–#14 | Domain, persistence, use cases and initial catalog API | Merged |
| #15–#18 | Person/credits, genres, releases/recordings and CRUD UI | Merged |
| #19 | Ratings, personal collection and comments — initial foundation | Merged |
| #20–#22 | Administrative reads, descriptive fields and Sources/Evidence | Merged |
| #23 | Dashboard with server-side aggregations | Merged |
| #24–#26 | Images, record merging, auditing and access logs | Merged |
| #27–#28 | Agent definitions and initial ingestion with review | Merged |
| #29–#30 | Live Dashboard and image gallery | Merged |
| #39, #45, #48 | Artist, Person and Line-up Discography/Songbook | Merged |
| #53 | Global catalog search | Merged |
| #56 | Dashboard multi-genre filters | Merged |
| #62 | Song ratings and ranking settings | Merged |
| #64 | Codespaces configuration | Merged |
| #67–#69 | MudBlazor UI standards and references | Merged |
| #84, #86, #88, #90, #92, #94 | RP-001 deliveries: solo Artist, Release/Track, recovery/Evidence, references, Line-up periods, pagination | Merged |
| #96–#97 | PostgreSQL integration coverage (issue #80) | Merged |
| #106, #118, #120 | Merged-branch cleanup workflow and corrections | Merged |
| #125 | Exact merge-SHA validation and workflow-driven branch cleanup | Merged |
| #116 | New main logo (Rockpedia-logo2) in README and web app | Merged |
| #119 | README reconciliation with roadmap/decisions | Merged |

Documentation PRs must not be confused with new product features. PR #65 remains Draft and is not included in the merged-deliveries table.

## 6. Measurement and governance rules

1. A percentage only increases when a verifiable deliverable is completed; documentation or build CI alone does not close functionality.
2. Functionality in an open/Draft PR does not count as completed on master.
3. Each activity must have acceptance criteria and evidence: merge, tests, CI on the exact SHA and, where applicable, runtime/browser validation.
4. **A green build does not mean runtime has been validated.** Local runtime does not mean production readiness.
5. One main activity at a time; do not open parallel workstreams without need.
6. Do not resume PR #65 or Issue #71 without explicit reprioritization.
7. Do not execute the Dashboard redesign (#66) while it remains deferred.
8. This roadmap does not authorize any merge, deployment, production migration or change in Auth-Gateway, AI-Gateway, MusicHub or Sentinel.
9. When an activity is completed or reordered, update this Issue before starting the next one.

## 7. How to change the backlog

Give instructions in natural language:
- “Move RP-007 to the first position.”
- “I want to complete geography before closing the catalog.”
- “Defer the Sentinel integration.”
- “Increase the priority of intelligent ingestion.”
- “Split RP-001 into smaller steps.”

The board will be updated and will become the reference for the next steps.

## 8. References

- Repository: https://github.com/marcosbrandi/Rockpedia
- Project memory: `PROJECT_MEMORY.md`
- Truth Document: `docs/architecture/domain-closure-proposal.md`
- Architecture: `docs/architecture/target-architecture.md`
- Ingestion: `docs/architecture/intelligent-catalog-ingestion.md`
- Sources and evidence: `docs/architecture/source-evidence-model.md`
- RP-001 current-state reconciliation: `docs/architecture/catalog-closure-audit-reconciliation.md`
- Local development: `docs/development/docker-aspire.md`
- PR #65: https://github.com/marcosbrandi/Rockpedia/pull/65
- Issue #66: https://github.com/marcosbrandi/Rockpedia/issues/66
- Issue #71: https://github.com/marcosbrandi/Rockpedia/issues/71

---

## Update history

- 2026-12-26: Recorded PR #140 lifecycle race tests, merge commit `f709dd49693fcc42750a48dbb7070b624e53561e`, exact-SHA post-merge CI run #51939085139 (3/3 jobs), and automated source-branch cleanup run #51939713542; percentages unchanged.
- 2026-12-23: Aligned with codebase/README at master `1fa0af094d1501d4eee7fb09d80bac5190c88892`: branch-cleanup workflow, new logo, RP-001.7/#81/#83 closeouts, open PRs #111/#112 and issues #82/#110 recorded; percentages unchanged (same basis as README table).
- 2026-12-23: Closed out PR #125 with exact merge-SHA post-merge validation run #51444478909 and automated cleanup run #51444917567; confirmed the source branch absent. No manual deletion, product-scope change, runtime validation or percentage recalibration.
- 2026-12-19: Initial version consolidated from Issue #72. Proposed next activity: RP-001. Percentages are initial estimates and should be recalibrated using acceptance criteria and evidence.
- 2026-12-20: RP-001 started; preliminary matrix in [catalog-closure-audit.md](architecture/catalog-closure-audit.md). Partial static audit, with no runtime validation; remaining checks pending.
- 2026-12-20: RP-001, additional static pass: a gap was identified in the atomic creation flow for a solo Artist + Person; Artist pagination and the absence of an Artist type were under review. Recording invariants were partially verified in code. Audit remains in progress; no percentage changes.

### RP-001 — relationship audit update

Additional static review recorded in the [catalog audit](architecture/catalog-closure-audit.md). The optional Title–LineUp association with Artist validation, and TitleSong operations for position, soft deletion and restoration, were confirmed. EF indexes, tests and editors still need verification, along with the current decision on Song attribution. No tests were run; percentages remain unchanged until the audit is closed. RP-001 remains in progress.

### RP-001 — persistence and attribution

The audit confirmed partial unique indexes for TitleSong, members, roles and credits, as well as position constraints. A Song without its own Artist is consistent with the current canonical-composition model. Editors, test coverage and restoration-conflict handling still need verification. See the [audit](architecture/catalog-closure-audit.md). No tests were run; percentages remain unchanged.

### RP-001 — pass 6 (2026-12-20)

The tracklist audit confirmed the editing controls and partial unique indexes in PostgreSQL. However, the located test coverage is insufficient to prove duplicate, position-collision, soft-delete and restoration cases: the workflow test uses EF Core InMemory, which does not execute relational constraints, and the metadata test only inspects the model. SQLSTATE 23505 handling exists in the UnitOfWork, but no PostgreSQL test evidence was found for it. Record relational test coverage as an RP-001 gap; do not change percentages or start RP-002.

### RP-001 — pass 7 (2026-12-20)

The Artist editor covers Line-up, member and multiple-role maintenance; Person DefaultRoles also has a dedicated UI and test, correctly preserving its suggestion-only nature. Controls were observed for creating/renaming/disambiguating a Line-up and adding/deleting/restoring a member, but no visible controls were found for editing existing periods. This is a UI gap to confirm against other workflows. The credits test covers duplicate membership, incompatible roles, Title/Song credits and auditing, but uses InMemory and does not validate PostgreSQL constraints. The decision record requires atomic Person + solo Artist creation, which is absent from the examined CRUD flow. “Artist type” remains unresolved: the record describes band/solo/project as identities but does not clearly settle a persisted Type field; no change will be inferred.

### RP-001 — pass 8 (2026-12-20)

The Person editor covers biographical fields, aliases, association with an existing Artist, activity periods and multiple DefaultRoles. The checkbox for atomic Person + solo Artist creation required by the approved decision is still missing. Location normalization remains in RP-002. The pagination finding was expanded: the Artists, Persons, Titles, Songs and Releases pages/editors always query page=1&pageSize=50, with no page navigation in the examined files. Treat this as a reusable, cross-cutting UX correction and confirm it in the browser. RP-001 remains open with no percentage changes.

### RP-001 — pass 9 (2026-12-20)

Static review of Release/Recording confirmed alignment with the approved model and good rule coverage in the workflow test, but that test uses EF Core InMemory and does not prove PostgreSQL constraints or restoration scenarios. Two UI defects were identified in ReleasesEditor: the date may fail to populate when selecting a Release (component reference used before rendering), and the Song is not preselected when editing a Track, forcing manual reloading of versions. Both were recorded as candidate fixes, with no code changes yet. RP-001 remains open.

### RP-001 — pass 10 (2026-12-20)

The Title and Song editors were reviewed: CRUD, lifecycle/merge, credits, genres, image and tracklist are covered; Title respects the association with exactly one Artist and waits for rendering to populate the date. No new domain divergence was found. An N+1 issue was recorded in the Title editor when loading each tracklist Song name through sequential calls; this is an efficiency improvement, not a functional blocker. Pagination gaps, PostgreSQL/restore tests and ReleasesEditor bugs remain. Endpoints/contracts and cross-cutting areas still need consolidation before RP-001 can close.

### RP-001 — pass 11 (2026-12-20)

The Source/Evidence review found an existing implementation (entities/migration/API/UI) with typed foreign keys for five facts, but `source-evidence-model.md` is outdated. Admin visibility failures were identified: SourcesEditor and EvidenceSection do not send `includeUnpublished=true`, so in Development they read as Visitor and hide inactive sources/evidence linked to unpublished facts. The Evidence UI does not allow editing Note/Locator or restoring links. General bibliography for Artist, Person, Title and Song is also missing; Evidence for an assertion does not replace a general entity reference. Record documentation reconciliation and gaps in the RP-001 queue.

### RP-001 — pass 12 (2026-12-20)

Images: multiple upload, metadata, ordering, primary selection and soft delete are implemented. A consistent visibility gap was identified: PrimaryImage, PrimaryImageEditor and ImageGallery do not send `includeUnpublished=true` in metadata/gallery queries, although content URLs do; Admin cannot view images of Draft/Archived entities in Development. RecordHistory and explorer/access-log endpoints are Development-only/Admin; no permission issue was identified in this review. Audit and roadmap updated; RP-001 remains open.

### RP-001 — pass 13 (2026-12-20)

Auxiliary catalog audit: Genres, Roles, TitleTypes and PersonActivityTypes have soft-delete/restore operations in the editor, but their stores always exclude `IsDeleted` from listings, including for Admin. Therefore, the Restore button exists, but the deleted record cannot be found in the UI. Record a cross-cutting fix: create an administrative deleted-record view or recovery endpoint, while keeping deleted records hidden from the public. ReleaseFormats has an equivalent CRUD editor, but store behavior still needs confirmation. No tests executed, no code changes and no percentage changes. See the [RP-001 audit](architecture/catalog-closure-audit.md).

### RP-001 — pass 14 (2026-12-20)

Final confirmation for the auxiliary catalog: ReleaseFormat also filters `IsDeleted` from its administrative listing. The recovery gap applies to all five catalogs: Genre, Role, TitleType, PersonActivityType and ReleaseFormat. `CatalogApiClient` already injects `includeUnpublished=true` for Admin, so the lack of an explicit parameter in editors must not be classified as a defect; the problem is that the stores never include soft-deleted rows. Genre/Role aliases have the same recovery limitation. Propose a cross-cutting administrative query/recovery solution and regression tests. No code changes, tests or percentage changes. See the [RP-001 audit](architecture/catalog-closure-audit.md).

### RP-001 — pass 15 (2026-12-20)

Visibility premise review: `CatalogApiClient` automatically injects `includeUnpublished=true` for Admin when reading Sources, Evidence and images (`GetListAsync`/`GetAsync`/`TryGetAsync`). Therefore, the alleged visibility bugs recorded in passes 11 and 12 are not confirmed and were removed from the bug backlog. Independent gaps remain: outdated Source/Evidence documentation, missing general bibliography and Evidence UI without edit/restore (subject to specific review). Audit and roadmap record the correction; no code changes, tests or percentage changes.

### RP-001 — pass 16 (2026-12-20)

Source/Evidence: Source also cannot be restored through the UI after soft deletion because `SourceStore.ListSourcesAsync` filters `IsDeleted`; deleted Evidence does not appear in the target's listing. The API already provides Evidence update and restore, but `EvidenceSection` only adds/deletes and does not edit Note/Locator or restore. No general bibliography tabs were found on Artist/Person/Title/Song; relationship Evidence does not replace generic entity References. `source-evidence-model.md` is materially outdated and must reflect the existing implementation. Four items were recorded in the RP-001 backlog. No code changes, tests or percentage changes.

### RP-001 — pass 17: consolidated backlog (2026-12-20)

The static audit of core workflows and auxiliary catalogs was consolidated in [catalog-closure-audit.md](architecture/catalog-closure-audit.md). Proposed priorities: atomic Person + solo Artist flow; two ReleasesEditor bugs; administrative recovery of soft-deleted catalog and Source/Evidence records; Evidence editing/restoration; general bibliographic References; editing Line-up/member periods; reusable pagination; PostgreSQL-backed tests. Artist Type remains an open domain decision and geography remains in RP-002. Source/Evidence documentation was reconciled with the existing implementation. RP-001 remains in progress; no tests/runtime were executed and percentages remain unchanged.

### RP-001 — executable queue (2026-12-20)

The audit was split into independent issues with scope and acceptance criteria:

- [#74 — Person + solo Artist](https://github.com/marcosbrandi/Rockpedia/issues/74)
- [#75 — Release and Track](https://github.com/marcosbrandi/Rockpedia/issues/75)
- [#76 — Catalog and Evidence recovery](https://github.com/marcosbrandi/Rockpedia/issues/76)
- [#77 — Bibliographic references](https://github.com/marcosbrandi/Rockpedia/issues/77)
- [#78 — Line-up periods](https://github.com/marcosbrandi/Rockpedia/issues/78)
- [#79 — Pagination](https://github.com/marcosbrandi/Rockpedia/issues/79)
- [#80 — PostgreSQL integration](https://github.com/marcosbrandi/Rockpedia/issues/80)
- [#81 — Lifecycle and aliases](https://github.com/marcosbrandi/Rockpedia/issues/81)
- [#82 — Tracklist performance](https://github.com/marcosbrandi/Rockpedia/issues/82)
- [#83 — Artist Type decision](https://github.com/marcosbrandi/Rockpedia/issues/83)

Prioritize #74–#77; confirm #78 before implementation; then #79–#81. #82 depends on measurement; #83 is a domain decision. RP-002 (geography) remains separate. No implementation or runtime validation in this pass; percentages unchanged.

### RP-001.1 — #74 (2026-12-20)

Implemented in `feature/74-person-solo-artist`, merged into `master` through PR #84 (squash commit `123dce72e6a624133ab64b36c3ea419b199b4fec`). Person and solo Artist are created within a single unit of work, with two linked audit events; the editor offers a Solo artist option and stage name while retaining the option to link to an existing Artist. Application, persistence and rollback tests use real PostgreSQL 17. CI for final head `d1f6d5f6d2dfe344c2923fb8395fc18a1aed99b6` passed all three jobs: `dotnet-test`, `dotnet-build` and `docker-build` (run 50674523579). Issue #74 was automatically closed by the merge. Global and phase percentages were unchanged because this isolated delivery does not justify recalibration without reassessing phase criteria.

### RP-001.2 — #75 (2026-12-20)

Fixes incorporated into `master` through PR #86 (squash commit `3b58040233e771108fda8c249fe69d815191ec5b`). The Release editor initializes the date from the selected record; the Track editor sets the Song and loads its RecordingVersions before selecting the existing version, clearing/reloading options when the Song changes. CI for final head `2429737023b394491756e44c080c7946e468e1ca` passed all three jobs: `dotnet-test`, `dotnet-build` and `docker-build` (run 50675569247). Issue #75 was automatically closed by the merge. Post-merge master CI was running in run 50675824988; validate it before marking the delivery as fully confirmed on master. Global and phase percentages were unchanged.

### RP-001.4 — #77 (2026-12-20)

General bibliographic references incorporated into `master` through PR #90 (squash commit `b7a281acc7a9d47e21335a6a32c427dcda8c85f0`). `CatalogReference` links `Source` to exactly one Artist, Person, Title or Song through four typed foreign keys and a check constraint; it includes optional Note/Locator, soft delete, optimistic concurrency, audited administrative CRUD and a reusable References component on the four detail pages. The distinction between general bibliographic references and `Evidence` for facts/relationships is preserved. The `CatalogReferences` migration was added. PR CI run [50687902813](https://github.com/marcosbrandi/Rockpedia/actions/runs/50687902813) passed all three jobs; 286 tests passed, with no failures or skips, including PostgreSQL integration. Post-merge master CI run [50688320835](https://github.com/marcosbrandi/Rockpedia/actions/runs/50688320835) passed all three jobs. Issue #77 closed. Global and phase percentages unchanged.

### RP-001.6 — #79 (2026-12-21)

Reusable pagination incorporated into `master` through PR #94 (squash commit `358350c5a825ac493a102fd290c1d80ff7ff6b11`). The `CatalogPagination` component was applied to Artists, Persons, Titles, Songs and Releases; search restarts at page 1 and applied search/genre criteria remain stable during navigation; the total uses `TotalCount` from the paginated API. Exact PR CI run [50792405312](https://github.com/marcosbrandi/Rockpedia/actions/runs/50792405312) passed. Post-merge master CI run [50793160964](https://github.com/marcosbrandi/Rockpedia/actions/runs/50793160964) is still pending. Issue #79 closed. Browser/runtime validation remains pending; global and phase percentages unchanged.


### RP-001.6 — post-merge validation correction (2026-12-22)

Post-merge master CI run [50793160964](https://github.com/marcosbrandi/Rockpedia/actions/runs/50793160964) completed successfully. This supersedes the earlier pending status recorded in the RP-001.6 entry. Browser/runtime validation remains pending; phase/global percentages remain unchanged.

### RP-001.7 — Issue #80: PostgreSQL integration coverage (2026-12-22)

PR #96 added PostgreSQL-backed coverage for Role/RoleAlias restoration conflicts and partial unique-index enforcement. PR #97 extended real PostgreSQL coverage to Genre/GenreAlias and TitleSong uniqueness, soft-delete/reuse and restoration behavior, and corrected the push workflow path filter so test-only changes under `tests/**` and changes to `Rockpedia.slnx` trigger post-merge validation.

- PR #96 merged as `eec883b47cc4eb239a1a6198cc38ae6d35d25a04`.
- PR #97 merged as `1d410a6926b38996848070a0d4a9a1ecaca4e082`.
- Exact-head PR CI run [50879961871](https://github.com/marcosbrandi/Rockpedia/actions/runs/50879961871) passed all required jobs.
- Post-merge master CI run [50939914198](https://github.com/marcosbrandi/Rockpedia/actions/runs/50939914198) passed.
- Issue #80 is closed. No phase/global percentage recalibration is implied; browser/runtime validation remains pending.

RP-001 remains open. Issue #81 lifecycle/aliases is complete; #82 tracklist performance still requires a reproducible PostgreSQL-backed baseline before optimization; #83 Artist Type is resolved at the domain-decision level.


### RP-001.10 — Issue #83: Artist Type decision (2026-12-22)

The owner decided that each Artist has exactly one `Type`, represented by a code-defined enum rather than an administrable catalog. The initial values are `Band`, `SoloArtist` and `Project`. `Duo` and `Trio` are not separate values because member count is not an identity category; the generic `Group` value is omitted as redundant.

The decision is documentation-only. It does not add a persisted property, EF Core mapping, database column, migration, API or UI. If/when implementation is authorized, existing Artist records require an explicitly reviewed backfill/default strategy; no values may be inferred silently. Issue #83 can be closed after this decision record is merged. RP-001 remains open. Issue #82 remains measurement-first; no optimization or runtime benchmark is claimed.


### Historical reconciliation closeout — 2026-12-22

PR #108 preserved the historical audit from draft #70 in `PROJECT_MEMORY.md` and merged as `57d1917a7c6f6cb0b42d00fe2d73cbd0ec6a12a8`. Exact-head CI [51145100180](https://github.com/marcosbrandi/Rockpedia/actions/runs/51145100180) passed all three jobs. No push-triggered run was found for the merge SHA at the time of checking. PR #70 was closed as superseded; #65 remains parked. No moderation code was merged. No phase or global percentage change.


### Dashboard SSE architecture — scale-out prototype (2026-12-25)

Draft PR [#134](https://github.com/marcosbrandi/Rockpedia/pull/134), branch `feat/dashboard-sse-architecture-2026-12-25`. Exact head `816f0efd97d29a32af29b61e8998c273ce3c851c` passed [CI #51799113183](https://github.com/marcosbrandi/Rockpedia/actions/runs/51799113183): build, tests and Docker/browser smoke. Two API containers received a new PostgreSQL notification through SSE; transactional outbox, rollback and listener restart are covered separately by PostgreSQL integration tests. The container smoke uses direct NOTIFY, not a migrated catalog write. ADR-006 remains proposed. Long-duration resource measurements, lifecycle races, retention, observability and production topology remain open. No roadmap percentage change or production rollout is implied.


### Dashboard SSE concurrency regression — 2026-12-25

Added in-process regression tests for 128 concurrent subscriptions, fan-out and subscription cleanup, plus latest-value coalescing for a slow subscriber after 1,000 notifications. These are bounded functional tests, not a network load or memory benchmark. CI [run #51802240709](https://github.com/marcosbrandi/Rockpedia/actions/runs/51802240709) for head `987cbd280e88c67bbc0db596c2178947d5e45cde` was in progress at recording time. Long-duration resource measurements, HTTP connection load, lifecycle races and production topology remain open. PR #134 remains draft; no merge or deployment authorized. No progress percentage change.


### Dashboard SSE — concurrent resource validation (2026-12-25)

Draft PR #134 exact head `09d997e11195cdd5cad332538a2d3372630b69ec` passed [CI #51802840176](https://github.com/marcosbrandi/Rockpedia/actions/runs/51802840176), including all 299 solution tests and Docker/browser smoke. The workflow held 128 HTTP SSE clients (64 per API replica) for 60 seconds; all clients received connection and heartbeat events. Twelve Docker stats samples measured 63.52–69.76 MiB and peak sampled CPU 1.89% on replica 1, and 63.05–71.11 MiB and peak sampled CPU 0.50% on replica 2. The GitHub runner reported 15.61 GiB available. This supports low resource overhead in the CI topology but is not a Contabo/SmarterASP benchmark or a long-duration production soak. ADR-006 remains Proposed; outbox retention, monitoring, lifecycle races and provider-specific hosting behavior remain open. No roadmap percentage change.


### Dashboard SSE prototype — merge and post-merge validation (2026-12-25)

PR [#134](https://github.com/marcosbrandi/Rockpedia/pull/134) was merged into `master` as `b89cc2a5ff048cd8147f91a303212bd1197f61c4`. Exact-SHA post-merge CI [#51804812850](https://github.com/marcosbrandi/Rockpedia/actions/runs/51804812850) passed all three jobs. Automated cleanup [#51805401888](https://github.com/marcosbrandi/Rockpedia/actions/runs/51805401888) verified the exact merge SHA and deleted the source branch; a subsequent branch lookup confirmed its absence. The 128-client/60-second CI resource baseline is recorded in ADR-006 and project memory. This closes prototype integration and post-merge validation only; it does not mark ADR-006 Accepted, authorize production deployment or change roadmap percentages. Long-duration soak, provider-specific hosting behavior, outbox retention/cleanup, monitoring, lifecycle races and production topology remain open.


### Dashboard SSE — outbox retention, listener health and SignalR retirement (2026-12-25)

**Status: Integrated and post-merge validated on `master` by PR #138.**

- Added bounded PostgreSQL outbox cleanup with configurable retention, batch size, maximum batches and interval; transient failures retry after one minute.
- Added per-replica PostgreSQL listener health and `GET /health/dashboard-events`, without changing existing liveness/readiness semantics.
- Added PostgreSQL integration coverage for retention cleanup and unit coverage for listener-health state transitions.
- Removed `DashboardHub`, `AddSignalR`, `MapHub`, the Web `Microsoft.AspNetCore.SignalR.Client` package and the SignalR-specific negotiation test. The Rockpedia dashboard live path is now SSE-only on `master`.
- PR #138 merged as `1b6842dbc6c4f88f820c561649dc6277f981f7f6`. Exact-SHA post-merge validation [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) passed all three jobs, including .NET tests/build and Docker/browser smoke. Automated cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded and deleted the source branch.
- The separate 30-minute soak workflow was integrated by PR #137 as `588dbf382841e3e9fdaae6f9aaf1c3dd8daf8ddd`; post-merge validation [#51857809620](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857809620) and cleanup [#51858442486](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858442486) succeeded.
- The owner explicitly decided that no Contabo VPS or SmarterASP validation will be performed in this phase. Provider-specific request-lifetime/proxy checks are deferred until a concrete deployment/provider is selected and are not current blockers.
- ADR-006 records the Accepted ecosystem-wide SSE-only decision. External monitoring and broader lifecycle/navigation/disposal race coverage remain production-readiness follow-ups. No functional roadmap percentage change.

# Rockpedia Audit Alignment Execution Plan

<!-- sealed-closed-snapshot -->
> **Closed historical snapshot — audit closed 2026-12-31.** This document is audit history, not current state. Its baselines, branch lists and percentages are frozen at capture time and must not be used as the current baseline. Current state, baseline, percentages, priority and next step live only in [Project Status](../project-status.md).

**Status:** Proposed execution plan — not an implementation authorization.  
**Date:** 2026-12-30  
**Audit source:** [Current-State Inventory and Audit Register](current-state-inventory.md)  
**Tracking issue:** [#149](https://github.com/marcosbrandi/Rockpedia/issues/149)  
**Authoritative implementation baseline:** `master` at `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`  
**Adopted shared documentation standard:** Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.

> This plan coordinates the audit findings and the project-owned roadmap. It does not replace `docs/project-roadmap.md`, establish new product scope, authorize code/schema changes, authorize merges, or authorize branch deletion. The inventory remains the evidence register; the roadmap remains the canonical source for active project work and progress.

## 1. Objective

Bring the Rockpedia implementation, tests, architecture/domain decisions, contributor guidance, project documentation and detailed roadmap into one evidence-consistent state.

The work must establish, for every material capability or requirement, whether it is:

- implemented and integrated on the authoritative branch;
- validated to the acceptance level required;
- partially implemented, with the remaining work explicit;
- approved but not implemented;
- planned but not yet approved;
- parked, deferred, superseded or historical; or
- unresolved and awaiting an owner decision.

No feature or product-evolution implementation starts until the current-state inventory and context-consistency review have passed their completion gate.

## 2. Authority and source hierarchy

Apply the adopted Repo-Governance v1.5.0 documentation and roadmap rules. Keep ownership boundaries explicit:

1. Current code, tests, migrations, configuration and exact-SHA CI/runtime evidence establish implementation reality.
2. Accepted owner decisions and current decision records establish approved product/domain/architecture intent.
3. `docs/project-roadmap.md` owns active/planned deliverables, acceptance criteria, dependencies, status and reproducible progress.
4. Topic documents explain current architecture, domain, development, security and operations; they must not contradict items 1–3.
5. `README.md` is a concise current-state and approved-direction summary, not a task log or second roadmap.
6. `docs/project-history.md` records significant completed events and one-off actions.
7. `PROJECT_MEMORY.md` is an engineering handoff index, not a substitute for the canonical records.

When sources disagree, record the discrepancy in the inventory, resolve the authoritative decision/evidence, then update dependent summaries. Do not silently choose the most recent prose or treat an open/Draft PR as integrated behavior.

## 3. Execution workstreams and order

### Workstream A — Close the current-state inventory

**Inputs:** `docs/audit/current-state-inventory.md`, current `master`, owner-approved decision records, current tests/migrations and exact-SHA workflow evidence.

Actions:

1. Recheck the inventory's audited SHA against live `master`; refresh it whenever the implementation baseline changes.
2. Complete every item marked Needs verification or Not assessed. Preserve Confirmed, Documentation mismatch and test-evidence gap as distinct classifications.
3. Complete the entity/configuration/migration/test crosswalk and the relational-invariant, migration-discovery and migration-execution checks.
4. Complete the roadmap-to-code evidence crosswalk for all phases and RP-001–RP-012, including the explicit counting treatment for shared outcomes so criteria are not double-counted.
5. Finish semantic verification of retained owner decisions and cross-project references. Record sibling-repository observations as external dependencies only; do not edit sibling repositories in this Rockpedia workstream.
6. Refresh live PR, remote-branch and workflow state. Inventory every remote branch, record its exact tip SHA, associated PR lifecycle, ancestry against master, protection/retention status and cleanup-workflow eligibility. Keep branch-retirement eligibility separate from active/open/protected branches; any cleanup must use the prescribed automation, never manual deletion.
7. Record unresolved owner decisions and missing evidence explicitly. Do not describe the inventory as complete while any required coverage remains unassessed.

- **PR freshness recheck (2026-12-30):** Current `master` is `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c` (PR #153). PR #122 remains open/non-draft, based on `650f2dc869021ba21a5677b1d11cc3a742962be1` and 38 commits behind; PR #148 remains open/non-draft and PR #150 open/draft, both based on `5f59b46974cbe1455c7ad44d8cb4298558aadf03` and 6 commits behind; PR #152 remains open/non-draft, based on `6d2e82f2db4450122dd73aa6a59373f5b682e504`; current master is one commit beyond that base. GitHub compare against the PR base reports hundreds of commits ahead/0 behind, while the net diff is exactly three documentation files and GitHub reports `mergeable=true`/`mergeable_state=clean`; retain this unusual long commit history as a review item, not an instruction to rebase. The exact count is snapshot-specific and is maintained in the live PR/issue metadata. The PR changes only `PROJECT_MEMORY.md`, `docs/audit/current-state-inventory.md` and `docs/audit/alignment-execution-plan.md`; no PR was rebased, closed or merged. Exact-head runs #52770201697 (`fee725...`) and #52772956206 (`c9d5...`) passed `dotnet-build`, Domain, Application, API, Infrastructure and Browser unit tests; Docker build was skipped by docs-only path classification. Exact-head run #52773751271 for head `a11ddd34a125a3a074af6000ee5504941c7b3c22` completed successfully: `changes`, `dotnet-build`, Domain, Application, API, Infrastructure, Browser unit and aggregate `dotnet-test` all succeeded; Docker was skipped by the docs-only path classifier. Any subsequent commit to the branch requires a new exact-head run before review/closeout. The branch subsequently advanced; latest exact head `51793e84c0db8b353b6005ae34fe0ee5922cf8e2` also passed workflow #52775089067 with the same required checks; Docker remained skipped for documentation-only changes. Any further commit requires another exact-head run.

**Exit criteria:**

- Every in-scope audit area has an explicit coverage status and source evidence.
- Every remote branch is inventoried and classified as integrated/retained, open/unintegrated, closed-unmerged, protected, or eligible only through the prescribed cleanup workflow.
- Every material finding has a unique ID, impact, current classification, next action and objective closure condition, including OPS-001 for the dual-database readiness gap.
- All false positives/withdrawn findings remain visible with their correction rationale. §9 consolidates current unverified claims and the evidence/decision required to close or retain each; the uncertainty-listing criterion is now complete, while the underlying gaps remain open.
- Current owner decisions and project boundaries are cross-checked; uncertainties are listed rather than hidden.
- The owner can review the inventory and understand exactly what is known, unknown and blocked.

**Current progress snapshot (2026-12-30):**

- Inventory register: 111 unique findings/corrections, including 27 TEST findings, UI-006, DOC-037–039, OPS-001/OPS-002 and GOV-001; independent ID scan found no duplicates. Tracking issue #149 has been refreshed with the current baseline, PR #152 state, audit artifacts and remaining gates. Workstream A remains in progress and the inventory is not complete. Twelve of the 16 §6 audit-coverage criteria are checked: BFF/authentication status; soft-delete/restore inventory; test-evidence crosswalk; query/request fan-out review; SSE/SignalR; readiness semantics; architecture/product-document classification; contributor/setup/API-example and repository-configuration comparison; public/Admin UI flow mapping; remote branch inventory; tracking-issue synchronization; and uncertainty register. Four criteria remain open.
- Domain/persistence: the entity/configuration/migration/test crosswalk is materially expanded in §§5.1/5.22/5.30/5.31/5.34. All 50 `CatalogDbContext` DbSet entity types have exact parity with 50 `IEntityTypeConfiguration<T>` registrations; the 50 unique physical table names match the 50 DbSet properties by normalized name, while the model snapshot has 67 `ToTable` calls due repeated entity/table mappings. Of 19 migration classes, 18 have discovery metadata; `MIG-001` is not discoverable, `MIG-002` has a lossy rollback transformation, and `TEST-015` records missing full-chain execution proof. §§5.34–5.43 now provide partial property/application/test crosswalks for all 50 DbSet entity types; §5.44 maps every entity exactly once to those crosswalks; §5.47 inventories the persisted `PartialDate` value object and all 20 Domain enum declarations (including three FK-derived discriminants and the separate absent ArtistType decision). This closes entity-family coverage mapping, not exhaustive semantic reconciliation. The Title/Song pass confirms the dedicated PostgreSQL TitleSong constraint test, identifies remaining core mutation and HTTP search/detail coverage gaps (TEST-025), and finds no additional N+1 in TitleStore, SongStore, GenreFilterExpansion or TitleSongStore. §5.45 rechecks all 11 PERF findings and distinguishes SQL N+1 from UI fan-out, unbounded reads and full-table materialization; no additional item-dependent lookup loops were identified in the newly reviewed batched read paths. Every entity family now has a partial crosswalk; the depth of semantic reconciliation remains incomplete across those 50 types. PostgreSQL evidence gaps TEST-004/011/016–020/027 remain; TEST-011 now includes Source metadata and typed-FK negative writes for Evidence/CatalogReference; TEST-016 covers all Comment and CatalogImage checks; TEST-017 includes TitleSong positive-position CHECK, required-FK/RESTRICT-delete and Title/LineUp same-Artist composite-FK gaps, LineUp differentiator/date and LineUpMember date constraints, Genre parent/display-order/alias-type and assignment constraints, plus Role/RoleContext and Person activity/default-role checks. TEST-027 adds LocalUser, rating, collection and ranking-tier constraint coverage.
- API composition: §5.25 verifies 25 conditionally mapped catalog/community/dashboard/audit endpoint modules, all 47 registered Application handlers referenced by endpoints, and exact parity between 29 Application store/unit-of-work ports and 29 Infrastructure registrations. §§5.32–5.33 cross-check typed request DTOs, handler/result-to-HTTP mapping, Development-only actor policy, distributed validation and the actual 31-scenario core catalog HTTP test matrix. The legacy API surface remains separately mapped.
- Operation/UI trace: §5.26 maps LineUp lifecycle/membership, Artist/Person/LineUp Discography/Songbook and Admin ranking settings through API, handlers, stores, UI and tests. The broader route-by-route trace remains open; UI-004 also records that primary and child restore controls are unreachable or shown on active-only rows; TEST-025 separately records missing focused Title/Song mutation and search/detail API tests; TEST-026 records missing Release/Recording operation-level HTTP tests beyond the existing integrated happy path. Both exclude the separately tracked restore (TEST-006/007) and association-route coverage (TEST-022). Additional UI request inspection confirmed only the already-recorded child-dependent fan-out in PERF-001/PERF-002; no new per-row loop was added. GlobalSearch's four concurrent category calls are fixed fan-out.
- API test evidence: `CatalogEndpointTests.cs` has 31 HTTP-level scenarios, but uses EF InMemory. TEST-021/022/023/025/026 record missing HTTP-level route families; TEST-024 records missing lifecycle integration coverage for LineUp/member/credit operations. `PersonCreditIntegrationTests` also uses EF InMemory, not PostgreSQL.
- Branch inventory: §5.46 refreshes the live 22-ref snapshot (21 non-master, all unprotected): 5 open-PR heads, 14 closed-unmerged PR heads, PR #3's merged-to-`main` head (`copilot/complete-implementation-plan`), and PR #5's merged-to-`master` but explicitly retained `main` branch. Both exact tips are ancestors of master; `main` is retained, while PR #3 targeted `main` rather than `master`, so neither branch is eligible for current cleanup. **0/21 non-master refs are currently eligible**; no branch was deleted or had protection changed. Scheduled cleanup run #52653812550 completed successfully, inspected 83 successful push validations, logged 83 source branches already absent and emitted no Eligible/Deleted entries. Refresh exact tips and PR/workflow state before closeout.
- Operations/documentation: OPS-001 records readiness omitting CatalogDbContext; OPS-002 records both CI smoke/soak workflows supplying one shared database connection to the legacy and catalog contexts, unlike AppHost's two-database topology. §5.6 records exact-SHA SSE smoke/soak evidence and qualifies the recently added weekly schedule; DOC-018/DOC-036 and proposal overlap remain open. DOC-030's manual link pass now covers all 54 Markdown files and 184 detected local file/directory targets with no missing targets, but the required `.github/workflows/docs-validation.yml` and `scripts/validate_docs.py` are still absent.
- Still required for G1: finish remaining semantic property/configuration/migration/test reconciliation within the 50 partially mapped entity types, complete operation-level traces and UI acceptance, and finish documentation/decision cross-checks, verify every outstanding security/operations/documentation item, reconcile all roadmap criteria, and record residual uncertainties. Do not proceed to feature/remediation implementation or roadmap percentage publication before the applicable gates.


- **Focused TitleSong and branch-snapshot corrections (2026-12-30):** §§5.35–5.36 now map TitleSong's exact persisted fields, FKs, positive-position CHECK, partial unique indexes, soft-delete/restore semantics, audited handlers, public/Admin read boundary and single-query Song/survivor projection. “No lifecycle of its own” is clarified as no separate CatalogStatus/publish/archive lifecycle, not absence of soft-delete/restore. §5.27's route paths were corrected against `CatalogTitleEndpoints.cs`: list is nested under the Title route; add/position/restore/delete use `/api/catalog/title-songs`. TEST-017 now includes the missing PostgreSQL invalid-position CHECK, required Title/Song FK and RESTRICT-delete assertions, and Title/LineUp composite-FK rejection test; the current suite only verifies TitleSong uniqueness/reuse/restore and the Title/LineUp domain check runs on EF InMemory. §5.22 was reconciled so it no longer overstates TitleSong PostgreSQL coverage. §5.24 now records a timestamped 2026-12-30 exact branch snapshot (22 refs; all 21 non-master refs unprotected; audit branch tip `556fcd...` at the snapshot). No code/tests/workflows/branch settings were changed.
- **Live PR recheck (2026-12-30):** #65 remains open Draft and currently reports `mergeable=false`; #122 remains open/non-Draft and its base is 38 commits behind current master; #148 remains open/non-Draft and #150 open/Draft, both based six commits behind master; #152 remains open/non-Draft, exactly three documentation files, mergeable/clean and one commit behind master at its base. No PR was closed, rebased or merged. Refresh current head and exact-head CI after any further branch update.

- **Audit/remediation gate clarification (2026-12-30):** Inventory closure is an evidence/coverage gate, not a requirement that all identified product gaps already be fixed. §6 now requires each capability, UI path, test, operational control, roadmap criterion and documentation area to be mapped; absent behavior and evidence remain explicit findings with closure conditions. Corrective implementation is Workstream D and remains separately authorized after Workstream A closes. This preserves the intended order: first establish the complete, consistent current state; then plan/authorize remediation.

- **PROJECT_MEMORY structural delta refresh (2026-12-30):** Compared current `master` and PR #152's branch memory as line multisets. The proposal retains 4,025/4,026 master line occurrences (only the superseded 2026-12-27 Last updated header is absent) and adds 238 occurrences, 155 nonblank. The earlier 144/103 count is superseded by this refreshed count. This is not semantic approval of the memory update; PR #148's larger reduction still requires heading/content mapping and cross-project preservation.

- **Value-object/enum and restore-path audit refresh (2026-12-30):** §5.47 inventories `PartialDate`, all 20 current Domain enum declarations and the Application-only `UseCaseStatus`, distinguishing persisted strings/converters from FK-derived discriminants and legacy Shared.Models enums. The TitleSong UI pass confirms its Restore button is rendered for active rows while the list query excludes deleted rows; UI-004 already captures this cross-cutting recovery defect. TEST-017 now includes TitleSong positive-position CHECK and Title/LineUp composite-FK PostgreSQL violation gaps.

- **Architecture/product classification pass (2026-12-30):** §5.48 classifies all 29 `docs/architecture/*.md` files and six ADRs into current owner authority, approved/planned design, implemented subset, historical/source inventory, superseded content or unresolved scope. Criterion 11 of §6 is checked. The matrix deliberately retains content corrections as open workstreams and does not authorize changing approved scope or implementation gates.

- **Contributor/setup/API-example comparison (2026-12-30):** Criterion 9 is checked after comparing `CONTRIBUTING.md`, `.github/copilot-instructions.md`, `dev/validate-setup.sh`, the retained Supabase start/stop scripts, `global.json`, the Aspire tool manifest, `docs/development/docker-aspire.md`, current API route mappings and `Rockpedia.Api.http`. DOC-037–039 record the active .NET 10/Supabase/main-era instructions, obsolete setup validation and unregistered `/weatherforecast/` sample. Corrections remain deferred to Workstream C/D; no scripts were executed, removed or modified.

- **UI route/access/state crosswalk (2026-12-30):** §5.49 inventories public list/detail routes, search/ranking/dashboard, community, reference administration and Admin operational pages; it confirms the Development-only AdminModeSection boundary, the existing public pagination/error/loading/empty behavior and UI-006's missing explicit empty feedback on five public list pages and six reference pages. UI-001–004 remain distinct activity-edit, alias-discovery, Admin-pagination and soft-delete recovery gaps. Criterion 3 remains open: route-by-route operation/authorization/visibility/recovery mapping and browser acceptance for public, community and Admin journeys are not complete.

- **DbSet/snapshot/migration parity (2026-12-30):** §5.50 re-read the CatalogDbContext, snapshot and all 19 migration sources. It maps 50/50 DbSet entity types to 50 unique snapshot tables and maps every EF-created table to its creating/additive migration source; the raw-SQL dashboard outbox is called out separately. `AddTitleLineUpAssociation` remains present in source/snapshot but undiscoverable by EF (MIG-001). This closes the structural table parity sub-check only; property semantics, constraints/seeds, legacy context, full-chain execution, rollback and PostgreSQL enforcement remain open, so criterion 1 stays unchecked.

- **Validation/HTTP outcome crosswalk (2026-12-30):** §5.51 documents Domain guards/normalizers, `UseCaseResult` status mapping, the only dedicated `IngestionProposalValidator`, image magic-byte inspection, Development actor/write guards and shared HTTP outcome translation. The 47 registered handlers are referenced by endpoint modules and the 29 Application store ports match 29 Infrastructure adapters. This is still a composition/validation overview, not a complete per-route validator→store→SQL→UI→test matrix; criterion 2 remains open.

- **UI editor/flow inventory closure (2026-12-30):** §5.52 adds the full Admin editor/shared-component map across Artists, Persons, Titles, Songs, Releases, Recordings, reference catalogs, Sources/Evidence/References, credits, images, community, merge, ingestion and operational Admin tools. Together with §§5.25–5.29 and §5.49, it maps routed surfaces to API/Application capabilities, Development-only visibility/authorization, pagination, lifecycle/recovery and empty/error behavior. All incomplete paths are logged (UI-001–006 and linked findings). Criterion 3 is checked as a crosswalk criterion; browser acceptance remains separate under TEST-013 and is not claimed.

- **Artist/Person operation trace (2026-12-30):** §5.53 follows each core Artist and Person route family through request DTOs, command/query handlers, domain validation, `IArtistStore`/`IPersonStore` and related ports, EF query shape, audit/actor outcomes and named unit/API/PostgreSQL tests. It confirms bounded count+page reads, merge-aware detail visibility, Development-only mutations and atomic Person+SoloArtist creation/rollback. UI-001/002 and TEST-001/005/008/018/021/022 remain explicit gaps. This closes only two product slices; criterion 2 remains open for the other endpoint families.

- **Title/Song/TitleSong operation trace (2026-12-30):** §5.54 follows search/detail/create/update/type/LineUp/lifecycle and tracklist operations through DTOs, handlers, ports, EF query shapes, Development authorization/audit and named tests. It confirms set-based genre filters, bounded count+page search and a single-query TitleSong join projection. TEST-017/022/025 and MIG-001/TEST-015 remain explicit constraint, HTTP-route and migration gates. This closes only the Title/Song/TitleSong slices; criterion 2 remains open.

- **LineUp/member/credit/Role operation trace (2026-12-30):** §5.55 maps LineUp lifecycle and read models, members/member roles, Title/Song credits and Role/RoleAlias through routes, handlers, stores, authorization/audit and test evidence. Confirms LineUp Songbook uses a bounded count/page/batched-title query pattern rather than N+1. Missing direct API and PostgreSQL negative tests remain TEST-017/021/022/026; criterion 2 remains open for remaining areas.

- **Genre taxonomy/tagging operation trace (2026-12-30):** §5.56 maps Genre CRUD/parent lifecycle, aliases and ambiguity, independent Title/Song associations and OR/AND/subgenre search expansion through endpoint groups, handlers, `IGenreStore`, EF queries and named Domain/Integration/PostgreSQL/API tests. Confirms batched alias ambiguity and set-based search filters. TEST-017/025 and UI-004 remain open; criterion 2 remains open for remaining families.

- **Release/Recording/Track operation trace (2026-12-30):** §5.57 maps Recording, Artist associations, Versions/Credits, Release/Format/Titles, Media/Tracks/TrackArtists through endpoints, handlers, stores, validation, visibility/audit and tests. The PostgreSQL tracklist test proves fixed query count and batched TrackArtist reads. Negative FK/unique/RESTRICT and full route coverage remain TEST-017/021/022; criterion 2 remains open for remaining families.

- **Source/Evidence/CatalogReference operation trace (2026-12-30):** §5.58 maps Source lifecycle, five typed Evidence target types and four CatalogReference target types through route, handler, validation, store/query and tests. It confirms joined Source projections and bounded grouped visibility queries with PostgreSQL query-count evidence. Broader provenance semantics remain PROV-001/DEC-001; criterion 2 remains open for remaining families.

- **Community and Images operation trace (2026-12-30):** §§5.59–5.60 map ratings, ranking, private collections, comments/moderation, LocalUser provisioning and primary/gallery image operations through endpoints, handlers, stores, persistence and tests. Confirms joined collection reads and image content-addressing/ETags, while retaining `COMM-001`/`PERF-008`, `IMG-001–003`, `PERF-009`, and TEST-017/013 gaps. New `PERF-012` records full rating-set materialization for summary/ranking aggregates. Criterion 2 remains open for Merge, Audit/Access, Agents/Ingestion, GlobalSearch and Dashboard.

- **Merge and Audit/Access operation trace (2026-12-30):** §§5.61–5.62 map merge preview/execution, four supported entity types, planner resolution, single audited transaction and merged-record redirects; also map Q9 audit search/history/detail/integrity/export and Q10 request capture/search/statistics/reveal. `PERF-011` remains the 28-table merge workspace risk; `AUDIT-001` and `SEC-002/003` retain hash-chain operations, partition/checkpoint/retention, forwarded-header trust and privacy gaps. PostgreSQL merge/audit concurrency evidence remains open (TEST-017/021). Criterion 2 remains open for Agents/Ingestion, GlobalSearch and Dashboard.

- **Remaining operation-family crosswalk completed (2026-12-30):** §§5.63–5.64 map Agent Definition and ingestion run/research/validation/promotion flows, GlobalSearch, Dashboard, ranking settings, PostgreSQL outbox/listener and SSE. The full API/Application operation-family criterion is now checked in §6 (13/16 inventory criteria checked). This does not close ING-001, PERF-005/010/011, AUDIT-001, SEC-002/003, TEST-013/014/015/017/021/026, or the roadmap/progress criteria. No runtime implementation is authorized by this inventory milestone.

- **Persistence/entity inventory completed at source level (2026-12-30):** §5.65 maps the legacy `RockpediaDbContext` (9 DbSets/9 tables/one InitialCreate migration/default history table) separately from the new `CatalogDbContext` (50 DbSets/50 tables/19 migration sources/custom history table plus raw-SQL outbox). §§5.34–5.44 and §5.50 cross-reference all current entity families, shared/owned value mappings, configurations, snapshot tables, seeds and migration sources. Criterion 1 is checked in §6 as inventory coverage; MIG-001/002/003, TEST-015, PostgreSQL constraint gaps and absence of a legacy-to-catalog data bridge remain explicit. Checklist status is now 14/16; only roadmap criterion decomposition and reproducible progress remain open.

- **Legacy context/migration boundary and final persistence exception (2026-12-30):** §5.65 distinguishes the nine-table legacy `RockpediaDbContext` and its single discoverable InitialCreate migration from the 50-table `CatalogDbContext` and its 19 migration sources. It records the separate DB/history-table configuration, unconditional legacy route mapping, unfiltered legacy public reads, no startup migration execution, no data bridge, unused legacy seeder and placeholders. `MIG-003` records the legacy EF 10.0.2 snapshot vs EF 11.0.0 package drift as unverified tooling risk. Criteria 1 and 2 are now checked; the inventory is 14/16. Only roadmap atomic criterion mapping and reproducible equal-weight progress remain open.

### Workstream B — Reconcile proposal overlap and establish one documentation change set

**Inputs:** open PRs #148, #150 and #152; current `master`; Issue #149.

Actions:

1. Treat PR #152 as the audit-register proposal and preserve its 107 uniquely identified findings/corrections as the current proposed inventory baseline.
2. Reconcile the shared README across PRs #122, #148 and #150; reconcile `AGENTS.md`, project history and roadmap across PRs #148 and #150. Do not create competing copies or merge stale snapshots independently.
3. Reconcile the `PROJECT_MEMORY.md` overlap between PRs #148 and #152: #148 proposes a broader memory audit/reorganization, while #152 retains the current master memory with audit pointers and handoff state. The refreshed line-multiset comparison against current master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c` shows #152 retains 4,025 of 4,026 master lines (the sole missing line is the superseded 2026-12-27 Last updated header) and adds 238 total line occurrences (155 nonblank audit handoff lines). This count includes the later 2026-12-30 branch, exact-head CI, TitleSong crosswalk and audit/remediation-gate handoffs; it is structural evidence, not semantic approval. PR #148's memory retains 3,548 of 4,026 master lines, with 478 line occurrences absent (403 distinct line values including the blank-line value; 406 nonblank occurrences across 402 distinct nonblank values) and 37 proposal additions; its own audit file uses an older master snapshot, so treat the refreshed comparison as current structural evidence. PR #150's memory has 15 line occurrences absent (9 unique nonblank current-master lines) and no additions; these reflect post-base master updates, not a separate memory reduction. These are structural comparisons only: complete semantic heading/content mapping and unresolved cross-project checks before accepting any memory reduction. Preserve all still-valid information in one canonical memory update.
4. Preserve the distinct useful material from each proposal: project-status/branch inventory and memory audit; roadmap/progress decomposition; architecture/Codespaces corrections; ecosystem-boundary README correction; and the canonical audit register.
5. Resolve the duplicate `docs/project-history.md` proposal once, and add the missing `docs/decisions/README.md` index required by the adopted documentation standard.
6. Reconcile the PR bases and current heads only through the repository's normal review/change-control process. Do not force-push, close, rebase or merge a PR without the required authorization.
7. Keep PR #122 open and untouched unless separately authorized; incorporate only independently verified useful content through the approved documentation change set.

**Verified proposal review (2026-12-29):**

- PR #122's unique README content still says Repo-Governance v1.1.0 and carries an older PR #79 recent-work snapshot; do not copy either claim unchanged. PR #150's README includes the adopted v1.5.0 commit, withdraws the unreproducible overall/phase estimates, and relocates RockCatalog to historical references. The three PRs' README overlap remains one consolidation task.
- PR #150's Phase 0 proposal contains 14 criteria (12 Completed, 1 Partial, 1 Pending) and calculates 12.5/14 = 89.3%. This is reproducible arithmetic, not yet an accepted denominator: P0-05 bundles provider/context setup, migration discoverability and full-chain execution, so split it into atomic outcomes before accepting the denominator. P0-11 remains Partial for missing PostgreSQL competing-writer regression; P0-14 remains Pending for the complete runtime cycle.
- PR #150's Phase 2 proposal correctly parks RP-002 outside the active denominator and explicitly preserves the owner-approved no-Place-in-V1 decision. This corrects DOC-031 in the proposal, but current master still contains the mismatch until an authorized documentation set is integrated. GEO-001's approved Person country-code/search-key gap remains distinct from a Place hierarchy.
- PR #150's Source/Evidence current-state section accurately distinguishes the implemented five typed targets and CatalogReference from unresolved assertion aspects/review metadata and PostgreSQL violation tests. Its historical proposal remains labelled historical; do not treat its richer proposed fields as approved schema.
- PR #150's `docs/development/github-codespaces.md` still uses `RockPedia` and `/workspaces/RockPedia`; it does not resolve DOC-034. The Rockpedia Auth-Gateway contract link to a deleted Auth-Gateway branch remains DOC-035 and is not changed by the proposal.
- PR #150's proposed README says the implementation gate is partially released, but its byte-identical-to-PR-148 `AGENTS.md` still says the gate is not released; the current owner decision register also retains a stale closed-gate paragraph. This does not resolve DOC-018. Do not integrate the proposed contributor instructions unchanged; reconcile the scoped owner-approved construction release while preserving the current audit-first and Artist.Type backfill gates.
- PR #148's `docs/project-memory-audit.md` maps 116 owner/decision/design headings and separately maps 18 removed headings / 7 added headings against its recorded 2026-12-28 source snapshot. A refreshed exact-line comparison against current master finds 478 line occurrences absent from PR #148's memory (403 distinct line values including the blank-line value; 406 nonblank occurrences across 402 distinct nonblank values) and 37 proposal-only line occurrences. The map is useful structural evidence, but line-level semantic preservation and current cross-project checks remain mandatory; no memory reduction is accepted by this review.
- PR #148's `docs/project-status.md` is a replaceable 2026-12-28 snapshot, not current live GitHub state. The current audit's 22-ref branch inventory and live PR metadata remain authoritative until refreshed again at closeout.
- The proposed `docs/project-history.md` stops before two current-master operational deliveries: PR #151 (`6d2e82f2db4450122dd73aa6a59373f5b682e504`) aligned cleanup with the validated branch lifecycle (exact post-merge workflow #52585842448 passed), and PR #153 (`36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`) fixed workflow lookup by filename (exact post-merge workflow #52593576981 passed). Both changed only the cleanup workflow/PROJECT_MEMORY, performed no branch deletion, and should be added to or explicitly classified in the canonical project history before PR #148/#150's history proposal is accepted.
- GOV-001 confirms the only active Rockpedia ruleset (ID `29373490`) protects `refs/heads/master`; all 21 non-master refs, including five open-PR heads, are unprotected. The owner-specific work-branch protection preference must be reconciled with Repo-Governance's cleanup exclusion for protected branches. Rockpedia's cleanup workflow skips `branch.protected` and has no repository `Administration:write` permission; GitHub's ruleset update API requires that permission. Therefore protection transition cannot be assumed to be available to the current workflow. Do not apply blanket protection or add a separate closed-unmerged retirement workflow without an approved lifecycle and explicit authorization; no settings or branches were changed.

**Exit criteria:**

- One canonical version of each document is proposed.
- Each open PR has a clear non-overlapping purpose or is explicitly superseded through an authorized decision.
- No current-state claim depends on an unmerged PR without being labelled proposed.
- All proposals are based on a reviewed current master baseline and have exact-head validation evidence.

- **2026-12-30 memory-delta arithmetic correction:** The exact multiset comparison has 478 absent line occurrences for PR #148, 403 distinct values including the blank-line value, and 406 nonblank occurrences across 402 distinct nonblank values. For PR #150 the result remains 15 absent occurrences, 10 distinct values including the blank-line value and 9 nonblank occurrences. PR #152 currently adds 238 occurrences, 155 nonblank. This corrects earlier shorthand that mixed distinct nonblank values with nonblank occurrence counts.

- **2026-12-30:** Refined the TEST-017 scope after reviewing the TitleSong PostgreSQL fixture: it currently proves live-pair/position uniqueness, soft-delete reuse and restore collision, but does not prove invalid Title/Song FKs or RESTRICT deletion of referenced parents. The follow-up now covers those along with the positive-position CHECK and Title/LineUp same-Artist composite FK.

- **2026-12-30 documentation-link cross-check:** Expanded the manual DOC-030 local-link pass to all 54 Markdown files in current master and 184 detected repository-local Markdown/HTML targets; no missing file/directory target was found. The normative CI validator remains absent and is still a deferred remediation item; the manual pass does not cover external URLs, heading anchors, Markdown rendering or style.

### Workstream C — Correct architecture, domain and contributor documentation

Execute only after Workstream A establishes the relevant implementation/decision truth.

Actions:

1. Reconcile architecture landing pages, target architecture, product workflows, domain closure, relational model, Artist membership/credits, Source/Evidence, search/rankings, ratings/collection and ingestion documents against current code and accepted decisions.
2. Label each statement Current, Approved/planned, Exploratory, Historical, Superseded or Unresolved. Preserve unique rationale and evidence when moving old proposals to historical status.
3. Correct contributor/agent/setup guidance and development scripts that still describe obsolete .NET, Supabase, branch, API or authentication conventions.
4. Review Postman/API examples and compatibility claims against actual mapped routes and authentication behavior; mark unverified examples instead of assuming they work.
5. Correct cross-project references owned by Rockpedia without changing another repository's files.
6. Document the actual MudBlazor JavaScript interop dependencies and keep any exception/replacement decision explicit; do not remove a dependency merely because its asset appears in the page.
7. Reconcile the residual SignalR references with the accepted SSE-only decision. SignalR must not be reintroduced as a fallback. Any code/configuration cleanup is a separate focused change after inventory completion.

**Exit criteria:**

- No active guidance presents superseded architecture or setup as current.
- Implemented, integrated and validated behavior are distinguished.
- Approved-but-unimplemented integrations and capabilities remain clearly planned.
- Historical documents retain unique evidence and are visibly historical.
- Links and references resolve to canonical current documents.

### Workstream D — Complete code and test remediation backlog

This workstream is gated by completion of Workstream A and by any required owner decisions. It is not permission to begin implementation now.

Order the resulting work by dependency and risk, using separate focused PRs and the existing project validation process. The inventory currently identifies, among other items:

1. Resolve the approved Artist.Type contract and migration/backfill policy before any schema/API/UI implementation. Do not infer Artist.Type from names or LineUps.
2. Restore access to soft-deleted Person/Artist aliases in Admin workflows while preserving uniqueness/conflict behavior.
3. Complete the Person activity-period editor workflow and focused lifecycle regression coverage.
4. Address confirmed HTTP request fan-out and true database N+1 patterns with batch/set-based reads, preserving behavior and query semantics.
5. Replace fixed first-page-only Admin editor reads with bounded search or server-side pagination where the audit confirms the limitation.
6. Add PostgreSQL-backed negative tests for declared relational constraints, visibility and lifecycle rules; distinguish missing test evidence from a proven schema defect.
7. Resolve the missing migration-discovery metadata for the Title.LineUp association and validate the complete migration chain through an appropriate test path before considering the migration issue closed.
8. Complete the remaining Evidence/provenance scope only after the owner decision is explicit.
9. Address image persistence/recovery and restore gaps only against an approved runtime/storage acceptance contract.
10. Complete browser-level regression coverage for catalog search, pagination, navigation and other accepted user flows.
11. Address security/privacy/audit-control findings only against the accepted requirements and required operational evidence.
12. Correct API readiness coverage so every configured database required by the active API surface is checked, including the catalog database when enabled; keep liveness separate.

For each implementation slice, record the exact branch/head, tests, exact-head CI, merge commit, exact-SHA post-merge validation and any applicable runtime/browser evidence. A build or documentation update alone does not close a product capability.

**Exit criteria:** each accepted remediation is either integrated and validated on the authoritative branch, or remains explicitly open with an owner-approved priority, acceptance criteria and dependency.

### Workstream E — Rebuild the roadmap from atomic acceptance criteria

**Inputs:** completed inventory, accepted decisions, integrated implementation and validation evidence.

Actions:

1. Reconcile Phases 0–9 against actual project scope and the inventory. Split broad or mixed criteria into atomic, comparable, non-overlapping acceptance criteria.
2. Map every criterion to its implementation evidence, tests and required validation level. A design document, scaffold, passing build or open PR is not proof of delivered product behavior by itself.
3. Classify each criterion as Completed (1), Partial (0.5), Pending (0), or parked/deferred/cancelled/exploratory (excluded), using the adopted v1.5.0 rules.
4. Record explicit numerator and denominator for each phase and overall. Calculate overall progress directly across all active criteria; do not average phase percentages.
5. Count shared outcomes once. Record scope additions/removals and their effect on the denominator.
6. Keep Phase 1 and overall percentages withheld until the complete owner-approved active denominator and evidence crosswalk are defensible. The proposed Phase 0 result of 12.5/14 = 89.3% in PR #150 remains a proposal until reviewed and integrated.
7. Separate parked/deferred work from the active queue. Preserve PR #65 and Issue #71 as parked; do not reactivate them implicitly. Keep the Dashboard redesign Issue #66 deferred unless reprioritized.
8. Reorder RP-001–RP-012 only after their dependencies, owner decisions and acceptance criteria are reconciled.

**Exit criteria:**

- Every active roadmap criterion is atomic, assigned to one phase, objectively verifiable and supported by evidence.
- Every phase and overall value is reproducible from the stated numerator/denominator.
- No open/Draft PR is counted as integrated delivery.
- README and roadmap use identical progress values, or omit values when the denominator/evidence is insufficient.

### Workstream F — Synchronize canonical project records and validate

Actions:

1. Update `docs/project-history.md` with significant completed events, exact PR/commit/CI evidence and material corrections; do not turn it into a commit log.
2. Create/maintain `docs/decisions/README.md` and ensure current versus superseded decisions are easy to identify.
3. Replace `docs/project-status.md` only if a current snapshot is needed for branch/workstream/validation handoff; keep it a replaceable snapshot, not a second roadmap.
4. Synchronize `PROJECT_MEMORY.md` with concise current pointers and handoff state. Do not reduce or rewrite memory merely to make it shorter.
5. Update `README.md` last: current identity, scope, actual capabilities, approved future direction, architecture, reproducible progress summary and canonical documentation links.
6. Refresh Issue #149 and roadmap tracking Issue #72 from the final canonical documents.
7. Implement the adopted local Markdown-link validation scope from Repo-Governance v1.5.0 (repository-local file/directory links on PRs to `master` and pushes to `master`). Do not expand this into external-link crawling, heading-anchor validation or general Markdown linting unless separately approved.
8. Run relevant documentation validation and the required code/test/Docker tiers for the changed paths. Verify exact PR head and, after an authorized merge, exact-SHA post-merge validation.

**Exit criteria:**

- README, roadmap, history, decisions, status snapshot (if used), topic documents and working memory agree with the authoritative implementation and owner decisions.
- Local documentation validation passes.
- Required exact-head CI passes; post-merge validation is verified after an authorized merge.
- Issue #149 records coverage, unresolved uncertainty, evidence and the next authorized work.
- No merge, deployment, production migration or branch deletion is inferred from documentation completion.

## 4. Dependency and gate summary

| Gate | Must be true before proceeding |
|---|---|
| G0 — Baseline | Current master SHA, adopted governance baseline and live PR/workflow state are verified. |
| G1 — Inventory complete | All required code, tests, migrations, docs, roadmap, decisions and context areas are assessed; uncertainty is explicit. |
| G2 — Scope/decision resolution | Required owner decisions and non-overlapping acceptance outcomes are explicit. |
| G3 — Documentation reconciliation | Canonical docs are corrected against verified implementation and decisions; duplicate proposals are reconciled. |
| G4 — Roadmap reproducibility | Atomic criteria, statuses, evidence and full active denominator are complete before publishing percentages. |
| G5 — Remediation authorization | Only then may approved code/test remediation slices begin, each through its own authorized PR and validation. |
| G6 — Project closeout | README/history/decisions/status/memory/issues are synchronized and exact validation evidence is recorded. |

Workstreams B and C may prepare documentation changes using already verified findings, but no product implementation begins before G1 and G2. Roadmap percentages are not published before G4. Any implementation item that requires an unresolved owner decision remains blocked.

## 5. Reporting format

For every execution update, report:

- **Workstream / gate**
- **Current status:** Not started / In progress / Blocked / Completed
- **Repository baseline:** branch and exact SHA
- **Evidence:** paths, symbols, tests, PRs and exact workflow runs
- **Changes made:** distinguish proposed branch changes from integrated master state
- **Remaining work / uncertainty**
- **Next actionable step and its dependency**

Do not use a single aggregate percentage for audit completion unless the audit itself has explicit, complete, equal-weight acceptance criteria. Do not imply that roadmap progress measures runtime quality, production readiness or schedule.

## 6. Explicit exclusions and safeguards

- No new feature or product-evolution work before G1 and G2.
- No direct commits to `master`.
- No merge, PR closure, force-push, rebase or branch-protection change without the required authorization.
- No manual branch deletion. The read-only branch inventory is part of Workstream A; branch cleanup is exclusively the prescribed automation after successful exact-SHA post-merge validation.
- No edits to Auth-Gateway, AI-Gateway, MusicHub, Sentinel or Repo-Governance from this Rockpedia workstream.
- No reopening of settled hosting decisions as part of this audit.
- No SignalR fallback or reintroduction.
- No unverified progress percentages or claims of complete context.

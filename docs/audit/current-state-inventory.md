# Rockpedia Current-State Inventory and Audit Register

**Status:** In progress — inventory baseline, not a completion or release report.  
**Audit snapshot:** 2026-12-29  
**Authoritative implementation branch:** `master`  
**Baseline commit:** `6d2e82f2db4450122dd73aa6a59373f5b682e504`  
**Tracking issue:** [#149](https://github.com/marcosbrandi/Rockpedia/issues/149)  
**Adopted shared documentation baseline:** Repo-Governance v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b` (adoption recorded by [PR #131](https://github.com/marcosbrandi/Rockpedia/pull/131)).

> This register consolidates findings from the Rockpedia-only current-state audit. It is intentionally explicit about confirmed facts, suspected/stale material still requiring verification, and uncompleted audit areas. It does not authorize implementation, merge, branch deletion, or changes to another repository.

## 1. Scope and audit rules

### Included

- Rockpedia source code, tests, configuration, workflows and repository documentation.
- Consistency between the implementation on `master`, architecture/domain decisions, README, detailed roadmap and project tracking.
- Rockpedia-local API/UI contracts, persistence behavior, query/request patterns and validation evidence.
- Open Rockpedia PRs only when they affect the interpretation of current project state.

### Excluded from this pass

- Audits or modifications to Auth-Gateway, AI-Gateway, MusicHub, Sentinel or other repositories.
- Cross-repository implementation/contract validation.
- Branch inventory, branch deletion, cleanup-workflow remediation or branch-protection changes. Branch cleanup is explicitly deferred.
- New product features or corrective code implementation before the current-state inventory is complete.
- Hosting/provider reassessment.

### Evidence and status vocabulary

- **Confirmed:** directly observed in the cited Rockpedia source or recorded exact-SHA workflow/PR evidence.
- **Documentation mismatch:** repository documentation contradicts implementation or an accepted project decision.
- **Needs verification:** the evidence identifies a credible issue, but a complete repository-wide check or test crosswalk remains outstanding.
- **Not assessed:** no conclusion is claimed yet.
- **Integrated / validated:** reserved for changes merged into `master` and validated against the exact integrated SHA as required. Open and Draft PRs are not current implementation.

Every material finding should identify its source path, relevant symbol/section, source blob or commit where available, impact, status, and the next verification or correction step. Do not infer absence from a failed or incomplete search.

## 2. Executive summary

The audit has already identified material divergence between current implementation and several architecture/product documents, unresolved domain/UI capability gaps, avoidable request fan-out in administrative/detail views, and legacy development/API examples that no longer describe the current stack.

The README and roadmap still expose legacy functional-progress percentages. They are not reproducible from the currently visible roadmap acceptance criteria and must not be treated as validated progress metrics until the criteria, statuses, numerator and denominator are reconciled under the adopted equal-weight calculation.

The audit is **not complete**. The remaining work is to finish the code/test/API/UI crosswalk, complete repository-wide searches for obsolete transport and legacy configuration references, reconcile every active roadmap criterion against implementation and exact-SHA validation, and record remaining uncertainties. No functional implementation is authorized by this inventory.

## 3. Confirmed findings and evidence register

### DOC-001 — README progress percentages are not reproducible

- **Area:** Project overview / progress reporting
- **Status:** Confirmed documentation issue; recalculation pending.
- **Evidence:** `README.md` (blob `321811aea609260892d8ccaf58e620fa6849be8a`) reports overall progress of 68% and ten phase percentages. The values are described as functional-scope estimates, but a reproducible mapping from atomic acceptance criteria to those percentages has not been established in the audit.
- **Impact:** Readers cannot independently reproduce the reported progress; phase averages or subjective estimates could misstate delivery.
- **Required follow-up:** Reconcile every active roadmap criterion with evidence and status; calculate each phase and overall progress using Completed = 1, Partial = 0.5, Pending = 0; exclude parked/deferred/cancelled/exploratory criteria; publish numerator/denominator; synchronize README only after the roadmap is defensible.
- **Constraint:** Do not invent replacement percentages or change the denominator silently.

### DOC-002 — Detailed roadmap snapshot and percentages are stale

- **Area:** Project roadmap
- **Status:** Confirmed documentation issue; full criterion reconciliation pending.
- **Evidence:** `docs/project-roadmap.md` (blob `d4f21995c1a80ff58867e7277732f50e234a36df`) labels its status snapshot as 2026-12-28 and identifies an older reconciliation baseline `db7ed044efba7d173350cd7e86a31d024d865345`. Its introductory text retains legacy estimates and explicitly says they have not yet been recalculated under the adopted v1.5.0 formula.
- **Impact:** Roadmap status is not a current, reproducible representation of the audited `master` baseline.
- **Required follow-up:** Reconcile all roadmap phases/criteria against baseline `6d2e82f2db4450122dd73aa6a59373f5b682e504`, update exact evidence references, separate active work from parked/deferred items, and then synchronize the README and tracking issue.

### DOC-003 — Architecture overview describes implemented runtime work as not started/proposed

- **Area:** Architecture documentation
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `docs/architecture/README.md` (blob `ceffedc5e673d0279fc32f9942587c29601e294c`) describes runtime implementation as not started and ADR-006 SSE as a proposed prototype pending validation. Rockpedia's SSE/outbox implementation and operational validation are already integrated into `master` (notably PRs #134 and #138, with exact-SHA validation evidence recorded in the roadmap).
- **Impact:** The architecture landing page misrepresents current implementation and validation.
- **Required follow-up:** Rewrite only the current-status statements to distinguish accepted decision, integrated implementation and validated behavior; preserve the original proposal history in the appropriate historical/decision record.

### DOC-004 — Product workflow document contains obsolete pending/proposed statements

- **Area:** Product workflows / domain capability documentation
- **Status:** Confirmed documentation mismatch; section-by-section reconciliation pending.
- **Evidence:** `docs/architecture/product-workflows.md` (blob `ea4c0621a0fb7c5e979c0682819bb91f92d32ce7`, 667 lines) contains statements that UI CRUD/read-first behavior is absent (around line 48), credit roles/catalog subjects/Recording remain open (around lines 220–221), SignalR is proposed/unvalidated and no outbox/notification mechanism exists (around lines 259–261), and Person Songbook / TitleLineUp persistence or UI is deferred (around lines 426, 431 and 500).
- **Impact:** The document combines historical proposals with current behavior without consistently marking what has since been implemented or decided.
- **Required follow-up:** Crosswalk each section against current Domain, Application, Infrastructure, API, Web and tests; classify each statement as current, approved/planned, historical, superseded or unresolved. Preserve decision rationale rather than deleting history wholesale.

### DOC-005 — Catalog search/ranking document retains superseded SignalR/change-capture proposal

- **Area:** Search, ranking and live updates
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `docs/architecture/catalog-search-and-rankings.md` (blob `a02e2db09cf1e3014a53f4187d9508ef06ea0be1`), around line 83, still describes PostgreSQL trigger/change-capture/SignalR work as deferred. The adopted SSE/outbox implementation is integrated and validated.
- **Impact:** The document presents a superseded transport and implementation plan as current.
- **Required follow-up:** Update the current-state description to PostgreSQL outbox + LISTEN/NOTIFY + SSE, with links to the relevant accepted decision and implementation evidence. Keep historical alternatives clearly labelled.

### DOC-006 — Ratings proposal leaves already-decided tier values open

- **Area:** Ratings and collection
- **Status:** Confirmed documentation mismatch; detailed implementation crosswalk pending.
- **Evidence:** `docs/architecture/ratings-and-collection-proposal.md` (blob `1dd68e96293ff6875a91dc1f754ca391f4ab5c8c`), around line 238, says exact tier values remain open, while owner-approved initial tiers and ranking settings implementation are recorded in project decisions/code.
- **Impact:** A proposal document obscures an already-made product decision.
- **Required follow-up:** Verify the exact current values and settings behavior in code/tests, then mark the proposal section as superseded or link the accepted decision and implementation.

### DOC-007 — Domain model document denies implementation that now exists

- **Area:** Domain model / implementation status
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `docs/architecture/domain-model.md` (blob `fc74b596b45feae7ac926d88f93bb8daa2fc5d47`), §13 around line 471, states that no schema, migration, endpoint, UI or runtime has been created/authorized, despite implemented domain and application capabilities.
- **Impact:** The document cannot reliably distinguish its original proposal baseline from current implementation.
- **Required follow-up:** Reconcile every statement in §13 with current code and tests; retain proposal scope as historical context and add current implementation references.

### DOC-008 — Target architecture describes SSE implementation as unmerged Draft work

- **Area:** Target architecture
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `docs/architecture/target-architecture.md` says SSE/outbox implementation remains on an unmerged Draft branch/not integrated into `master`. This is obsolete: SSE/outbox work is integrated and validated on `master`.
- **Impact:** The principal architecture reference gives an incorrect implementation status.
- **Required follow-up:** Correct implementation status and evidence links while retaining the target architecture itself where still valid.

### DOC-009 — Historical source capability assessment is being mistaken for current status

- **Area:** Architecture / source assessment
- **Status:** Confirmed classification issue.
- **Evidence:** `docs/architecture/source-capability-assessment.md` is a dated 2026-12-04 comparison of historical source repositories. It reports Person, ratings and public ranking as missing in Rockpedia, although current Rockpedia contains Person, dashboard aggregation and Title/Song rating-summary use cases.
- **Impact:** A historical comparison can be read as a current capability matrix.
- **Required follow-up:** Mark it prominently as a frozen historical assessment or move it into the history/reference area without losing its provenance. Do not silently rewrite historical findings as if they were current observations.

### DOC-010 — Relational model proposal retains outdated implementation-gate language and examples

- **Area:** Relational model / domain design
- **Status:** Confirmed classification and consistency issue; full model crosswalk pending.
- **Evidence:** `docs/architecture/relational-model-proposal.md` says the implementation gate is not released and that no schema/entity/mapping/migration/API/UI is created by the proposal. It also retains old studio-only/TitleFormat/SignalR shapes and links to an absent `foundation/architecture` path. Related `artist-membership-and-credits.md` retains Duo/Trio identity examples.
- **Impact:** Current and historical design guidance are mixed; some links and examples no longer reflect accepted decisions or implementation.
- **Required follow-up:** Verify current relational model and migration state; classify obsolete examples and gate statements as historical/superseded; repair or remove broken links only after link validation.

### DOM-001 — Artist.Type is not implemented despite an accepted domain decision

- **Area:** Domain model / persistence
- **Status:** Confirmed implementation gap.
- **Evidence:** `src/Rockpedia.Domain/Catalog/Artist.cs` (blob `96940a0d554fcfc973186271b0e59a01d5a4142a`) has no `Type` property; `ArtistConfiguration` (blob `7da4a3daf96b401fb286ce9142a564fbf06f9a8f`) has no corresponding mapping. No property/migration was identified in the inspected implementation. The source XML summary still lists band, group, project, solo artist, duo and trio.
- **Decision context:** Approved values are `Band`, `SoloArtist` and `Project`; Group/Duo/Trio are excluded.
- **Impact:** The domain model and persistence do not yet represent the accepted Artist classification; the code comment also contradicts the decision.
- **Required follow-up:** Complete migration/schema/test crosswalk and establish an explicit default/backfill policy for existing rows before implementation is proposed. Do not infer a safe default.

### UI-001 — Person activity periods can be added/deleted/restored but not edited in the UI

- **Area:** Administrative UI / Person
- **Status:** Confirmed UI capability gap.
- **Evidence:** `PersonsEditor.razor` (blob `fac40f3916ac55ea60c49ffb3825a97b00331093`) exposes Add/Delete/Restore for activity periods but no edit selection/form/save flow. The Application update command and API route exist.
- **Impact:** An update capability exists below the UI boundary but cannot be exercised through the administrative editor.
- **Required follow-up:** Crosswalk command/handler/validator/endpoint/tests and design the UI edit path only after audit completion. Verify whether authorization and concurrency rules are consistent across the layers.

### UI-002 — Person and Artist deleted aliases cannot be rediscovered for restoration

- **Area:** Administrative UI / alias lifecycle
- **Status:** Confirmed defect in list/query contract.
- **Evidence:** Person/Artist alias list queries do not expose an `includeDeleted` option; `AliasQueryHandlers` call `ListPersonAliasesAsync` / `ListArtistAliasesAsync`, and `PersonCreditStores` filters deleted aliases. The editors expose Delete and Restore, but the list path hides deleted aliases. Genre/Role alias endpoints already support `includeDeleted` and their editors expose a “Show deleted records” toggle.
- **Impact:** A deleted Person/Artist alias cannot be found through the corresponding editor to invoke Restore.
- **Required follow-up:** Compare all four alias types end-to-end (API query, handler, store, editor, tests), then align Person/Artist behavior with the established Genre/Role pattern if no domain-specific reason prevents it.

### UI-003 — Administrative editors appear limited to the first 50 records

- **Area:** Administrative UI / pagination
- **Status:** Confirmed limitation in inspected editors; full product decision pending.
- **Evidence:** Person, Artist, Title, Song and Release administrative editors request page 1 with page size 50 and no navigation was identified in the inspected components. Public catalog pages do implement `CatalogPagination`.
- **Impact:** Administrative users may not be able to discover or manage records beyond the first page.
- **Required follow-up:** Inspect each editor's complete loading/filtering path and API pagination contract; verify whether search/filter can reach records outside the first page. Do not generalize this finding to public catalog pages.

### PERF-001 — Artist detail and Artist editor perform per-LineUp member requests

- **Area:** UI/API request efficiency
- **Status:** Confirmed request fan-out pattern; runtime impact not benchmarked.
- **Evidence:** `ArtistDetail.razor` (blob `c5e85224e2885163a9d0d6f1a07cd1855e9281bf`), around lines 175–178, and `ArtistsEditor.razor` (blob `9fe294b880882633dc3b52c4e3753d87a5957d4a`), around lines 346–353, issue one `/line-ups/{id}/members` request per LineUp.
- **Impact:** Request count grows with the number of LineUps.
- **Required follow-up:** Inspect available batch/projection APIs and test coverage; prefer one batched read/projection over per-item requests where the same data can be loaded together. Capture request-count regression tests; do not claim measured latency improvement without a benchmark.

### PERF-002 — Release editor performs per-medium and per-Recording requests

- **Area:** UI/API request efficiency
- **Status:** Confirmed request fan-out patterns; detail-page loader still requires verification.
- **Evidence:** `ReleasesEditor.razor` (blob `4cb9d937b2c5b2785d22221b8f7a8165a571d7d3`), around lines 320–327, issues one tracks request per medium; around lines 469–480, issues one versions request per Recording. `ReleaseDetail.razor` (blob `79b1cbe2700e8209f719eea65e40e73f02f4f52a`) renders track data across media, but its request loader needs a focused check before classifying it as a fan-out defect.
- **Impact:** Administrative request volume scales with nested collection size.
- **Required follow-up:** Inspect API collection endpoints/projections and add bounded request-count tests. Complete the ReleaseDetail loader review separately.

### LEGACY-001 — Contributor and local setup instructions describe an obsolete stack

- **Area:** Developer experience / setup
- **Status:** Confirmed documentation/configuration mismatch.
- **Evidence:** `CONTRIBUTING.md` (blob `725445cb06f5443c151b6141044a0334d9f4c4f3`) refers to .NET 10, Supabase CLI, branches from `main` and Supabase tests. `dev/dev-start.sh` (blob `2148b66641663a115db44bf14116a68e2ac779d0`), `dev/dev-stop.sh` (blob `eb22ada8b6b629dd9b17080fc0ccf847e41918e6`) and `dev/validate-setup.sh` (blob `dadb1f8c1b8042df23e69d0b1d896373bf9243f4`) still reference Supabase CLI and/or .NET 10.
- **Current stack evidence:** `global.json` pins .NET SDK 11.0.100 (blob `568ee5c91401cfc126595155c98277b177329594`); `Directory.Build.props` sets C# 15 (blob `c16cdd3d80810b7cdd9c7c70d2790c74de73dd1b`).
- **Impact:** New contributors may follow invalid setup instructions or use obsolete tools.
- **Required follow-up:** Reconcile Windows-first development instructions and scripts with the actual .NET 11/PostgreSQL/Docker/Aspire workflow. Keep platform-specific scripts only when they remain supported and tested.

### LEGACY-002 — Copilot instructions describe obsolete architecture and tooling

- **Area:** AI-assisted contribution guidance
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `.github/copilot-instructions.md` (blob `710a88ab765dd073eb48c0acaf467693966a54ca`) refers to .NET 10, Supabase Auth/Postgres, GitHub Pages/static WASM, `supabaseJwt` and an old layout.
- **Impact:** Automated contributors may receive instructions that conflict with current architecture and repository policy.
- **Required follow-up:** Rewrite only after the complete architecture and contributor-documentation crosswalk; keep instructions concise and consistent with current canonical docs.

### LEGACY-003 — Postman collection contains legacy routes and Supabase JWT assumptions

- **Area:** API examples / manual testing
- **Status:** Confirmed legacy examples; endpoint compatibility not yet tested.
- **Evidence:** `postman/Rockpedia-API-collection.json` (blob `09c10145fe1180886d98afb708c84a300ee1ff59`) uses legacy `/api/titles`, `/api/releases`, `/api/artists`, `/api/songs` routes and `Bearer {{supabaseJwt}}`.
- **Impact:** API consumers/testers may execute invalid routes or authentication assumptions.
- **Required follow-up:** Compare every collection request against current Minimal API route definitions, authorization policies and a supported token flow; update or clearly archive incompatible requests.

### ARCH-001 — Residual SignalR reverse-proxy configuration remains

- **Area:** Realtime transport / deployment configuration
- **Status:** Confirmed residual configuration; removal decision pending complete repository-wide search.
- **Evidence:** `src/Rockpedia.Web/nginx.conf` (blob `3201ef21b8c332caed4484ce05b976bf99aa1a87`) retains a `/hubs/` proxy block with WebSocket upgrade headers and SignalR/fallback-transport comments. Inspected `Program.cs` sections map dashboard SSE endpoints and show no SignalR setup; `Rockpedia.Web.csproj` has no SignalR client package in the inspected snapshot.
- **Impact:** Dead configuration may confuse operations and future contributors; it could also conceal an overlooked legacy hub dependency if repository-wide search is incomplete.
- **Required follow-up:** Search all source, tests, Docker/Nginx, workflows and docs for `AddSignalR`, `MapHub`, `HubConnectionBuilder`, `Microsoft.AspNetCore.SignalR`, `/hubs` and `negotiate`. Confirm no runtime route/package/test depends on it before proposing removal. SSE remains the approved exclusive transport; SignalR is not a fallback.

## 4. Open PR and tracking interpretation

The audit has previously recorded the following Rockpedia documentation work as proposed, not integrated:

- PR #148 — open documentation/inventory work; its base was reported stale at the time of inspection.
- PR #150 — open Draft documentation/inventory work.
- PR #151 — merged into the audit baseline as `6d2e82f2db4450122dd73aa6a59373f5b682e504`; this PR concerns branch cleanup automation and is outside the active inventory scope.

These PR references must be refreshed from GitHub before any later status report. Their presence does not make their proposed content current implementation. Branch cleanup is deferred and must not be mixed into the remaining Rockpedia product/documentation inventory.

Issue #149 remains the audit tracking thread. Use it for concise progress and links to this canonical register; avoid duplicating the full finding text in issue comments.

## 5. Remaining audit work

The following items are still open. They are work to complete the inventory, not authorization to implement fixes.

1. **Domain and persistence crosswalk**
   - Enumerate domain entities/value objects/configurations and their migrations.
   - Reconcile accepted decisions with entity properties, constraints, indexes, relationships and seed/backfill behavior.
   - Finish the Artist.Type migration/default-policy analysis.
   - Verify relational integrity and delete/restore semantics for Person, Artist, Title, Song, Release, Recording, aliases, credits, memberships and activity periods.

2. **Application and API crosswalk**
   - Map each relevant command/query to handler, validator, store/repository, endpoint, authorization and tests.
   - Verify pagination, filtering, sorting, batch-read contracts and error semantics.
   - Finish Person activity-period update tests and API-to-UI traceability.
   - Verify alias include-deleted/restore contracts for all alias types.

3. **UI crosswalk**
   - Map public catalog and admin screens to their API calls and application capabilities.
   - Verify admin pagination and search reachability beyond the first 50 records.
   - Complete ReleaseDetail loader analysis.
   - Inventory loading/error/empty states, edit/restore workflows, and duplicate request paths.

4. **Query and request efficiency**
   - Search all Blazor components and Application/Infrastructure data access for per-item HTTP/database loops.
   - Distinguish true N+1/fan-out from legitimate single-entity lookups.
   - Identify existing batch endpoints/projections and missing tests.
   - Record measured query/request counts only where automated tests or instrumentation provide evidence.

5. **Realtime and infrastructure remnants**
   - Complete repository-wide SignalR/hub/negotiate search.
   - Verify PostgreSQL outbox lifecycle, retention, listener reconnection/health, SSE authorization, cancellation/disposal, multi-replica behavior and test coverage against current code.
   - Distinguish CI smoke/soak evidence from production operational evidence.

6. **Tests and validation map**
   - Inventory unit, integration, browser, contract and workflow tests by feature/capability.
   - Link each roadmap criterion to the tests and exact-SHA workflow runs that support it.
   - Identify untested behavior without inferring test absence from a single failed search.
   - Record validation gaps and flaky/blocked checks separately from product implementation gaps.

7. **Documentation and roadmap reconciliation**
   - Classify each architecture/product document as current normative, current descriptive, proposal, historical/reference or superseded.
   - Repair obsolete links and outdated contributor/setup/API examples after the code crosswalk is complete.
   - Rebuild atomic roadmap criteria, statuses and evidence; calculate progress from the exact denominator and numerator.
   - Synchronize README, roadmap and Issue #149 only after reconciliation.

## 6. Audit completion criteria

The current-state inventory is complete only when all of the following are satisfied:

- [ ] Domain entities, value objects, configurations and migrations are inventoried and reconciled.
- [ ] Application commands/queries, handlers, validators, stores and API endpoints are mapped for all active product areas.
- [ ] Public and administrative UI flows are mapped to API/Application capabilities.
- [ ] Unit, integration, browser and workflow test coverage is cross-referenced with the relevant capabilities.
- [ ] Query/request fan-out review is complete across UI and data-access layers.
- [ ] Realtime/SSE implementation and all residual SignalR references are fully cross-checked.
- [ ] Repository configuration, contributor instructions and API examples match the current stack and routes.
- [ ] Architecture/product docs are classified and every material current-state contradiction is logged.
- [ ] Every active roadmap criterion has objective acceptance evidence and a defensible status.
- [ ] README/roadmap progress is reproducible using the adopted equal-weight formula, or percentages are omitted until it is.
- [ ] Tracking issue #149 links to this register and reflects the remaining actionable queue.
- [ ] All remaining uncertainties and unverified claims are explicitly listed.

Completion of this checklist means the inventory is ready for review. It does not itself authorize feature implementation, merges, branch deletion or changes outside Rockpedia.

## 7. Change log

- **2026-12-29:** Initial consolidated register created from the Rockpedia-only audit findings recorded in Issue #149 and the prior code/document inspections. Baseline fixed at `master` commit `6d2e82f2db4450122dd73aa6a59373f5b682e504`. Audit remains in progress; no product fixes are included in this document.

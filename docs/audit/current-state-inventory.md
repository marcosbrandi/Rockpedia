# Rockpedia Current-State Inventory and Audit Register

**Status:** In progress — inventory baseline, not a completion or release report.  
**Audit snapshot:** 2026-12-29  
**Authoritative implementation branch:** `master`  
**Baseline commit:** `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`  
**Tracking issue:** [#149](https://github.com/marcosbrandi/Rockpedia/issues/149)  
**Execution plan:** [Codebase–roadmap–documentation alignment plan](alignment-execution-plan.md)  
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
- Branch deletion, cleanup-workflow remediation or branch-protection changes. A read-only remote-branch inventory and integration/cleanup-eligibility classification are included; any deletion remains exclusively automated under the adopted workflow.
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

The audit has identified material divergence between current implementation and several architecture/product documents, unresolved domain/UI capability gaps, avoidable request/query fan-out, and legacy development/API examples that no longer describe the current stack.

Confirmed current-master gaps include: Artist.Type absent despite an accepted three-value decision; Person activity-period update missing from the editor and without focused update tests, with separate delete/restore lifecycle tests also missing (TEST-008); deleted Person/Artist aliases and primary/child catalog records not recoverable through current list queries; incomplete lifecycle regression coverage for Person/Artist aliases, primary entities, Release/Recording children, Person activity periods, relationship records and auxiliary catalogs (TEST-005–TEST-010); no admin page navigation; unbounded comment reads and no report/review workflow on master (candidate work is parked in diverged Draft PR #65); and no persistent/shared API image-storage volume in the current AppHost configuration, and no user-reachable restore path for soft-deleted images. Authentication remains fail-closed outside Development, but the approved Rockpedia-owned BFF is not implemented; legacy public GET routes remain mapped alongside the new catalog API. MudBlazor's JS asset is included without a completed component-level interop exception matrix.

The audit also identified request/query fan-out and full-data materialization across LineUp members, Release media/tracks, Recording versions, multi-image upload, Genre assignments, Recording/Release associations, multi-ID create validation, ingestion promotion and merge workspace loading. These are source-level findings, not measured latency claims. The persistence crosswalk confirmed that Release/Recording/Track composite constraints are declared in EF configuration and migrations but lack negative PostgreSQL regression tests (TEST-004), and that Community comment target integrity and CatalogImage owner/primary constraints (TEST-016), Person/membership/credit/activity and Genre relationship constraints (TEST-017), plus Artist/Person descriptive-field CHECK constraints (TEST-018), AgentDefinition/IngestionRun persistence constraints (TEST-019), and AuditEvent/AccessLog CHECK and uniqueness constraints (TEST-020), also lack PostgreSQL violation tests; it also found that `AddTitleLineUpAssociation` is missing EF migration-discovery metadata, so its schema change is omitted from the discovered migration sequence (MIG-001). No inspected CI/test/runtime path applies the full CatalogDbContext migration chain (TEST-015). Dashboard full-snapshot aggregation and image durability are tracked separately from N+1. The focused security pass also confirmed that forwarded-header trust lists are cleared (SEC-002), allowing forwarded values from any peer contrary to the approved trust-nothing-by-default rule; access logging lacks the approved Q10 raw-data retention/anonymization lifecycle and production privacy gate (SEC-003); and Q9 audit operations lack the daily external checkpoint, partition/retention and database-privilege controls (AUDIT-001). The API composition crosswalk found no missing handler or store-port registrations, but identified untested HTTP-level endpoint families for LineUp lifecycle, Artist/Person/LineUp Discography/Songbook and Admin ranking settings (TEST-021), TitleSong/Genre/SongCredit/Person activity routes (TEST-022), and GlobalSearch plus successful ingestion lifecycle routes (TEST-023). Title/Song core mutation and search/detail route coverage is also incomplete (TEST-025); Release/Recording HTTP coverage remains limited to one integrated happy-path scenario (TEST-026). Community rating/collection/ranking-tier PostgreSQL constraint coverage is also missing (TEST-027). Deployment reachability and privacy/legal sign-off remain unverified.

Several older audit claims were withdrawn after current-source verification: CatalogApiClient automatically injects Development Admin visibility flags for catalog GETs (including Source/Evidence and image metadata/gallery); LineUp/member period editing, Person+solo Artist creation, Evidence edit/restore, CatalogReference UI, Release date/Track prefill and Title tracklist batching already exist. Do not reintroduce these as open gaps.

The README and roadmap still expose legacy functional-progress percentages. They are not reproducible from the currently visible roadmap acceptance criteria and must not be treated as validated progress metrics until atomic criteria, statuses, evidence, numerator and denominator are reconciled. The adopted v1.5.0 formula is already normative: equal-weight criteria, Completed = 1, Partial = 0.5, Pending = 0, with parked/deferred/cancelled/exploratory criteria excluded. No replacement percentage is calculated until the roadmap evidence and active denominator are defensible.

The adopted documentation standard is also not fully reflected in the current `master` structure: `docs/project-history.md` and `docs/decisions/README.md` are absent. Open PRs #148 and #150 both propose the same `docs/project-history.md`, but neither is integrated and neither adds the missing decision index; their duplicate history proposal requires reconciliation rather than a third copy (DOC-032).

The current register contains **107 uniquely numbered findings/corrections**, including 27 test-evidence findings and two operations findings (OPS-001/OPS-002), plus one governance-configuration finding (GOV-001); an independent scan found no duplicate IDs. A read-only branch/ruleset check found 22 remote branches, only `master` protected by active ruleset `29373490`, and zero non-master branches eligible for the adopted automated cleanup. All 21 non-master branches are currently unprotected; GOV-001 records the conflict between the owner-specific active-work-branch protection requirement and the cleanup workflow's protected-branch exclusion and missing Administration permission. No branch or GitHub setting was changed. PERF-009 records sequential per-file uploads in the multi-image UI; it is not a database N+1 or measured latency claim.

The proposal review also found that PR #150's Phase 2 correctly parks the geographic Place hierarchy under the owner-approved no-Place V1 decision, while its Phase 0 P0-05 remains compound and must be split before accepting the proposed 89.3% denominator. PR #148's memory audit is a useful structural map, but its proposed 404-line reduction is not semantically approved; the unique information and current cross-project decisions still require review.

The audit is **not complete**. The remaining work is to finish the entity/configuration/migration/test crosswalk, verify the uncovered PostgreSQL relational constraints and bounded-query tests, reconcile every active roadmap criterion against implementation and exact-SHA validation, and record remaining uncertainties. No functional implementation, merge or branch cleanup is authorized by this inventory.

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
- **Required follow-up:** Reconcile all roadmap phases/criteria against baseline `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`, update exact evidence references, separate active work from parked/deferred items, and then synchronize the README and tracking issue.

### DOC-003 — Architecture overview describes implemented runtime work as not started/proposed

- **Area:** Architecture documentation
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `docs/architecture/README.md` (blob `ceffedc5e673d0279fc32f9942587c29601e294c`) describes runtime implementation as not started and ADR-006 SSE as a proposed prototype pending validation. Rockpedia's SSE/outbox implementation and operational validation are already integrated into `master` (notably PRs #134 and #138, with exact-SHA validation evidence recorded in the roadmap).
- **Impact:** The architecture landing page misrepresents current implementation and validation.
- **Required follow-up:** Rewrite only the current-status statements to distinguish accepted decision, integrated implementation and validated behavior; preserve the original proposal history in the appropriate historical/decision record.

### DOC-004 — Product workflow document contains obsolete pending/proposed statements

- **Area:** Product workflows / domain capability documentation
- **Status:** Confirmed documentation mismatch; section-by-section reconciliation pending.
- **Evidence:** `docs/architecture/product-workflows.md` (blob `ea4c0621a0fb7c5e979c0682819bb91f92d32ce7`, 667 lines) contains statements that UI CRUD/read-first behavior is absent (around line 48), credit roles/catalog subjects/Recording remain open (around lines 220–221), SignalR is proposed/unvalidated and no outbox/notification mechanism exists (around lines 259–261), and Person Songbook eligibility plus the old many-to-many `TitleLineUp`/`TitleLineUpSong` model remain pending (around lines 426, 431 and 500). Current owner decisions and implementation instead define Person Songbook by explicit SongCredit and a single optional `Title.LineUpId`; Person and Line-up Discography/Songbook pages and API/read stores are implemented. It also retains the obsolete `TitleFormat` term in the release/tracklist workflow (around line 415), despite the current model using `TitleType` plus Release-level `ReleaseFormat`.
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
- **Evidence:** `docs/architecture/ratings-and-collection-proposal.md` (blob `1dd68e96293ff6875a91dc1f754ca391f4ab5c8c`), around line 238, says exact tier values remain open, while owner-approved initial tiers and ranking settings implementation are recorded in project decisions/code. `docs/architecture/product-workflows.md` (blob `ea4c0621a0fb7c5e979c0682819bb91f92d32ce7`) repeats the stale “exact tier values remain open” statement around line 78, even though the same document lists the owner-approved initial defaults around line 443.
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

- **Area:** Domain model / persistence / API / UI
- **Status:** Confirmed implementation gap; backfill policy remains unresolved.
- **Evidence:** `Artist.cs` (blob `96940a0d554fcfc973186271b0e59a01d5a4142a`) has no Type property; `ArtistConfiguration.cs` (blob `7da4a3daf96b401fb286ce9142a564fbf06f9a8f`) has no Type mapping; the current migration directory contains no Artist.Type migration and the model snapshot has no corresponding property. The XML summary still lists group/duo/trio, which conflicts with the accepted values `Band`, `SoloArtist`, `Project`. The conceptual `domain-entity-catalog.md` (blob `0d896220d08cb1b357f71d1a7fdfad144ef9469f`) still lists a candidate `ArtistKind` with `Other`, which is also superseded by the owner-approved three-value decision.
- **Decision context:** Approved values are `Band`, `SoloArtist` and `Project`; Group/Duo/Trio are excluded. The same owner decision defines `Person.ArtistId` as a link only to an individual/solo Artist identity, not a band or project. The Application `ArtistResult`/`CreateArtistCommand`, API `CreateArtistRequest`/detail DTOs and `ArtistsEditor` create/edit forms also have no type field or selector; creation sends only name and optional descriptive fields.
- **Backfill evidence refinement:** The current `CatalogDbContext` model configurations seed controlled reference data (TitleType, Genre, Role/RoleContext and ReleaseFormat), but `ArtistConfiguration` has no `HasData` seed. Current catalog Artist creation is through `ArtistStore` and `IngestionStore`; the only sample Artist seeder found is LEGACY-005 and writes to the separate legacy `RockpediaDbContext`. No repository-backed current-catalog Artist dataset or deployed database row inventory is available in this audit, so the number and nature of existing rows remain unverified. `PersonCommandHandlers.ValidateLinkTargetAsync` checks that the Artist exists and is not already linked, but cannot verify that it is a `SoloArtist`; `CreatePersonCommand` with `SoloArtistName` creates an Artist and links it without a persisted type. `PersonSoloArtistTests` verifies atomic creation/linking and one-to-one behavior using test doubles, not the missing kind invariant. The create workflow and `PersonSoloArtistTests` therefore prove the one-to-one link flow only; they cannot prove the accepted solo-kind restriction.
- **Impact:** The accepted three-kind Artist distinction is not represented or enforceable in the current model, persistence, API or UI. The related Person.ArtistId invariant can enforce one-to-one linkage but cannot enforce that the linked Artist is an individual/solo identity; a Person can currently be linked to any existing Artist kind because no kind is stored.
- **Required follow-up:** After audit completion, define the existing-row backfill using actual stored Artist records; no safe default can be inferred from the current schema alone. Then add the domain property, constrained persistence mapping, migration/backfill, API contract and editor behavior; enforce that `Person.ArtistId` can target only a `SoloArtist` in both create-and-link and later link/replace handlers; and add domain/Application/PostgreSQL/API tests for the kind invariant and existing one-to-one constraint. Do not silently classify all existing Artists as one type.

### UI-001 — Person activity periods can be added/deleted/restored but not edited in the UI

- **Area:** Administrative UI / Person
- **Status:** Confirmed UI capability gap.
- **Evidence:** `PersonsEditor.razor` (blob `fac40f3916ac55ea60c49ffb3825a97b00331093`) exposes Add/Delete/Restore for activity periods but no edit selection/form/save flow. The Application update command and API route exist.
- **Impact:** An update capability exists below the UI boundary but cannot be exercised through the administrative editor.
- **Required follow-up:** Crosswalk command/handler/validator/endpoint/tests and design the UI edit path only after audit completion. Verify whether authorization and concurrency rules are consistent across the layers.

### UI-002 — Person and Artist deleted aliases cannot be rediscovered for restoration

- **Area:** Administrative UI / alias lifecycle
- **Status:** Confirmed defect in list/query contract.
- **Evidence:** The four alias families were compared across API, Application, Infrastructure and editor code. Person/Artist alias GET routes in `CatalogPersonEndpoints.cs` accept `includeUnpublished` but do not accept `includeDeleted`; `includeUnpublished` controls Draft/Archived visibility and is not a soft-delete filter. `AliasQueryHandlers` call `ListPersonAliasesAsync`/`ListArtistAliasesAsync`, and `PersonCreditStores` unconditionally filters `!IsDeleted` for both. `PersonsEditor` and `ArtistsEditor` call those list routes without query parameters and expose Restore buttons only on returned aliases, so deleted aliases cannot be discovered. By contrast, Genre/Role alias GET routes accept `includeDeleted`, their stores apply it conditionally, and `GenresEditor`/`RolesEditor` expose a “Show deleted records” toggle and pass the flag when loading aliases. The corresponding Genre/Role restore tests exist; Person/Artist alias lifecycle test gaps remain TEST-005.
- **Impact:** A deleted Person/Artist alias cannot be found through the corresponding editor to invoke Restore; active aliases may display a Restore action that cannot succeed.
- **Required follow-up:** Align Person/Artist alias query contracts and editors with the established Genre/Role `includeDeleted` pattern, unless an explicit domain reason prevents it; add PostgreSQL restore/collision tests under TEST-005. Do not treat `includeUnpublished` as equivalent to `includeDeleted`.

### UI-003 — Administrative editors have no page navigation for broad result sets

- **Area:** Administrative UI / pagination
- **Status:** Confirmed navigation limitation; search can still locate matching records beyond the initial page.
- **Evidence:** `ArtistsEditor` (blob `9fe294b880882633dc3b52c4e3753d87a5957d4a`), `PersonsEditor` (`fac40f3916ac55ea60c49ffb3825a97b00331093`), `TitlesEditor` (`94c8592f8d61d6baeb1bb738eadd6451dd745cbc`), `SongsEditor` (`8b7310ad1212961d8dc2f1708bb0f72c6499bf98`) and `ReleasesEditor` (`4cb9d937b2c5b2785d22221b8f7a8165a571d7d3`) request page 1 with page size 50. Their search inputs are passed to store queries, so a matching search can find a record outside the unfiltered first page. No page navigation control was identified in these editors. Public catalog pages do implement `CatalogPagination`.
- **Impact:** Administrators cannot browse subsequent pages or inspect the full unfiltered list in the UI; search is a workaround, not full pagination.
- **Required follow-up:** Decide whether administrative lists need page navigation, then implement consistent page/count controls and test next/previous navigation. Do not report this as an absolute inability to locate records beyond the first 50, and do not generalize it to public catalog pages.

### UI-004 — Soft-deleted primary and child catalog records cannot be recovered through the current editor lists

- **Area:** Administrative lifecycle / recovery
- **Status:** Confirmed cross-cutting UI/API query gap, with an additional mismatch between child Restore buttons and active-only lists.
- **Primary entities:**
  - ArtistStore.SearchAsync in ArtistStore.cs (blob dfd6be9ddf5e46afc7cc0fb016e0c80a0814d7f1), PersonStore.SearchAsync in PersonCreditStores.cs (blob 29956035eb8780d20aae4342e8854ca3ad0b8716), TitleStore/SearchAsync and SongStore/SearchAsync in CatalogStores.cs (blob 79f35189ae0096bb1a76b3c753364919cb9d4cbf), ReleaseStore.SearchAsync and RecordingStore.ListBySongAsync in ReleaseRecordingStores.cs (blob e92b5b416ff1fb575288a15d13c12ed90312e02c) unconditionally filter deleted rows and expose no includeDeleted parameter.
  - ArtistsEditor, PersonsEditor, TitlesEditor, SongsEditor, ReleasesEditor and RecordingsEditor use LifecycleButtons for primary records. LifecycleButtons renders Restore only when IsDeleted is true, but the list queries only return non-deleted records. The Restore branch is therefore unreachable through these editors.
- **Child/relationship records:**
  - LineUp and LineUpMember list queries filter deleted rows; ArtistsEditor has Restore actions for returned LineUp/member items, but those items are active.
  - TitleSong list query filters deleted rows; TitlesEditor displays a Restore action for each returned active tracklist entry.
  - Title/Song credit lists filter deleted rows; CreditsEditor displays Restore actions for returned active credits.
  - Person activity-period list filters deleted rows; PersonsEditor displays Restore actions for returned active periods.
  - RecordingVersion list explicitly uses includeDeleted:false; ReleaseMedium list uses includeDeleted:false; Track read rows filter !IsDeleted. ReleasesEditor/RecordingsEditor nevertheless display Restore actions for the returned active media/tracks/versions.
  - GenreAssignmentEditor also displays Restore actions while its collection query returns active assignments only.
- **Impact:** Deleted records cannot be discovered for restoration. For primary entities, the conditional Restore control never appears. For child records and aliases, a Restore button can appear beside an active row and fail because the record is not deleted; it does not provide a route to discover the deleted record. This is an administrative recovery-path defect, not a public visibility issue.
- **Scope exclusions:** Auxiliary catalog editors Genre, Role, TitleType, PersonActivityType and ReleaseFormat, plus Source/Evidence, have includeDeleted support and visible deleted-record toggles in the inspected current source. Do not report those as part of this finding. Person/Artist aliases remain separately tracked in UI-002 because their list contracts do not expose includeDeleted.
- **Required follow-up:** Design a consistent Admin-only deleted-record recovery path for primary entities and child records, either through includeDeleted query support or dedicated recovery lists. Keep public reads filtered. Add end-to-end tests proving soft-delete → discover → restore → visible again for each supported entity family; do not treat the presence of a Restore button alone as coverage.

### COMM-001 — Public comment list on master is unbounded and has no pagination

- **Area:** Community UI / API / query efficiency
- **Status:** Confirmed gap on current master; a complete candidate implementation exists only in unmerged Draft PR #65.
- **Evidence:**
  - Current CommunityEndpoints.cs (blob 721e23362e4c79a50ae26d9ff3c7f8de56d24f51) maps GET /api/community/comments without cursor, page-size or sort-direction parameters.
  - Current CommunityUseCases.cs (blob 89a3948f8e8ea1ac601ce6169df59ecc228b1b08) defines ListCommentsQuery without pagination fields and calls ICommunityStore.ListCommentsAsync returning the entire list.
  - Current CommunityStore.cs (blob c4800c0a56e384c81b88f49239a68647b94617c5) orders comments and calls ToListAsync with no Take/cursor bound. CommentsSection.razor (blob aa6f95229f441f142cfdafdc6ccc715ebbe69337) loads and renders all returned comments.
  - Owner-approved community design requires bounded, paginated comment lists. Draft PR #65 contains cursor-bound 20-item keyset pagination, newest-first by default, optional oldest-first, visibility filtering before pagination, and PostgreSQL-backed HTTP cursor tests. This code is not present on master.
- **Impact:** Public comment read cost and DOM size grow with the full comment count for a target; no continuation contract bounds the response.
- **Required follow-up:** Review the PR #65 implementation against current master after its stale/diverged base is reconciled. Do not implement a second pagination solution or merge the old branch without rebase, current-head CI and review. Preserve the owner-approved cursor integrity/key-ring requirements.

### COMM-002 — Comment and catalog reporting/review workflows are absent from master

- **Area:** Community reports / moderation workflow
- **Status:** Confirmed product gap on current master; a substantial implementation is parked in Draft PR #65.
- **Evidence:**
  - Current CommunityEndpoints.cs maps rating, collection, comment create/edit/delete and hide/unhide routes, but repository-wide search finds no CommentReport, CatalogInformationReport, report submission, reporter history, reconsideration or Admin report-review model/handler/endpoint in master.
  - Current CommunityUseCases.cs contains rating, collection and comment command/query types only; current CommunityStore.cs persists comments but no report entities.
  - Draft PR #65 adds CommentReport and CatalogInformationReport Domain entities, Application submit/reconsider/review handlers, typed PostgreSQL persistence and append-only review history, reporter and Admin APIs, MyReports and CommunityReports pages, safe-text rendering, and corresponding Domain/Application/API/PostgreSQL tests. Its latest documented validation passed on its own stale head, not on current master.
  - The roadmap Phase 5 correctly says the report/moderation expansion in PR #65 is parked and is not part of master. The PR remains Draft/open/unmerged and GitHub reports a dirty merge state against its original base.
- **Impact:** The current master supports basic comments and direct Admin hide/unhide/delete, but not user-submitted comment/catalog reports, reporter history/reconsideration, or a private Admin review queue. These capabilities must not be reported as implemented until PR #65 (or a reviewed replacement) is integrated.
- **Required follow-up:** Treat PR #65 as the candidate implementation and perform a full current-master rebase/diff review after the inventory is complete and with explicit authorization. Revalidate all tests, migrations, workflow and production fail-closed behavior on the resulting exact head. Do not merge the existing diverged branch as-is.

### UI-005 — Withdrawn: image metadata and gallery reads receive the Development Admin visibility flag automatically

- **Area:** Images / administrative UI visibility
- **Status:** False positive withdrawn after tracing the shared API client.
- **Evidence:**
  - PrimaryImage.razor (blob 1051d71bc6bbf76709ab7967603ea646227dd161) calls CatalogApiClient.TryGetAsync for the metadata route.
  - PrimaryImageEditor.razor (blob 9f7a51d7c18f5c9a4b952a1bd84d16b084e808f8) and ImageGallery.razor (blob ec1034c7bd1159d656cc7da20f0f31157c01437e) use CatalogApiClient.GetListAsync for gallery metadata.
  - CatalogApiClient.cs (blob 8af65cec3bcd2fdabeb67c66285b6d784172e11c) applies WithUnpublished(url, true) in GetAsync, GetListAsync and TryGetAsync. For authorized Development Admin mode it appends includeUnpublished=true to all GET URLs under /api/catalog/, unless explicitly disabled or already supplied.
  - CatalogImageEndpoints.cs accepts the flag and resolves the Development Admin actor through CatalogEndpointSupport.ReadActor.
- **Correction:** The fact that the component source does not spell out includeUnpublished on the metadata/gallery URL is not a defect; the shared client injects it. The earlier UI-005 claim is withdrawn. Do not add redundant query parameters to these components or weaken the shared client.
- **Separate issue retained:** Image bytes use local disk and have no persistent API-container volume configured in the inspected AppHost; that durability concern remains tracked independently as IMG-001.

### IMG-001 — Image bytes use local container disk without a configured persistent API volume

- **Area:** Image persistence / runtime durability
- **Status:** Confirmed storage implementation; no persistent-volume wiring is present in the inspected repository/AppHost configuration. Any external runtime override remains unverified.
- **Evidence:**
  - `LocalDiskImageStorage.cs` (blob `e85cdc98961b32417241574d33224d3b7624f11c`) writes content-addressed image blobs to the configured local root, using a temporary file followed by an atomic move; it protects against path traversal and deduplicates identical content.
  - `Rockpedia.Api/Program.cs` (blob `d1a0353dad1d3f9c53be41edbb363865df4cff96`) defaults `Images:StoragePath` to `{ContentRootPath}/App_Data/images` unless explicitly configured.
  - `Rockpedia.AppHost/Program.cs` (blob `e61334668798d31766d035c75732fa4e11aad55d`) configures a PostgreSQL data volume but does not configure a persistent volume or shared storage path for the API image directory. No `Images:StoragePath` override or Compose volume mapping for image bytes was found in the repository search.
  - `LocalDiskImageStorageTests.cs` (blob `be8d6f348d1b83401fcf6dd94e24aa83937ee861`) verifies local Save/Open/Delete round-trip behavior. `CatalogEndpointTests.cs` (blob `9b3fe9d5f0813fb59e39cc96edcde21aeb2f0871`) uses a temporary `Images__StoragePath` and covers API upload, public/Admin Draft reads, ETag, gallery add/list/reorder/primary/remove and production fail-closed behavior; it does not verify persistence across container recreation or shared visibility across replicas.
  - `ImageUseCases.cs` (blob `98af399074f1b394653fa64b2e6d4350a2befd0f`) explicitly retains bytes when metadata is soft-deleted/replaced so restore and content deduplication continue to work; blob cleanup is described as future maintenance, and no scheduled reference-aware cleanup path was identified.
  - The storage implementation's own summary says the configured directory becomes a Compose volume in the final phase or the implementation is swapped behind `IImageStorage`; that wiring is not present in the inspected AppHost.
- **Impact:** Unless the runtime supplies an external mounted path through `Images:StoragePath`, PostgreSQL can retain image metadata/storage keys while bytes live in the API container's writable layer. Recreating/replacing the API container can then orphan image metadata or lose image bytes; separate API replicas would not automatically share locally written files.
- **Required follow-up:** Verify the effective `Images:StoragePath` in the actual runtime. If it is not already a persistent/shared mount, configure one behind the existing local-disk abstraction and add a restart/read-back test plus a multi-replica visibility test before treating image persistence as complete. Do not reassess hosting providers; this is a repository runtime-wiring gap.

### IMG-002 — Image soft-delete has no restore command, API route or Admin recovery list

- **Area:** Image lifecycle / soft-delete recovery
- **Status:** Confirmed implementation gap between Domain and Application/API/UI.
- **Evidence:**
  - `CatalogImage.cs` (blob `79b68a5cb09f84f35a92cd3d5279c11873c112f7`) defines `Restore(DateTimeOffset)` as a domain operation.
  - `ImageUseCases.cs` (blob `98af399074f1b394653fa64b2e6d4350a2befd0f`) exposes upload, update-credit, reorder, set-primary and soft-delete commands, but no restore command. Its `IImageStore` contract has only live-image lookups.
  - `ImageStore.cs` (blob `4ada2ddaba29a030ffaccff4bd3635ac37831b43`) filters `!IsDeleted` from live owner/ID queries and has no deleted-image list/recovery query.
  - `CatalogImageEndpoints.cs` (blob `e19e042712363428c58464d47ee23c6cdaaf3474`) maps upload/update/order/primary/delete and read routes, but no restore route.
  - `PrimaryImageEditor.razor` (blob `9f7a51d7c18f5c9a4b952a1bd84d16b084e808f8`) loads only the live gallery and offers soft-delete, with no “show deleted” toggle or Restore action.
  - `CatalogEndpointTests.cs` covers gallery removal but has no restore scenario; `ImageHandlerTests.cs` covers upload/update/order/primary/delete but no restore handler exists to exercise.
  - The Application comment says soft-deleted image bytes are retained so an image can be restored, but no user-reachable restore path exists in the inspected layers.
- **Impact:** An Admin can soft-delete an image, but cannot rediscover or restore it through the current API/UI even though the Domain supports restoration and the blob is retained.
- **Required follow-up:** Add an Admin-only deleted-image query, restore command/endpoint and editor recovery UI. Test primary-image replacement, gallery ordering, owner visibility, duplicate content-addressed blobs and restore behavior. Keep this separate from the withdrawn UI-005 false positive and the persistent-volume concern (IMG-001).

### IMG-003 — Agent-proposed image workflow is not represented in the current ingestion contract

- **Area:** Image/media workflow / intelligent-ingestion boundary
- **Status:** Roadmap-pending capability; not an existing manual image CRUD defect.
- **Evidence:**
  - docs/project-roadmap.md Phase 3 asks to confirm the workflow for images suggested by ingestion/agents and administrative approval, separately from delivered manual CRUD.
  - src/Rockpedia.Domain/Ingestion/IngestionRun.cs defines IngestionItemKind as ArtistDetails, Person, Title, Song, LineUp, LineUpMember, Credit and Evidence; there is no Image item kind.
  - IngestionProposalValidator.cs validates source-backed catalog proposal items but has no image payload kind or image-content reference contract.
  - Manual Admin image upload/gallery workflows are implemented through CatalogImageEndpoints, ImageUseCases and PrimaryImageEditor; these do not establish an agent image suggestion/review workflow.
- **Impact:** The roadmap's image-agent acceptance item has no current proposal contract, review state or promotion path. This should not be mistaken for a defect in the already-delivered manual image CRUD.
- **Required follow-up:** Decide whether agent image suggestions remain deferred or require a separate proposal type, safe content acquisition/validation, source attribution, Admin review and explicit promotion. Do not add image ingestion to the current flow by inference.

### PERF-001 — Artist detail and Artist editor perform per-LineUp member requests

- **Area:** UI/API request efficiency
- **Status:** Confirmed UI request fan-out.
- **Evidence:** `ArtistDetail.razor` (blob `c5e85224e2885163a9d0d6f1a07cd1855e9281bf`) and `ArtistsEditor.razor` (blob `9fe294b880882633dc3b52c4e3753d87a5957d4a`) loop over LineUps and issue one `/line-ups/{id}/members` request per LineUp. The inspected API exposes a per-LineUp member read; no Artist-wide batch member read was identified in the endpoint set.
- **Impact:** HTTP request volume grows with the number of LineUps for an Artist.
- **Required follow-up:** Add or reuse a batch read model for all members of an Artist and validate bounded HTTP request counts. Do not conflate this UI fan-out with an N+1 SQL claim without database query instrumentation.

### PERF-002 — Release editor and detail page issue per-child collection requests

- **Area:** UI/API request efficiency
- **Status:** Confirmed UI request fan-out; backend per-medium tracklist query itself is bounded.
- **Evidence:**
  - `ReleasesEditor.razor` (blob `4cb9d937b2c5b2785d22221b8f7a8165a571d7d3`) issues one tracks request per medium during selected Release reload and one RecordingVersion request per Recording when loading Recording data.
  - `ReleaseDetail.razor` (blob `79b1cbe2700e8209f719eea65e40e73f02f4f52a`) loads Release media, then loops through each medium and issues `GET /api/catalog/release-media/{mediumId}/tracks`.
  - The API exposes a per-medium tracks endpoint in `CatalogReleaseRecordingEndpoints.cs` (blob `c34310ea28cdd5ae3f323f44b21411c0f8a3ca5f`). The PostgreSQL test `ReleaseTracklistBatchPostgresTests.TracklistReadUsesFixedQueryCountAndPreservesPublicAndAdminVisibility` (blob `06196aeea591189e94636ee877d1ce09a7d23514`) proves that each medium's tracklist is loaded with a fixed four reader commands, independent of track count. It does not eliminate the UI's one HTTP request per medium.
- **Impact:** HTTP request count grows with the number of media/Recordings; backend query count per medium is bounded and should not be mislabeled as an N+1 SQL query.
- **Required follow-up:** Consider a batch endpoint returning all tracks grouped by ReleaseMedium (or an equivalent Release detail projection) and a batch RecordingVersion read, then verify with request-count tests. Keep existing per-medium SQL bounded-query tests. Do not assume the API already offers a Release-wide tracklist endpoint.

### PERF-003 — Release media query performs one database lookup per medium format

- **Area:** Application/Infrastructure query efficiency
- **Status:** Confirmed database N+1 pattern; runtime impact not benchmarked.
- **Evidence:** `src/Rockpedia.Application/ReleaseRecording/ReleaseRecordingUseCases.cs` (blob `ba77a515acbf5209fa35eb68651f551fde58d353`), `ListReleaseMediaQuery` handler around lines 2205–2228, loads the media collection once and then loops over every medium, awaiting `releaseStore.FindFormatByIdAsync(...)` for each row.
- **Impact:** Database round trips grow with the number of ReleaseMedia rows in a Release.
- **Required follow-up:** Replace per-medium lookups with a single projection/join or one batched format read and an in-memory ID map. Add a query-count regression test that remains bounded as the number of media grows. Keep soft-deleted format visibility semantics intact.

### PERF-004 — Title/Song genre listing performs one database lookup per assignment

- **Area:** Application/Infrastructure query efficiency
- **Status:** Confirmed database N+1 pattern; runtime impact not benchmarked.
- **Evidence:** `src/Rockpedia.Application/Genres/GenreUseCases.cs` (blob `c1acad53d11b779dac8ed441cee843e51c1e5540`), `ListTitleGenresQuery` around lines 841–869 and `ListSongGenresQuery` around lines 875–900, first loads the assignment collection and then awaits `genreStore.FindByIdAsync(...)` once for each assignment.
- **Impact:** Database round trips grow with the number of Genre assignments for a Title or Song.
- **Required follow-up:** Batch-load the distinct Genre IDs once (or return a joined projection from the store), map by ID and preserve public active-only versus Admin visibility semantics. Add query-count regression tests for both Title and Song lists.

### PERF-005 — Dashboard aggregation materializes the complete snapshot before in-memory filtering

- **Area:** Dashboard read-model scalability
- **Status:** Confirmed fixed-query full-table materialization; scale impact not benchmarked. This is not an N+1 pattern.
- **Evidence:** `src/Rockpedia.Infrastructure/Catalog/DashboardStore.cs` (blob `2f64e0d0456da0e290051e4fe931320f8e03b755`) performs 17 fixed database reads: full `ToListAsync` loads for Artists, Persons, Titles, TitleTypes, Songs, Releases, Recordings, TitleRatings, SongRatings, CollectionItems, Comments, TitleSongs, TitleGenres, SongGenres and Genres, plus a user count and all ranking-threshold tiers. `DashboardQueryHandlers` (blob `6eee5ee2c38f6087fa986d5e501d319ea373ccaf`) then filters, groups and aggregates these full snapshots in memory.
- **Impact:** Query count is bounded, but memory use and transferred rows grow with the complete catalog/community dataset, even when the dashboard request uses restrictive filters or small chart limits.
- **Required follow-up:** Benchmark with representative and growth-scale data. If measured thresholds justify it, move high-volume aggregates/filters into SQL projections or dedicated read models while preserving the existing deterministic dashboard contract. Do not misclassify this as N+1 or optimize without a measured threshold.

### PERF-006 — Recording and Release association reads perform per-item lookups

- **Area:** Application query efficiency / Recording and Release read models
- **Status:** Confirmed database N+1 patterns; runtime latency not benchmarked.
- **Evidence:** `src/Rockpedia.Application/ReleaseRecording/ReleaseRecordingUseCases.cs` (blob `ba77a515acbf5209fa35eb68651f551fde58d353`) contains four affected paths:
  - `ListRecordingArtistsQuery` (around lines 1053–1080) loads RecordingArtist associations, then calls `artistStore.FindByIdAsync` once per association.
  - `ListRecordingCreditsQuery` (around lines 1101–1129) loads credits, then calls `personStore.FindByIdAsync` and `roleStore.FindByIdAsync` separately for each credit.
  - `ListReleaseTitlesQuery` (around lines 2173–2198) loads ReleaseTitle associations, then calls `titleStore.FindByIdAsync` once per association.
  - `BuildTrackArtistResultsAsync` (around lines 2107–2125) loads TrackArtist associations for a Track, then resolves each Artist individually when building the mutation result.
- **Impact:** Database round trips scale with association count. Recording credits can perform approximately two additional lookups per credit; visibility checks and soft-delete behavior are applied inside these loops.
- **Required follow-up:** Add batch store reads or joined projections for Artists, Persons, Roles and Titles; preserve Admin/public visibility and deleted-row semantics. Add query-count tests for list endpoints and mutation-result mapping.

### PERF-007 — Multi-ID create commands validate each referenced entity with a separate lookup

- **Area:** Application command efficiency / batch validation
- **Status:** Confirmed per-ID database lookup loops for command payloads containing collections.
- **Evidence:** `src/Rockpedia.Application/ReleaseRecording/ReleaseRecordingUseCases.cs` (blob `ba77a515acbf5209fa35eb68651f551fde58d353`) contains:
  - `CreateRecordingCommand` (around lines 400–420): loops over distinct `ArtistIds` and awaits `artistStore.FindByIdAsync` for each ID before creating the Recording and RecordingArtist rows.
  - `CreateReleaseCommand` (around lines 1240–1255): loops over distinct `TitleIds` and awaits `titleStore.FindByIdAsync` for each ID before creating ReleaseTitle rows.
  - Track creation (around lines 1570–1585): loops over distinct `ArtistIds`, loads each Artist individually, then creates the Track and TrackArtist rows.
- **Impact:** Validation round trips grow linearly with the number of referenced IDs, despite the request already providing the full identifier set.
- **Required follow-up:** Add set-based FindMany/validation reads that return the matching IDs in one query, compare against the requested distinct IDs, and preserve the current not-found and visibility semantics. Do not replace these with parallel per-ID requests; the desired contract is bounded database access.

### PERF-008 — Community comment reads are unbounded and filter hidden rows after materialization

- **Area:** Community API read efficiency / moderation visibility
- **Status:** Confirmed unbounded collection read and avoidable in-memory overfetch; no runtime benchmark.
- **Evidence:** `CommunityEndpoints.cs` (blob `721e23362e4c79a50ae26d9ff3c7f8de56d24f51`) exposes `GET /api/community/comments` with target type/ID and optional `includeHidden`, but no page size, cursor or limit. `CommunityUseCases.cs` (blob `89a3948f8e8ea1ac601ce6169df59ecc228b1b08`) calls `communityStore.ListCommentsAsync(... includeHidden: true)` for every caller, then filters hidden rows in Application. `CommunityStore.cs` (blob `c4800c0a56e384c81b88f49239a68647b94617c5`) materializes every non-deleted comment for the target with `ToListAsync`; it supports SQL-side visible-only filtering when `includeHidden` is false, but the handler does not use it. `CommentsSection.razor` (blob `aa6f95229f441f142cfdafdc6ccc715ebbe69337`) requests the entire collection without paging.
- **Impact:** Read cost and response size grow with the full comment history for a target. Public requests also load hidden comments into application memory before discarding them, although the hidden content is not returned to the caller.
- **Required follow-up:** Pass the authorized `includeHidden` value into the store so public reads filter in SQL, then add bounded keyset pagination (stable CreatedAt/Id ordering, protected cursor and maximum page size). Add tests for visible/hidden isolation, stable cursor traversal, deleted rows and bounded result size. PR #65 contains a proposed keyset-pagination implementation but is Draft, 235 commits ahead/118 behind current master and must not be merged/rebased as part of this audit.

### PERF-009 — Multi-image upload sends one sequential HTTP request per selected file

- **Area:** UI/API request efficiency / Admin image gallery upload
- **Status:** Confirmed user-triggered request fan-out; latency impact not measured. This is not a database N+1 query.
- **Evidence:**
  - PrimaryImageEditor.razor UploadAsync iterates the selected IReadOnlyList<IBrowserFile>, opens/copies each file, then awaits Api.UploadImageAsync once per file inside the loop.
  - CatalogImageEndpoints.cs exposes POST /api/catalog/images/{ownerType}/{ownerId} with a single IFormFile parameter; no multi-file upload route was found.
  - The API integration suite tests single-image upload and gallery operations through separate requests; it does not assert multi-file request count or batch semantics.
- **Impact:** Selecting N images produces N sequential HTTP uploads and round trips. This may be an intentional per-file contract, but the current UI's multi-select behavior is not a single batch API operation. Partial failures can leave earlier uploads committed before a later file fails.
- **Required follow-up:** Decide whether the multi-select interaction should remain explicitly per-file or gain a bounded multipart batch endpoint. If batching is adopted, define maximum file count/aggregate bytes, per-file validation and partial-failure semantics, then add API/UI tests for bounded request count and successful refresh after partial/full completion. Do not parallelize the existing per-file calls as a substitute for a batch contract; no runtime change during this inventory pass.

### PERF-011 — Merge preview and execution materialize 28 complete catalog tables

- **Area:** Infrastructure query efficiency / Admin merge scalability
- **Status:** Confirmed full-table materialization; scale impact not benchmarked. This is a fixed-query-count/full-data-load risk, not N+1.
- **Evidence:**
  - `MergeCommandHandlers.HandleAsync` calls `store.LoadWorkspaceAsync` for both preview and execution before the planner validates the survivor/loser pair.
  - `MergeStore.LoadWorkspaceAsync` issues 28 sequential `ToListAsync` queries over complete tracked DbSets: Artists, Persons, Titles, Songs, LineUps, LineUpMembers, LineUpMemberRoles, TitleCredits, SongCredits, RecordingCredits, PersonActivityPeriods, PersonDefaultRoles, PersonAliases, ArtistAliases, TitleGenres, SongGenres, TitleSongs, Recordings, RecordingArtists, ReleaseTitles, Tracks, TrackArtists, TitleRatings, SongRatings, CollectionItems, Comments, CatalogImages and Evidence.
  - `MergePlanner` then filters and plans relationships in memory for the requested pair. The load occurs even when the requested merge is invalid or has blockers.
  - `MergeHandlerTests` uses a fake store; `CatalogEndpointTests` exercises the Development route through the EF InMemory factory. No PostgreSQL command-count or representative-catalog scale test was found.
- **Impact:** Each preview and execution loads all rows from 28 tables into the change tracker, with memory and query cost proportional to the entire catalog rather than the two records and their related rows. This may become expensive as catalog, community and evidence tables grow; no latency or memory benchmark is claimed.
- **Required follow-up:** Replace the global workspace load with a targeted merge workspace that fetches survivor/loser records and only the dependent/redirect/association rows needed for that pair, using set-based predicates and explicit FK inventory. Preserve atomicity, deduplication, visibility, evidence repointing and conflict detection. Add PostgreSQL query-count and representative-data tests for preview and execution, including invalid/blocking pairs. Do not parallelize the 28 full-table reads or add pagination to a correctness-sensitive merge as a substitute for a filtered workspace; no runtime change during this inventory pass.

### PERF-010 — Ingestion promotion performs per-proposal-item catalog and relationship lookups

- **Area:** Application/Infrastructure query efficiency / batch ingestion promotion
- **Status:** Confirmed item-dependent database query fan-out; runtime latency not benchmarked. The initial agent duplicate-candidate search is already batched and is not this finding.
- **Evidence:**
  - `IngestionProposalValidator.MaxItems` permits up to 200 proposal items per run.
  - `IngestionPromoter.PromoteAsync` iterates selected pending items and dispatches each to a per-item promotion method.
  - `PromotePersonAsync`, `PromoteTitleAsync` and `PromoteSongAsync` each call `SearchCatalogAsync` for one item. Title promotion can additionally call `FindTitleAsync` for each exact-name candidate returned.
  - `PromoteLineUpAsync`, `PromoteMemberAsync` and `PromoteCreditAsync` perform individual Artist/Person/Role/LineUp/association existence lookups as each selected item is processed; multiple roles on one member cause an additional existence check per role.
  - `IngestionStore.SearchCatalogAsync` and the Find/Exists methods each execute individual EF Core queries. By contrast, `IngestionExecutionService` uses `SearchCatalogBatchAsync` for the earlier duplicate-candidate stage; that method is not used by the promotion methods.
  - `ResolveSourceAsync` caches Source records by URL within one promotion, so repeated identical source URLs are not counted as an uncached lookup per evidence item.
- **Impact:** Query count grows with selected proposal-item count and relationship count, potentially reaching many sequential database round trips in a run with up to 200 items. This is an Application batch-operation N+1 pattern, not a claim that every proposal item executes the same number of queries.
- **Required follow-up:** Design set-based prefetch/validation for existing Artists, Persons, Titles, Songs, Roles, LineUps, members, credits and source URLs, while preserving dependency order, duplicate linking, intra-batch references, visibility and idempotent retry behavior. Add PostgreSQL command-count tests for promotion runs with increasing item/relationship counts. Do not parallelize per-item queries as a substitute for batching; no runtime change during this inventory pass.

### LEGACY-001 — Contributor and local setup instructions describe an obsolete stack

- **Area:** Developer experience / setup
- **Status:** Confirmed documentation/configuration mismatch.
- **Evidence:** `CONTRIBUTING.md` (blob `725445cb06f5443c151b6141044a0334d9f4c4f3`) refers to .NET 10, Supabase CLI, branches from `main` and Supabase tests. `dev/dev-start.sh` (blob `2148b66641663a115db44bf14116a68e2ac779d0`), `dev/dev-stop.sh` (blob `eb22ada8b6b629dd9b17080fc0ccf847e41918e6`) and `dev/validate-setup.sh` (blob `dadb1f8c1b8042df23e69d0b1d896373bf9243f4`) still reference Supabase CLI and/or .NET 10. Repository-wide searches for `Supabase`, `SupabaseClient`, `supabase.com` and `supabaseJwt` found no current application-source or project-package references; the remaining hits are historical docs, setup scripts, Postman and old Copilot instructions. This indicates the Supabase references are legacy tooling/documentation rather than an active runtime dependency on master.
- **Current stack evidence:** `global.json` pins .NET SDK 11.0.100 (blob `568ee5c91401cfc126595155c98277b177329594`); `Directory.Build.props` sets C# 15 (blob `c16cdd3d80810b7cdd9c7c70d2790c74de73dd1b`).
- **Impact:** New contributors may follow invalid setup instructions or use obsolete tools.
- **Required follow-up:** Reconcile Windows-first development instructions and scripts with the actual .NET 11/PostgreSQL/Docker/Aspire workflow. Keep platform-specific scripts only when they remain supported and tested.

### LEGACY-002 — Copilot instructions describe obsolete architecture and tooling

- **Area:** AI-assisted contribution guidance
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `.github/copilot-instructions.md` (blob `710a88ab765dd073eb48c0acaf467693966a54ca`) refers to .NET 10, Supabase Auth/Postgres, GitHub Pages/static WASM, `supabaseJwt` and an old layout.
- **Impact:** Automated contributors may receive instructions that conflict with current architecture and repository policy.
- **Required follow-up:** Rewrite only after the complete architecture and contributor-documentation crosswalk; keep instructions concise and consistent with current canonical docs.

### LEGACY-003 — Postman collection exercises the legacy API surface, not the current catalog API

- **Area:** API examples / manual testing / authentication assumptions
- **Status:** Confirmed route mapping; collection-to-current-catalog coverage gap and authentication assumptions require correction.
- **Evidence:**
  - `postman/Rockpedia-API-collection.json` (blob `09c10145fe1180886d98afb708c84a300ee1ff59`) calls `/api/artists`, `/api/titles`, `/api/songs`, `/api/releases`, `/api/ratings`, `/api/usercollection` and sync/upload placeholders.
  - These legacy routes are still mapped: `src/Rockpedia.Api/Program.cs` (blob `d1a0353dad1d3f9c53be41edbb363865df4cff96`) calls `ApiEndpoints.MapEndpoints(app)`; `src/Rockpedia.Api/Endpoints/ApiEndpoints.cs` (blob `7d327ce57e76f28648e3b211b59d11351569dffd`) maps those legacy routes against `RockpediaDbContext` and `Rockpedia.Shared.Models.Entities`.
  - The same `Program.cs` separately registers/maps the new catalog API when the `rockpedia-db` connection string is present; its routes are under `/api/catalog/*`. The Postman collection contains no requests for this current catalog API.
  - The collection sends `Authorization: Bearer {{supabaseJwt}}` on some requests, but the legacy handlers do not inspect the Authorization header. Searches for `AddAuthentication`, `UseAuthentication` and `RequireAuthorization` returned no code matches. The non-Development guard in `Program.cs` blocks mutations and user-specific endpoints with 404; it is not JWT validation. In Development, the legacy mutation handlers are mapped without an authentication requirement in the inspected code.
  - The `/api/sync/*` and `/api/uploads/process` routes are explicitly placeholder handlers returning “to be implemented” messages.
- **Impact:** The collection is not a reliable test suite for the current catalog API. Its Supabase JWT variable gives a false impression that those requests are authenticated. Legacy routes are still part of the mapped API surface, so they must not be described as nonexistent.
- **Additional architectural evidence:** `src/Rockpedia.AppHost/Program.cs` (blob `e61334668798d31766d035c75732fa4e11aad55d`) explicitly records the owner decision (2026-12-12) to keep the legacy API on the `rockpedia` database and the new catalog model on the separate `rockpedia-db` database so same-named tables do not collide. The AppHost forces `ASPNETCORE_ENVIRONMENT=Development` for the local scaffold and explicitly warns that unauthenticated mutations are reachable in this mode and must never be promoted to HML/PRD.
- **Required follow-up:** Keep the existing Postman collection clearly labelled as legacy API coverage; do not retire or merge the legacy surface by inference. Create a separate current-catalog collection using `/api/catalog/*`, current request DTOs and the actual supported Development/production authorization model. Remove or replace the misleading Supabase JWT header only when the legacy collection's intended authentication/testing contract is explicitly settled. Preserve the Development-only unauthenticated scaffold boundary and do not promote it to HML/PRD.

### LEGACY-004 — Legacy API routes remain mapped alongside the new catalog API

- **Area:** API surface / legacy compatibility / runtime security boundary
- **Status:** Confirmed dual API surface; deprecation/retirement policy is not established by the inspected code.
- **Evidence:**
  - `src/Rockpedia.Api/Program.cs` (blob `d1a0353dad1d3f9c53be41edbb363865df4cff96`) always calls `ApiEndpoints.MapEndpoints(app)`, which maps `/api/artists`, `/api/titles`, `/api/songs`, `/api/releases`, `/api/ratings`, `/api/usercollection`, `/api/sync/pull`, `/api/sync/push` and `/api/uploads/process`. The new `/api/catalog/*` endpoints are mapped separately only when `ConnectionStrings:rockpedia-db` is configured.
  - `src/Rockpedia.Api/Endpoints/ApiEndpoints.cs` (blob `7d327ce57e76f28648e3b211b59d11351569dffd`) implements the legacy routes against `RockpediaDbContext`; `src/Rockpedia.Api/Data/RockpediaDbContext.cs` (blob `55fa4c212160f2b041185f9468517f81c37d3a8c`) maps the older entity model and tables.
  - `Program.cs` requires the legacy `rockpedia` connection string and treats the newer `rockpedia-db` catalog connection as optional. The two contexts are explicitly separate.
  - In non-Development environments, middleware blocks all `/api` POST/PUT/PATCH/DELETE requests and blocks reads under `/api/ratings`, `/api/usercollection` and `/api/community/collection`. It does not block the legacy public GET routes for artists, titles, songs, releases or the placeholder `/api/sync/pull`.
  - The legacy `/api/sync/pull` and `/api/uploads/process` handlers explicitly return “to be implemented” placeholders. The Postman collection uses legacy routes rather than the new catalog API. Repository searches for `/api/artists`, `/api/titles`, `/api/songs`, `/api/releases`, `/api/ratings` and `/api/usercollection` found no current `src/Rockpedia.Web` consumers; matches are limited to the legacy API implementation, historical documentation, Postman and old Copilot instructions. The current API test project has no focused legacy-route compatibility suite. The Postman collection remains the only in-repo API client artifact found and still uses the legacy Supabase Bearer variable.
- **Impact:** The application has two API surfaces and two persistence contexts. The old public read routes remain operational in Production even when the new catalog connection is absent; clients may therefore read a legacy catalog that is distinct from the new catalog. The current code does not establish whether those routes are intentionally retained for compatibility or should be retired.
- **Required follow-up:** Record the owner-approved compatibility/deprecation policy for the legacy API. No current Web consumer was found, but external consumers remain unknown. If retained, document which routes are supported, test them and confirm public GET behavior is intended. If retired, remove/disable routes and legacy context only in a separately reviewed migration plan after confirming no external consumers. Keep production mutation and user-data fail-closed guards until authenticated authorization is implemented. Do not infer that old routes are safe to delete solely because the Postman collection is outdated.
### LEGACY-005 — Unreferenced legacy sample seeder remains in the API project

- **Area:** Legacy API / development data setup
- **Status:** Confirmed unreferenced code path; whether to retain or remove it is an owner decision.
- **Evidence:**
  - `src/Rockpedia.Api/Data/DataSeeder.cs` (blob `5465c989188ffd54ec6acd463f36a17f1717fd92`) defines `DataSeeder.SeedAsync(RockpediaDbContext)` and creates sample Artist, Song, Title, TitleSong, Release and Track records using `Rockpedia.Shared.Models.Entities`.
  - The method is guarded by `context.Artists.AnyAsync()` and writes to the legacy `RockpediaDbContext`, not the current `CatalogDbContext`. Its sample Artist rows therefore do not represent current catalog Artist records and do not provide a backfill/default basis for the missing `Artist.Type` decision.
  - Current `Program.cs` registers the legacy context and maps `ApiEndpoints`, but does not invoke `DataSeeder.SeedAsync` or a legacy migration/seed routine at startup. A repository-wide code search for `DataSeeder` returned only the class definition.
  - The legacy context and route surface are separately tracked in LEGACY-003/LEGACY-004; this finding is limited to the orphaned sample-data routine.
- **Impact:** The method can be mistaken for the active catalog seed path or assumed to populate the current database, but no call site was found. Its sample data cannot be used to decide Artist.Type migration semantics.
- **Required follow-up:** Confirm whether the legacy sample seeder is intentionally retained for manual/legacy use. If retained, document its scope and invocation path; if obsolete, remove it only in a separately reviewed legacy-retirement change. Do not use its sample records as current CatalogDbContext data or infer a production backfill from them.

### ARCH-001 — Residual SignalR reverse-proxy configuration remains

- **Area:** Realtime transport / reverse-proxy configuration
- **Status:** Confirmed stale configuration; repository-wide code search completed.
- **Evidence:** `src/Rockpedia.Web/nginx.conf` (blob `3201ef21b8c332caed4484ce05b976bf99aa1a87`) retains a `/hubs/` proxy block with WebSocket upgrade headers and comments describing SignalR/fallback transports. Searches on the current default branch found no code/test matches for `AddSignalR`, `MapHub`, `HubConnectionBuilder`, `Microsoft.AspNetCore.SignalR` or `negotiate`; the only matches for AddSignalR/MapHub/SignalR client package are historical roadmap text documenting their removal in PR #138. The inspected `Program.cs` maps dashboard SSE endpoints, and `Rockpedia.Web.csproj` has no SignalR client package.
- **Impact:** The proxy route is misleading dead configuration and may suggest a transport that the current application no longer uses.
- **Required follow-up:** Record the `/hubs/` block as a stale configuration cleanup candidate and remove it only in a focused, reviewed documentation/configuration change after confirming no external deployment configuration depends on it. SSE remains the approved exclusive transport; SignalR is not a fallback.

## 4. Open PR and tracking interpretation

The following Rockpedia PRs are documentation/audit work or historical context; their content must not be treated as integrated until GitHub confirms merge:

- **PR #65 — P2-17 comment and catalog information reports:** Draft/open/unmerged. Base SHA ead48252dc39fe872e104775ee3cc956e788b7b5; head SHA 81469e0cb15fc64e2789b87ce9bab4b21ad3f81d. It contains 235 commits, 58 files, 7,298 additions and 200 deletions. Comparison against current master 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c reports a diverged history (235 commits ahead, 118 behind) and GitHub reports mergeable_state=dirty. It overlaps current master in CommunityEndpoints, CommunityUseCases/Store, Program, CommentsSection, API tests, migrations, CatalogDbContext model snapshot, workflow and AppHost. The branch includes report domain/Application/API/UI, Admin review queues/history, comment keyset pagination, protected cursors, safe-text rendering and PostgreSQL integration tests. Its latest recorded workflow #692 passed on its own head, but that predates integration with the 118 newer master commits and is not current-base validation. **Do not merge or rebase as part of this inventory; explicit authorization and a focused rebase/review are required after the current-state audit.**
- **PR #148 — documentation/memory/roadmap work:** Open, not Draft; base is the shared ancestor `5f59b46974cbe1455c7ad44d8cb4298558aadf03`, now 6 commits behind current master and 125 commits ahead/diverged. It changes `AGENTS.md`, `PROJECT_MEMORY.md`, `README.md`, `docs/project-history.md`, `docs/project-memory-audit.md`, `docs/project-roadmap.md` and `docs/project-status.md` (7 files; 1,374 additions). Its `AGENTS.md`, README, history and roadmap overlap PR #150; its README also overlaps PR #122; and its `PROJECT_MEMORY.md` overlaps this PR #152 audit handoff. Exact file comparison confirms PR #148 and #150 have byte-identical AGENTS.md, README, project-history and project-roadmap files; PR #122's README is a distinct older snapshot, while PR #150's README includes the v1.5.0 governance reference and withdrawn legacy estimates. The memory files are not interchangeable: at this comparison snapshot, PR #152's version retains 4,025 of 4,026 master line occurrences and adds 42 new nonblank lines; PR #148's proposal has 478 master line occurrences absent (403 distinct line values) and adds 37 new line occurrences. These are structural line-level comparisons, not a semantic approval of either memory change; refresh counts before final consolidation. Reconcile all shared files and complete the semantic memory audit rather than integrating snapshots independently.
- **PR #150 — architecture/roadmap documentation work:** Open Draft; same stale base, 6 commits behind and 67 ahead/diverged. It changes `AGENTS.md`, `README.md`, `docs/architecture/product-workflows.md`, `docs/architecture/source-evidence-model.md`, `docs/architecture/target-architecture.md`, `docs/development/github-codespaces.md`, `docs/project-history.md` and `docs/project-roadmap.md` (8 files; 837 additions). Its `AGENTS.md`, README, history and roadmap overlap PR #148; README also overlaps PR #122. It directly addresses confirmed stale architecture statements, but its proposal must be reconciled against this inventory before integration.
- **PR #122 — ecosystem/governance README clarification:** Open, not Draft, and left untouched. Its only changed file is `README.md`, which also appears in PRs #148 and #150; extract any still-useful ecosystem-boundary correction into the single reconciled README rather than merging three competing snapshots.
- PR #151 — merged as `6d2e82f2db4450122dd73aa6a59373f5b682e504`.
- PR #153 — merged as current master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`; its only file change is `.github/workflows/cleanup-merged-branches.yml`. The workflow's branch-cleanup behavior remains outside the active inventory scope and is deferred.
- PR #152 — this canonical inventory and alignment-plan proposal; open, documentation-only, not merged, based on merge-base `6d2e82f2db4450122dd73aa6a59373f5b682e504`, one commit behind current master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`. Its head at the initial branch-inventory snapshot was `3cbd19415c537ac71f44f349db05b06cb891ce67`; comparison at that snapshot reported 226 commits ahead and 1 behind/diverged. Its net diff is exactly three documentation files (`docs/audit/current-state-inventory.md`, `docs/audit/alignment-execution-plan.md` and `PROJECT_MEMORY.md`); no product code, tests, workflow or runtime configuration is changed. Exact-head workflow [#52636326194](https://github.com/marcosbrandi/Rockpedia/actions/runs/52636326194) passed build, all five test partitions and aggregate tests; Docker build was skipped for documentation-only changes. Do not rebase/update the branch without authorization; the one-commit base drift remains unresolved.

These PR references must be refreshed from GitHub before any later status report. Their presence does not make proposed content current implementation. Branch cleanup is deferred and must not be mixed into the remaining Rockpedia product/documentation inventory.

Issue #149 remains the audit tracking thread. Use it for concise progress and links to this canonical register; avoid duplicating the full finding text in issue comments.

## 5. Remaining audit work

The following items are still open. They are work to complete the inventory, not authorization to implement fixes.

1. **Domain and persistence crosswalk**
   - **Progress:** Enumerated 16 Domain/Catalog source files, 50 `CatalogDbContext` DbSets, 21 persistence configuration/helper files, 19 migration classes and 67 `ToTable` calls mapping 50 unique physical table names. Repeated mappings include entity fragments/owned or derived entity types mapped to the same table; all 50 unique table names were directly matched to the 50 DbSet properties after snake_case-to-PascalCase normalization. This verifies name-level mapping, not semantic configuration/constraint/migration coverage. This is a structural inventory, not yet a property/index/FK/seed-by-seed semantic reconciliation. `Artist.Type` absence is confirmed in the entity, configuration and migration/model snapshot.
   - Reconcile every accepted decision with entity properties, constraints, indexes, relationships and seed/backfill behavior; the full entity-to-configuration-to-migration matrix is not yet complete.
   - **Verified semantic subset:** `Title.LineUpId` uses a composite FK to `(LineUp.Id, LineUp.ArtistId)`; `TitleSong` has live-row uniqueness for `(TitleId, SongId)` and `(TitleId, DefaultPosition)`; `Track` has composite FKs proving its medium belongs to its Release and its Title belongs to that Release; Track position is unique within a medium; `TrackArtist` and `RecordingArtist` have unique pair indexes; `ReleaseMedium` requires a ReleaseFormat FK; RecordingVersion has a partial unique index for at most one live default, with create/update/delete use cases maintaining at least one; Q11's Draft-only exception is enforced in Recording publication and Release publication handlers. Full end-to-end constraint/test mapping remains open.
   - Finish the Artist.Type existing-row backfill policy using current data inventory; no default is assumed.
   - Verify relational integrity and delete/restore semantics for Person, Artist, Title, Song, Release, Recording, aliases, credits, memberships and activity periods.

2. **Administrative lifecycle recovery**
   - **Progress:** Confirmed UI-004 across primary entities and child/relationship records; separately verified that auxiliary Genre, Role, TitleType, PersonActivityType, ReleaseFormat and Source/Evidence have working include-deleted list patterns.
   - Complete the Admin list/query/endpoint/handler/store/test trace for each affected Restore control and map any exceptions.
   - Preserve the working include-deleted patterns already present in auxiliary catalogs and Source/Evidence.

3. **Application and API crosswalk**
   - **Progress:** Person activity-period update command and endpoint are confirmed; focused update tests are absent. Person/Artist alias list contracts lack include-deleted, while Genre/Role alias contracts already support it.
   - **Progress (2026-12-29):** The API composition-root pass confirmed that Program.cs maps all 21 MapCatalog... endpoint modules plus four Community/Dashboard/DashboardEvent/AuditAccess modules (25 total) only when ConnectionStrings:rockpedia-db is configured; AddCatalogApplication and AddCatalogPersistence are registered under the same condition. The legacy ApiEndpoints.MapEndpoints surface remains mapped independently. The Application composition root has 48 scoped registrations: 47 handler classes plus IngestionExecutionService; the source crosswalk found all 47 handlers referenced by the endpoint modules, while the execution service is resolved by IngestionRunWorker. Infrastructure has 29 scoped registrations: 28 store adapters plus ICatalogUnitOfWork. CatalogEndpointTests.cs contains 31 HTTP-level scenarios, but its factory replaces both EF contexts with EF InMemory, so it does not prove PostgreSQL relational enforcement. See §5.25 for the handler-family, auth-boundary and test-evidence crosswalk. The operation-level command/query/validator/store/SQL/UI/test trace remains open.
   - Map each relevant command/query to handler, validator, store/repository, endpoint, authorization and tests.
   - Verify pagination, filtering, sorting, batch-read contracts and error semantics.
   - Finish Person activity-period update tests and API-to-UI traceability after the audit.
   - Verify alias include-deleted/restore contracts for all alias types.

4. **UI crosswalk**
   - **Progress:** Confirmed admin editors have no page navigation, but search can reach matching records outside the initial page; ReleaseDetail loader is now confirmed to request tracks per medium. The initial public-detail trace maps Artist, Person, Title, Song, Release and Recording pages to their current catalog endpoints. ArtistDetail and ReleaseDetail perform child-dependent requests per LineUp and ReleaseMedium respectively (PERF-001/PERF-002); PersonDetail, TitleDetail, SongDetail and RecordingDetail use fixed detail-page request sets in the inspected load paths, with no additional per-item request loop identified in this pass.
   - **Progress (2026-12-29):** Extended the Admin editor trace across Artists, Persons, Titles, Songs, Releases, Recordings, Genres, Roles, TitleTypes, ReleaseFormats, ActivityTypes and Sources. The only per-child HTTP loops found in these inspected editors remain ArtistsEditor (members per LineUp) and ReleasesEditor (tracks per ReleaseMedium and versions per Recording), already recorded in PERF-001/PERF-002. ReleaseDetail has the matching per-medium track request in PERF-002. SourcesEditor loads evidence only when one Source is selected, not once for every row. The other inspected editors load related collections once for the selected record or load one list; no additional per-row request loop was identified. Five main Admin list editors still expose only the first 50 records without page navigation (UI-003).
   - Map public catalog and admin screens to their API calls and Application capabilities.
   - Decide on administrative pagination; do not confuse the absence of page navigation with inability to search all records.
   - Inventory loading/error/empty states, edit/restore workflows, and duplicate request paths.

5. **Query and request efficiency**
   - **Progress:** Extended the Application scan beyond the initial Genre/ReleaseMedia findings. Confirmed per-association lookups in RecordingArtist, RecordingCredit, ReleaseTitle and TrackArtist result paths, plus per-ID validation loops for Recording, Release and Track creation. These are separate from the already-recorded UI HTTP fan-out.
   - **False-positive checks:** `AgentDefinitionStore` loads existing keys once before adding missing seed definitions; the initial duplicate-candidate stage in `IngestionExecutionService` batches searches by entity type through `SearchCatalogBatchAsync`, but the later `IngestionPromoter` still has per-item catalog/relationship queries (PERF-010); `ImageUseCases.SetPrimaryImage` iterates an already-loaded gallery in memory; and `CatalogStores` builds Genre filters into one deferred IQueryable rather than executing a query per group. `CatalogUseCaseSupport.ResolveMergeRedirectAsync` performs sequential lookups along one redirect chain with cycle detection; this is graph traversal, not per-item collection fan-out.
   - **UI request classification:** `GlobalSearch.razor` issues four concurrent category-specific requests to `/api/catalog/search` through `Task.WhenAll`; this is a fixed four-way fan-out by search category, not an item-dependent N+1 pattern. Keep it distinct from PERF-001/PERF-002 child-collection fan-out. The latter are confirmed in current Artist and Release detail/editor loaders; runtime latency has not been benchmarked.
   - Distinguish true N+1/fan-out from legitimate single-entity lookups.
   - Identify existing batch endpoints/projections and missing tests; specifically cross-check whether the newly identified association/command paths have bounded-query regression coverage.
   - Record measured query/request counts only where automated tests or instrumentation provide evidence.

6. **Realtime and infrastructure remnants**
   - **Progress:** Targeted repository-wide search for SignalR registration, hub routes, client builder, package and negotiate endpoint is complete; no runtime SignalR path remains. Stale references still exist in the Nginx `/hubs/` proxy block and the Application DI comment that describes a SignalR-backed notifier (ARCH-001/DOC-024).
   - **Verified SSE/outbox behavior:** PostgreSQL listener reconnects with exponential backoff capped at 30 seconds and invalidates the local dashboard snapshot after each successful LISTEN; the outbox maintenance service retains 30 days by default and deletes in bounded batches. The SSE endpoint is intentionally anonymous and carries only an invalidation timestamp; authoritative dashboard data is refetched through the existing query endpoint.
   - **Verified tests:** `DashboardPostgresListenerTests` (blob `a1c7a9cfdd552ee50407964393c560034371efc5`) covers committed vs rolled-back outbox writes, delivery to two listeners, reconnect invalidation and bounded 30-day retention cleanup. `DashboardPostgresListenerHealthTests` (`92a71d9f3203789c3174a1e6d06a3cfa0a771bb1`) covers health state and sensitive-error suppression. `DashboardLiveTests` (`13ea1086f08e04a689be5a9d832273823d5df75c`) and `DashboardStreamConcurrencyTests` (`5037ef663459c7b11caec8c26550a63784d0978f`) cover coalescing, fan-out, slow subscribers and subscription disposal.
   - **Workflow evidence:** `.github/workflows/validate-dev-scaffold.yml` (blob `0d55e25901635ac821f444a6e4f66d4c07c5decf`) provisions PostgreSQL and runs API, Application, Domain, Infrastructure and Browser unit test projects; it also has conditional Docker/SSE/proxy/two-replica smoke checks. `.github/workflows/dashboard-sse-soak.yml` (blob `781bdce6ba690cd2139059e67ac53ce7c9ea5079`) schedules a 128-stream, 30-minute, two-replica soak weekly and supports manual dispatch.
   - **Remaining:** Review exact-SHA CI and soak run history, distinguish CI evidence from production operational evidence, and verify cancellation/disposal/reconnection edge cases against current tests. The soak exercises notification fan-out directly; it is not a production load test.


7. **Tests and validation map**
   - **Progress:** Enumerated current test projects and Infrastructure.Tests PostgreSQL suites; corrected the InMemory-vs-Npgsql distinction. Release tracklist SQL query-count test is identified.
   - **Progress:** Complete directory-level crosswalk confirms the targeted PostgreSQL suites already listed in TEST-002; PersonCreditIntegrationTests is a separate EF InMemory handler/store flow and is not PostgreSQL proof; the N+1 paths PERF-003, PERF-004, PERF-006 and PERF-007 have no dedicated bounded-query tests identified (TEST-003). PERF-005 is a separate full-snapshot scalability risk with no representative-data benchmark identified. Release tracklist per-medium query count is already covered. TEST-004 records the lack of PostgreSQL constraint tests for the Release/Recording/Track model, while preserving existing TitleSong and Person+solo Artist PostgreSQL coverage. TEST-024 separately records missing integration coverage for the remaining LineUp, LineUpMember and TitleCredit/SongCredit lifecycle commands; the existing PersonCreditIntegrationTests covers only create/visibility and selected conflict/role cases.
   - Link each roadmap criterion to tests and exact-SHA workflow runs that support it.
   - Identify untested behavior without inferring test absence from a single failed search; verify each remaining query pattern against test source and distinguish functional assertions from SQL command-count assertions.
   - Record validation gaps and flaky/blocked checks separately from product implementation gaps.

8. **Documentation and roadmap reconciliation**
   - **Progress — first classification pass:** `domain-closure-proposal.md` is the owner decision register (with the stale implementation-gate text tracked in DOC-018); `product-concept-assessment.md` is the owner-defined product baseline; `catalog-bibliographic-references.md` is a current implementation design to verify against its code; `auth-gateway-integration-contract.md` and `local-user-lifecycle.md` describe the approved BFF/identity boundary, not implemented runtime; `vertical-slice-example.md` is explicitly a structural example, not code. `reference-project-assessment.md` and `source-repository-assessment.md` are dated source assessments; `domain-entity-catalog.md` and `domain-refinement-proposal.md` are early conceptual proposals; `title-format-song-model.md` is explicitly superseded in full; `title-release-song-recording.md` is historical exploration whose closing owner register prevails; `catalog-closure-audit.md` is historical passes with a later reconciliation document. These are initial classifications, not a completed classification of all architecture/product documents. Root `IMPLEMENTATION_SUMMARY.md`, `STATUS.md`, `QUICKSTART.md`, `QUICK_START.md`, `SETUP_DOCKER.md` and `Rockpedia — Complete Implementation.md` explicitly identify themselves as historical/superseded; retain them as history and do not use their old .NET 10/Supabase claims as current. `docs/ingestion/agents/*.md` are not inert proposals: AgentSeedCatalog embeds them as version-1 runtime seed prompts; the persisted Admin-editable database versions become authoritative after initial seed, and the seed process does not overwrite existing definitions. `docs/governance/SHARED-GOVERNANCE.md` is the local adoption record; the adopted Repo-Governance v1.5.0 normative documents pinned to `40defd73fb4fbb11e5aa0f53969fd5989dab745b` were consulted for this audit's process, but a line-by-line conformance audit of the local adoption record is not part of this pass.
   | Architecture document | First-pass classification | Current-state note |
|---|---|---|
| README.md | Architecture index / current descriptive | Its runtime-started/SSE-prototype status is stale (DOC-003). |
| artist-membership-and-credits.md | Historical design proposal | Persistence/implementation boundary and old Artist identity examples are stale (DOC-023, DOC-025). |
| auth-gateway-integration-contract.md | Current approved integration contract | BFF boundary is approved; Rockpedia runtime integration is not implemented (AUTH-001). |
| catalog-bibliographic-references.md | Implemented design reference | RP-001.4 is implemented; status/remaining scope needs reconciliation (DOC-023). |
| catalog-closure-audit-reconciliation.md | Historical audit reconciliation | Contains contradictory/stale capability claims; preserve chronology and supersede inaccurate claims (DOC-011, DOC-013). |
| catalog-closure-audit.md | Historical audit chronology | Not a current capability matrix; use the later reconciliation plus current source. |
| catalog-search-and-rankings.md | Proposal/design reference with implemented features | Ranking/filter/settings implementation exists; tier status is internally contradictory (DOC-005, DOC-021). |
| community-comments-and-catalog-reports.md | Owner-approved capability proposal | Basic comments are implemented for Development; reports remain absent on master and candidate code is in PR #65 (DOC-026, COMM-002). |
| discography-and-songbook.md | Mixed design and implementation record | Artist/Person/LineUp read models are implemented; earlier “no code” statements are stale (DOC-023). |
| domain-closure-proposal.md | Normative owner decision register | Decision content is authoritative; implementation-gate status is stale (DOC-018). |
| domain-entity-catalog.md | Early conceptual entity proposal | Candidate ArtistKind values are superseded by Band/SoloArtist/Project (DOM-001, DOC-027). |
| domain-model.md | Current descriptive domain model with stale section | §13 still claims no schema/runtime implementation (DOC-007). |
| domain-refinement-proposal.md | Early conceptual proposal | DM-02–DM-09 open/proposed statuses are superseded by later owner decisions (DOC-027). |
| genre-classification.md | Early taxonomy proposal | No-hierarchy/no-alias statements are superseded by the approved two-level taxonomy (DOC-019). |
| intelligent-catalog-ingestion.md | Future-program design reference | Initial robot-button ingestion slice is implemented; broader program remains future work (DOC-020). |
| local-user-lifecycle.md | Approved BFF/user-lifecycle design | BFF is owner-selected, not conditional; runtime remains unimplemented (DOC-014, AUTH-001). |
| product-concept-assessment.md | Current owner-defined product baseline | Use as product intent; reconcile each capability with current implementation and roadmap. |
| product-workflows.md | Current workflow reference with stale status claims | Several implemented flows and approved lifecycle decisions are still marked open/deferred (DOC-004, DOC-022). |
| ratings-and-collection-proposal.md | Historical design proposal | Ratings, collection, comments and ranking settings exist; exact tier/open-status claims are stale (DOC-021). |
| reference-project-assessment.md | Historical source/reference assessment | Dated comparison; not current Rockpedia capability status. |
| relational-model-proposal.md | Historical relational proposal | No-schema/closed-gate statements are superseded by current migrations and scoped release (DOC-010, DOC-018). |
| solution-boundaries.md | Initial architecture proposal | Preserve as design history; current solution split and implemented persistence supersede its initial gate text. |
| source-capability-assessment.md | Historical capability snapshot | Dated 2026-12-04; several “missing” capabilities now exist. Do not use as current matrix (DOC-011). |
| source-evidence-model.md | Current design with implementation addendum | §10 supersedes earlier no-implementation text; top-level status remains stale and Evidence target scope remains open (DOC-023, DEC-001). |
| source-repository-assessment.md | Historical source assessment | Dated assessment; not a current Rockpedia-only implementation matrix. |
| target-architecture.md | Target architecture reference with stale decision status | BFF selection and current implementation stages need reconciliation (DOC-014). |
| title-format-song-model.md | Superseded model proposal | Replaced by the Title/Release/Song/Recording model; retain for history only. |
| title-release-song-recording.md | Historical domain exploration | Closing owner decision register and current domain model prevail; gate status is stale (DOC-018). |
| vertical-slice-example.md | Structural example | Illustrates architecture; it is not an implemented product feature. |

The 29 Markdown files under docs/architecture are now classified at a first-pass level. The remaining work is section-level status/content reconciliation and repair of material contradictions; this table does not imply that each document has already been edited.

**Other repository documentation families:** ADR-006 is the current SSE-only transport decision; ADR-003 remains an accepted UI/JavaScript policy but its SignalR open question is superseded (DOC-024). ADR-002/ADR-004/ADR-005 remain accepted identity, application-architecture and Aspire/Docker constraints; their runtime implementation status is tracked separately (AUTH-001, DOC-014, DOC-017). docs/governance/SHARED-GOVERNANCE.md is the local adoption record; Repo-Governance v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b` was consulted as the normative source, while a full local adoption-conformance audit remains outside this Rockpedia product-state pass. docs/ingestion/agents/*.md are embedded runtime seed prompts, not inert planning documents. docs/development/docker-aspire.md is the current local setup guide but its validation instructions are stale (DOC-017); docs/development/github-codespaces.md is an optional future workspace guide and no Codespace was created or required in this audit. The root historical setup/status files are listed above and must not be used as current operational guidance.
   - Repair obsolete links and outdated contributor/setup/API examples after the code crosswalk is complete.
   - Rebuild atomic roadmap criteria, statuses and evidence; calculate progress from the exact denominator and numerator.
   - Synchronize README, roadmap and Issue #149 only after reconciliation.


### ARCH-003 — Rockpedia AppHost does not provision the database role required by the shared PostgreSQL architecture

- **Area:** Development PostgreSQL composition / least-privilege database access
- **Status:** Confirmed scaffold limitation, already called out by the development guide; no sibling repository was inspected.
- **Decision evidence:** docs/decisions/ADR-001-platform-and-hosting.md requires the integrated development PostgreSQL container to use separate databases and users for each application project. docs/development/docker-aspire.md says the current AppHost is standalone and per-application database-user provisioning must be reconciled before claiming compliance.
- **Current Rockpedia implementation evidence:**
  - src/Rockpedia.AppHost/Program.cs (blob e61334668798d31766d035c75732fa4e11aad55d) calls AddPostgres("postgres").WithDataVolume() and creates databases rockpedia and rockpedia-db. It does not provision a dedicated Rockpedia database role/user or set a least-privilege role for either connection.
  - Both API connection strings are generated by the same Postgres resource. The API receives the legacy DefaultConnection and catalog rockpedia-db connection; no separate Rockpedia application role is declared in AppHost.
  - The CI smoke test uses a single temporary user/database and is not evidence of the shared per-application role policy.
- **Impact:** The AppHost proves separate legacy/catalog databases and a persistent PostgreSQL data volume, but not the approved per-application database-user isolation or least-privilege grant model.
- **Required follow-up:** Reconcile the Rockpedia database role and grants with the integrated AppHost design before claiming Phase 0 complete. Do not inspect or configure Auth-Gateway/AI-Gateway roles in this Rockpedia-only audit.

### ARCH-002 — MudBlazor JavaScript asset is required by selected components, but the policy exception is undocumented

- **Area:** Frontend / accepted no-JavaScript policy
- **Status:** Third-party interop is confirmed for components currently used; whether to approve these dependencies as exceptions or replace the components remains an owner decision.
- **Evidence:**
  - ADR-003 (blob `7a820810114f6caf409901ccae63812cb140b3c9`) prohibits JavaScript for Rockpedia application features, requires individual review of third-party component interop, and says not to include or invoke MudBlazor's JavaScript asset merely by copying default installation instructions.
  - `src/Rockpedia.Web/wwwroot/index.html` (blob `013012503a4133d760a4188d8ae0f689d161fcb6`) includes `_content/MudBlazor/MudBlazor.min.js`. `Rockpedia.Web.csproj` references MudBlazor 9.15.0.
  - The actual MudBlazor v9.15.0 source confirms these dependencies:
    - **MudFileUpload — required:** injects `IJSRuntime` and calls `mudInput.resetValue`, `mudFileUpload.openFilePicker` and `mudFileUpload.getRelativePaths` ([source](https://github.com/MudBlazor/MudBlazor/blob/v9.15.0/src/MudBlazor/Components/FileUpload/MudFileUpload.razor.cs)).
    - **MudPopoverProvider — required:** its `PopoverService` calls the JS interop for provider count, initialization, connect/disconnect and disposal ([service source](https://github.com/MudBlazor/MudBlazor/blob/v9.15.0/src/MudBlazor/Services/Popover/PopoverService.cs)).
    - **MudDatePicker — required for keyboard interception:** it inherits `MudPicker`, whose disposal unsubscribes through `KeyInterceptorService`; that service uses JS interop ([picker source](https://github.com/MudBlazor/MudBlazor/blob/v9.15.0/src/MudBlazor/Components/Picker/MudPicker.razor.cs), [service source](https://github.com/MudBlazor/MudBlazor/blob/v9.15.0/src/MudBlazor/Services/KeyInterceptor/KeyInterceptorService.cs)).
    - **MudDialog — required for keyboard interception:** `MudDialogContainer` unsubscribes its key interceptor through the same JS-backed service ([dialog source](https://github.com/MudBlazor/MudBlazor/blob/v9.15.0/src/MudBlazor/Components/Dialog/MudDialogContainer.razor.cs)).
  - Rockpedia uses `MudPopoverProvider` and `MudDialogProvider` in `MainLayout`, `MudDialog` in `ImageGallery` and `IngestionDialog`, `MudFileUpload` in `PrimaryImageEditor`, and `MudDatePicker` in `Audit`. `MudHidden` was not found in the indexed Web source.
  - MudBlazor's official installation guide includes `MudBlazor.min.js` in its standard setup ([installation guide](https://mudblazor.com/getting-started/installation)); that is corroboration, not the reason for the dependency. The reason is the component/service source above.
  - Repository searches for direct application `IJSRuntime`, `JSImport`, `JSInvokable` and custom application JavaScript interop returned no code matches. The Blazor WebAssembly framework script is separate and required by the host.
- **Impact:** Removing `MudBlazor.min.js` without replacing or disabling these selected components would break file-picker operations, popover positioning/registration and keyboard-interaction behavior. Keeping it is a third-party JavaScript dependency that needs an explicit, component-scoped policy exception; the current audit has not established that there is no viable Blazor/.NET replacement.
- **Required follow-up:** Record an explicit owner decision for each selected component: approve the narrowly scoped MudBlazor interop dependency, or plan replacement with a Blazor/native alternative. Do not remove the asset blindly, do not add custom JavaScript or `IJSRuntime` wrappers, and do not describe the asset as unused.

### 5.1 Domain and persistence inventory baseline (enumeration complete; reconciliation ongoing)

- **Domain source areas enumerated:** `Catalog` (16 source files), `Community` (2), `Auditing` (2), `Ingestion` (2) and `Common` (6). The source files intentionally group related entity types (for example, aliases, credits, release/recording and source/evidence); file count is not entity count.
- **EF model:** `src/Rockpedia.Infrastructure/Persistence/CatalogDbContext.cs` (blob `678f26f841750459686184557cfff0a14a514bfe`) exposes 50 DbSets and applies configuration classes from the Infrastructure assembly.
  - Catalog and relationship sets: Artists, LineUps, Titles, Songs, TitleSongs, TitleTypes, Persons, Roles, RoleContexts, RoleAliases, LineUpMembers, LineUpMemberRoles, TitleCredits, SongCredits, PersonActivityTypes, PersonActivityPeriods, PersonDefaultRoles, PersonAliases, ArtistAliases, Genres, GenreAliases, TitleGenres, SongGenres, Recordings, RecordingArtists, RecordingVersions, RecordingCredits, ReleaseFormats, Releases, ReleaseTitles, ReleaseMedia, Tracks and TrackArtists.
  - Community sets: Users (LocalUser), TitleRatings, SongRatings, RankingThresholdTiers, CollectionItems and Comments.
  - Source/metadata sets: Sources, Evidence, CatalogReferences and CatalogImages.
  - Operational sets: AuditEvents, AccessLogs, AgentDefinitions, AgentDefinitionVersions, IngestionRuns, IngestionRunEvents and IngestionProposalItems.
- **Persistence configuration inventory:** 21 files under `src/Rockpedia.Infrastructure/Persistence/Configurations`, of which 18 contain 50 unique `IEntityTypeConfiguration<T>` registrations and three are helpers/converters. A direct type comparison confirms exact parity with all 50 `CatalogDbContext` DbSet entity types: no DbSet entity lacks an explicit configuration and no extra configuration type was found. Configurations are assembly-discovered; a one-file-per-entity assumption would be incorrect.
- **Model snapshot:** `CatalogDbContextModelSnapshot.cs` contains 67 `ToTable` calls but only 50 unique physical table names; repeated calls map multiple entity fragments/owned or derived entity types to the same tables (for example `artists`, `line_ups`, `persons`, `line_up_members` and `person_activity_periods`). A direct comparison confirms all 50 unique table names map one-to-one by name to the 50 `CatalogDbContext` DbSet properties after snake_case-to-PascalCase normalization. This verifies name-level mapping only, not each entity's full configuration, constraints, migration discoverability or chain execution. Do not treat 67 calls as 67 physical tables.
- **Migration inventory:** 19 migration source classes plus `CatalogDbContextModelSnapshot.cs` under `src/Rockpedia.Infrastructure/Persistence/Migrations`. Only 18 classes carry EF migration-discovery metadata: `20261216090000_AddTitleLineUpAssociation.cs` has no `[DbContext]`/`[Migration]` attributes or Designer file, despite the model snapshot/configuration including its Title.LineUpId schema change (MIG-001). The remaining source files cover initial catalog core, concurrency, Person/Credits, Genre, Release/Recording, ratings/collection/comments, descriptive fields, Source/Evidence, images, merge, access log, agents, ingestion, image gallery, Song ratings/scale, ranking tiers, CatalogReferences and Dashboard outbox.
- **Important confirmed omission:** Artist.Type is absent from the Artist entity, its configuration and the current model snapshot; no Artist.Type migration exists. Its accepted values are Band, SoloArtist and Project. Existing-row backfill/default policy remains unresolved and must not be guessed.
- **Limit of this inventory:** Enumeration is complete for these current source directories, DbSets, configuration files and migration classes. The full entity-to-configuration-to-migration-to-test matrix, constraint semantics, seed/backfill behavior and lifecycle coverage are still open tasks in item 1 above.

### 5.6 SSE/outbox implementation-to-test crosswalk (completed for current CI evidence)

The approved realtime mechanism is SSE only (ADR-006); SignalR is rejected. The following is a current-master implementation/test crosswalk, not a production-readiness claim.

- **HTTP/event stream:** `DashboardEventEndpoints.cs` (blob `ff743d853abd66d509abace971dd20a40572c30e`) maps public `GET /api/events/dashboard`. `DashboardEventStream.cs` (blob `bca4534879a6c7adfded8a6b24854e5db214161d`) emits `connected`, `DashboardChanged` and periodic `heartbeat` events; it bounds subscriber queues and coalesces pending invalidations for slow subscribers.
- **Transactional outbox:** Migration `20261225120000_DashboardChangeOutbox.cs` (blob `df75667dcedad5ed6c6c7c9a43050ef1a5d37bf1`) creates `dashboard_change_outbox`, a trigger function that records committed changes and sends `pg_notify` wake-up hints, plus triggers for the tables consumed by the DashboardStore snapshot.
- **Per-replica listener:** `DashboardPostgresListener.cs` (blob `694af1e13c60cad2cd8d6a14a3f15ee3240df71c`) maintains a dedicated PostgreSQL LISTEN connection per API replica. It establishes LISTEN before issuing a snapshot invalidation, marks health connected/disconnected, and retries after failures. Notifications are hints; the outbox is the durable record.
- **Retention/health:** `DashboardOutboxMaintenanceService.cs` (blob `f4eec912d1a31a174368284ffa88be62bc1dc1af`) deletes expired rows in bounded batches (default 30-day retention, batch size 1,000, at most 10 batches per run). `DashboardPostgresListenerHealth.cs` and `DashboardPostgresListenerHealthTests.cs` cover enabled/disabled listener health states; `GET /health/dashboard-events` exposes per-replica status.
- **Application aggregation:** `DashboardStore.cs` (blob `2f64e0d0456da0e290051e4fe931320f8e03b755`) loads the snapshot used by `DashboardQueryHandlers` (blob `6eee5ee2c38f6087fa986d5e501d319ea373ccaf`). Its fixed 17-query full-snapshot strategy is tracked separately as PERF-005; it is bounded-query, not N+1.
- **API/unit tests:** `DashboardLiveTests.cs` (blob `13ea1086f08e04a689be5a9d832273823d5df75c`) verifies connected events, invalidation fan-out and slow-subscriber coalescing. `DashboardStreamConcurrencyTests.cs` (blob `5037ef663459c7b11caec8c26550a63784d0978f`) exercises 128 subscribers and slow-subscriber behavior. `DashboardPostgresListenerTests.cs` (blob `a1c7a9cfdd552ee50407964393c560034371efc5`) provisions PostgreSQL, applies the outbox migration, checks multiple listeners/notifications, restart invalidation after a missed change, and bounded retention cleanup. The restart test does not simulate an actual network fault during a running listener; automatic retry is present in code but direct fault-injection coverage was not identified. Health-state tests are in `DashboardPostgresListenerHealthTests.cs` (blob `92a71d9f3203789c3174a1e6d06a3cfa0a771bb1`).
- **Browser lifecycle tests:** `DashboardLiveUpdatesLifecycleTests.cs` (blob `89fef3f76923eed9539ca237f6b2d987115c61dc`) covers disposal during pending reads and stop/dispose races. `DashboardSseBrowserTests.cs` (blob `cf5008f6118a7560fc14956125dde475451bffc2`) covers reconnect after API stream interruption and navigation away/back.
- **CI integration:** `.github/workflows/validate-dev-scaffold.yml` (blob `0d55e25901635ac821f444a6e4f66d4c07c5decf`) classifies Docker, two-replica and browser smoke checks by changed paths; its test job provisions PostgreSQL and supplies `ROCKPEDIA_TEST_POSTGRES`. `.github/workflows/dashboard-sse-soak.yml` (blob `781bdce6ba690cd2139059e67ac53ce7c9ea5079`) separately runs 128 HTTP streams for 30 minutes across two API replicas, with 30 notification rounds and heartbeat checks.
- **Recorded exact-SHA evidence:** ADR-006 records two-replica smoke run [#51853347781](https://github.com/marcosbrandi/Rockpedia/actions/runs/51853347781) on `5ce187a29d24813ac8636c7794aca682fc9ab884` (all `dotnet-test`, `dotnet-build` and `docker-build` jobs passed; Docker smoke steps verified direct SSE handshake/headers, Nginx flush, cross-replica invalidation and browser reconnection); 30-minute 128-stream soak [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) on `10f57f143ae0f2eb5d79e8b726809d9e7b4b1cee` (all job steps passed; logs confirm all 128 streams connected and received 30 notification rounds over 30 minutes); post-merge PR #138 validation [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) on `1b6842dbc6c4f88f820c561649dc6277f981f7f6`; and PR #137 validation [#51857809620](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857809620) on `588dbf382841e3e9fdaae6f9aaf1c3dd8daf8ddd).
- **Topology qualification (OPS-002):** the successful soak job used the same `rockpedia_test` connection string for both `DefaultConnection` and `rockpedia-db`; it proves 128-stream/two-replica notification fan-out in that test run, but not the intended separate-database topology provisioned by AppHost.
- **Schedule evidence:** the weekly cron (`0 3 * * 0`, GitHub schedule timezone UTC) was added to the active workflow in commit `db7ed044efba7d173350cd7e86a31d024d865345` on 2026-12-28 at 12:19 UTC, after that week's Sunday schedule window. The full available Actions history through 2026-12-30 contains only the earlier push-triggered soak run, so no scheduled execution was expected yet; the first post-change weekly trigger is expected Sunday 2027-01-03 at 03:00 UTC. Treat schedule operation as pending evidence, not as a failed run.
- **Remaining uncertainty:** CI demonstrates the architecture and integration under its test topology. It does not establish production-scale capacity, provider-specific network behavior or operational alerting. The PostgreSQL listener's automatic retry/backoff path is implemented but has no fault-injection test that interrupts an active connection and observes recovery (TEST-014). No production runtime evidence is claimed.

### 5.7 Preliminary roadmap phase-to-current-evidence crosswalk (no percentage recalculation)

This crosswalk is a current-state classification, not a new progress score. The roadmap's existing phase/global percentages remain legacy estimates until each phase is decomposed into objective acceptance criteria, every criterion is reconciled against current code/tests and exact validation evidence, and phase/global numerators and denominators can be reproduced. The adopted v1.5.0 equal-weight formula and status credits are normative and are not pending owner approval. No percentages are changed here.

| Roadmap phase | Current evidence-based classification | Confirmed remaining work / qualification |
|---|---|---|
| **0 — Technical foundation and architecture** | .NET 11/C# 15, Clean Architecture, Vertical Slices, PostgreSQL/EF Core, Blazor/MudBlazor, Docker/Aspire scaffold, persistent PostgreSQL data volume and CI are present. CI validates API/Web containers and Nginx SSE flush. | Full Aspire-orchestrated browser/API/database restart cycle is not evidenced; AppHost does not provision the dedicated Rockpedia database role/grants required by the shared ADR (ARCH-003); MudBlazor JavaScript interop exceptions need owner decision (ARCH-002); stale /hubs proxy remains (ARCH-001). |
| **1 — Main catalog and administrative CRUD** | Broad Artist/Person/Title/Song/Release/Recording CRUD, credits, membership, Line-ups, publication lifecycle and merge foundations are integrated. | Artist.Type is absent (DOM-001); approved Person birth/death country codes and normalized place keys are absent (GEO-001); Person activity-period editing is missing in UI; deleted primary/child rows and Person/Artist aliases cannot be rediscovered for Restore; admin editors have no page navigation; relational constraints and browser acceptance need further coverage. |
| **2 — Sources, evidence and reference data** | Source/Evidence CRUD, five typed targets, CatalogReference, editor visibility/edit/restore and batched visibility checks are integrated. | Owner-approved LineUp target, assertion-aspect/conflict-review and publication-warning/unverified semantics are missing (PROV-001); additional identity/biographical targets remain undecided (DEC-001); Person country codes/search keys are missing (GEO-001); Roadmap Country/Region/City wording conflicts with no-Place-in-V1 decision (DOC-031); Evidence PostgreSQL violation tests missing (TEST-011).
| **3 — Images and media** | CatalogImage, primary upload/read/replace, gallery metadata/order/captions/credits, multiple upload and primary selection are implemented and covered by Application/API/storage tests. | IMG-001: no persistent/shared API image storage wiring or restart/multi-replica evidence; IMG-002: Domain Restore exists but no Application/API/Admin recovery path; IMG-003: no agent-suggested image proposal/review/promotion kind. Backup/retention and agent workflow remain open. UI-005 is withdrawn.
| **4 — Query, search and navigation** | GlobalSearch for Artist/Person/Title/Song, alias matching, deterministic per-group paging, public CatalogPagination, and Artist/Person/Line-up Discography/Songbook read models are integrated. | Admin editors remain first-50 (UI-003); UI/API fan-out is tracked in PERF-001–007; complete browser acceptance for global search/public pagination/detail navigation is missing (TEST-013); consistency of filters/sorting/navigation remains to be validated.
| **5 — Collection, ratings and user participation** | Title/Song ratings, Title collection with private PersonalNote, UserId-scoped CommunityStore queries, and Development comments/moderation are integrated. | Production identity/authorization remains absent (AUTH-001); owner isolation lacks PostgreSQL and real multi-principal tests (TEST-012); comments remain unbounded/overfetch hidden rows (PERF-008); CommentReport/CatalogInformationReport are absent on master (COMM-002).
| **6 — Dashboard and statistics** | Dashboard aggregations, Top 10s, genre filters, ranking thresholds/preview and PostgreSQL outbox + LISTEN/NOTIFY + SSE are integrated; §5.6 records API, PostgreSQL, browser and historical exact-SHA soak evidence. SignalR is not an active transport. | DashboardStore still materializes a fixed 17-query full snapshot (PERF-005); production-scale benchmark, network-fault/operational alerting evidence remain open. The active weekly/manual soak workflow exercises 128 streams across two API replicas for 30 minutes. Visual redesign is explicitly deferred.
| **7 — Intelligent ingestion and agents** | Versioned AgentDefinitions, persisted runs/events/proposals, AI-Gateway-compatible client, read-only catalog_search/fetch_url tools, source URL validation, duplicate detection, Admin review, selected transactional Draft promotion and idempotent promotion are implemented. | Current scope is single-process and Development-only: in-memory Channel has no restart recovery/lease (ING-001); evidence is incomplete by item kind (PROV-001); Image/Release/Recording workflows and broader criteria are absent; live AI-Gateway execution is not validated with configured credentials; no distributed worker/concurrency guarantee. DOC-020's old no-implementation status is stale.
| **8 — External integrations** | Rockpedia documents the selected Rockpedia-owned BFF boundary and intended Auth-Gateway/MusicHub/AI-Gateway/Sentinel roles; an AI-Gateway-compatible client is implemented for ingestion. | BFF/OIDC runtime is absent; no MusicHub provider-link model/API/UI or Sentinel integration exists in Rockpedia; live configured AI-Gateway execution is not evidenced. No other repository was inspected. |
| **9 — Security, runtime and production** | Development scaffold and CI exist; non-Development mutations and user-specific endpoints fail closed. | SEC-002 confirms forwarded headers are accepted from any peer because both trust lists are cleared; SEC-003 confirms missing Q10 retention/anonymization and the production privacy gate; AUDIT-001 confirms Q9's daily external checkpoint, partition/retention and database-privilege controls are missing. Real authenticated identity/roles/ownership, secrets/key management, full runtime/browser validation, operational recovery/observability and production security review remain gates. Development unauthenticated writes must never be promoted to HML/PRD. |

### 5.8 Roadmap acceptance-criterion reconciliation

The roadmap's explicit 100% criteria are the starting point, not a claim that each criterion is satisfied. No numeric score is assigned.

| Phase | Acceptance criterion | Current assessment |
|---|---|---|
| 0 | Local runtime, persistence and main workflows validated | Scaffold and CI exist; full Aspire/browser/database restart evidence is not established. |
| 1 | Approved invariant checklist, complete admin CRUD and essential tests | Broad implementation exists; Artist.Type, deleted-row recovery, activity-period editing and lifecycle tests remain open (DOM-001, UI-004, TEST-001–010). |
| 2 | Validated provenance and normalized geographic data | Source/Evidence exists; geography is absent and Evidence target scope needs owner decision (DEC-001). |
| 3 | Runtime image operations, persistence and operational policy | Manual workflows exist; restore and persistence evidence remain open (IMG-001/002). |
| 4 | Browser-validated search/navigation with regression coverage | Public pagination and search exist; admin pagination and request fan-out gaps remain. Full browser acceptance coverage is not established. |
| 5 | Real identity, ownership isolation and authorization tests | Development flows exist; production identity and ownership validation remain gates (AUTH-001). Draft #65 is not delivered master functionality. |
| 6 | Dashboard runtime validation and drill-down adjustments | Aggregation, filters, ranking and SSE are integrated (§5.6); representative scale validation remains open (PERF-005). Visual redesign is deferred, not completed. |
| 7 | Governed research-to-promotion workflow, evidence and concurrency | Initial reviewed ingestion slice exists; broader criteria, provider/entity coverage and durable execution remain incomplete (DOC-020). |
| 8 | Functional external integrations with documented boundaries | Rockpedia-side BFF decision exists; runtime integration does not. Other repositories are outside this audit. |
| 9 | Production identity/ownership, runtime, secrets, recovery and security gates | CI, health endpoints and fail-closed non-Development paths exist; forwarded-header trust, Q10 access-log privacy controls and Q9 audit operational controls remain incomplete (SEC-002/003, AUDIT-001); production acceptance and operational evidence are not established. |

**Remaining reconciliation:** split each compound criterion into independently verifiable items, attach exact code/test/runtime evidence or a missing-evidence marker, and distinguish implemented, validated, deferred and decision-required work. Reconcile the prioritized backlog and historical delivery log against these items before changing percentages. Phase 6's criterion must account for the owner's deferred visual redesign.

### 5.9 Prioritized backlog reconciliation

The roadmap §3 queue is a proposed ordering, not authorization to implement. The following crosswalk preserves its IDs and separates current evidence from pending decisions.

| ID | Current disposition | Evidence / next gate |
|---|---|---|
| RP-001 | Audit in progress | This inventory extends the static closure review; acceptance and test gaps remain. No product fix is authorized by this document. |
| RP-002 | Pending | Geographic normalization remains unimplemented; follow RP-001 and obtain domain/import policy decisions. |
| RP-003 | Partial | Source/Evidence and CatalogReference exist; DEC-001 remains open for additional claim targets. |
| RP-004 | Partial | Manual image workflows exist; IMG-001/002 and runtime persistence evidence remain open. |
| RP-005 | Partial | Public search and pagination exist; UI/API fan-out and browser acceptance remain open. |
| RP-006 | Partial | Collection/ratings exist in Development; AUTH-001 and ownership validation remain gates. |
| RP-007 | Queued | Rockpedia-side provider integration remains pending; no external repository assessment performed. |
| RP-008 | Partial / conditional | Initial reviewed ingestion exists; DOC-020 describes broader incomplete scope. |
| RP-009 | Pending | Rockpedia BFF boundary selected, runtime identity and authorization not integrated (AUTH-001). |
| RP-010 | Pending | CI/scaffold exists; full runtime and production acceptance evidence remains open. |
| RP-011 | Planned | Sentinel integration is future scope; no external readiness claim. |
| RP-012 | Deferred | Dashboard redesign remains explicitly deferred; functional dashboard and SSE are already integrated. |

The RP-001 subqueue in roadmap §3 also requires reconciliation: its original six items predate the additional lifecycle, test and documentation findings in this register. Preserve the existing ordering until the owner approves a revised executable queue. Do not treat a historical delivery entry or a draft PR as acceptance evidence for an unfinished criterion.

### 5.10 Phase 1 acceptance items — first decomposition

This is a traceability checkpoint, not a complete acceptance checklist or a release score. Status describes current master only.

| Acceptance item | Status | Evidence / remaining gate |
|---|---|---|
| Artist classification supports the approved three types | Missing | DOM-001: entity/configuration/migration lack Type; existing-row backfill policy requires a decision. |
| Person activity periods can be created and updated | Partial | Application/API update exists; UI editing absent (UI-001), focused update regression absent (TEST-001). |
| Deleted Person/Artist aliases can be recovered | Partial | Restore commands/routes exist; list contracts hide deleted rows (UI-002); lifecycle tests missing (TEST-005). |
| Primary and child catalog records can be recovered | Partial | Restore commands exist but editor discovery is missing (UI-004); focused lifecycle tests remain incomplete (TEST-006–010). |
| Administrative lists can navigate the full result set | Partial | Five editors fetch the first page without navigation (UI-003); search is available and public pagination is separate. |
| Relationship integrity is enforced | Partial | §5.1 records verified composite FK and uniqueness rules; TEST-004 identifies remaining PostgreSQL constraint coverage. |
| Administrative reads are bounded across collections | Partial | PERF-001–004/006–007 identify UI HTTP fan-out and separate database query fan-out; TEST-003 tracks missing regression evidence. |

The Person activity-period API passes the Development Admin actor to the update/delete/restore commands (CatalogPersonEndpoints.cs, blob a479851a07b01129a48304b68cac6af73596c502); this does not establish production authorization. PersonActivityUseCases.cs (blob 671cca17460501c8522506d7c37c786cdaa9d314) implements the lifecycle operations and audit commits. AUTH-001 remains the separate runtime identity boundary gate.

### 5.11 Remaining phase acceptance items — traceability queue

These are proposed verification items derived from the roadmap's existing criteria, not newly approved scope. A delivered component is not equivalent to acceptance of the complete workflow. Exact runtime/test evidence and owner decisions remain to be attached where indicated.

| Phase | Acceptance item | Current evidence / gap |
|---|---|---|
| 0 | Build and test solution | CI workflow exists; exact-head result required for each change. |
| 0 | Run API/Web/PostgreSQL through Aspire and verify persistence after restart | Scaffold exists; complete runtime evidence not established. |
| 0 | Resolve third-party JavaScript policy exceptions | ARCH-002 identifies component-level interop; owner decision required. |
| 2 | Attach sources/evidence to supported facts and relationships | **Partially implemented; important approved semantics remain absent.** Current Evidence targets are LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod; the owner-approved initial target LineUp is missing (PROV-001). EvidenceSection is present for all five implemented target kinds; Source/Evidence CRUD and general CatalogReference for Artist/Person/Title/Song are implemented. However, Evidence has no approved assertion-aspect field, relation/conflict state or review lifecycle, and the approved manual-publish warning/internal unverified flag is not implemented; agent promotion only auto-attaches Evidence to membership and credit items. DEC-001 is narrowed to additional identity/biographical targets beyond the owner-approved baseline. TEST-011 records the absence of PostgreSQL constraint-violation coverage for the Evidence target FKs/check constraint. |
| 2 | Normalize Country/Region/City and maintain aliases | **Partially represented, not normalized.** `Artist` stores `OriginCountryCode` (ISO alpha-2) and free-text `OriginCity`; `Person` stores free-text `BirthPlace`/`DeathPlace`. Current Domain files: `Artist.cs` blob `96940a0d554fcfc973186271b0e59a01d5a4142a` and `Person.cs` blob `958444fda33940551c8f54c1a659c5eb146f9064`. No Country/Region/City catalog entities or corresponding IDs appeared in the Domain catalog directory; searches for `CountryId`, `RegionId`, `CityId` and geographic alias entities returned no matches. The roadmap still requires normalization, migrations, API/UI, reference data and an import/alias policy. No authoritative owner-approved geographic model/import policy was located in this pass; keep RP-002 pending and do not infer hierarchy, country-code policy or historical-name semantics. |
| 3 | Upload, read, order and select primary images | **Implemented in source and handler tests; browser/runtime acceptance not established.** `CatalogImageEndpoints` exposes primary and gallery upload/read/reorder/set-primary/update/delete routes; `ImageHandlerTests` exercises upload validation, replacement, credit update, delete and gallery lifecycle. `LocalDiskImageStorageTests` verifies save/open/delete round-trip in a temporary directory, not deployment persistence. |
| 3 | Recover deleted images and preserve bytes across restart | **Not accepted yet.** `CatalogImage.Restore` exists at Domain level, but `ImageUseCases`, `CatalogImageEndpoints` and Admin UI expose no restore workflow. Storage is local disk (`LocalDiskImageStorage`); AppHost configures a PostgreSQL data volume but no API image-storage volume, `Images:StoragePath` is empty in `appsettings.json`, and `dev/docker-compose.yml` contains only Adminer. Tests use temporary local directories/fake storage; no restart-durability or multi-replica test was found. See IMG-001/002. |
| 4 | Search, filter, paginate and navigate public catalog | **Functional public baseline is implemented; browser acceptance is only partial.** `Artists.razor` uses server-side search and `CatalogPagination`; the reusable component exposes previous/next page and total count. The Playwright test project currently contains only `DashboardLiveUpdatesLifecycleTests` and `DashboardSseBrowserTests`; no browser test for public catalog search, filters, pagination, detail navigation, Discography or Songbook was found. Thus CI's browser partition does not yet establish RP-005 acceptance for those flows. Manual/browser acceptance evidence remains to be recorded. |
| 4 | Bound administrative list and association requests | UI-003 and PERF-001–004/006–007; distinguish HTTP from SQL fan-out. |
| 5 | Maintain own collection and ratings with authenticated ownership | **Application-level owner scoping is implemented and unit-tested; real identity and persistence-boundary isolation are not accepted.** `CommunityCommandHandlers` requires `ActorContext.LocalUserId` for writes and queries collection/rating rows by that local user ID; `CommunityStore` applies `UserId` predicates in SQL. `CommunityHandlerTests.Collection_SetListAndRemove_IsPrivateToOwner` verifies a stranger cannot see/remove another user's collection using the test fake store. The API currently provisions one fixed Development identity; non-Development user-specific routes fail closed. No CommunityStore PostgreSQL integration test or authenticated multi-user browser/API test was found (TEST-012; AUTH-001). |
| 5 | Moderate comments and handle reports | Comment foundation exists; report workflow remains parked in draft #65. |
| 6 | Aggregate dashboard data and publish invalidation via SSE | Implemented; automated evidence crosswalk in §5.6. |
| 6 | Validate representative scale and browser behavior | PERF-005 and runtime evidence remain open; visual redesign is deferred. |
| 7 | Review ingestion proposals before explicit promotion | Initial slice exists; full criteria-driven workflow, evidence enforcement (PROV-001), provider coverage and durable execution remain open (DOC-020/ING-001). The worker dispatch queue is an in-process unbounded `Channel<Guid>`; no persisted dispatch/lease or startup recovery query exists in `IIngestionStore`. |
| 8 | Implement Rockpedia-side BFF identity boundary | Approved design; runtime integration pending (AUTH-001). |
| 8 | Consume provider and monitoring integrations | Rockpedia-side contracts/runtime acceptance remain pending; no sibling repository readiness claim. |
| 9 | Enforce authenticated roles and ownership outside Development | Non-Development fail-closed behavior exists; real identity integration remains pending. |
| 9 | Validate recovery, operational configuration and security | CI/scaffold exist; production acceptance evidence remains open. |

### 5.12 Phase 2 acceptance items — Source/Evidence and geographic reference data

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Reusable Source CRUD and metadata | Implemented baseline | Source has Title, Type, optional AuthorOrPublisher, Year, URL, active/deleted state; Application/API and SourcesEditor provide create/update/activate/deactivate/soft-delete/restore. Current Type enum is Book/Website/LinerNotes/Interview/Other. |
| Claim-specific Evidence with typed FK integrity | Partial | Five target kinds are implemented and the DB check enforces exactly one target column. The owner-approved LineUp target is missing; current targets also include later-added RecordingCredit and PersonActivityPeriod. |
| Evidence identifies the exact assertion it supports | Missing approved behavior | The owner decision requires aspect values for formation existence/name/dates, membership/individual dates/role, and Title/Song credit participation/role/detail. Current Evidence only has TargetType/TargetId, Note and Locator; no aspect is stored (PROV-001). |
| Conflicting evidence is retained and routed to editorial review | Missing approved behavior | Current Evidence has no relation (supports/contradicts/qualifies/cannot-establish), conflict status, review state, reviewer or review outcome fields. |
| Manual CRUD can publish facts with a warning and internal unverified flag | Missing approved behavior | CatalogEntity has status/deletion/timestamps only; no unverified flag or evidence-warning state. Current Publish handlers do not check for Evidence or return an evidence warning (PROV-001). |
| Agent-ingested facts require Evidence before approval | Partial / not enforced end-to-end | Ingestion items require an HTTP(S) source URL, but automatic typed Evidence creation occurs only for LineUpMember and Title/Song Credit promotions. ArtistDetails, Person, LineUp, Title and Song promotions do not attach typed Evidence; there is no publication-time Evidence gate. Promoted records are saved as Draft. |
| Evidence create/edit/delete/restore UI and browsing | Implemented for current target types | EvidenceSection is used by ArtistDetail (LineUpMember), PersonDetail (PersonActivityPeriod), TitleDetail, SongDetail and RecordingDetail. It supports add, edit Note/Locator, soft-delete, show-deleted and restore. SourcesEditor lists evidence by source. |
| General bibliography distinct from claim Evidence | Implemented | CatalogReference has typed references to Artist, Person, Title and Song and a shared add/edit/delete/restore UI. It is not a substitute for Evidence about a specific assertion. |
| PostgreSQL enforcement regression tests | Partial | Domain tests verify the exactly-one target invariant; EvidenceVisibilityBatchPostgresTests tests valid typed targets and bounded visibility queries, but no focused test deliberately violates the Evidence target CHECK or FK constraints (TEST-011). |
| Country/Region/City normalization and aliases | Roadmap/domain-decision mismatch; Person fields incomplete | The owner-approved V1 Person decision specifies free-text birth/death place plus ISO alpha-2 birth/death country codes and normalized search keys, and explicitly says there is no Place entity in V1. Current Person.cs (blob 958444fda33940551c8f54c1a659c5eb146f9064), PersonCreditConfigurations.cs (blob 980df40f7662fc37a36de21157f144b0eb805fc4), API contracts and PersonsEditor store only free-text BirthPlace/DeathPlace; BirthCountryCode/DeathCountryCode and normalized place search keys are absent (GEO-001). Artist has ISO OriginCountryCode and free-text OriginCity. No Country/Region/City entities, IDs or geographic alias tables exist. Roadmap Phase 2 asks for normalized catalogs, which must be reconciled against the later owner-approved no-Place-in-V1 decision (DOC-031). Do not create a Place hierarchy by inference. |

**Source-of-truth correction:** domain-closure-proposal.md §“Source / Evidence — domain closure status” records the 2026-12-12 owner approval. The opening status in source-evidence-model.md and the older “no implementation authorized” paragraphs are historical and contradict both that decision and current implementation; keep DOC-012/DOC-018 for the documentation reconciliation. Do not infer that the old proposal's every optional metadata field was individually approved unless the decision register says so.

### 5.13 Phase 3 acceptance items — image/media lifecycle

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Upload and validate a primary image | Implemented in code/tests | ImageHandlerTests covers Admin-only upload, MIME/content validation, size limits, storage and audit metadata; CatalogEndpointTests covers API upload and public/Admin visibility. |
| Read primary image and content | Implemented in code/tests | ImageUseCases and CatalogImageEndpoints provide metadata/content reads; API tests cover ETag and visibility. Runtime/browser evidence beyond CI is not established. |
| Replace primary image | Implemented in code/tests | Replacement soft-deletes the previous metadata while retaining bytes; ImageHandlerTests verifies one live primary remains. |
| Maintain gallery, captions/credits, ordering and primary selection | Implemented in code/tests | PrimaryImageEditor supports add/edit/reorder/set-primary/remove; ImageHandlerTests and CatalogEndpointTests exercise the workflow. |
| PostgreSQL enforcement of image owner/primary constraints | EF model declarations exist; PostgreSQL violation tests missing | ImageConfigurations declares exact-one-owner CHECK, owner FKs and one-live-primary partial unique indexes; current ImageHandlerTests use fake storage/store (TEST-016). |
| Restore soft-deleted image | Missing Application/API/UI path | Domain CatalogImage.Restore and Domain test exist, but no restore command, deleted-image list query, endpoint or Admin action exists (IMG-002). |
| Preserve image bytes across API container recreation and share across replicas | Not validated / runtime wiring absent in repository | LocalDiskImageStorage round-trip tests use a temporary directory; AppHost does not mount/configure persistent/shared API image storage. Verify effective Images:StoragePath and add restart/shared-read evidence (IMG-001). |
| Backup, retention and reference-aware blob cleanup | Policy/runtime acceptance open | Bytes are retained on metadata soft-delete/replacement; no reference-aware cleanup job or validated backup/restore policy was identified. |
| Agent-suggested image review and approval | Not implemented; roadmap pending | IngestionItemKind has no Image kind; no proposal/content acquisition/review/promotion contract exists (IMG-003). Keep distinct from manual CRUD. |

### 5.14 Phase 4 acceptance items — search, pagination and navigation

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Global search across Artist, Person, Title and Song | Implemented baseline | SearchCatalog API + GlobalSearchReadStore perform bounded server-side filtering, alias matching for Artist/Person, publication visibility and deterministic paging. GlobalSearchReadStoreTests covers aliases, visibility/merge exclusion and per-group pagination. |
| Search UI paging and navigation | Implemented in UI; browser acceptance missing | GlobalSearch.razor presents four result groups with independent Previous/Next paging and canonical detail links. It issues a fixed four parallel requests per search, not a request per returned item. No dedicated browser test was found (TEST-013). |
| Public list pagination | Implemented baseline | Artists, Persons, Titles, Songs and Releases use CatalogPagination with server-side page state; do not confuse this with the separate first-50 admin-editor limitation (UI-003). |
| Artist/Person/LineUp Discography and Songbook | Implemented baseline | Read models, API endpoints and detail tabs are present and paginated; current audit found no source-level claim that these read models are absent. Browser workflow validation remains open. |
| Multi-genre filtering and ranking navigation | Implemented baseline | Dashboard and ranking filters include multi-genre selection; dashboard/SSE tests cover realtime behavior, not the complete catalog search/navigation journey. |
| Cross-screen consistency of filters, sort, pagination and detail links | Not fully validated | Roadmap explicitly requires a consistency audit; Browser.Tests currently contains only DashboardLiveUpdatesLifecycleTests and DashboardSseBrowserTests. No dedicated end-to-end search, public pagination or catalog-navigation browser test exists (TEST-013). |
| Admin list reachability and association request bounds | Known gaps | Five Admin editors fetch only page 1/pageSize 50 (UI-003); UI/API collection fan-out is recorded separately in PERF-001–007. |

### 5.15 Phase 5 acceptance items — collection, ratings and participation

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Title and Song ratings as separate identities, score 1–5 | Implemented baseline | Separate TitleRating/SongRating domain entities, handlers, endpoints and UI; Domain tests verify integer 1–5 bounds; API Development flow verifies Song rating summary. |
| Personal collection for canonical Title with status and private note | Implemented baseline | CollectionItem stores UserId, TitleId, Owned/Wishlist status and optional PersonalNote (max 1,000 chars); Domain and Application tests cover note normalization, create/list/remove and owner-vs-stranger behavior. |
| Enforce owner scoping in application and persistence queries | Code path implemented; persistence proof incomplete | CommunityStore scopes rating and collection lookups/lists by UserId; CommunityConfigurations has unique (UserId, TitleId/SongId) indexes. No CommunityStore PostgreSQL ownership-isolation test exists (TEST-012). |
| Resolve real authenticated identity to a Rockpedia local user | Not implemented in runtime | CommunityEndpoints provisions one fixed Development local user; non-Development user-specific endpoints return 404 until the approved BFF/identity integration exists (AUTH-001). |
| Verify two authenticated users cannot access each other's ratings/collection | Not accepted | Application fake-store test covers collection owner vs stranger; API test uses one Development identity and EF InMemory. No two-principal PostgreSQL/API/browser isolation test exists (TEST-012). |
| Comments and moderation foundation | Implemented in Development | Comment CRUD, author edit/delete, Admin hide/unhide and visibility rules exist; API integration test exercises the Development user. Production identity/moderation access remains gated by AUTH-001. |
| PostgreSQL enforcement of comment target constraints | EF model declarations exist; PostgreSQL violation tests missing | CommunityConfigurations declares exactly-one-target CHECK plus author/target FKs; Application fake-store and API EF-InMemory tests do not prove PostgreSQL enforcement (TEST-016). |
| Comment reporting and catalog information reports | Not implemented on master | No CommentReport/CatalogInformationReport entity, migration or endpoint exists; candidate workflows remain in Draft PR #65 (COMM-002). |
| Public comment list pagination and bounded reads | Missing | Comment list has no page/limit contract; Application requests hidden rows from the store then filters after materialization, and PERF-008 records unbounded per-target reads. |
| Real-identity browser acceptance for collection/rating/comments | Not validated | Browser.Tests has no authenticated multi-user workflow; only dashboard SSE/lifecycle browser tests exist. Keep separate from the current Development API integration test. |

### 5.16 Phase 6 acceptance items — dashboard, rankings and realtime updates

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Dashboard totals and Top 10 Artist/Title/Song | Implemented baseline | DashboardQueryHandlers aggregates totals and ranked lists; Application tests cover pooled Artist scores, independent Song ratings, vote counts and deterministic ranking order. |
| Genre filters and ranking thresholds | Implemented baseline | Parent/subgenre expansion and OR/AND behavior are in the handler; DashboardHandlerTests cover filters. RankingSettingsHandlers provide Admin save/preview; RankingSettingsHandlerTests cover validation and preview changes. |
| Live invalidation after catalog commits | Implemented and integration-tested | Transactional PostgreSQL outbox, LISTEN/NOTIFY listener per API replica, SSE connected/change/heartbeat events, bounded queues/coalescing and retention maintenance are mapped in §5.6. |
| Browser SSE lifecycle/reconnect | Implemented and tested | Browser tests cover reconnect after API stream interruption and navigation away/back; lifecycle tests cover disposal and pending-read races. |
| Multi-replica SSE delivery/soak | Workflow implemented; historical pass recorded | Active dashboard-sse-soak.yml exercises 128 streams over two API replicas for 30 minutes and 30 notification rounds. §5.6 records a historical passing exact-SHA soak run; this is not a production-capacity benchmark. |
| Dashboard scale and query efficiency | Partial / scale risk | DashboardStore issues a fixed 17-query snapshot, but loads full tables and DashboardQueryHandlers filters/materializes in memory (PERF-005). No representative production-scale benchmark was found. |
| Visual redesign and indicator/drill-down refinements | Deferred / pending prioritization | Owner explicitly deferred the visual redesign. Do not treat deferred redesign as a defect or start it during this audit; functional/browser review of remaining indicators is separate. |
| Production monitoring and network-fault operations | Not fully validated | Tests cover reconnect and listener restart invalidation, but direct fault injection of an active PostgreSQL listener/network partition and production alerting/operational response evidence remain open. |

### 5.17 Phase 7 acceptance items — intelligent ingestion and agents

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Versioned agent definitions and Admin management | Implemented baseline | AgentDefinition + immutable AgentDefinitionVersion rows store Markdown versions and hashes; Admin Agents screen/API can list, edit/save a new version and deactivate. |
| Execute research through AI-Gateway | Adapter implemented; live runtime not validated | AiGatewayLlmClient is OpenAI-compatible and configured via Ingestion:LlmBaseUrl/ApiKey/Model outside the repository. API returns 503 when missing; Application tests use a fake LLM. No live configured AI-Gateway execution evidence was found. |
| Read-only catalog/source tools | Implemented baseline | Agent has catalog_search and guarded fetch_url only; no catalog write tool exists. WebFetcher validates public HTTP(S) hosts and revalidates redirects. |
| Proposal schema, source validation and duplicate detection | Partial | Server validates structured proposal/source URLs and batches Person/Title/Song duplicate searches. IngestionItemKind covers ArtistDetails, Person, Title, Song, LineUp, LineUpMember, Credit and Evidence; Release/Recording/Image proposals are absent. |
| Conflict and assertion-level evidence review | Incomplete | Proposal carries optional duplicate/conflict text and Admin checkbox review, but approved per-assertion Evidence aspects/conflict-review/publish policy are not implemented (PROV-001). |
| Admin review and explicit transactional promotion | Implemented initial slice | Admin selects/rejects proposal items; selected items promote transactionally as Draft. Repeated promotion is idempotent; tests cover cancellation, selected-only promotion and Source/Evidence creation for supported relationship items. |
| Evidence before approval for all agent-researched facts | Incomplete | Only membership and Title/Song credit promotion auto-create typed Evidence; ArtistDetails, Person, LineUp, Title and Song facts do not (PROV-001). |
| Durable dispatch, restart recovery and multi-worker concurrency | Not implemented | Persisted run/events/proposals are dispatched through a process-local unbounded Channel; no startup recovery, persisted claim/lease or concurrency test exists (ING-001). |
| Production authorization and multi-user review | Not implemented in runtime | Ingestion endpoints are Development-only and use the Development Admin actor; non-Development returns 404 until the approved BFF identity integration (AUTH-001). |

### 5.18 Phase 8 acceptance items — external integration boundaries (Rockpedia-only evidence)

| Integration | Current Rockpedia-side evidence | Remaining acceptance gate |
|---|---|---|
| Auth-Gateway / OIDC / BFF | Owner-approved Rockpedia-owned BFF boundary and integration contract are documented; LocalUser supports issuer+subject mapping; AUTH-001 records the runtime gap. | No AddAuthentication/UseAuthentication/OIDC middleware, BFF session/cookie/CSRF endpoints or token validation exists in Program.cs. Production user-specific endpoints fail closed. Implement only after the approved BFF contract and client registration are ready. |
| MusicHub provider discovery | README/roadmap describe the intended provider discovery and external Song links boundary. | No provider-link/external-provider model, provider ID fields, availability API or Song provider-link UI were found in Rockpedia source; searches for Spotify, Deezer, providerId and ExternalProvider returned no code results. Do not inspect or infer MusicHub repository readiness in this Rockpedia-only audit. |
| AI-Gateway | Rockpedia has an OpenAI-compatible AiGatewayLlmClient used by the initial ingestion slice, configured by Ingestion:LlmBaseUrl/ApiKey/Model. | This is a narrow ingestion adapter, not broad AI orchestration; live configured execution is not evidenced. No other repository or provider runtime was inspected. |
| Sentinel | README/roadmap and architecture docs describe future monitoring direction. | No Sentinel client, contract, synchronization, webhook or UI integration was found in Rockpedia source. Sibling-repository readiness is outside scope. |

### 5.19 Phase 9 acceptance items — security, runtime and operational readiness

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Build/test/Docker validation and development scaffold | Implemented baseline | GitHub Actions validates .NET build/test and Docker build where applicable; CI provisions PostgreSQL 17 and sets ROCKPEDIA_TEST_POSTGRES. AppHost and health endpoints exist. |
| Non-Development fail-closed behavior | Implemented baseline | Program.cs rejects API mutations and user-specific endpoints outside Development until real authentication/local authorization is integrated; API tests verify representative rejection paths. This is a safety gate, not production authentication. |
| Real authentication, local roles and ownership enforcement | Not implemented in runtime | AUTH-001: approved BFF boundary is documented, but no OIDC/BFF authentication middleware or session boundary exists. Community and ingestion are Development-only. |
| Trusted proxy/client-IP handling | Defective against approved Q10 decision | SEC-002: Program.cs enables forwarded headers while clearing KnownProxies and KnownNetworks, which removes the allow-list and processes headers from any peer; approved trust-nothing-by-default behavior is not met. |
| Access-log privacy, retention and anonymization | Incomplete | SEC-003: Q10 requires retention/anonymization and production privacy gates that are not operationalized; access logging exists but does not satisfy the full approved controls. |
| Audit integrity, external checkpoint and retention | Incomplete | AUDIT-001: Q9 daily external checkpoint, partition/retention and least-privilege database controls are missing or not evidenced. |
| Secrets and Data Protection key persistence | Not validated / not yet integrated | Ingestion secrets are read from external configuration, not committed appsettings. No BFF cookie/Data Protection key-ring setup or production secret-rotation evidence exists; reassess when BFF implementation is authorized. |
| Database migration, backup and recovery operations | Not accepted | The full CatalogDbContext chain is not exercised by CI (TEST-015), and the Title.LineUp migration is not discoverable by EF (MIG-001); no production migration/recovery run or backup/restore acceptance evidence was found. No production operational readiness claim. |
| Browser/E2E and operational security review | Incomplete | Browser.Tests currently covers dashboard SSE lifecycle/reconnect only; TEST-013 records search/navigation gaps and TEST-012 records missing authenticated multi-user tests. No complete product E2E or production security review is evidenced. |

**Phase 9 boundary:** these findings describe repository evidence only. They do not authorize production deployment, infrastructure changes, migration execution or changes outside Rockpedia.

### 5.20 Phase 0 acceptance items — technical foundation and runtime

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| .NET 11/C# 15, Clean Architecture, Vertical Slices and solution build | Implemented/build-validated | global.json pins .NET SDK 11.0.100; Directory.Build.props sets C# 15; CI builds API, Web and AppHost and runs five test projects. |
| PostgreSQL/EF Core schema and migrations | Versioned; discovery defect and full-chain execution gap | Legacy rockpedia and new rockpedia-db contexts/databases are wired in AppHost; 19 migration source classes exist, but AddTitleLineUpAssociation is not discoverable by EF (MIG-001), startup does not apply migrations, and no test applies the complete chain to a fresh database (TEST-015). |
| Dockerfiles and Aspire AppHost | Build-validated; full AppHost runtime not validated | API/Web Dockerfiles and AppHost build in CI. The CI smoke workflow starts PostgreSQL/API/Web containers directly; it does not execute the Aspire AppHost as the orchestrator. |
| Persistent PostgreSQL data | Configured in AppHost | AppHost PostgreSQL resource uses WithDataVolume; this establishes the declared volume, not a verified restart/restore test of the complete application. |
| Separate databases and least-privilege application users | Partial | AppHost has separate legacy/catalog databases, but does not provision a dedicated Rockpedia database role/user or grants required by the shared ADR (ARCH-003). Sibling project roles are outside this audit. |
| Same-origin Web/API proxy and SSE flush | Partially validated by CI | Nginx proxies /api and /api/events; CI smoke checks direct API SSE handshake and SSE flush through Nginx. It does not demonstrate full browser navigation/API CRUD through a complete Aspire cycle. |
| Complete Aspire → PostgreSQL → API → Web → browser → restart persistence cycle | Not demonstrated | CI builds AppHost and runs direct Docker smoke plus targeted SSE browser tests; no recorded full Aspire browser workflow or app/database restart persistence acceptance exists. |
| Health checks and CI | Baseline implemented; readiness coverage incomplete (OPS-001) | `/health/live`, `/health/ready` and `/health/dashboard-events` exist; `/health/ready` checks only the legacy DB, and AppHost probes `/health/live` rather than readiness. CI includes build/test, PostgreSQL-backed test matrix, Docker smoke and targeted BrowserSmoke when relevant files change. |
| JavaScript policy for MudBlazor components | Decision/validation gap | MudFileUpload, MudPopoverProvider, MudDatePicker and MudDialog use MudBlazor JS interop; scoped exceptions vs replacement remain undecided (ARCH-002). |
| Residual SignalR references | Stale infrastructure/code comments | Nginx retains the `/hubs/` WebSocket proxy and Application DI retains a comment describing a SignalR-backed notifier; current runtime uses SSE only and has no SignalR registration (ARCH-001/DOC-024). |


**Roadmap candidate review result:** PR #150 marks P0-05 (“Catalog persistence uses EF Core with the PostgreSQL provider, a dedicated catalog DbContext and versioned migrations”) Completed. Its wording bundles three separable outcomes and is not atomic under the adopted documentation standard. Source evidence confirms the PostgreSQL provider, a dedicated `CatalogDbContext`, and a versioned migration mechanism; 18 of 19 migration source classes have EF discovery metadata. `AddTitleLineUpAssociation` is the one undiscoverable class (MIG-001), and no inspected path executes the complete chain (TEST-015). The criterion does not explicitly promise that every declared migration is discoverable or that the full chain has been executed, so MIG-001/TEST-015 alone do not establish that its narrow “mechanism exists” status is false. For Workstream E, split the bundled outcome into atomic criteria: (a) EF Core/PostgreSQL provider and dedicated context configured (candidate Completed); (b) every intended migration is discoverable (candidate Partial, 18/19); and (c) the complete ordered migration chain applies successfully to a fresh database and is validated (Pending until demonstrated). Confirm scope against owner-approved acceptance intent before counting the split, then recalculate the active denominator; do not preserve 12.5/14 automatically. This is an acceptance-criterion decomposition recommendation, not an implementation authorization.
### 5.21 Phase 1 acceptance items — main catalog and administrative CRUD

| Acceptance item | Status | Evidence and remaining gate |
|---|---|---|
| Core entities and persistence | Broadly implemented | Artist, Person, Title, Song, Release, Recording/Version, Track/Medium, LineUp/Membership, credits, genres, aliases, Source/Evidence and CatalogReference have Domain/configuration/migration mappings; see §5.1 inventory. |
| Approved Artist classification | Missing | Artist.Type and its mapping/migration are absent despite approved Band/SoloArtist/Project values (DOM-001). |
| Approved Person biographical fields | Partial | Birth/Death place text exists; approved birth/death ISO country codes and normalized search keys are absent (GEO-001). |
| Admin CRUD for core catalog and supporting records | Broadly implemented | Editors exist for Artist, Person, Title, Song, Release, Recording, TitleType, ReleaseFormat and Sources; relation editors cover credits, memberships, genres and aliases. The audit does not recommend rebuilding existing CRUD. |
| Person activity-period edit workflow | API/Application implemented; UI incomplete | Update command and API route exist, but PersonsEditor has no edit selection/form/save path (UI-001); update/lifecycle tests remain incomplete (TEST-001/008). |
| Soft-delete recovery and alias restore discovery | Partial | Restore commands/routes exist for many root/child types, but Admin lists hide deleted records for multiple families; Person/Artist alias lists lack includeDeleted. See UI-002/UI-004 and TEST-005–010. |
| Relationship and publication invariants | Partial; one migration is not discoverable | Release/Recording/Track composite FKs, unique indexes and checks are present in EF configuration/migrations; however, `AddTitleLineUpAssociation` lacks EF migration-discovery metadata (MIG-001). TEST-004 and TEST-017 identify missing negative PostgreSQL writes for recording/release/track and Person/membership/credit/Genre relationships; TEST-015 records that the complete migration chain is not exercised. |
| Administrative list navigation | Incomplete | Five Admin editors fetch only page 1/pageSize 50 without navigation (UI-003); public CatalogPagination is implemented separately. |
| Bounded association reads | Incomplete | Artist/Release UI HTTP fan-out and Release database query fan-out remain in PERF-001–007; distinguish UI requests from actual SQL N+1. |
| Essential browser acceptance | Incomplete | Browser.Tests is currently limited to dashboard SSE/lifecycle; catalog edit/recovery/search/navigation journeys lack end-to-end coverage (TEST-013). |

**Scoring method: normatively defined by the adopted Repo-Governance v1.5.0 baseline.** The Shared Project Documentation Standard defines equal-weight active criteria with Completed = 1, Partial = 0.5 and Pending = 0; parked, deferred, cancelled and exploratory criteria are excluded. Phase progress is calculated directly from that phase's criterion scores. Overall progress is calculated directly across all active criteria, not by averaging phase percentages; values are rounded to one decimal place and accompanied by numerator/denominator. The unresolved work is to make the criteria atomic and non-overlapping, reconcile their current status and exact evidence, and establish the complete active denominator. No owner re-approval of the formula or weights is required; do not calculate replacement percentages until the evidence and denominator are reproducible.

### 5.22 Persistence invariant and migration-execution crosswalk

This pass reconciles high-risk relational mappings against the current EF configuration, migration and test sources. It confirms model intent and schema declarations; it does not claim that the full migration chain has executed successfully.

| Invariant | Domain / EF / migration evidence | PostgreSQL test evidence | Current assessment |
|---|---|---|---|
| Title.LineUp belongs to the same Artist as Title | `TitleConfiguration` declares the composite FK (LineUpId, ArtistId) → LineUp (Id, ArtistId); migration source contains the column/constraint operations | No focused invalid-composite-FK write test found | Model declaration exists, but the migration class lacks EF discovery attributes and has no Designer file; the schema change is not discoverable by EF migration enumeration (MIG-001). |
| One live default RecordingVersion per Recording | Partial unique index `ux_recording_versions_default`; at-least-one rule is transactional in Application use cases | Model metadata assertion only; ReleaseRecording workflow tests use InMemory | At-most-one is declared for PostgreSQL; at-least-one is not a DB constraint and lacks dedicated PG transaction coverage (TEST-004). |
| ReleaseMedium ownership, format and position | Required Release and ReleaseFormat FKs; `position > 0`; partial unique (ReleaseId, Position); alternate key (Id, ReleaseId) | No focused invalid-FK/duplicate-write test found | Declared in model/migration; negative PG enforcement tests missing (TEST-004). |
| ReleaseTitle membership | Unique (ReleaseId, TitleId), with required Release and Title FKs | No focused invalid/duplicate PG test found | Declared in model/migration; negative PG enforcement tests missing (TEST-004). |
| Track medium/Release and Title/Release consistency | Composite FKs to ReleaseMedium (Id, ReleaseId) and ReleaseTitle (ReleaseId, TitleId); required RecordingVersion FK; `position > 0`; live (ReleaseMediumId, Position) unique | PostgreSQL suite verifies read query count/visibility, not invalid writes; workflow semantics use InMemory | Cross-record consistency is declared in model/migration, but invalid combinations are not directly tested against PostgreSQL (TEST-004). |
| RecordingArtist and TrackArtist pairs | Required parent FKs and unique (RecordingId, ArtistId)/(TrackId, ArtistId); positive optional display positions | No focused duplicate-pair PG test found | Declared in model/migration; negative PG enforcement tests missing (TEST-004). |
| Artist and Person descriptive-field constraints | Artist ISO alpha-2 origin code and formed/ended partial-date precision; Person birth/death partial-date precision and birth-name length | `DescriptiveFieldTests` and handler/API tests cover domain validation and valid flows; `CatalogDbContextTests` inspects model metadata only; `PersonSoloArtistPostgresTests` covers the separate one-to-one invariant, not descriptive CHECK violations | Declared in EF configuration/migration; no negative PostgreSQL enforcement tests found (TEST-018). |
| Person membership, roles, credits and activity | Required Person/LineUp/Role/Title/Song FKs; live unique pairs for membership, member roles, credits and default roles; RoleContext allowed-value/unique constraints; ongoing-period CHECK | `PersonCreditIntegrationTests` uses EF InMemory; `PersonSoloArtistPostgresTests` covers only the separate Person/Artist one-to-one | Declared in model/migration; PostgreSQL violation tests for these relationship families are missing (TEST-017). |
| Genre hierarchy and assignments | Parent Genre FK; unique normalized name/slug; TitleGenre/SongGenre target FKs and live pair uniqueness | `GenreIntegrationTests` uses EF InMemory; `GenreRestorePostgresTests` covers Genre/GenreAlias uniqueness/restore only | Declared in model/migration; PostgreSQL violation tests for parent/assignment constraints are missing (TEST-017). |
| Evidence typed target | Exactly-one-of-five-target CHECK plus Source and five optional target FKs | PostgreSQL visibility test creates valid rows but does not violate CHECK/FKs | Declared in model/migration; negative PG tests separately tracked by TEST-011. |
| TitleSong pair and position | Partial unique (TitleId, SongId)/(TitleId, DefaultPosition) and positive-position check | `TitleSongPostgresTests` executes duplicate pair/position, soft-delete reuse and restore conflict against PostgreSQL | Direct PG enforcement coverage exists for this relationship; do not duplicate TEST-004. |

**Migration execution boundary:** the catalog has 19 migration source classes and a current model snapshot, but only 18 have EF migration-discovery metadata; `AddTitleLineUpAssociation` is missing `[DbContext]`/`[Migration]` attributes and a `.Designer.cs` file (MIG-001). API startup and AppHost do not apply CatalogDbContext migrations; `docs/development/docker-aspire.md` explicitly describes migration execution as a separately controlled task. CI's direct Docker smoke uses PostgreSQL without catalog migrations. PostgreSQL tests generally use `EnsureCreatedAsync`; CatalogReference tests manually apply one migration after EnsureCreated and comment that the historical full chain has unrelated legacy failures. Model-snapshot parity checks metadata, not migration execution. See MIG-001 for the undiscoverable Title.LineUp migration and TEST-015 for the full-chain validation gap.
**Two-context boundary (verified):** `src/Rockpedia.Api/Program.cs` always registers the legacy `RockpediaDbContext` against `ConnectionStrings:rockpedia` (falling back to `DefaultConnection`); the legacy `ApiEndpoints.MapEndpoints` routes and `/health/ready` still use it. Its 2025 `InitialCreate` migration/snapshot belongs to `Rockpedia.Api`. Separately, when `ConnectionStrings:rockpedia-db` is configured, Program registers `CatalogDbContext` through `AddCatalogPersistence`; the new catalog endpoints and all Domain-based stores use it, with migrations in `Rockpedia.Infrastructure` and history table `__ef_migrations_history`. AppHost provisions both databases and waits for both. These are intentionally separate databases/contexts, not duplicate migrations targeting one database; do not remove the legacy context merely because the new catalog is primary. However, `/health/ready` checks only the legacy context, not the configured catalog database; this is recorded as OPS-001 below.




### 5.23 Community, image, ingestion and audit persistence crosswalk

This pass extends the persistence review beyond the Release/Recording/Track subset. It records EF model declarations and their boundaries; it does not claim that every migration has been applied or that every constraint has a negative PostgreSQL test. The full-chain migration limitation and MIG-001 remain applicable (TEST-015/MIG-001).

| Area | Current EF persistence declarations | Validation boundary / remaining evidence |
|---|---|---|
| Local user identity | `LocalUserConfiguration` maps the nullable issuer/subject pair with an exactly-both-or-neither CHECK and a partial unique index on live non-null issuer+subject. | This is a database identity mapping, not authentication. AUTH-001 remains: runtime identity/BFF is not integrated. |
| Ratings | TitleRating and SongRating each require UserId plus their target FK; score CHECK enforces integer 1–5; partial unique indexes enforce one live rating per user/target. | Application and Domain tests exist, but the API uses a fixed Development identity and EF InMemory in the relevant endpoint flow. No two-principal PostgreSQL/API isolation proof was found (TEST-012). |
| Collection | CollectionItem requires LocalUser and Title FKs; status CHECK limits values to owned/wishlist; partial unique index enforces one live item per user/title. PersonalNote is bounded by its configured maximum. | The owner-vs-stranger test uses the fake Application store; the PostgreSQL persistence boundary is not directly tested for cross-user isolation (TEST-012). |
| Comments | Comment requires an author FK and exactly one Title/Artist/Song target via CHECK; target FKs are RESTRICT; moderation state and body length have CHECK constraints; target/author indexes are declared. | The mapping does not provide pagination. Current handler requests hidden rows then filters in Application, and the UI materializes the full list (COMM-001/PERF-008). No dedicated negative PostgreSQL test for exactly-one-target/FK enforcement was identified (TEST-016). |
| Images | CatalogImage requires exactly one Title/Artist/Person owner via CHECK and corresponding FKs; content type, positive bounded size, optional positive dimensions, credit/caption lengths and positive position have CHECK constraints. Partial unique indexes allow one live primary per owner; owner/position indexes support gallery ordering. | The metadata model does not persist image bytes. IMG-001/002 remain separate storage-durability and restore-path gaps; image handler/API tests cover lifecycle operations but do not prove PostgreSQL enforcement of exact-owner/FK/one-live-primary constraints (TEST-016), nor shared/restart storage. |
| Agent definitions and immutable versions | AgentDefinition target/key/name/current-version checks and unique key; AgentDefinitionVersion parent FK, positive version, content/hash lengths and unique (definition, version) | AgentDefinitionHandlerTests uses a fake store; CatalogDbContextTests inspects model metadata | Declared in EF configuration/migrations, but no negative PostgreSQL writes prove key/target/current-version, parent/version/content/hash constraints (TEST-019). |
| Ingestion runs/events/proposals | IngestionRun status/target/agent-version checks; event Run FK, positive/unique sequence; proposal kind/status checks, Run FK and unique (RunId, ClientRef); proposal payload is JSONB. | IngestionTests uses fake stores; IngestionDuplicateSearchPostgresTests uses PostgreSQL for batch search only. Promoted-entity and duplicate references are polymorphic IDs without typed catalog FKs; the process-local Channel lacks durable dispatch/recovery/lease (ING-001). | Declared in EF configuration/migrations, but no negative PostgreSQL writes prove run/event/proposal constraints (TEST-019); schema shape does not provide worker recovery or typed referential integrity. |
| Audit events | AuditEvent has positive sequence, allowed actor/outcome checks, 64-character hashes and failure-reason requirement; sequence is unique, with entity-history, actor, correlation and BRIN time indexes. Hash chaining and redaction are implemented in the writer/domain creation path. | Domain tests verify hash/sequence logic; fake-store handler tests verify chain break detection. Existing PostgreSQL paths persist valid audit rows, but no focused negative write tests violate the CHECK/unique constraints (TEST-020). Application-level immutability/hash chaining does not itself establish database-enforced append-only behavior or external verification/retention; see AUDIT-001. |
| Access logs | AccessLogEntry constrains HTTP status 100–599 and non-negative duration; stores path template, actor fields, resolved IP, raw forwarded header, user agent, referer and correlation ID with time/path/status indexes. | AccessLog handler tests use a fake store; no PostgreSQL append/query or negative status/duration CHECK test was found. Retention/anonymization and restricted DB privileges remain deferred; trusted-proxy handling and Q10 privacy lifecycle remain incomplete (TEST-020/SEC-002/SEC-003). |

**Audit test and execution evidence:** `AuditEventTests` verifies positive sequence, row-hash calculation and previous-hash chaining at Domain level. `AuditAccessHandlerTests` uses a fake store to verify Admin-only access, masking, export logging and the integrity verifier's detection of a broken link. Existing Infrastructure integration tests (including Artist, Person/Credits, Person+SoloArtist and catalog replication flows) read persisted audit rows and verify their row hashes/sequence in PostgreSQL-backed test paths. `CatalogUnitOfWork` uses a PostgreSQL transaction-scoped advisory lock and commits domain changes with audit rows atomically. However, no dedicated concurrent-writer/fork regression test was found by the targeted test search. The integrity verifier is an Admin-invoked handler that loads the complete chain with an `int.MaxValue` limit; no scheduled daily verifier or external checkpoint workflow was found. Access-log masking/reveal/statistics tests use the Application fake store; no focused PostgreSQL AccessLog append/query/retention test was found. These are validation/operational gaps, not evidence that the current hash calculation or log write path is failing.

**Crosswalk conclusion:** these mappings declare meaningful FK, CHECK, uniqueness and indexing rules. They must not be reported as proven PostgreSQL enforcement unless a test applies the relevant schema and attempts both valid and invalid writes. The existing evidence remains specific: TEST-011 for Evidence target violations, TEST-012 for Community owner isolation, TEST-016 for Community comment and image ownership constraints, TEST-017 for Person/membership/credit/Genre relationship constraints, TEST-018 for Artist/Person descriptive-field CHECK constraints, TEST-019 for AgentDefinition/IngestionRun constraints, TEST-020 for AuditEvent/AccessLog constraints, TEST-004 for Release/Recording/Track relational violations, TEST-015 for the full migration chain, and AUDIT-001/SEC-002/SEC-003 for operational audit/access-log controls. No new migration or runtime behavior was introduced by this review.

### 5.24 Remote branch inventory and automated-cleanup eligibility

**Snapshot:** 2026-12-29, read from the GitHub branches API and compared with `master` at `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`. The repository has 22 remote branches: `master` plus 21 non-master branches. GitHub reports only `master` as protected in the branch-list response. The table reflects the live branch names and tips observed on 2026-12-29; PR #152's exact head and validation state are refreshed in the PR description and tracking issue. This is a read-only inventory; no branch was deleted or modified.

| Remote branch | Tip SHA at snapshot | PR / lifecycle evidence | Relationship to master | Cleanup classification |
|---|---|---|---|---|
| `copilot/complete-implementation-plan` | `59385ba709e2c174f0254b5de54997b30b2c2c23` | PR #3 merged into `main`, not directly into `master` | Tip is contained in current `master` | Not eligible under the cleanup workflow: its associated merged PR targets `main`, not `master`; no exact-SHA successful push-validation run was found for PR #3's merge SHA. |
| `copilot/featurescaffold-rockpedia` | `38203bfd6f77fe803346ac9aa83865c86eb85714` | PR #1 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `copilot/featurescaffold-rockpedia-again` | `fa12253096028f8f8f5f7c22c842b9ec024158ef` | PR #2 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `docs/auth-gateway-bff-contract-sync-2026-12-14` | `e225c22adafa92dfd160ca7e93f431e9a91bbe35` | PR #32 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `docs/auth-gateway-bff-contract-sync-rebased-2026-12-14` | `7040ade230bef343d1d7582fdb3624a3fde0949a` | PR #35 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `docs/current-state-inventory-2026-12-29` | `3b85a0f879d66ca69671f7e6ee26e76725bd2674` | PR #152 open | Diverged; 233 commits ahead and 1 behind `master` at `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c` | Retain; open PR. |
| `docs/project-memory-sync-2026-12-18` | `5d08deaa15059b773ed54e56f63741ebd9d4bc30` | PR #70 closed, unmerged | Diverged / not contained | Retain pending an explicit disposition; no merged-PR cleanup evidence. |
| `docs/readme-ecosystem-governance-clarification-2026-12-23` | `ad024903e362ca205a406f7c7191d44a0f173518` | PR #122 open | Diverged / not contained | Retain; open PR. |
| `docs/record-pr37-merge-2026-12-15` | `d044db7f2f0f5ad297eb60abc44a6a79bde500c7` | PR #38 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `docs/record-pr-52-and-53-2026-12-16` | `3a7f5e6a6ccd0e62c7a3b065bc080abeacc7d53d` | PR #54 closed, unmerged; a separate v2 PR #55 was merged | Diverged / not contained | Retain; this exact branch is not the merged PR #55 source branch. |
| `docs/record-ranking-settings-merge-2026-12-16` | `ce04346dd550a1bfd4c326d5c9dddc5888052d26` | PR #63 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `docs/repository-state-and-branch-inventory-2026-12-28` | `c0224c12826fbfda0e1d97bafd784f3a0bde31a5` | PR #148 open | Diverged / not contained | Retain; open PR and overlapping documentation proposal. |
| `docs/rp001-7-postgres` | `d7a6632d99dbf93ddbbb63e274c309aca1d1a654` | PR #98 closed, unmerged; a separate current-master sync PR #102 was merged | Diverged / not contained | Retain; this exact branch is not the merged PR #102 source branch. |
| `docs/withdraw-unverified-roadmap-percentages-2026-12-28` | `7ec8a17ee68819d84eef1547264a2abda34eca22` | PR #150 open, Draft | Diverged / not contained | Retain; open Draft PR. |
| `feature/admin-ranking-settings-2026-12-16-ci` | `958f8a5a3977ed49bd785ca1b560eff2571d1d84` | PR #60 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `feature/admin-ranking-settings-2026-12-16-final` | `580ad39b0757457157c30578398f4ac6ee3aea5b` | PR #59 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `feature/admin-ranking-settings-2026-12-16-verified` | `8e0471f4757a2b7a00199c607d0e246974428e1d` | PR #61 closed, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `feature/admin-ranking-settings-2026-12-16` | `441f66cdea9e1f01c3ed8de0fef0768c5d779805` | PR #58 closed, Draft, unmerged | Diverged / not contained | Retain; no merged-PR cleanup evidence. |
| `feature/comment-reports-2026-12-17` | `81469e0cb15fc64e2789b87ce9bab4b21ad3f81d` | PR #65 open, Draft | Diverged / not contained | Retain; open Draft PR and parked product scope. |
| `main` | `42315469b2ddc22ed5e4bd1da4bbad1bd81ebf9e` | PR #5 merged into `master` | Tip is contained in current `master` | Retain: the cleanup workflow explicitly reserves the branch name `main`, even though GitHub reports it unprotected. |
| `test/81-lifecycle-aliases` | `a4adca28c41669636a42ef33878a86af54a488bb` | PR #99 closed, unmerged; a separate current-master test PR #103 was merged | Diverged / not contained | Retain; this exact branch is not the merged PR #103 source branch. |

**Cleanup decision:** zero branches are currently demonstrated eligible for deletion by the prescribed workflow. Two non-master tips are contained in `master`; `main` is explicitly retained by the workflow, and `copilot/complete-implementation-plan` does not satisfy the workflow's merged-PR-to-`master` and exact-SHA validation requirements. The remaining 19 non-master branches are not contained in `master`; five are heads of currently open PRs and fourteen are associated with closed-unmerged or otherwise unmerged work. The cleanup workflow on current `master` (blob `bc78d4cc7ceaf90e3bf1e0d00612c4e330924bd7`) only deletes a same-repository PR source branch after a successful exact-merge-SHA push validation for a merged PR targeting `master`, and also preserves retained names, protected branches, open-PR heads and moved branch tips. Its scheduled backfill does not justify bypassing those checks. Do not delete any branch manually; re-evaluate through the workflow after the required evidence exists.

**2026-12-30 post-cleanup recheck:** the live branches API still returns 22 refs (the same 21 non-master names plus `master`); all non-audit-branch tips in the 2026-12-29 table are unchanged. The audit branch tip had advanced to `6bd94f10ef0597ec1956e04145d65df0b9cc9dea` at this recheck; the live PR #152 head is always refreshed in the PR and Issue #149 rather than treating the self-referential table SHA as current. The scheduled cleanup run [#52653812550](https://github.com/marcosbrandi/Rockpedia/actions/runs/52653812550) completed successfully against master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`; it inspected 83 successful exact-identity push validations, logged 83 merged-PR source branches as already absent, and emitted no `Eligible` or `Deleted` entries. The branch list remained unchanged after the run. This confirms that the workflow executed and found no new deletion candidate; no manual deletion was performed.

### GOV-001 — Active work branches are not covered by the required protection lifecycle

- **Area:** Repository governance / branch protection and automated cleanup
- **Status:** Confirmed configuration gap against the owner-established local policy; no GitHub settings were changed.
- **Evidence:**
  - The GitHub repository rulesets endpoint returns one active ruleset, ID `29373490`, named `master protection`. Its only included ref is `refs/heads/master`; rules enforce deletion/force-push protection, pull-request integration and required `dotnet-build`, `dotnet-test` and `docker-build` status checks. No bypass actors are configured.
  - The live branches API returns 22 branches. Only `master` reports `protected: true`; all 21 non-master branches report `protected: false`, including all five current open-PR heads.
  - Repo-Governance v1.5.0 `BRANCH-STRATEGY.md` requires default-branch protection and PR-based changes. `BRANCH-LIFECYCLE.md` permits automatic deletion only for merged PR source branches after successful exact-resulting-SHA post-merge validation; protected branches are excluded. Closed-unmerged branches require separate explicit authorization and are not part of the automatic merged-branch path.
  - Rockpedia's `.github/workflows/cleanup-merged-branches.yml` grants only `actions: read`, `contents: write` and `pull-requests: read`; it explicitly checks `getBranch(...).protected` and skips protected sources. It does not unprotect branches or update rulesets.
  - GitHub's [repository rulesets update API](https://docs.github.com/en/rest/repos/rules#update-a-repository-ruleset) requires repository `Administration` permission (write). The current cleanup workflow does not have that permission. Do not assume its `GITHUB_TOKEN` can transition branch protection after validation.
  - The owner-established Rockpedia local preference is stricter: protect `master` and unintegrated/unvalidated work branches; integrated and validated branches need not remain protected.
  - PR #150's proposed roadmap GOV-01 explicitly calls for active work-branch protection that does not block exact-SHA cleanup, matching the owner preference but remaining proposal-only. Its BR-02/03 proposes a separate allowlisted workflow for closed-unmerged branches; Repo-Governance's current merged-PR cleanup process does not authorize that workflow, so it remains decision-required and must not be enabled or used without explicit approval.
- **Impact:** The current ruleset does not enforce the requested protection against deletion/force-push or required checks for active work branches. Conversely, a blanket rule protecting every non-default branch would cause the existing cleanup workflow to skip validated merged source branches because protected branches are excluded.
- **Required follow-up:** Review PR #150 GOV-01 as the candidate design, then define and test a protection lifecycle compatible with the exact-SHA cleanup workflow: active unintegrated/unvalidated branches must be protected, and protection may be removed only after the merged result is validated, through explicitly authorized automation with the required narrowly scoped Administration permission or another reviewed mechanism. The current cleanup workflow cannot perform this transition and will skip a protected source branch. Keep the default branch protected throughout. Treat BR-02/03's closed-unmerged retirement workflow as a separate owner decision, not part of the adopted merged-PR cleanup path. Do not manually delete or unprotect branches; do not change GitHub settings until the lifecycle, permissions and cleanup interaction are reviewed and explicitly authorized.

### TEST-021 — Selected catalog endpoint families lack HTTP-level regression tests

- **Area:** API composition / LineUp, catalog read models and ranking settings
- **Status:** Confirmed API test-coverage gap; no current endpoint failure is asserted.
- **Implementation evidence:**
  - `Program.cs` conditionally maps the LineUp lifecycle and LineUp catalog endpoint modules, plus ArtistCatalog and PersonCatalog read modules, and `CatalogRankingSettingsEndpoints`, when `ConnectionStrings:rockpedia-db` is configured.
  - The routes expose LineUp/member lifecycle operations, Artist/Person/LineUp Discography and Songbook reads, and Admin ranking settings read/save/preview.
  - The Application handler types are registered and referenced by the mapped endpoint modules; the 29 Application persistence ports have exact parity with the 29 Infrastructure registrations. No DI registration mismatch was found in this crosswalk.
- **Test evidence:**
  - The complete `tests/Rockpedia.Api.Tests` tree has five source files. `CatalogEndpointTests.cs` contains 31 HTTP-level scenarios; the other four cover SSE stream behavior, listener health/reconnect and concurrency.
  - No HTTP-level request/response test was found for the LineUp lifecycle/membership endpoint module, ArtistCatalog/PersonCatalog/LineUpCatalog Discography/Songbook modules, or the Admin ranking-settings GET/PUT/preview module.
  - Store-level `ArtistCatalogReadStoreTests` and `PersonCatalogReadStoreTests` exercise visibility, deduplication and selected paging/validation behavior with EF InMemory; no `LineUpCatalogReadStore` test file was found. These do not substitute for HTTP-level route tests or PostgreSQL query/provider proof.
  - Application-level `RankingSettingsHandlerTests` covers validation/save/preview logic, but does not exercise endpoint binding, response codes, Development/production host behavior or API serialization.
- **Impact:** Route registration and handler registration are verified, but API composition and authorization/visibility behavior for these endpoint families can regress without a request-level test. This is narrower than saying the feature is unimplemented and separate from TEST-009's LineUp/relationship restore lifecycle gap and AUTH-001's missing production identity integration.
- **Required follow-up:** Add focused API integration tests for LineUp create/update/publish/archive/restore and member add/remove/role/date operations; Artist/Person/LineUp Discography and Songbook paging plus public/Admin visibility; and ranking settings GET/PUT/preview, validation failures and non-Development fail-closed behavior. Use the existing API factory for route composition, while keeping PostgreSQL persistence enforcement in dedicated Infrastructure tests. Do not change runtime code during this inventory pass.

### OPS-001 — API readiness checks only the legacy database, not the active catalog database

- **Area:** Runtime health/readiness and dual-database persistence
- **Status:** Confirmed readiness-coverage gap when the catalog connection is configured; no runtime outage is inferred.
- **Evidence:**
  - `src/Rockpedia.Api/Program.cs` (blob `d1a0353dad1d3f9c53be41edbb363865df4cff96`) requires the legacy `rockpedia`/ `DefaultConnection` string and registers `RockpediaDbContext`; it separately registers `CatalogDbContext` only when `rockpedia-db` is present.
  - The same Program maps the new catalog API only when `rockpedia-db` is configured. `src/Rockpedia.AppHost/Program.cs` (blob `e61334668798d31766d035c75732fa4e11aad55d`) provisions both databases, passes both connection strings and waits for both resources.
  - `src/Rockpedia.Api/Endpoints/HealthEndpoints.cs` (blob `a9618bacda687947b0b7d0a53dbfe152e07cf347`) implements `GET /health/ready` by calling `CanConnectAsync` only on `RockpediaDbContext`; it never checks `CatalogDbContext`. The separate `/health/dashboard-events` checks listener state, not general catalog database readiness.
  - `src/Rockpedia.AppHost/Program.cs` (blob `e61334668798d31766d035c75732fa4e11aad55d`) configures Aspire's API health check against `/health/live`, not `/health/ready`; therefore the local orchestration health signal is liveness-only as well.
  - `docs/development/docker-aspire.md` (blob `529a7568b47c9c9b714e33f1ff6492e72b03ef06`) describes `/health/ready` as database connectivity readiness and AppHost provisions both databases.
- **Impact:** If the legacy database remains reachable while `rockpedia-db` becomes unavailable after startup, the API readiness endpoint can continue returning 200 although all new catalog endpoints depend on the unavailable catalog database. In addition, the current AppHost probes `/health/live`, so it does not consume readiness at all. This can mislead orchestrators/monitoring.
- **Required follow-up:** Define readiness semantics for optional versus configured catalog persistence, then make the readiness check verify every database required by the enabled API surface. Add endpoint tests for legacy-only mode, both-database healthy mode, and catalog-database failure while legacy remains reachable. Keep liveness separate. Do not change startup/migration behavior as part of this audit.

### 5.25 API composition, handler registration and integration-test crosswalk

**Implementation baseline:** master at 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c.

- **Composition root:** Program.cs maps the 21 MapCatalog... endpoint modules plus Community, Dashboard, DashboardEvent and AuditAccess (25 catalog/community/dashboard/audit modules total) only when ConnectionStrings:rockpedia-db is configured. AddCatalogApplication and AddCatalogPersistence are guarded by the same condition. The legacy ApiEndpoints.MapEndpoints surface is mapped independently and remains a separate legacy API/DbContext boundary (LEGACY-004).
- **Application registrations:** DependencyInjection.cs has 48 scoped registrations: 47 command/query handler classes plus IngestionExecutionService. A source crosswalk of the 21 catalog modules and the four supporting modules found all 47 registered handler types referenced by the endpoint layer; no registered handler was left unreferenced. IngestionExecutionService is resolved by IngestionRunWorker inside a scoped background-worker execution, not by an HTTP endpoint.
- **Infrastructure registrations:** AddCatalogPersistence has 29 scoped registrations: 28 persistence/read-store adapters plus ICatalogUnitOfWork. A source-level comparison of the 29 Application store/unit-of-work interfaces against the 29 Infrastructure registrations found exact parity: no missing Application port and no unreferenced Infrastructure registration. This count is distinct from the 47 Application handlers; the registrations are ports/adapters and are not a one-to-one count.
- **Handler family coverage:** Artist and ArtistCatalog; LineUp and LineUpCatalog; Title and TitleSong; Song; TitleType; Person, PersonCatalog, PersonActivity and Alias; Role; Credit; Genre; Recording and Release; Community; Source; CatalogReference; Dashboard; RankingSettings; Image; Merge; Audit and Access; AgentDefinition; Ingestion; and GlobalSearch. Dashboard SSE is intentionally not an Application handler: DashboardEventEndpoints exposes DashboardEventStream directly and explicitly allows anonymous subscribers.
- **Authorization/visibility boundary:** catalog writes use the fixed Development Admin actor and are enabled only in Development; outside Development the host rejects API mutations with 404. Catalog reads use Visitor by default; includeUnpublished=true is honored only in Development and maps to the Development Admin actor. Audit/access and Agent endpoints are Development-only. The production behavior is deliberately fail-closed while Auth-Gateway authentication/authorization remains unimplemented (AUTH-001); it must not be described as production authentication.
- **API test evidence:** CatalogEndpointTests.cs contains 31 HTTP-level scenarios spanning core CRUD/public visibility, Development writes, production fail-closed behavior, genres/person/roles, releases/recordings, community, source/evidence, dashboard, images, merge, audit/access, agents, ingestion and catalog references. Four additional API test files cover dashboard stream behavior, listener health/reconnect and concurrency. These are meaningful API composition/behavior tests, but CatalogApiFactory replaces both EF contexts with EF InMemory; they do not prove PostgreSQL constraint enforcement or migration execution. No HTTP-level test was found for the LineUp lifecycle/membership endpoint module, Artist/Person/LineUp Discography/Songbook read modules, or the Admin ranking-settings GET/PUT/preview module (TEST-021). Keep the dedicated PostgreSQL Infrastructure suites and TEST-004/011/014–023 separate.
- **UI request trace:** CatalogApiClient is a shared generic HTTP client used by the catalog pages and editors. The inspected public detail pages and Admin editors route through the current catalog endpoints. Confirmed child-dependent HTTP fan-out remains PERF-001 (members per LineUp) and PERF-002 (tracks per ReleaseMedium and versions per Recording); GlobalSearch's four concurrent category requests are fixed fan-out, not item-dependent. No additional per-row request loop was found in the inspected Persons, Titles, Songs, Recordings, Genres, Roles, TitleTypes, ReleaseFormats, ActivityTypes or Sources editors, nor in EvidenceSection, CatalogReferencesSection, CreditsEditor, CommentsSection, IngestionDialog or RecordingDetail. Evidence/Source and catalog-reference/source lists are fetched once per component load; IngestionDialog's loop is one cancellable run-status poll every 1.5 seconds, not a per-proposal request. ReleaseDetail and ReleasesEditor issue per-medium track requests, ReleasesEditor also issues RecordingVersion requests per Recording, and ArtistDetail/ArtistsEditor issue member requests per LineUp; these are the confirmed child-dependent data-loading UI fan-out patterns in this pass (PERF-001/PERF-002). PrimaryImageEditor separately sends one sequential upload request per selected image (PERF-009), a user-triggered multi-file upload fan-out rather than data-loading N+1. Per-selection reads, including Source evidence, are not N+1 by themselves.
- **Remaining gap:** this is a composition and feature-family crosswalk, not a completed operation-level trace. Still map each route/verb and query parameter to its exact command/query, validation branch, store method, persistence query, authorization behavior, UI control and focused test. Identify untested operations without inferring coverage from a neighboring scenario. Browser acceptance remains open under TEST-013; person activity-period update and alias restore gaps remain TEST-001/005/008. The endpoint-family omissions listed in TEST-021 are explicit test gaps, not evidence that the mapped handlers or routes are unimplemented.

### 5.26 Focused operation crosswalk — LineUp, Discography/Songbook and ranking settings

**Implementation baseline:** `master` at `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`. This is a source/UI/test trace for the previously untested endpoint families; it does not authorize remediation.

| Capability | API route and Application operation | Persistence path | UI consumer | Existing test evidence / gap |
|---|---|---|---|---|
| LineUp list/detail | `GET /api/catalog/artists/{artistId}/line-ups` → `ListArtistLineUpsQuery`; `GET /api/catalog/line-ups/{lineUpId}` → `GetLineUpQuery`, both through `LineUpQueryHandlers`. | `ILineUpStore` → `LineUpStore.ListByArtistAsync/FindByIdAsync`; list filters deleted rows and applies Published-only unless Development Admin visibility is requested. | `ArtistsEditor`, `ArtistDetail`, `LineUpDetail`, `TitleDetail`. | No API request-level test for these routes (TEST-021). |
| LineUp lifecycle | POST create → `CreateLineUpCommand`; PUT name/dates/differentiator → `RenameLineUpCommand`, `SetLineUpDatesCommand`, `SetLineUpDifferentiatorCommand`; POST publish/archive/republish/restore and DELETE → corresponding `LineUpCommandHandlers` commands. | `ILineUpStore`, `IArtistStore`, `ICatalogUnitOfWork`; audit snapshots committed with domain changes. | `ArtistsEditor` creates, renames, edits period/differentiator and uses `LifecycleButtons` for publish/archive/republish/restore/delete. | `PersonCreditIntegrationTests.FullPersonCreditFlow_PublishesAndListsWithVisibility` covers create/publish at Application+Infrastructure boundary using EF InMemory; no API route test or focused LineUp restore lifecycle invocation (TEST-009/021). |
| LineUp membership and roles | GET members → `ListLineUpMembersQuery`; POST member → `AddLineUpMemberCommand`; PUT dates → `SetLineUpMemberDatesCommand`; DELETE/restore → lifecycle commands; POST/DELETE roles → add/remove role commands through `CreditQueryHandlers`/`CreditCommandHandlers`. | `ICreditStore`, `ILineUpStore`, `IPersonStore`, `IRoleStore`; `CreditStore.ListMembersByLineUpAsync` loads a LineUp's members and `ListMemberRolesAsync` batches roles for a collection of member IDs. | `ArtistsEditor` edits member periods, adds/removes members and assigns roles. | `PersonCreditIntegrationTests` covers create, duplicate-member conflict, valid/invalid role assignment and member list with EF InMemory; no HTTP-level tests for member route binding or delete/restore (TEST-009/021). |
| Artist Discography/Songbook | GET `/api/catalog/artists/{artistId}/discography` and `/songbook` → `GetArtistDiscographyQuery`/`GetArtistSongbookQuery` via `ArtistCatalogQueryHandlers`. | `IArtistCatalogReadStore` → `ArtistCatalogReadStore`; paged title/song projections, count queries and set-based relationship reads. | `ArtistDetail` pages both sections at 20 items per page. | `ArtistCatalogReadStoreTests` covers visibility/deduplication with EF InMemory; no API request-level test for paging, visibility or serialization (TEST-021); browser coverage remains TEST-013. |
| Person Discography/Songbook | GET `/api/catalog/persons/{personId}/discography` and `/songbook` → `GetPersonDiscographyQuery`/`GetPersonSongbookQuery` via `PersonCatalogQueryHandlers`. | `IPersonCatalogReadStore` → `PersonCatalogReadStore`; count/page queries and batched credit/title appearance reads. No per-result store lookup loop was identified in this store. | `PersonDetail` pages both sections at 20 items per page. | `PersonCatalogReadStoreTests` covers visibility, deduplication, explicit credits and invalid paging with EF InMemory; no API request-level test for paging, visibility or serialization (TEST-021); browser coverage remains TEST-013. |
| LineUp Discography/Songbook | GET `/api/catalog/line-ups/{lineUpId}/discography` and `/songbook` → `GetLineUpDiscographyQuery`/`GetLineUpSongbookQuery` via `LineUpCatalogQueryHandlers`. | `ILineUpCatalogReadStore` → `LineUpCatalogReadStore`; count/page queries and set-based title/song appearance reads. No per-result store lookup loop was identified in this store. | `LineUpDetail` pages both sections at 20 items per page. | No dedicated `LineUpCatalogReadStoreTests` or API request-level test was found for paging, visibility or serialization (TEST-021); browser coverage remains TEST-013. |
| Admin ranking settings | GET/PUT `/api/admin/settings/rankings/` → `GetRankingSettingsQuery`/`SaveRankingSettingsCommand`; POST `/preview` → `PreviewRankingSettingsQuery`, via `RankingSettingsHandlers`. | `IRankingThresholdTierStore`/ `RankingThresholdTierStore` loads the five tiers; `ICatalogUnitOfWork` persists updates and audit; preview reads `IDashboardStore.LoadAsync` and computes proposed results in memory. | `RankingSettings.razor` loads tiers, posts preview and puts saved settings; `CatalogPermissions.CanEditCatalog` gates the editor. | Three Application handler tests cover validation/save/audit/preview without persistence; no API request-level test for DTO binding, status codes or environment guard (TEST-021). |

**Cross-cutting authorization boundary:** `CatalogEndpointSupport.ReadActor` grants Development Admin visibility only when `includeUnpublished=true` is requested in Development; otherwise these catalog reads use Visitor. LineUp writes are explicitly gated by `WritesAllowed` and use the fixed Development Admin actor. All three ranking-settings endpoints are explicitly Development-only (including GET); outside Development they return 404. This is consistent with the current AUTH-001 fail-closed boundary, not production authentication or a substitute for the approved BFF.

**Query/request behavior:** Artist and Person/LineUp Discography/Songbook stores use bounded page sizes and set-based reads; the inspected store code did not reveal a per-row SQL lookup loop. `ArtistDetail` and `ArtistsEditor` still fetch members once per LineUp while loading an Artist; this is already captured by PERF-001 and must not be duplicated as a new finding. `LineUpDetail` loads the LineUp, its Artist, and the two paged sections through a fixed number of HTTP calls. Ranking preview uses the existing dashboard snapshot path; its fixed multi-query snapshot cost remains PERF-005, not a per-tier N+1.

**Result:** The route → handler → store → UI trace is now materially more specific for these endpoint families, and it distinguishes existing Application-level workflow tests from missing API-level tests. TEST-021 remains the explicit request-level coverage gap. The broader operation-level crosswalk for all other route families, validators, exact store methods, SQL, UI controls and focused tests remains open; do not mark the global Application/API crosswalk complete.

### 5.27 Focused operation crosswalk — TitleSong, Genre associations, Song credits and Person activity

**Implementation baseline:** master at 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c. This is a source/API/test trace of relationship routes; it does not authorize remediation.

| Capability | API/Application path | Persistence and UI | Test evidence / gap |
|---|---|---|---|
| TitleSong collection | GET/POST /api/catalog/titles/{titleId}/songs → TitleSongQueryHandlers/TitleSongCommandHandlers; PUT position, POST restore and DELETE operate on TitleSong IDs. | ITitleSongStore → TitleSongStore; TitleDetail and TitlesEditor load/manage the tracklist. | TitleSongPostgresTests covers persistence-level behavior, but CatalogEndpointTests has no TitleSong HTTP route invocation. Route DTO binding, host guard and serialization remain untested (TEST-022). |
| TitleGenre/SongGenre | GET/POST /api/catalog/titles/{titleId}/genres and /api/catalog/songs/{songId}/genres; restore/delete association routes use GenreQueryHandlers/GenreCommandHandlers. | IGenreStore → GenreStore; GenreAssignmentEditor is embedded in Title/Song editing flows. | GenreIntegrationTests uses EF InMemory; the API test suite tests Genre catalog behavior but no title/song genre assignment route. PostgreSQL alias restore tests are not assignment-route coverage (TEST-022). |
| Song credits | GET/POST /api/catalog/songs/{songId}/credits; update/restore/delete by credit ID through CreditQueryHandlers/CreditCommandHandlers. | ICreditStore → CreditStore; CreditsEditor is used on SongDetail/editor surfaces. | PersonCreditIntegrationTests exercises credit workflows below the HTTP boundary using EF InMemory; no SongCredit HTTP route test was found (TEST-022). |
| Person activity periods/default roles | GET/POST activity periods; PUT update, restore and delete by period ID; GET/POST/DELETE default roles through PersonActivityQueryHandlers/PersonActivityCommandHandlers. | IPersonActivityStore → PersonActivityStore; PersonsEditor loads activity types, periods and default roles. | No Person activity/default-role route invocation was found in CatalogEndpointTests. TEST-001/008 already track focused activity update/lifecycle test gaps; TEST-022 separately records missing API boundary coverage. |

The common API boundary applies CatalogEndpointSupport.DevelopmentAdmin and WritesAllowed to these mutation routes; reads use Visitor unless includeUnpublished=true is honored in Development. Production mutations fail closed with 404. The current API suite's EF InMemory test factory does not establish PostgreSQL constraint enforcement. API route tests prove HTTP composition/authorization/serialization, while PostgreSQL suites prove relational behavior.

### 5.28 Focused operation crosswalk — GlobalSearch and ingestion HTTP workflows

**Implementation baseline:** master at 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c. This trace separates API route evidence from read-store/handler and worker evidence.

| Capability | API/Application path | Persistence/runtime path | UI consumer | Test evidence / gap |
|---|---|---|---|---|
| GlobalSearch | GET /api/catalog/search binds q, type, page and pageSize to SearchCatalogQuery → GlobalSearchQueryHandlers. | IGlobalSearchReadStore → GlobalSearchReadStore; the query is a bounded read-model projection with grouped result paging. | GlobalSearch.razor issues four concurrent category-specific requests through Task.WhenAll; this is fixed fan-out, not N+1. | GlobalSearchReadStoreTests covers read-store behavior, but no HTTP-level search route test was found (TEST-023); browser acceptance remains TEST-013. |
| Ingestion start | POST /api/catalog/ingestion/runs binds agentKey, targetType, targetId and targetName to StartIngestionRunCommand. A successful handler result is enqueued and returns 202. | IIngestionStore → IngestionStore persists the run; IIngestionRunQueue is implemented by the API's in-process Channel; IngestionRunWorker resolves IngestionExecutionService in a scope. | IngestionDialog starts the run and polls GET /runs/{runId} every 1.5 seconds with a cancellable loop. | CatalogEndpointTests covers only unconfigured-LLM 503 and Production 404; no successful HTTP start/poll test was found (TEST-023). |
| Ingestion poll/promote/cancel | GET /runs/{runId}, POST /runs/{runId}/promote and POST /runs/{runId}/cancel map to GetIngestionRunQuery, PromoteIngestionRunCommand and CancelIngestionRunCommand. | IngestionHandlers reads persisted events/proposals and promotes selected proposals through the same unit of work/audit boundary. The worker's process-local queue durability gap remains ING-001. | IngestionDialog displays run state/items, submits selected IDs for promotion and exposes cancel/reject behavior. | IngestionTests covers Application handler/execution paths with test doubles; no API route-level successful lifecycle test was found (TEST-023). IngestionDuplicateSearchPostgresTests covers batch search only. |

The API test gap does not imply missing routes or handlers. Keep HTTP composition/serialization tests, PostgreSQL relational tests, background-worker durability/recovery tests and browser acceptance as separate evidence levels.

### 5.29 Focused operation crosswalk — Sources/Evidence, references, images, community, dashboard, merge, audit and agents

**Implementation baseline:** master at 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c. This crosswalk closes the feature-family mapping for the remaining major endpoint modules; it does not imply every route/verb has an individual test.

| Capability | API/Application path | Persistence and UI | Existing test evidence / remaining qualification |
|---|---|---|---|
| Source and Evidence | CatalogSourceEndpoints maps source CRUD/lifecycle and Evidence list/create/update/delete/restore to SourceQueryHandlers/SourceCommandHandlers. | ISourceStore → SourceStore; Sources.razor/SourcesEditor manage sources, EvidenceSection loads one selected target's evidence and source choices. | CatalogEndpointTests.SourceAndEvidence_DevelopmentWriteThenPublicRead exercises the HTTP flow. TEST-011 still records missing PostgreSQL negative tests for Evidence target constraints; PROV-001 records approved but unimplemented LineUp target/assertion/review/publication semantics. |
| CatalogReference | CatalogReferenceEndpoints maps list/create/update/restore to CatalogReferenceQueryHandlers/CatalogReferenceCommandHandlers. | ICatalogReferenceStore → CatalogReferenceStore; CatalogReferencesSection loads target references and source options once per component load. | CatalogReferences_AdminLifecycleAndPublicVisibility exercises Admin lifecycle and public visibility; CatalogReferencePostgresTests separately covers its target constraint. Do not mistake this typed reference capability for the broader unresolved Evidence assertion model (PROV-001). |
| Images and gallery | CatalogImageEndpoints maps primary image metadata/content, upload/replace, credit, delete, gallery list/add/order/primary/remove operations to ImageQueryHandlers/ImageCommandHandlers. | IImageStore → ImageStore plus IImageStorage → LocalDiskImageStorage; PrimaryImage, ImageGallery and PrimaryImageEditor are the UI consumers. | Image_DevelopmentUploadThenPublicReadWithETag, Gallery_AddListReorderPrimaryAndRemove_InDevelopment and ImageUpload_RejectsNonImage_AndProductionFailsClosed cover API paths. IMG-001 records local-disk durability/shared-replica gaps; IMG-002 records no restore path; IMG-003 records no agent image proposal; TEST-016 records missing PostgreSQL owner/primary constraint violation tests; PERF-009 records one sequential upload request per selected file. |
| Community ratings, collection and comments | CommunityEndpoints maps rating summaries/updates, ranking, collection and comment create/edit/delete/hide/unhide to CommunityQueryHandlers/CommunityCommandHandlers. | ICommunityStore → CommunityStore; SongCommunityPanel, TitleCommunityPanel, Ranking.razor, MyCollection.razor and CommentsSection.razor. Each component loads its collection once; per-row loops render local data rather than issuing per-row GETs. | Community_DevelopmentUserRatesCollectsAndComments exercises the Development HTTP flow; CommunityWrite_InProduction_FailsClosedWithNotFound verifies the fail-closed boundary. AUTH-001 remains the production identity gap; PERF-008 records unbounded comment reads; COMM-002 records missing report/review workflows; TEST-012/016 retain ownership/relational test gaps. |
| Dashboard snapshot | DashboardEndpoints maps GET /api/catalog/dashboard to DashboardQueryHandlers. | IDashboardStore → DashboardStore; Home.razor loads the dashboard snapshot once per filter submission. | Dashboard_PublicRead_ReturnsPublishedTotalsOnly covers the API read. PERF-005 records the fixed 17-query full-snapshot materialization; SSE/outbox/listener coverage is cross-referenced separately in §5.6. |
| Merge | CatalogMergeEndpoints maps POST preview/execute to MergeCommandHandlers. | IMergeStore → MergeStore; MergeDialog loads preview and submits the selected merge. MergeStore currently loads all rows from 28 tables for both preview and execution (PERF-011). | Merge_PreviewExecuteAndRedirect_InDevelopment and Merge_InProduction_FailsClosedWithNotFound cover preview/execute and the environment guard; no PostgreSQL scale/query-count test covers workspace loading. |
| Audit and access | AuditAccessEndpoints maps audit event/detail/history/integrity/export and access statistics/log/reveal routes to AuditQueryHandlers/AccessQueryHandlers. | IAuditAccessStore → AuditAccessStore; Audit.razor, Access.razor and RecordHistory.razor. List/detail/export actions are user-triggered; row loops render already-loaded page results. | AuditExplorer_DevelopmentFlow_WithExportAndIntegrity and AccessLog_DevelopmentFlow_StatisticsMaskingAndReveal cover Development API paths; AuditAndAccess_InProduction_FailClosedWithNotFound covers the guard. TEST-020 records missing PostgreSQL negative constraint tests; AUDIT-001 and SEC-003 retain Q9/Q10 operational retention, privilege and privacy gates. |
| Agent definitions | CatalogAgentEndpoints maps list/open/save/version/activate/deactivate to AgentDefinitionHandlers. | IAgentDefinitionStore → AgentDefinitionStore; Agents.razor loads the definition list once and fetches details/versions only for the selected definition. | Agents_DevelopmentFlow_ListOpenSaveVersionAndDeactivate and Agents_InProduction_FailClosedWithNotFound cover the endpoint lifecycle. TEST-019 records missing PostgreSQL negative constraint tests. Ingestion run routes/worker are traced separately in §5.28. |

**Cross-cutting boundary:** these Admin mutation/inspection endpoints are Development-only and use the fixed Development Admin actor. Outside Development they fail closed; this is not production authentication. API integration scenarios use the EF InMemory factory and therefore do not replace PostgreSQL persistence tests. Dashboard SSE uses its separate anonymous stream/outbox path in §5.6.

**Request review:** no additional per-row data-loading HTTP loops were identified in these components. Evidence and CatalogReference source lists are fetched once per component load; Community collections and Audit/Access lists are fetched once per query/page; Agent versions are fetched only for the selected definition. The explicit exceptions remain PERF-001/002 and the user-triggered multi-image upload in PERF-009.

**Result:** the major remaining endpoint families now have a feature-level route → handler → store → UI → test map. The complete operation-level matrix for every route/verb, validator branch, SQL projection, response/error code and focused test remains open; do not mark Workstream A complete on the basis of this feature-family map alone.

### 5.30 Migration inventory and reversibility cross-check

**Catalog migration set:** 19 migration source classes are present under `Rockpedia.Infrastructure/Persistence/Migrations`, plus `CatalogDbContextModelSnapshot`. All 19 source classes implement both `Up` and `Down`. The migration CreateTable operations produce 50 distinct table names, matching the 50 unique table names in the snapshot and the 50 CatalogDbContext DbSets; the snapshot has 67 `ToTable` mapping calls because table mappings are repeated alongside entity constraints.

| Migration group | Discovery metadata | Operation shape | Audit result |
|---|---|---|---|
| Initial Catalog core through ImageGallery (the first 14 migrations) | Generated Designer files provide `[DbContext]` and `[Migration]` metadata. | Primarily EF migration operations for schema, indexes and seed rows. | Discovery metadata present; full-chain execution remains unproven (TEST-015). |
| AddTitleLineUpAssociation | No Designer file and no `[DbContext]`/`[Migration]` attributes on the partial migration class. | Adds nullable Title.LineUpId, alternate key/FK and supporting index; Down removes them. | **MIG-001 confirmed:** EF migration discovery cannot enumerate this class as a normal CatalogDbContext migration. The current model snapshot already includes the association, so snapshot presence does not repair migration discovery. |
| SongRatingsAndFivePointScale | Attributes embedded in the migration source file; no separate Designer file. | Up normalizes legacy 0–10 half-point scores to whole 1–5 values; Down restores the legacy schema constraint but cannot restore original half-point values (MIG-002). | Discovery metadata present; PostgreSQL tests must assert the intentionally lossy rollback semantics and backup/forward-fix policy. |
| RankingThresholdTiers | Attributes embedded in the migration source file; no separate Designer file. | Creates/seeds tier table and indexes; Down drops the table. | Discovery metadata present; seed/state compatibility still needs end-to-end migration validation. |
| CatalogReferences | Generated Designer file supplies discovery metadata. | Creates table, indexes and seed/reference schema. | Discovery metadata present; full-chain execution remains unproven. |
| DashboardChangeOutbox | Attributes embedded in the migration source file; no separate Designer file. | Raw SQL creates outbox and trigger/function infrastructure; Down removes the SQL objects. | Discovery metadata present; raw SQL apply/rollback is not covered by the existing complete-chain test gap. |

**Important distinctions:**

- A missing Designer file is not itself a defect when the migration source carries both required EF attributes; this is true for SongRatingsAndFivePointScale, RankingThresholdTiers and DashboardChangeOutbox.
- AddTitleLineUpAssociation is different: its source class has neither attribute and no companion Designer file. It adds `titles.line_up_id`, the composite LineUp/Artist FK and unique constraint; these are present in the model snapshot but absent from the EF-discoverable migration set. This is the single discovery gap found in the 19-class scan (MIG-001), and it means a fresh database created through the discoverable migration sequence will not receive that association schema.
- The presence of `Up` and `Down` methods is only source-level reversibility evidence. It does not prove that the complete ordered chain applies or rolls back against PostgreSQL, nor that SQL transformations preserve production data.
- TEST-015 remains open: no inspected CI/test path executes the complete 19-class migration sequence against an empty PostgreSQL database and verifies the final model/schema or the SongRatingsAndFivePointScale data conversion/rollback outcomes (MIG-002). The current PostgreSQL tests instead use EnsureCreatedAsync; CatalogReferencePostgresTests drops/recreates only catalog_references and applies only CatalogReferences through IMigrationsAssembly, while DashboardPostgresListenerTests applies only DashboardChangeOutbox directly. Neither is a full-chain test. The missing migration metadata must be resolved in a separately reviewed migration change before a complete-chain test can pass.
- No migration, snapshot, database or schema was changed during this audit.

**Required follow-up:** before remediation, decide whether AddTitleLineUpAssociation is intended to be part of the authoritative history (the current snapshot and later migrations imply that it is). Then repair migration metadata using EF's generated pattern, verify migration IDs/order and snapshot consistency, and add PostgreSQL tests for empty-database full-chain apply, pending-migration count, representative constraints, and safe rollback/data transformation where rollback is supported. Do not regenerate or rewrite migration history in this audit PR.

### 5.31 Domain → EF Core model → migration crosswalk

**Implementation baseline:** master at 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c.

- `CatalogDbContext` exposes **50 DbSet entity types**. The `CatalogDbContextModelSnapshot` contains **50 entity types**; after normalizing namespace-qualified snapshot names to CLR type names, the DbSet/model entity sets match exactly. No DbSet-only or snapshot-only entity was found in this comparison.
- The persistence assembly contains explicit EF configurations covering the same 50 entity types across Artist, Title/Song/LineUp, Person/credit/role, Genre, Recording/Release/Track, Community, Source/Evidence, CatalogReference, images, audit/access and ingestion/agents. `CatalogDbContext.OnModelCreating` applies all configurations from the Infrastructure assembly.
- `CatalogEntity` is a shared mapped base configuration, not a separate table/entity. `PartialDate` is an owned value object; its Artist/Title/Song ownership and precision/value columns are represented in the snapshot rather than as standalone DbSets.
- The Catalog context explicitly targets the separate `rockpedia-db` connection, and its migration history table is `__ef_migrations_history`. The legacy `RockpediaDbContext` in the API remains a distinct context/database boundary; do not conflate its `InitialCreate` history with the Catalog chain.
- The snapshot already contains the optional Title.LineUpId composite index and same-Artist foreign key. The corresponding `20261216090000_AddTitleLineUpAssociation` migration source contains the schema operations but is missing both `[DbContext(typeof(CatalogDbContext))]` and `[Migration(...)]` attributes. This is a concrete model/history divergence: EF migration discovery omits a change that is present in the snapshot. The next migrations inspected (`SongRatingsAndFivePointScale`, `RankingThresholdTiers`, and `DashboardChangeOutbox`) do carry both attributes; the missing metadata finding is specific to AddTitleLineUpAssociation, not a blanket claim about the chain.
- The snapshot includes mapped owned values and relational constraints, but source-level parity is not proof that the chain can be applied to a clean PostgreSQL database. TEST-015 remains open because no inspected test/CI path applies the complete Catalog migration chain; the API factory uses EF InMemory and cannot validate PostgreSQL DDL, trigger/function SQL or migration ordering.
- Existing PostgreSQL tests cover selected relationships/constraints, but TEST-004 and TEST-011/016–020 still enumerate missing negative-constraint cases. Do not infer that every declared CHECK/unique/FK constraint has a database rejection test.

**Required follow-up:** keep the migration repair out of this documentation-only audit PR. In a separately authorized remediation change, restore generated EF migration metadata for AddTitleLineUpAssociation, verify `GetMigrations()` and pending migration order against the snapshot, then add a clean-database PostgreSQL `MigrateAsync` test and representative rollback/data-preservation checks. Do not regenerate or rewrite deployed migration history as part of the inventory.

### 5.32 API request validation, actor policy and error-contract cross-check

**Implementation baseline:** master at 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c. The following is a cross-cutting contract review of the catalog endpoint modules and the sampled LineUp, Credit and Genre operation paths; it is not a claim that every route has an individual regression test.

- **Boundary DTOs:** endpoint modules define request records for writes and translate them into Application command/query records. For example, `CatalogLineUpEndpoints.cs` converts `PartialDateRequest` into `PartialDateInput` before constructing `CreateLineUpCommand` or date-update commands; `CatalogCreditEndpoints.cs` converts membership/credit DTOs into typed commands. Domain entities and EF entities are not bound directly as request bodies in these inspected paths.
- **Validation strategy:** no FluentValidation package, `IValidator<T>` registration or `ValidateAsync` pipeline was found in the repository search. Validation is distributed intentionally across request binding/route constraints, Application handler preconditions (actor role, referenced Person/Artist/Role/LineUp existence, duplicate checks and context-specific role applicability), Domain factory/mutator invariants (which surface `DomainException`), and database constraints. The explicit `IngestionProposalValidator` is a separate structured-agent-output validator with a 200-item cap; it is not a general HTTP request validator. The target architecture describes FluentValidation “or equivalent boundary validation where it adds value”, so absence of FluentValidation alone is not a defect. The current docs should describe the actual distributed strategy rather than imply a generic validator pipeline.
- **Actor policy:** `CatalogEndpointSupport.ReadActor` uses Visitor by default; `includeUnpublished=true` elevates reads to the Development Admin actor only when the host is Development. Outside Development the query parameter is ignored. `WritesAllowed` permits catalog writes only in Development, and the sampled LineUp, Credit and Genre mutation endpoints independently return 404 outside Development before invoking the handler. Application handlers also check `ActorContext.IsAdmin`, providing a second business-layer guard. This is fail-closed Development scaffolding, not production authentication; AUTH-001 remains open.
- **HTTP result contract:** `CatalogEndpointSupport.ToHttpResult` maps Succeeded to JSON 200 by default (selected create routes pass 201), NotFound to 404, ValidationFailed to 400, Conflict to 409 and Forbidden to 403; unexpected statuses map to a generic 500. This shared mapping is the expected contract for handlers returning `UseCaseResult<T>`.
- **Test implication:** the current CatalogEndpointTests factory substitutes both DbContexts with EF InMemory. It can validate route binding, actor policy, response codes and serialization, but cannot prove PostgreSQL constraints or transaction semantics. Application/Infrastructure integration tests provide lower-level evidence, and PostgreSQL-specific tests are required for relational behavior. TEST-021/022/023 track missing HTTP route families; TEST-024 tracks the narrower LineUp/credit command lifecycle gaps not covered by the existing PersonCreditIntegrationTests scenario.

**Result:** the sampled request/handler path has a coherent typed DTO → command/query → handler → result-to-HTTP mapping, with Development-only write gates and distributed validation. Remaining work is route-by-route coverage and explicit documentation of this validation strategy; do not introduce a generic validation framework solely because it appears as an optional target-architecture example.

### 5.33 Core Artist, Person, Title and Song HTTP regression-test matrix

**Implementation baseline:** master at 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c. This matrix is based on the 31 named scenarios in `CatalogEndpointTests.cs`; it records what the current HTTP tests actually exercise, not the full endpoint surface.

| Test scenario | Verified HTTP behavior | Important untested neighboring operations |
|---|---|---|
| `DevelopmentWrite_ThenPublicRead_SeesOnlyPublished` | Artist create returns 201/Draft; Draft detail is hidden from Visitor; publish returns 200; published detail and list search work. | Artist rename, full edit, archive, republish, restore and delete; pagination boundaries and include-deleted behavior. |
| `DescriptiveFields_DevelopmentWriteThenPublicRead` | Artist create with origin/formation data; publish; details update with chronology warning and null biography; Person create with birth data; Release create with edition metadata. | Person descriptive update and identity/link lifecycle; Artist descriptive-field clearing and invalid-country/date cases. |
| `PersonAndRoleEndpoints_DevelopmentWriteThenPublicRead` | Role list and context data; Person create, Draft-hidden/public-published read, alias create/list, and activity-type list. | Person rename/details/link/replace/unlink; alias update/delete/restore; activity-period create/update/delete/restore; default-role add/remove. Some gaps are tracked by TEST-001/005/008/022. |
| `ReleaseRecordingEndpoints_DevelopmentWriteThenPublicRead` | ReleaseFormat list; Artist/Song create and publish; community rating; Recording create, blocked publish without Artist, Artist association and successful publish; default version; Title create/publish; Release create, medium/track creation and Release publish; public track list. | TitleSong, Genre assignment, SongCredit, Release/Recording child update/delete/restore and additional invalid relationship branches. TEST-022 tracks the missing route families; TEST-004/016/017 track relational negative tests. |
| `ProductionWrite_FailsClosedWithNotFound`, `PersonWrite_InProduction_FailsClosedWithNotFound`, related feature-specific cases | Representative production mutation requests return 404; separate tests cover Community, Genre, Release, Image, Merge, Audit/Access, Agent and CatalogReference fail-closed paths. | This is sampled feature coverage, not a per-route proof that every mutation endpoint remains fail-closed. |

**Coverage interpretation:** the 31 scenarios are broad feature-level HTTP integration tests, not one test per route or command. They provide representative create/publish/public-read and environment-guard evidence, but do not close the complete operation-level matrix. API route gaps already tracked by TEST-021/022/023 should be resolved by route-family test plans rather than counting the number of existing scenarios as proof of endpoint completeness. The InMemory test factory still does not establish PostgreSQL behavior.

### OPS-002 — CI smoke and SSE soak workflows collapse the two isolated databases into one

- **Area:** AppHost topology / CI and operational validation
- **Status:** Confirmed workflow-configuration divergence from the owner-approved two-database topology; no current CI failure is inferred.
- **Evidence:**
  - `src/Rockpedia.AppHost/Program.cs` declares two PostgreSQL databases: `rockpedia` for the legacy API context and `rockpedia-db` for the new catalog context. Its comment explicitly says they are separate so same-named tables never collide; the API receives each resource through separate `WithReference` calls.
  - `src/Rockpedia.Api/Program.cs` registers `RockpediaDbContext` from `rockpedia` or `DefaultConnection`, and separately registers catalog persistence from `rockpedia-db`.
  - `.github/workflows/validate-dev-scaffold.yml` creates one database, `rockpedia_test`, and passes the exact same connection string as both `ConnectionStrings__DefaultConnection` and `ConnectionStrings__rockpedia-db` for the primary API container (lines 182, 187–188) and second API replica (lines 254, 258–259).
  - `.github/workflows/dashboard-sse-soak.yml` likewise creates one `rockpedia_test` database and passes the same connection string to both contexts (lines 34, 38–39).
  - The successful two-replica smoke run [#51853347781](https://github.com/marcosbrandi/Rockpedia/actions/runs/51853347781) used commit `5ce187a29d24813ac8636c7794aca682fc9ab884`; its workflow blob `5a32be7b4a5019fdabf23a431da9478d8ca75943` passes the same connection string to both contexts for both replicas (lines 80, 85–86 and 149, 153–154).
  - The successful 30-minute soak [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) used commit `10f57f143ae0f2eb5d79e8b726809d9e7b4b1cee`; its workflow blob `38e58046ca846c3a458ab990abf445137965295c` also injects the same connection string into both contexts (lines 33, 37–38).
- **Impact:** The CI smoke and SSE soak environments do not reproduce the database isolation that AppHost uses and that the architecture comment explicitly requires. They may introduce cross-context table/schema interference and cannot prove that the legacy and catalog contexts operate correctly against their separate databases. A passing smoke/soak run is therefore weaker evidence for the intended deployment topology than the workflow names suggest.
- **Required follow-up:** Provision both `rockpedia` and `rockpedia-db` in each workflow, assign distinct connection strings to the two API contexts and both replicas, wait for both databases, and make smoke/soak assertions cover the catalog and legacy paths separately. Keep this as a workflow-only remediation proposal; do not modify CI during the inventory pass.

### 5.34 Artist and Person property-to-configuration-to-migration crosswalk (partial)

**Scope:** Artist and Person only. This closes one slice of the 50-entity mapping; it does not imply that the remaining entities have completed property-level reconciliation.

| Domain property | EF mapping / physical column | Migration evidence | Constraint / behavior |
|---|---|---|---|
| Shared CatalogEntity lifecycle | `CatalogEntityConfiguration`: `id`, `status`, `is_deleted`, `created_at_utc`, `updated_at_utc`, `first_published_at_utc`, `published_at_utc`; PostgreSQL `xmin` is the concurrency token. | Initial catalog migration creates the base columns; snapshot maps the concurrency token. | Status CHECK is on the entity table; soft-delete and publication timestamps are persisted separately. |
| Artist.Name | Required `name` column. | `InitialCatalogCore` creates the Artist table and required name. | Domain `Guard.RequiredText`; no maximum length is declared in the current Artist mapping. |
| Artist.OriginCountryCode | Nullable `origin_country_code`, varchar(2). | `DescriptiveFields` adds the column. | DB CHECK accepts NULL or uppercase ISO alpha-2 pattern; domain normalizer validates/canonicalizes the value. |
| Artist.OriginCity | Nullable `origin_city`, varchar(200). | `DescriptiveFields` adds the column. | Optional short text. |
| Artist.FormedDate / EndedDate | Each owned `PartialDate` maps to value + `_precision` columns on `artists`. | `DescriptiveFields` adds both value/precision pairs. | Shared check requires both NULL or a supported YYYY[/MM[/DD]] form plus one of exact/circa/before/after/on_or_before/on_or_after. |
| Artist.Biography | Nullable `biography`, varchar(5,000). | `DescriptiveFields` adds the column. | Optional long text. |
| Person.BirthName | Required `birth_name`, varchar(200). | `PersonCredits` creates the `persons` table. | DB CHECK enforces char_length 1–200; Domain normalization collapses whitespace and enforces the same maximum. |
| Person.ArtistId | Nullable `artist_id` FK to `artists`, RESTRICT delete. | `PersonCredits` creates the FK and unique filtered index. | Unique among live Person rows where `artist_id IS NOT NULL AND NOT is_deleted`; this enforces one-to-one, but cannot enforce the approved SoloArtist kind while Artist.Type is absent (DOM-001). |
| Person.BirthDate / DeathDate | Each owned `PartialDate` maps to value + `_precision` columns on `persons`. | `DescriptiveFields` adds both pairs. | Same shared partial-date CHECK pattern as Artist. |
| Person.BirthPlace / DeathPlace | Nullable `birth_place` / `death_place`, varchar(200). | `DescriptiveFields` adds both columns. | Optional short text; approved birth/death country codes and normalized place search keys remain absent (GEO-001). |
| Person.Biography | Nullable `biography`, varchar(5,000). | `DescriptiveFields` adds the column. | Optional long text. |
| Artist/Person.MergedIntoId | Nullable self-FK `merged_into_id`, RESTRICT delete, indexed. | `RecordMerge` adds columns, indexes, self-FKs and no-self CHECK constraints. | Domain disallows self-merge; DB also rejects a self-reference. Merge is not automatically reversible in V1. |

**Test crosswalk:**
- `ArtistHandlerTests` covers create, validation, lifecycle, public/Admin visibility and soft-delete/restore with a fake store.
- `PersonSoloArtistTests` covers atomic Person+Artist creation and one-to-one application behavior with test doubles.
- `PersonSoloArtistPostgresTests` uses PostgreSQL to force a Person insert failure and verify the paired Artist, Person and audit rows roll back atomically; it calls `EnsureCreatedAsync`, so it is not evidence that the ordered migration chain is discoverable or executable (TEST-015).
- `TEST-018` records missing direct PostgreSQL violation tests for the Artist/Person descriptive-field CHECK constraints; the existence of EF mappings and migration SQL is not proof that PostgreSQL rejects invalid rows.
- The current test set does not prove the missing Artist kind or the Person-to-SoloArtist restriction because the domain/API/schema have no Artist.Type field (DOM-001).

**Result:** Artist/Person properties that currently exist have explicit configuration and corresponding migration/snapshot evidence for the reviewed fields. The material mismatches are approved-but-absent Artist.Type and Person birth/death country codes/search keys; the Person.ArtistId unique FK enforces cardinality but not the SoloArtist semantic. Full-chain execution and PostgreSQL constraint-violation evidence remain separate open items.

### 5.35 Title and Song property crosswalk (partial)

| Domain | EF mapping | Migration / validation evidence |
|---|---|---|
| Title.ArtistId | Required artist_id, restricted Artist FK and index | Initial catalog schema; exactly one owning Artist. |
| Title.TitleTypeId | Required title_type_id, restricted TitleType FK and index | Initial catalog schema; domain guards nonempty ID. |
| Title.LineUpId | Nullable line_up_id; composite FK (LineUpId, ArtistId) to LineUp (Id, ArtistId), restricted delete | AddTitleLineUpAssociation is not discoverable (MIG-001); snapshot alone is not deployment evidence. Domain AssignLineUp checks same Artist. |
| Title.Name | Required name | Domain Guard.RequiredText; no maximum length in mapping. |
| Title.OriginalReleaseDate | Owned PartialDate value and precision columns | Shared partial-date mapping; distinct from Release edition date. |
| Title.Description | Optional description, long-text maximum | Domain OptionalLongText normalization; descriptive-fields migration. |
| Song.Name | Required name | Domain Guard.RequiredText; no maximum length in mapping. |
| Song.Description | Optional description, long-text maximum | Domain OptionalLongText normalization; descriptive-fields migration. |
| Title/Song.MergedIntoId | Nullable indexed self-FK, restricted delete, no-self CHECK | RecordMerge migration; MarkMergedInto soft-deletes; redirect chain maintenance is not automatic reversal. |
| Both shared lifecycle fields | CatalogEntityConfiguration | Same shared status, timestamps, soft-delete and concurrency mapping as §5.34. |

Song is a composition and has no owning Artist; Title has exactly one. The composite Title/LineUp association is a database enforcement boundary as well as a domain check. Its presence in the snapshot does not prove the deployed migration chain creates it. The property-level mapping is not yet a complete test crosswalk: inspect Title/Song handler, PostgreSQL and HTTP tests and negative constraint cases before closing this slice. TEST-015 and MIG-001 remain open. No runtime or migration changes.

### 5.36 Title/Song relational test evidence

`TitleSongPostgresTests.TrackUniquenessSoftDeleteAndRestoreUsePostgresConstraints` creates an isolated PostgreSQL database with EnsureCreatedAsync, creates an Artist, Title and two Songs, and exercises duplicate song/position conflicts, soft-delete reuse, restore conflict and a direct unique-violation insert. It proves the tested TitleSong constraints on the model-created schema, not the ordered migration chain (TEST-015). It returns early when ROCKPEDIA_TEST_POSTGRES is absent; a passing test run alone does not prove this database path ran. It is not evidence for the Title/LineUp composite FK, Title/Song merge constraints or descriptive fields. Continue the separate handler and HTTP test crosswalk before closing this slice.

### 5.37 Title and Song application boundary and query review (partial)

- `TitleUseCases.cs`: creation requires Admin, an existing non-deleted Artist and active TitleType; domain exceptions become validation failures. Successful writes use the catalog unit of work and audit snapshot (description length, not text). The handler exposes rename, details, type, LineUp assignment and catalog lifecycle commands.
- `SongUseCases.cs`: Song creation requires Admin; the domain validates name and description. The handler exposes rename, details, publish, archive, republish, soft-delete and restore; snapshots retain description length rather than content.
- `CatalogTitleEndpoints.cs` and `CatalogSongEndpoints.cs`: read/search/detail routes use actor-aware queries; mutation routes are guarded by `WritesAllowed` and construct a DevelopmentAdmin actor. The write guard returns 404 when writes are not allowed. Search defaults to page 1, size 20, OR genre matching and inclusion of subgenres. Title songs have a separate read route.
- **Application test evidence:** `CatalogReplicationIntegrationTests` uses EF InMemory and covers Title/Song creation/publication, TitleSong visibility, Title-to-LineUp same-Artist validation and LineUp clearing. `ReleaseRecordingIntegrationTests` and `GenreIntegrationTests` also use EF InMemory and exercise Title/Song creation/publication as prerequisites to other workflows. These scenarios do not establish complete Title/Song lifecycle coverage. No focused test invocation was found for Title rename/details/type change, Song rename/details, Title/Song archive/republish/soft-delete or their failure/audit cases; Title.LineUp assignment has only the InMemory scenario noted above. Restore coverage remains separately tracked in TEST-006.
- **HTTP test evidence:** `CatalogEndpointTests` exercises Title and Song creation/publication in larger Release, Community and Source/Credit scenarios. It does not directly invoke Title/Song search/detail, rename/details, TitleType/LineUp mutation, archive, republish or soft-delete routes. Restore route coverage remains TEST-006; TitleSong/association route coverage remains TEST-022. TEST-025 records the remaining core Title/Song operation-boundary gap.
- **Persistence query review:** `TitleStore.SearchAsync` and `SongStore.SearchAsync` each issue a count query and one paged entity query. Genre subgenre expansion loads the active taxonomy once through `GenreFilterExpansion`; the stores translate selected genre groups into correlated `Any` predicates rather than per-title/per-song lookups. `TitleSongStore.ListByTitleAsync` uses one projected query with left joins to Song and its merge survivor; it does not load each Song separately. No additional N+1 was found in these reviewed paths. Query-count/scale evidence for these Title/Song search and tracklist paths is not established by this static inspection; retain the existing distinct N+1 and performance findings for other catalog paths.
- The PostgreSQL TitleSong test is not blanket coverage for Title or Song lifecycle, Title.LineUp's composite FK, merge constraints or descriptive-field CHECK constraints. TEST-015 and MIG-001 remain independent migration-chain/discovery gates. No runtime, test, schema or migration changes were made.

### 5.38 Release/Recording domain, API and test crosswalk (partial)

- **Domain entities:** `ReleaseRecording.cs` defines Recording (SongId, optional display name, partial recording date and location), RecordingArtist, RecordingVersion, RecordingCredit, ReleaseFormat, Release (edition name, partial date, country code, label, catalog number and barcode), ReleaseTitle, ReleaseMedium, Track and TrackArtist. The 10 corresponding DbSet entity types are covered by explicit configurations in `ReleaseRecordingConfigurations.cs`.
- **EF mapping:** Recording's date uses `PartialDateConfiguration`; Release's date does likewise. Recording and Release descriptive fields have bounded lengths and explicit check constraints where declared (Recording display-name length; Release edition-name length and uppercase two-letter country code). The configuration also declares required Song/Artist/Person/Role/Release/Title/ReleaseFormat/RecordingVersion relationships, positive positions, pair uniqueness, the partial unique live-default RecordingVersion index, live ReleaseMedium/Track position indexes and Track composite FKs tying a Track to both its owning ReleaseMedium/Release and ReleaseTitle/Title. The migration `20261213000000_ReleaseRecording.cs` creates the ten tables, FK constraints and associated indexes; the current model snapshot contains the same mapped entity family. This verifies source-level model/migration declarations, not ordered-chain execution (TEST-015).
- **Seed contract:** ReleaseFormat defines six administered seeds (LP, CD, Cassette, SP, Digital and Other), and the EF configuration seeds them. The API test confirms the six formats and the LP code are returned in Development.
- **Application/API surface:** `ReleaseRecordingUseCases.cs` exposes Recording, RecordingArtist, RecordingVersion, RecordingCredit, ReleaseFormat, Release, ReleaseTitle, ReleaseMedium, Track and TrackArtist command/query handlers. `CatalogReleaseRecordingEndpoints.cs` maps the corresponding routes under recordings, recording-versions, recording-credits, release-formats, releases, release-media and tracks; all mutation routes inspected use the Development-only `WritesAllowed` guard.
- **Test evidence:** `ReleaseRecordingIntegrationTests.RecordingAndRelease_FullFlowWithInvariants` and `Release_WithoutTitles_CannotPublish` exercise substantial domain/use-case behavior with EF Core InMemory, including default RecordingVersion creation, publication blocked until a RecordingArtist exists, Release/Title/Medium/Track relationships and position validation. They do not execute PostgreSQL constraints. `ReleaseTracklistBatchPostgresTests.TracklistReadUsesFixedQueryCountAndPreservesPublicAndAdminVisibility` provisions PostgreSQL, creates a 20-track medium and asserts bounded reader-command counts/visibility for tracklist reads; it uses `EnsureCreatedAsync`, so it is not full migration-chain evidence.
- **Query and batch review:** Recording artist and credit read handlers resolve associated Artist/Person/Role records in per-association loops; Release title reads resolve each Title separately; TrackArtist result construction resolves each Artist separately. These are already captured by PERF-006. Release media reads resolve each ReleaseFormat separately (PERF-003). The three collection-input validation loops for Recording artists, Release titles and Track artists are already captured by PERF-007. The tracklist read path instead uses `ListTrackReadRowsAsync` and `ListTrackArtistReadRowsAsync` batch projections and has the dedicated fixed-query-count PostgreSQL test. No new N+1 finding is added by this pass.
- **HTTP coverage boundary:** `CatalogEndpointTests.ReleaseRecordingEndpoints_DevelopmentWriteThenPublicRead` is one end-to-end happy-path scenario. It directly covers format listing, Recording create/publish guard/add Artist/publish/list versions, Release create, Medium create, Track create, Release publish and Track list. `ReleaseWrite_InProduction_FailsClosedWithNotFound` checks Release create is blocked in Production and public format listing remains available. Neither scenario directly tests Recording/Release detail/search, Recording descriptive update/archive/republish/delete/restore, RecordingArtist removal, RecordingVersion mutation/default/delete/restore, RecordingCredit routes, Release detail/update/archive/republish/delete/restore, ReleaseTitle list/add/remove, ReleaseMedium list/update/delete/restore, Track update/delete/restore or TrackArtist add/remove. TEST-026 records this route-level coverage gap. Child restore coverage remains TEST-007; primary Release/Recording restore coverage remains TEST-006; relational constraint enforcement remains TEST-004; query fan-out remains PERF-003/006/007.
- No runtime, schema, migration or test code was changed during this audit pass.

### 5.39 LineUp, membership, credit and Person activity property/persistence crosswalk (partial)

- **Domain model:** `LineUp.cs` models Artist ownership, required name, optional differentiator and partial start/end dates; chronology is surfaced as a warning rather than a blocking invariant. `Credits.cs` models soft-deletable LineUpMember rows with Person/LineUp and partial start/end dates, soft-deletable member-role associations, and TitleCredit/SongCredit values inherited from CreditBase (Person, Role, credited-as, credit detail, normalized detail and optional display order). `PersonActivity.cs` models the administered activity-type catalog, PersonActivityPeriod (optional activity type, partial dates, ongoing flag and note) and PersonDefaultRole (Person, Role and optional display order).
- **EF configuration:** `LineUpConfiguration.cs` maps the partial dates into value/precision columns and declares differentiator length, start/end date shape/precision checks, Artist FK, composite (Id, ArtistId) alternate key and live differentiator uniqueness for a given Artist/name. `PersonCreditConfigurations.cs` maps the membership, role, credit, activity and default-role records; declares required RESTRICT relationships, live membership/member-role/credit/default-role uniqueness, RoleContext allowed-value/uniqueness, credit length/display-order checks, PersonActivityPeriod partial-date and ongoing/end-date checks, and PersonDefaultRole display-order check. `20261212180000_InitialCatalogCore.cs` creates LineUp and its date/differentiator constraints; `20261212220000_PersonCredits.cs` creates membership, roles, credits, activity and alias tables plus their constraints/indexes. This is source-level model/migration parity, not proof that the complete ordered migration chain runs (TEST-015).
- **Test evidence:** `PersonCreditIntegrationTests` has five broad scenarios using EF Core InMemory. Its full-flow test covers LineUp create/publish, member add and duplicate conflict, role assignment, and Title/Song credit create/list/duplicate/validation. Its activity test covers seeded types, activity-period creation and an invalid ongoing period with an end date, plus default-role create/list; it does not invoke the update command. Alias, Person/Artist link and batched-ambiguity behavior are covered by the remaining scenarios. This suite does not prove PostgreSQL constraint enforcement.
- **Existing PostgreSQL scope:** `PersonSoloArtistPostgresTests` covers the live Person/SoloArtist one-to-one constraint; `RoleRestorePostgresTests` covers Role/RoleAlias uniqueness and restore collision; `GenreRestorePostgresTests` covers Genre/GenreAlias uniqueness and restore collision. No focused PostgreSQL violation suite was found for LineUp differentiator/date checks, LineUpMember date/unique constraints, member-role pairs, Title/Song credit constraints, RoleContext values, PersonActivityPeriod date/ongoing checks, PersonDefaultRole uniqueness/display order or TitleGenre/SongGenre assignment constraints. These uncovered assertions are consolidated under TEST-017; the Person/Artist descriptive checks remain TEST-018.
- **Application read/query behavior:** `CreditQueryHandlers.ListLineUpMembers` loads member Person records with one `PersonStore.ListByIdsAsync` call and member roles with one batched `ListMemberRolesAsync` call. Title/Song credit read mapping loads Persons by distinct IDs and Roles once, then projects in memory. No per-member/per-credit database lookup loop was identified in these read handlers. The LineUp/credit UI and route/test boundary is already traced in §§5.26–5.27; missing route-level coverage remains TEST-021/022 and lifecycle integration gaps remain TEST-001/008/009/024.
- No additional N+1 finding was added. No runtime, test, schema or migration code was changed during this inventory pass.

### 5.40 Source, Evidence and CatalogReference property/persistence/UI crosswalk (partial)

- **Domain separation:** `SourceEvidence.cs` defines reusable Source metadata (Title, SourceType, optional author/publisher, year, URL, active/deleted state) and Evidence for a specific fact/relationship. Evidence has a required SourceId, exactly one typed target among LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod, optional Note/Locator and soft-delete timestamps. `CatalogReference.cs` is deliberately separate: it links a Source to exactly one top-level Artist, Person, Title or Song, with optional Note/Locator and soft-delete lifecycle. Do not treat CatalogReference as an Evidence target or generalize Evidence to an untyped target ID.
- **EF/migration mapping:** `SourceEvidenceConfigurations.cs` maps Source title/type/year checks and Evidence's exactly-one-of-five target CHECK, required Source FK, five typed target FKs, Note/Locator length constraints and target/source indexes. `CatalogReferenceConfiguration.cs` maps exactly-one-of-four typed target CHECK, bounded Note/Locator, required Source and four target FKs, plus one live Source/target pair per target type. `20261213040358_SourceEvidence.cs` creates Sources and Evidence; `20261220120000_CatalogReferences.cs` adds the separate CatalogReference table and typed relationships. The latter is explicitly generated and applied by `CatalogReferencePostgresTests` after creating the surrounding schema; this does not prove the complete ordered migration chain (TEST-015).
- **Application/API/UI:** Source and Evidence command/query handlers provide Source create/update/activate/deactivate/soft-delete/restore and Evidence create/update/soft-delete/restore plus target/source listing. CatalogReference has audited create/update/soft-delete/restore and target listing. `CatalogSourceEndpoints` and `CatalogReferenceEndpoints` expose those contracts; writes use the Development-only guard. `SourcesEditor` exposes show-deleted, edit, activate/deactivate, restore and delete; `EvidenceSection` exposes show-deleted, edit Note/Locator, restore, delete and add; `CatalogReferencesSection` exposes add/edit/delete/restore and show-deleted. The four top-level detail pages Artist, Person, Title and Song render CatalogReferencesSection. EvidenceSection is present for all five implemented Evidence target kinds, including RecordingCredit in RecordingDetail.
- **Development visibility:** Components do not all spell out `includeUnpublished=true` in their URL strings, but `CatalogApiClient.GetListAsync` injects it automatically for authorized Development Admin catalog GETs unless the caller overrides it. Do not record the earlier Source/Evidence visibility concern as a live defect; VIS-001 withdrew that false positive. Outside Development, the shared client and API actor policy remain fail-closed (AUTH-001).
- **Test evidence:** `SourceHandlerTests` exercises Source/Evidence command/query behavior with a fake store; `CatalogEndpointTests.SourceAndEvidence_DevelopmentWriteThenPublicRead` covers one HTTP create/list path and `SourceWrite_InProduction_FailsClosedWithNotFound` covers representative Production write denial. `EvidenceVisibilityBatchPostgresTests` creates all five Evidence target kinds in PostgreSQL and proves bounded reader counts and visibility (2 queries for the 14-row source containing one target type; 5 queries for a source spanning all five target types), using `EnsureCreatedAsync`. It does not attempt invalid target/source FK or exactly-one violations. `CatalogReferences_AdminLifecycleAndPublicVisibility` covers the API lifecycle; `CatalogReferencePostgresTests` manually applies the actual CatalogReferences migration operations, validates all four valid target types, active uniqueness/soft-delete reuse and the zero-target CHECK. It does not explicitly assert rejection of a nonexistent typed target FK. Neither PostgreSQL suite proves full-chain migration execution.
- **Remaining approved semantics:** PROV-001 remains open for the owner-approved LineUp Evidence target, assertion-aspect semantics, conflict/review state, manual-publish warning/unverified flag and per-kind ingestion Evidence enforcement. DEC-001 remains narrowed to additional identity/biographical targets. These are product/behavior gaps, not missing implementation of the current five Evidence target routes or four CatalogReference target routes.
- **Constraint-test reconciliation:** TEST-011 now includes the missing Source checks, Evidence invalid typed-target/source FK and exactly-one violation tests, and CatalogReference invalid typed-target FK tests. Existing positive-path, uniqueness, target-shape and bounded-visibility tests remain distinct evidence. TEST-015 remains the full migration-chain gate.
- No runtime, test, schema or migration code was changed during this audit pass.

### 5.41 Community, ratings, collection, comments, images and ranking-tier property/persistence crosswalk (partial)

- **Domain model:** `Community.cs` defines LocalUser identity (nullable Issuer/Subject pair and DisplayName), TitleRating/SongRating (whole-number score 1–5, soft deletion), CollectionItem (Owned/Wishlist status, personal note and AddedAt), and Comment (author, exactly one Title/Artist/Song target, body, Visible/Hidden moderation state, soft deletion and EditedAt). `CatalogImage.cs` defines exactly one Title/Artist/Person owner, storage key, supported content type, size/dimensions, credit/caption, position, primary flag, uploader/time and soft-delete state. `RankingThresholdTier.cs` defines ordered tiers and minimum registered-user/global-vote/item-vote thresholds.
- **EF mapping:** `CommunityConfigurations.cs` maps the LocalUser issuer/subject pair CHECK and live unique identity index; Title/Song rating score CHECKs, required User/target FKs and live user/target uniqueness; CollectionItem status CHECK, User/Title FKs and live user/title uniqueness; and Comment exact-target, moderation-state and body-length CHECKs with required author and typed target FKs. `ImageConfigurations.cs` declares exact-owner, content-type, size, dimensions, credit-note, caption and positive-position CHECKs, typed owner FKs and one-live-primary partial unique indexes for each owner type. `RankingThresholdTierConfiguration.cs` declares tier order 1–5, non-negative registered/global vote thresholds, item-vote range 1–10 and unique tier order. The migration sources include `20261213010000_RatingCollectionComments.cs`, `20261213113634_CatalogImages.cs`, `20261216120000_SongRatingsAndFivePointScale.cs` and `20261216150000_RankingThresholdTiers.cs`; the title-rating scale transition and lossy rollback remain separately tracked by MIG-002.
- **Application/API/UI:** Community handlers scope rating and collection operations by the resolved LocalUser ID; current API identity remains one fixed Development user and non-Development user operations fail closed until AUTH-001. `TitleCommunityPanel` provides rating/collection interactions; `CommentsSection` provides comment interactions; image endpoints and gallery components provide metadata/byte upload, ordering and primary selection. Ranking settings are exposed through Development-only GET/PUT/preview and the Admin editor (HTTP coverage gap TEST-021). Image bytes remain outside PostgreSQL; local storage durability and missing user-reachable image restore remain IMG-001/IMG-002.
- **Test evidence:** Domain `CommunityTests` checks rating score ranges, collection status parsing, Comment target/moderation behavior and LocalUser issuer/subject pairing. `CommunityHandlerTests` uses a fake store for rating/collection ownership and comment workflows; `RankingSettingsHandlerTests` uses fake stores for validation/save/audit/preview; `CatalogEndpointTests` exercises a single Development identity with EF InMemory and Production fail-closed behavior. These do not prove PostgreSQL enforcement or isolation between distinct persisted users (TEST-012). No focused PostgreSQL violation suites were found for LocalUser identity, Title/Song rating scores and live uniqueness, CollectionItem status/uniqueness or RankingThresholdTier bounds/order; TEST-027 records this gap.
- **Comment/image constraints:** `TEST-016` is expanded to include all configured comment checks (exactly one target, allowed moderation state, body length and typed author/target FKs) and CatalogImage checks (exactly one owner, supported content type, size range, positive optional dimensions, credit/caption lengths, positive position, typed owner FKs and one-live-primary uniqueness). Current tests include Domain/fake-store/API happy paths and model metadata, not negative PostgreSQL writes for these constraints.
- **Operational/read boundaries:** Community comment reads remain unbounded and public handlers currently load hidden comments before filtering; COMM-001/PERF-008 remain separate. DashboardStore's full-snapshot materialization remains PERF-005, not an item-level N+1. No new performance finding was added.
- No runtime, test, schema or migration code was changed during this audit pass.

## 6. Audit completion criteria

The current-state inventory is complete only when all of the following are satisfied:

- [ ] Domain entities, value objects, configurations and migrations are inventoried and reconciled, including the intentional legacy/catalog DbContext boundary and each context's migration history.
- [ ] Application commands/queries, handlers, validators, stores and API endpoints are mapped for all active product areas.
- [ ] Public and administrative UI flows are mapped to API/Application capabilities.
- [ ] The approved BFF architecture, current authentication implementation status and production fail-closed behavior are accurately documented.
- [ ] Every soft-delete/restore workflow has a discoverable Admin recovery path and end-to-end coverage.
- [ ] Unit, integration, browser and workflow test coverage is cross-referenced with the relevant capabilities.
- [ ] Query/request fan-out review is complete across UI and data-access layers.
- [ ] Realtime/SSE implementation and all residual SignalR references are fully cross-checked.
- [ ] Repository configuration, contributor instructions and API examples match the current stack and routes.
- [ ] Liveness/readiness semantics cover every database required by the configured API surface.
- [ ] Architecture/product docs are classified and every material current-state contradiction is logged.
- [ ] Every active roadmap criterion has objective acceptance evidence and a defensible status.
- [ ] README/roadmap progress is reproducible using the adopted v1.5.0 equal-weight formula, with atomic criteria, evidence, statuses and phase/global numerators and denominators reconciled; otherwise percentages are omitted until it is.
- [ ] Read-only remote branch inventory identifies the exact branch heads, PR states, integration status, protection/retention status and automated-cleanup eligibility; no manual deletion is performed.
- [ ] Tracking issue #149 links to this register and reflects the remaining actionable queue.
- [ ] All remaining uncertainties and unverified claims are explicitly listed.

Completion of this checklist means the inventory is ready for review. It does not itself authorize feature implementation, merges, branch deletion or changes outside Rockpedia.

## 7. Follow-up cross-checks and corrections — 2026-12-29

This pass compared earlier audit notes with the actual `master` source and the existing catalog-closure reconciliation. It found both additional gaps and stale/contradictory statements in the older audit material. The current source takes precedence over older prose.

### VIS-001 — Development Admin visibility is correctly injected by the shared API client (false positive withdrawn)

- **Area:** Admin visibility / Source, Evidence and catalog reads
- **Status:** Verified behavior; no defect established for the previously alleged missing query parameter.
- **Evidence:**
  - `src/Rockpedia.Web/Catalog/CatalogApiClient.cs` (blob `8af65cec3bcd2fdabeb67c66285b6d784172e11c`) adds `includeUnpublished=true` automatically to `/api/catalog/*` GET requests when `CatalogPermissions.CanEditCatalog` is active, unless the caller explicitly disables it or already supplied the parameter.
  - `SourcesEditor.razor` and `EvidenceSection.razor` use `CatalogApiClient.GetListAsync`, whose default is `includeUnpublished = true`. Their source code not spelling out the query parameter is therefore not evidence of a missing parameter.
  - `CatalogEndpointSupport.cs` (blob `0c3de3bc4371edc91f7db671cc75d25b2a11c730`) correctly maps that query parameter to a Development Admin actor and remains Visitor-scoped outside Development.
  - `SourceStore.cs` (blob `f1937c48cf24894212c289688901e0b8f3e6ab91`) supports conditional inclusion of deleted Sources and Evidence; the relevant editors expose deleted-record toggles.
- **Correction:** Withdraw the previous SEC-001 claim in this inventory. Do not create a task to add explicit `includeUnpublished=true` to these component URLs. Keep the existing fail-closed API behavior.
- **Remaining verified gap:** Person/Artist alias list contracts do not expose `includeDeleted`; this is separately recorded as UI-002 and is not corrected by the shared client.

### TEST-001 — Person activity-period update path has no focused regression test

- **Area:** Domain / Application / API / UI test coverage
- **Status:** Confirmed focused update-test gap; Person test-directory crosswalk completed.
- **Evidence:**
  - `src/Rockpedia.Application/Persons/PersonActivityUseCases.cs` (blob `671cca17460501c8522506d7c37c786cdaa9d314`) defines `UpdatePersonActivityPeriodCommand` and dispatches it through `ExecutePeriodAsync`.
  - `src/Rockpedia.Api/Endpoints/Catalog/CatalogPersonEndpoints.cs` (blob `a479851a07b01129a48304b68cac6af73596c502`) maps the update endpoint.
  - `tests/Rockpedia.Infrastructure.Tests/PersonCreditIntegrationTests.cs` (blob `b10293df7d5659c43e91ea2084dc0013c6830063`) contains `ActivityPeriodsAndDefaultRoles_FollowP1D`; it exercises creation, list behavior and invalid ongoing/end-date input using EF Core InMemory, but does not invoke `UpdatePersonActivityPeriodCommand`.
  - `tests/Rockpedia.Domain.Tests/Catalog/PersonCreditTests.cs` (blob `96fb5d705e011102c7fff2bf1817ed3e7ad07688`) tests the invariant that an ongoing period cannot have an end date, but contains no update-operation test.
  - The complete `tests/Rockpedia.Application.Tests/Persons` directory contains only `PersonSoloArtistTests.cs` (blob `14755deac89714ad606f08321900751889c01cbe`); no dedicated activity-period Application test exists.
  - The complete `tests/Rockpedia.Api.Tests` directory contains `CatalogEndpointTests.cs` and dashboard test files; no focused activity-period update route/request-binding test exists.
- **Impact:** The update handler/endpoint lacks a focused regression test for changing type, partial dates, ongoing state and note, including validation and audit behavior.
- **Required follow-up:** After the inventory is complete, add focused Application tests for update success, invalid chronology/ongoing combinations, missing/deleted period and audit snapshots; add an API test for route and request binding. Add PostgreSQL coverage only if the update path relies on a relational invariant not covered elsewhere. Keep the separate UI edit gap (UI-001) open.

### TEST-002 — InMemory integration suites must not be mistaken for PostgreSQL proof; targeted PostgreSQL coverage already exists

- **Area:** Persistence test fidelity
- **Status:** Confirmed test-provider distinction; a substantial set of targeted PostgreSQL suites exists, but the full invariant-to-test matrix remains open.
- **Evidence — InMemory suites:**
  - `PersonCreditIntegrationTests.cs` (blob `b10293df7d5659c43e91ea2084dc0013c6830063`) and `ReleaseRecordingIntegrationTests.cs` (blob `a4121427e6c7ecfe4aa307e54901898a6852c464`) use `UseInMemoryDatabase`. These are useful handler/workflow tests, not proof of database-enforced foreign keys, partial unique indexes, PostgreSQL transactions or provider-specific behavior.
  - `CatalogEndpointTests.cs` (blob `9b3fe9d5f0813fb59e39cc96edcde21aeb2f0871`) also replaces the provider with EF InMemory for API tests.
- **Evidence — model metadata/snapshot tests:** `tests/Rockpedia.Infrastructure.Tests/Persistence/CatalogDbContextTests.cs` (blob `253890eb7fe82b74efe7f75eb70758e4fd406b42`) configures the Npgsql provider and verifies the mapped table set, that all model foreign keys use `DeleteBehavior.Restrict`, selected live-row partial unique index filters, seed definitions, generated create script and no pending EF model changes against the snapshot. These are model-metadata assertions and do not execute relational constraints against a running PostgreSQL server.
- **Evidence — existing PostgreSQL suites:** the current Infrastructure.Tests directory includes `AliasAmbiguityBatchPostgresTests.cs` (blob `ef5932ef56e5d6bb851551ee21ba348d73dd5661`), `CatalogReferencePostgresTests.cs` (`a6c56a40bf3979766e1e304873ab462e4d5ef8cc`), `EvidenceVisibilityBatchPostgresTests.cs` (`70eed545cd06e9751a2bcbf62d5e92e4f40dc559`), `GenreRestorePostgresTests.cs` (`537e7bfa0516727a2f92d2a40a53a3ff31757bcb`), `RoleRestorePostgresTests.cs` (`08ec804bed1f88361a655461cdc2a62578516293`), `TitleSongPostgresTests.cs` (`d9042a24f7cf70538edfec98ac6e67177d21e2ea`), `PersonSoloArtistPostgresTests.cs` (`38568c5a1379163ac46de3ec935eaa5a0ce25e74`) and `ReleaseTracklistBatchPostgresTests.cs` (`06196aeea591189e94636ee877d1ce09a7d23514`). These use Npgsql and `ROCKPEDIA_TEST_POSTGRES` when provisioned by CI. The current `.github/workflows/validate-dev-scaffold.yml` provisions a PostgreSQL 17 service and sets `ROCKPEDIA_TEST_POSTGRES` for every test-project matrix job, so these suites are enabled in the normal CI matrix.
  - In particular, `ReleaseTracklistBatchPostgresTests.TracklistReadUsesFixedQueryCountAndPreservesPublicAndAdminVisibility` verifies a fixed four-reader-command query count for one medium with small and larger tracklists, as well as public/admin visibility.
- **Impact:** Test reports must distinguish InMemory behavioral coverage from PostgreSQL relational guarantees. It would be inaccurate to describe the repository as lacking PostgreSQL integration coverage; the actual gap is the still-unfinished mapping of every important invariant to an appropriate provider-specific test. The PostgreSQL test methods return early when `ROCKPEDIA_TEST_POSTGRES` is absent rather than reporting a skipped test, so a local green run without that environment variable does not prove those PostgreSQL assertions executed; CI supplies the variable.
- **Required follow-up:** Complete a constraint-by-constraint matrix, identify only uncovered invariants, and avoid duplicating existing PostgreSQL coverage. Keep the Person activity-period update test gap (TEST-001) separate.

### TEST-003 — Newly identified query fan-out paths lack bounded-query or scale regression coverage

- **Area:** Query efficiency / test coverage
- **Status:** No dedicated query-count tests identified in the complete current test-project directory crosswalk; functional tests exist for some flows.
- **Evidence:**
  - `tests/Rockpedia.Infrastructure.Tests/GenreIntegrationTests.cs` (blob `166d2f1e509bfc4a10df19be066aeab3e5fec89a`) covers Genre lifecycle, taxonomy/search and alias ambiguity batching, but does not assert query counts for `ListTitleGenresQuery` or `ListSongGenresQuery`.
  - `tests/Rockpedia.Infrastructure.Tests/ReleaseRecordingIntegrationTests.cs` (blob `a4121427e6c7ecfe4aa307e54901898a6852c464`) covers Recording/Release workflows with EF Core InMemory; it does not assert database command counts for RecordingArtist, RecordingCredit, ReleaseTitle or ReleaseMedia list queries.
  - The current Infrastructure.Tests project contains a dedicated query-count test for Release tracklists per medium (`ReleaseTracklistBatchPostgresTests`, blob `06196aeea591189e94636ee877d1ce09a7d23514`), but no analogous query-count suite for the N+1 paths PERF-003, PERF-004, PERF-006 and PERF-007. PERF-005 is a separate full-snapshot scalability risk and has no representative-data benchmark identified.
  - The complete Application.Tests directory has no Genres or ReleaseRecording test subdirectory; the API test suite has functional Release/Recording and Genre endpoint coverage but no bounded-query assertions for these collection reads. IngestionTests.Promote_SelectedOnly_DraftRecordsSourceEvidenceAndIdempotent uses a fake store and one small proposal; the PostgreSQL IngestionDuplicateSearchPostgresTests proves the earlier SearchCatalogBatchAsync stage uses one reader command per entity type, but neither test exercises query growth in IngestionPromoter's per-item SearchCatalog/Find/Exists calls (PERF-010). MergeHandlerTests uses a fake store and CatalogEndpointTests uses EF InMemory; no PostgreSQL query-count or representative-catalog test covers MergeStore's 28 full-table reads (PERF-011).
- **Impact:** Existing functional success cannot prevent regressions back to per-row database access. InMemory tests cannot establish PostgreSQL command counts.
- **Required follow-up:** After the inventory, add Npgsql-backed query-count/scale tests for ReleaseMedia format resolution, Title/Song Genre lists, Recording artists/credits, Release titles, batched ID validation, multi-item ingestion promotion (PERF-010) and targeted Merge workspace loading (PERF-011). Use growing collection sizes to prove command counts remain bounded; preserve the already-existing four-command-per-medium tracklist test. Separately benchmark DashboardStore with representative data before deciding whether its full-snapshot strategy needs SQL projections.

### TEST-004 — Release/Recording/Track relational invariants lack focused PostgreSQL constraint tests

- **Area:** Persistence correctness / provider-specific test coverage
- **Status:** Confirmed coverage gap. The current model/configuration/migration contain the listed constraints; negative PostgreSQL regression coverage is missing.
- **Evidence:**
  - `ReleaseRecordingConfigurations.cs` maps Recording, RecordingArtist, RecordingVersion, RecordingCredit, ReleaseFormat, Release, ReleaseTitle, ReleaseMedium, Track and TrackArtist. It defines the live-default partial unique index; ReleaseMedium positive-position check, required Release/ReleaseFormat FKs, live Release/Position unique index and (Id, ReleaseId) alternate key; ReleaseTitle (ReleaseId, TitleId) unique key; Track positive-position check, composite FKs to its owning ReleaseMedium and ReleaseTitle, RecordingVersion FK and live medium-position unique index; and unique RecordingArtist/TrackArtist pairs.
  - `TitleConfiguration.cs` maps optional Title.LineUp through composite FK (LineUpId, ArtistId) to LineUp (Id, ArtistId), preventing a Title from referencing a LineUp owned by another Artist. Migration `20261216090000_AddTitleLineUpAssociation.cs` adds that FK.
  - Migration `20261213000000_ReleaseRecording.cs` creates the Release/Recording/Track constraints and indexes; `CatalogDbContextModelSnapshot.cs` contains the corresponding model metadata.
  - `ReleaseRecordingIntegrationTests.cs` exercises Recording/Release/Track workflow semantics, including default RecordingVersion, Draft-only missing-Artist behavior, Title ownership, positions and publication, but uses EF Core InMemory.
  - The Infrastructure.Tests directory has no dedicated `ReleaseRecordingPostgresTests` suite. `ReleaseTracklistBatchPostgresTests` uses PostgreSQL for bounded tracklist reads and visibility, not deliberate invalid writes.
  - `CatalogDbContextTests.cs` verifies Npgsql model metadata, all-FK RESTRICT configuration, selected partial-index filters, seed data and model-snapshot parity; it does not execute the listed constraints against PostgreSQL.
  - `TitleSongPostgresTests.cs` exercises TitleSong uniqueness/soft-delete/restore against PostgreSQL, but does not cover the separate Release/Recording/Track invariants.
- **Uncovered relational behavior:** PostgreSQL rejection of invalid ReleaseMedium/ReleaseFormat references, duplicate live medium positions, duplicate live default RecordingVersions, duplicate RecordingArtist/TrackArtist pairs, and Track writes whose medium/redundant Release or Title/Release pair disagree. Q11's minimum-Artist-before-publication rule is an Application-level invariant, not a database CHECK; it needs tests through the actual use-case path. The Title.LineUp composite FK also lacks a focused invalid-write test.
- **Impact:** EF model metadata and InMemory handler tests do not prove PostgreSQL rejects invalid writes or preserves transactional guarantees under concurrent writers.
- **Required follow-up:** Add a focused Npgsql suite that provisions an isolated database and attempts invalid FK/unique writes, partial-index violations and relevant publication/transaction edge cases. Retain the existing query-count test separately; do not duplicate its read-path assertions.

### TEST-005 — Person/Artist alias soft-delete and restore commands lack focused regression coverage

- **Area:** Application / API / PostgreSQL lifecycle test coverage
- **Status:** Confirmed test-coverage gap from the complete relevant test-directory and symbol crosswalk.
- **Evidence:**
  - `src/Rockpedia.Application/Persons/AliasUseCases.cs` (blob `47df72a2f97d9170da01bad77dbcfc452e80d542`) implements `SoftDeletePersonAliasCommand`, `RestorePersonAliasCommand`, `SoftDeleteArtistAliasCommand` and `RestoreArtistAliasCommand`. The shared handlers load aliases with `includeDeleted: true`, apply domain lifecycle methods and commit audit snapshots.
  - `src/Rockpedia.Api/Endpoints/Catalog/CatalogPersonEndpoints.cs` (blob `a479851a07b01129a48304b68cac6af73596c502`) maps DELETE and POST restore routes for both Person and Artist aliases.
  - `tests/Rockpedia.Infrastructure.Tests/PersonCreditIntegrationTests.cs` (blob `b10293df7d5659c43e91ea2084dc0013c6830063`) tests alias creation, collision/override rules and list ambiguity, but has no soft-delete or restore command invocation.
  - `tests/Rockpedia.Infrastructure.Tests/AliasAmbiguityBatchPostgresTests.cs` (blob `ef5932ef56e5d6bb851551ee21ba348d73dd5661`) verifies bounded alias-list ambiguity queries across Person, Artist, Genre and Role; it does not exercise Person/Artist alias lifecycle.
  - `tests/Rockpedia.Infrastructure.Tests/GenreRestorePostgresTests.cs` and `RoleRestorePostgresTests.cs` cover restore for those other alias/catalog families, not PersonAlias or ArtistAlias.
  - `tests/Rockpedia.Api.Tests/CatalogEndpointTests.cs` (blob `9b3fe9d5f0813fb59e39cc96edcde21aeb2f0871`) tests Person alias create/read and Genre alias creation, but contains no focused Person/Artist alias DELETE or restore route test. Its other restore assertions concern merged-Artist rejection and CatalogReference restore, not alias lifecycle.
  - `src/Rockpedia.Infrastructure/Persistence/Configurations/PersonCreditConfigurations.cs` defines partial unique indexes on `(PersonId, NormalizedAlias)` and `(ArtistId, NormalizedAlias)` filtered by `NOT is_deleted`; restoring an alias can therefore encounter a real PostgreSQL uniqueness conflict if a replacement live alias now exists.
  - `CatalogUnitOfWork.cs` translates PostgreSQL unique violations (SQLSTATE `23505`) into `CatalogConflictException`, and `CatalogUseCaseSupport.CommitAsync` maps that exception to a typed `Conflict` result. The conflict path exists in code, but no Person/Artist alias restore test currently proves that the database violation is translated as intended.
- **Impact:** The command handlers and routes exist, but their soft-delete, restore, audit, authorization and duplicate-live-alias behavior are not protected by focused regression tests. This is separate from UI-002 (deleted aliases cannot be rediscovered in the editor) and TEST-002 (provider-specific relational coverage).
- **Required follow-up:** After the inventory is complete, add Application tests for both owner types covering delete/restore state transitions, repeated operations, authorization and audit snapshots; add API tests for DELETE/restore route binding and fail-closed behavior; add PostgreSQL tests proving restoration succeeds when unique and rejects a same-owner live normalized-alias collision without corrupting state. Keep the include-deleted list/UI gap (UI-002) separate.

### TEST-006 — Primary catalog restore commands lack focused regression coverage beyond Artist

- **Area:** Application / API / persistence lifecycle test coverage
- **Status:** Confirmed gap in the focused test crosswalk for primary catalog restore operations.
- **Evidence:**
  - Restore commands and API routes exist for Person (`RestorePersonCommand`), Title (`RestoreTitleCommand`), Song (`RestoreSongCommand`), Release (`RestoreReleaseCommand`) and Recording (`RestoreRecordingCommand`); the corresponding use-case and endpoint definitions are present in the current master source.
  - The focused test search finds `RestoreArtistCommand` in `tests/Rockpedia.Application.Tests/Artists/ArtistHandlerTests.cs`, where `SoftDelete_ThenRestore_ReturnsToPreviousStatus` verifies the Artist lifecycle.
  - No focused test invocation was found for the Person, Title, Song, Release or Recording restore commands in the current test-project crosswalk. `PersonSoloArtistTests.cs`, `PersonCreditIntegrationTests.cs` and `ReleaseRecordingIntegrationTests.cs` do not cover these primary restore commands.
  - `TitleSongPostgresTests.cs` verifies restore of the TitleSong association, not restoration of the Title or Song entity itself. Genre/Role restore suites likewise cover different entity families.
  - The current `CatalogEndpointTests.cs` has no focused route/request test for these primary restore endpoints.
- **Impact:** Existing restore command/route availability is not equivalent to regression coverage. The lifecycle paths for five primary catalog entity types can regress without a focused test detecting it. This does not establish that the current handlers are defective.
- **Required follow-up:** After the inventory is complete, add Application lifecycle tests for Person, Title, Song, Release and Recording, including soft-delete → restore state and status behavior, authorization and audit snapshots. Add API tests for route mapping and fail-closed behavior. Add PostgreSQL assertions only where provider-enforced uniqueness/FK/transaction behavior is part of the restore invariant. Keep UI-004 (records cannot be rediscovered in the current editors) separate from this test-coverage finding.

### TEST-007 — Release/Recording child restore commands lack focused lifecycle regression coverage

- **Area:** Application / API / PostgreSQL child-record lifecycle test coverage
- **Status:** Confirmed gap in the current Release/Recording test-directory and restore-symbol crosswalk.
- **Evidence:**
  - Current Application and API source define restore operations for `RecordingVersion`, `RecordingCredit`, `ReleaseMedium` and `Track` in `ReleaseRecordingUseCases.cs` and `CatalogReleaseRecordingEndpoints.cs`.
  - `tests/Rockpedia.Infrastructure.Tests/ReleaseRecordingIntegrationTests.cs` exercises RecordingVersion soft-delete, but the inspected flow does not invoke `RestoreRecordingVersionCommand`; no focused restore invocation was found for ReleaseMedium or Track.
  - The current Infrastructure.Tests directory contains `ReleaseTracklistBatchPostgresTests.cs` for bounded tracklist reads and `ReleaseRecordingIntegrationTests.cs` for InMemory workflow behavior, but no dedicated PostgreSQL Release/Recording lifecycle restore suite. No focused test invocation was found for `RestoreRecordingCreditCommand` either.
  - `TitleSongPostgresTests.cs` covers the separate TitleSong association and does not exercise ReleaseMedium, Track or RecordingVersion restoration.
- **Impact:** The child-record restore routes are not protected by focused regression coverage for lifecycle transitions, parent/child consistency, audit behavior or provider-enforced uniqueness/position constraints. This is a test-coverage gap, not evidence that the current handlers are defective.
- **Required follow-up:** After the inventory is complete, add Application tests for soft-delete → restore on RecordingVersion, RecordingCredit, ReleaseMedium and Track, including repeated operations, authorization and audit snapshots. Add PostgreSQL tests for relevant unique-position, FK and partial-index constraints during restore; add API tests for route binding and fail-closed behavior. Keep UI-004's deleted-row discoverability problem separate.

### TEST-008 — Person activity-period soft-delete and restore lack focused lifecycle regression coverage

- **Area:** Application / API / persistence lifecycle test coverage
- **Status:** Confirmed gap in the current command-symbol and test-directory crosswalk.
- **Evidence:**
  - `PersonActivityUseCases.cs` defines `SoftDeletePersonActivityPeriodCommand` and `RestorePersonActivityPeriodCommand`; both route through `ExecutePeriodAsync`, which loads the row with `includeDeleted: true`, applies the domain lifecycle operation and commits an audit snapshot.
  - `CatalogPersonEndpoints.cs` maps DELETE and POST `/{periodId}/restore` routes for activity periods.
  - The same file maps the Person activity-period GET route without an `includeDeleted` parameter. `ListPersonActivityPeriodsQuery` has no such field, and `PersonCreditStores.ListPeriodsByPersonAsync` filters `!period.IsDeleted`. The editor therefore cannot rediscover deleted periods; this UI/API discoverability issue is already tracked separately under UI-004.
  - GitHub code search for `SoftDeletePersonActivityPeriodCommand` and `RestorePersonActivityPeriodCommand` returns only the Application and API definitions, not test invocations. `PersonCreditIntegrationTests.ActivityPeriodsAndDefaultRoles_FollowP1D` covers creation, list behavior and invalid ongoing/end-date input, but does not exercise soft-delete or restore. The Domain test suite checks the ongoing/end-date invariant, not lifecycle transitions.
  - This is distinct from TEST-001, which tracks the missing update-command regression test.
- **Impact:** The activity-period delete/restore handlers and routes have no focused regression protection for state transitions, repeated operations, authorization, audit snapshots or restoration after deletion. This is a test-coverage gap; it does not prove the current handlers are defective.
- **Required follow-up:** After the inventory is complete, add Application tests for soft-delete → restore, repeated delete/restore, non-admin rejection and audit snapshots; add API tests for DELETE/restore route binding and fail-closed behavior. Add PostgreSQL coverage only if a provider-enforced constraint is part of the lifecycle invariant. Keep deleted-row discovery in UI-004 separate.

### TEST-009 — Relationship-record restore commands lack focused lifecycle regression coverage

- **Area:** Application / API / PostgreSQL relationship lifecycle test coverage
- **Status:** Confirmed gap in the current restore-command and test-directory crosswalk.
- **Evidence:**
  - Current Application and API source define restore operations for `TitleGenre` and `SongGenre` in `GenreUseCases.cs` / `CatalogGenreEndpoints.cs`; `LineUp` in `LineUpUseCases.cs` / `CatalogLineUpEndpoints.cs`; and `LineUpMember`, `TitleCredit` and `SongCredit` in `CreditUseCases.cs` / `CatalogCreditEndpoints.cs`.
  - Exact-symbol searches for `RestoreTitleGenreCommand`, `RestoreSongGenreCommand`, `RestoreLineUpCommand`, `RestoreLineUpMemberCommand`, `RestoreTitleCreditCommand` and `RestoreSongCreditCommand` returned the Application and API definitions but no test invocations.
  - `GenreIntegrationTests.cs` tests Genre and GenreAlias restore (including collision behavior), but does not invoke the TitleGenre/SongGenre restore commands.
  - `PersonCreditIntegrationTests.cs` covers credit creation and Person activity-period/default-role creation, but no LineUp, LineUpMember, TitleCredit or SongCredit restore invocation was found. `ArtistUseCaseIntegrationTests.cs` has no LineUp restore invocation.
  - Existing `TitleSongPostgresTests.cs` covers the separate TitleSong association and cannot be treated as coverage for Genre assignments, LineUp membership or credits.
  - `CatalogEndpointTests.cs` contains focused restore-route assertions for Artist and CatalogReference, but no URL-level restore assertions for TitleGenre, SongGenre, LineUp, LineUpMember, TitleCredit or SongCredit.
  - This finding excludes entity and child-record families already covered by TEST-005 through TEST-008, and does not assert that the current restore handlers are defective.
- **Impact:** Six existing relationship restore paths lack focused regression protection for state transitions, authorization, audit snapshots, parent/child consistency and relevant database uniqueness constraints.
- **Required follow-up:** After the inventory is complete, add Application lifecycle tests for soft-delete → restore and repeated operations across these six relationship types; add API tests for route binding and fail-closed behavior. Add PostgreSQL tests only for provider-enforced uniqueness/FK constraints that materially affect restore. Keep the deleted-row discovery problem in UI-004 separate.

### TEST-010 — Auxiliary catalog restore commands lack focused regression coverage

- **Area:** Application / API catalog lifecycle test coverage
- **Status:** Confirmed gap in the restore-command to test-invocation crosswalk.
- **Evidence:**
  - Current Application/API source defines restore operations for `TitleType`, `PersonActivityType` and `ReleaseFormat`, and the corresponding administrative editors expose deleted-record recovery toggles.
  - Exact-symbol searches for `RestoreTitleTypeCommand`, `RestorePersonActivityTypeCommand` and `RestoreReleaseFormatCommand` returned the Application and API definitions but no test invocations.
  - Existing tests cover adjacent auxiliary/reference families: Genre and GenreAlias (`GenreIntegrationTests` / `GenreRestorePostgresTests`), Role and RoleAlias (`RoleRestoreIntegrationTests` / `RoleRestorePostgresTests`), and Source/Evidence (`SourceHandlerTests`). Those tests do not cover TitleType, PersonActivityType or ReleaseFormat.
  - This finding is separate from TEST-009's relationship records and from UI-004's administrative deleted-row discoverability crosswalk.
- **Impact:** Three existing restore handlers/routes lack focused regression protection for lifecycle transitions, authorization, audit snapshots and any relevant uniqueness conflicts. This is a test-coverage gap, not evidence that the current handlers are defective.
- **Required follow-up:** After the inventory is complete, add focused Application tests for soft-delete → restore, repeated operations, non-admin rejection and audit snapshots for TitleType, PersonActivityType and ReleaseFormat. Add PostgreSQL tests only where provider-enforced uniqueness materially affects restore; add API route tests where route binding/fail-closed behavior is not already covered.

### TEST-011 — Source, Evidence and CatalogReference constraints lack PostgreSQL violation tests

- **Area:** Provenance persistence / Source, typed Evidence and bibliographic CatalogReference constraints
- **Status:** Confirmed focused test gap; positive-path, Domain validation, visibility and selected constraint tests exist.
- **Implementation evidence:**
  - `SourceEvidenceConfigurations.cs` declares Source title-length, SourceType and year-range CHECKs; Evidence's exactly-one-of-five-target CHECK, required Source FK and five optional typed target FKs; and bounded Note/Locator columns.
  - `CatalogReferenceConfiguration.cs` declares an exactly-one-of-four-target CHECK, required Source FK, four typed Artist/Person/Title/Song FKs, bounded Note/Locator and partial unique live Source/target indexes.
- **Test evidence:**
  - `SourceHandlerTests.cs` exercises Source validation and Evidence behavior using a fake store, not PostgreSQL.
  - `EvidenceVisibilityBatchPostgresTests.cs` creates valid Evidence for all five target kinds and verifies bounded query counts/visibility with PostgreSQL and `EnsureCreatedAsync`; it does not attempt zero/multiple targets, invalid Source/target FKs or Source CHECK violations.
  - `CatalogReferencePostgresTests.cs` manually applies the actual CatalogReferences migration operations, creates valid references for all four target kinds, verifies active uniqueness/soft-delete reuse and rejects a zero-target row. It does not explicitly attempt a nonexistent Source or typed target FK. The test does not execute the complete ordered migration chain (TEST-015).
- **Impact:** Current tests establish domain validation, positive typed relationships, selected database checks, uniqueness and visibility behavior, but do not prove PostgreSQL rejects invalid Source metadata, invalid Evidence target cardinality/FKs or invalid CatalogReference target FKs.
- **Required follow-up:** Add focused PostgreSQL negative writes for Source title/type/year constraints; Evidence zero/multiple target values and invalid Source/LineUpMember/TitleCredit/SongCredit/RecordingCredit/PersonActivityPeriod FKs; and CatalogReference invalid Source/Artist/Person/Title/Song FKs. Preserve the existing CatalogReference zero-target/uniqueness test and Evidence bounded-query test. Keep full-chain migration validation (TEST-015) separate. Do not change runtime or migration code during this inventory pass.


### DOC-031 — Roadmap Phase 2 geographic catalog conflicts with the owner-approved no-Place V1 decision

- **Area:** Roadmap/domain decision consistency
- **Status:** Confirmed normative-document mismatch; no geographic implementation is authorized by this finding.
- **Evidence:**
  - Current `master` `docs/project-roadmap.md` Phase 2 (lines 214–228) says to create/normalize Country, Region and City, including reference data and an import/alias policy.
  - `docs/architecture/domain-closure-proposal.md` §3.1 (owner-approved 2026-12-12) specifies Person birth/death place text plus ISO country codes and explicitly says there is no Place entity in V1; a place catalog may be extracted later.
  - Current Person code implements only free-text BirthPlace/DeathPlace and omits the separately approved country-code and normalized-search fields (GEO-001). Artist uses OriginCountryCode plus free-text OriginCity.
  - RP-002 is queued as pending in current `master`; no later explicit owner decision approving a full Country/Region/City entity hierarchy was found in this in-scope pass.
  - The unmerged PR #150 roadmap proposal (head `7ec8a17ee68819d84eef1547264a2abda34eca22`) explicitly parks RP-002 outside the active Phase 2 denominator and states that Person V1 has no Place entity. This is a useful corrective proposal, not integrated master content.
- **Impact:** The roadmap appears to authorize a larger geographic catalog than the owner-approved V1 domain decision. Implementing it without reconciliation could violate the approved minimal Person model or create unneeded scope.
- **Required follow-up:** Preserve the PR #150 correction when consolidating the roadmap: keep the already-approved Person country-code/search-key fields as a concrete implementation gap (GEO-001), and treat a full Country/Region/City catalog, aliases and historical names as deferred/decision-required unless the owner explicitly supersedes the no-Place V1 decision. Do not treat the PR #150 proposal as integrated until the reconciled documentation set is approved and merged.

### DOC-011 — Existing catalog-closure reconciliation contains stale and internally contradictory Evidence/reference claims

- **Area:** Audit documentation quality
- **Status:** Confirmed; source cross-check completed for the affected UI claims.
- **Evidence:**
  - `docs/architecture/catalog-closure-audit-reconciliation.md` (blob `31c0ee087a444189887f8c87a533e556043b49a8`) says in its historical findings table that PR #90 implemented general CatalogReference support for Artist, Person, Title and Song, but a later paragraph in the same document says those references and detail-page tabs were not found.
  - Current `ArtistDetail.razor` (blob `c5e85224e2885163a9d0d6f1a07cd1855e9281bf`), `PersonDetail.razor` (blob `84d03045e21946968f612f9d75af487c1be85ce7`), `TitleDetail.razor` (blob `c3173ba1202bf650ddf7c1ccf3d44e5c439246c1`) and `SongDetail.razor` (blob `3d10dee9310e07e10a7b23379c6d9b38e50a75a2`) all include `CatalogReferencesSection`. The claim that general references are absent is therefore stale.
  - Current `EvidenceSection.razor` (blob `2e8fa4b3af1d72d2ea400909bccaa05b0110443b`) has an explicit show-deleted toggle, Edit/Save for Note and Locator, and Restore. The earlier `catalog-closure-audit.md` statement that Evidence editing/restoration are absent from the component is stale.
  - `RecordingDetail.razor` (blob `43acaf428c175680c60df7397f6fb652a2d2b91a`) renders `EvidenceSection` for `recording_credit`; RecordingCredit evidence is not merely awaiting a separate UI check.
- **Impact:** The earlier reconciliation itself cannot be used as a fully current capability matrix without correction. Its contradictory claims risk reintroducing already-resolved work into the backlog.
- **Required follow-up:** Correct the affected sections in the historical audit documents in a dedicated documentation pass. Preserve the dated audit history, but clearly supersede inaccurate statements with exact current-source evidence. Keep the separate SEC-001 visibility defect open: the component has edit/restore controls, but its read request omits `includeUnpublished`.

### DOC-012 — Source/Evidence proposal status and current implementation need explicit separation

- **Area:** Source and Evidence architecture documentation
- **Status:** Confirmed stale proposal status; detailed requirements reconciliation pending.
- **Evidence:** `docs/architecture/source-evidence-model.md` is identified by the catalog closure audit as still describing schema/implementation as open and using old candidate targets, while current `CatalogSourceEndpoints.cs`, `SourceUseCases.cs`, `EvidenceSection.razor` and `RecordingDetail.razor` show implemented Source/Evidence domain, API and UI behavior.
- **Impact:** Readers may treat an implemented feature as only a proposal and may miss actual limitations, including the independently tracked Person/Artist alias recovery gap.
- **Required follow-up:** Mark proposal status as historical/superseded where appropriate and add a concise current implementation section with exact target types, lifecycle behavior, visibility semantics and known gaps.

### DOC-013 — Earlier RP-001 audit passes 7–16 contain multiple superseded UI conclusions

- **Area:** Historical audit reconciliation
- **Status:** Confirmed stale statements; current source cross-check performed for the cases listed below.
- **Evidence and corrections:**
  - **Development Admin visibility (old passes 11–12):** The claims that Sources/Evidence/image reads omit `includeUnpublished` were explicitly corrected in pass 15. Current `CatalogApiClient.cs` confirms automatic injection for catalog GET requests when admin permissions are active. This inventory's former SEC-001 was withdrawn as a false positive (see VIS-001).
  - **Deleted-record recovery (old passes 13–16):** Current `GenreStore.cs` (blob `2c3d51bb611c619c7f0d77d9a44c3ec47b826ee5`), `CatalogStores.cs` (blob `79f35189ae0096bb1a76b3c753364919cb9d4cbf`), `PersonCreditStores.cs` (blob `29956035eb8780d20aae4342e8854ca3ad0b8716`) and `ReleaseRecordingStores.cs` (blob `e92b5b416ff1fb575288a15d13c12ed90312e02c`) support `includeDeleted` for the relevant catalog list queries. Current Genre, Role, PersonActivityType, TitleType, ReleaseFormat and Source editors expose “Show deleted records” toggles. Current Source/Evidence stores also accept `includeDeleted`, and SourcesEditor/EvidenceSection expose the relevant toggles. The older broad claims that these entities cannot be found for restoration are superseded.
  - **LineUp and member period editing (old pass 7):** Current `ArtistsEditor.razor` (blob `9fe294b880882633dc3b52c4e3753d87a5957d4a`) has Edit period controls for both LineUp and LineUpMember and a shared Save period flow. Do not retain this as an open UI gap.
  - **Person + solo Artist creation (old passes 7–8):** Current `PersonsEditor.razor` exposes the “Solo artist?” checkbox and stage-name field; the existing audit reconciliation records atomic creation in the handler and PostgreSQL rollback coverage. Do not retain the old “checkbox/create flow missing” claim.
  - **Release date and Track editing (old pass 9):** Current `ReleasesEditor.razor` (blob `4cb9d937b2c5b2785d22221b8f7a8165a571d7d3`) binds the Release date component through `InitialDate=` and its `EditTrack` sets `_trackSongId = track.SongId`, loads versions, then selects the existing `RecordingVersionId`. The old prefill defects are not confirmed in current source.
  - **Title tracklist N+1 (old pass 10):** Current `TitlesEditor.razor` (blob `94c8592f8d61d6baeb1bb738eadd6451dd745cbc`) consumes `SongName` already present on `TitleSongDto`; the old claim that it makes one Song detail request per entry is not supported by current code.
  - **Evidence UI (old passes 11 and 16):** Current `EvidenceSection.razor` (blob `2e8fa4b3af1d72d2ea400909bccaa05b0110443b`) has a deleted-evidence toggle, Edit/Save for Note and Locator, and Restore. The old claims that these UI actions are absent are superseded.
  - **General CatalogReference UI (old passes 11 and 16):** Current Artist, Person, Title and Song detail pages contain `CatalogReferencesSection`; see DOC-011. The older claim that all four lack general references is superseded.
- **Impact:** RP-001 historical notes contain stale gaps that could cause duplicate work or misstate current capabilities if treated as live backlog.
- **Required follow-up:** Preserve the historical chronology, but add a dated correction/supersession note to `catalog-closure-audit.md` and `catalog-closure-audit-reconciliation.md`. Reconcile remaining claims against current code before importing any older item into the active roadmap.

### DOC-016 — Roadmap Phase 6 still describes SignalR and an unmerged SSE prototype

- **Area:** Roadmap / realtime implementation status
- **Status:** Confirmed stale and contradictory current-state description.
- **Evidence:**
  - `docs/project-roadmap.md` (blob `d4f21995c1a80ff58867e7277732f50e234a36df`) Phase 6, around lines 287–306, still lists “Real-time updates through SignalR — PR #29” as delivered and describes SSE as branch-local/in progress on the old PR #134 branch. It says SignalR remains available during comparison and that browser rendering, long-duration connections, reconnect and multi-instance delivery remain outstanding.
  - The same roadmap's earlier “Current architectural decision” and “Latest completed delivery” sections already record the SSE-only decision and merged/post-merge-validated PRs #137 and #138. Later entries record PRs #140 and #142 as merged browser lifecycle/navigation coverage.
  - Current master has the SSE endpoint `/api/events/dashboard`, PostgreSQL outbox/listener and no SignalR runtime registration, hub mapping, client package or negotiate endpoint. Residual stale references include the `/hubs/` Nginx proxy block (ARCH-001), the Application DI comment that still describes a SignalR-backed notifier (DOC-024), and the older architecture/ADR text already captured in DOC-005, DOC-016 and DOC-024.
  - Current workflow/test evidence is summarized in section 5.6 of this register: PostgreSQL listener/outbox tests, 128-subscriber stream tests, browser lifecycle tests, two-replica smoke and weekly 128-stream soak.
- **Impact:** Phase 6 materially misstates the selected transport and the implementation/validation status, and may cause a future contributor to reintroduce a rejected SignalR path or duplicate the already-merged SSE work.
- **Required follow-up:** Rewrite Phase 6 to describe SSE as the exclusive accepted and integrated transport, distinguish merged implementation and tests from remaining runtime/operational evidence, and remove the obsolete branch-local PR #134 narrative and SignalR delivery bullet. Keep the Dashboard visual redesign (#66) separately deferred. Do not change phase percentages until the full criteria-based roadmap reconciliation is complete.

### DOC-017 — Docker/Aspire development guide describes the superseded all-PR validation workflow

- **Area:** Development documentation / CI validation tiers
- **Status:** Confirmed documentation mismatch.
- **Evidence:**
  - `docs/development/docker-aspire.md` (blob `529a7568b47c9c9b714e33f1ff6492e72b03ef06`), around lines 44–46, says the validation workflow builds both Docker images, starts temporary PostgreSQL/API/Web containers and checks SSE/Nginx behavior as a single focused smoke test.
  - Current `.github/workflows/validate-dev-scaffold.yml` (blob `0d55e25901635ac821f444a6e4f66d4c07c5decf`) has a path-classification job. The .NET build and five test partitions run for every PR; the required Docker job remains present but is skipped for documentation-only/non-application changes and runs for application/browser-test/Docker/development-infrastructure changes. SSE handshake, Nginx flush, two-replica fan-out and browser lifecycle checks are conditional on relevant paths.
  - The separate `.github/workflows/dashboard-sse-soak.yml` (blob `781bdce6ba690cd2139059e67ac53ce7c9ea5079`) owns the scheduled/manual 128-stream, 30-minute capacity exercise.
- **Impact:** Contributors may expect Docker integration checks on every documentation PR or misunderstand which workflow tier validates browser/SSE behavior.
- **Required follow-up:** Update the guide's automated-validation section to describe the path classifier, always-run build/test partitions, conditional Docker/SSE/browser checks, and the separate capacity soak. Keep its limitations about local Aspire/browser/data-persistence validation accurate; CI success is not proof of a complete local runtime cycle.


### DOC-018 — Implementation-gate status is not consistently propagated across project instructions

- **Area:** Repository instructions / domain decision register / implementation authorization
- **Status:** Confirmed documentation inconsistency. The owner-approved scoped construction release exists and is explicit in the decision register, but contributor instructions and later gate-reassessment text retain conflicting closed-gate wording.
- **Evidence:**
  - `README.md` under “Domain decision authority” says the implementation gate is partially released and construction may proceed in owner-approved vertical slices with green CI before each merge.
  - `docs/architecture/domain-closure-proposal.md` contains a 2026-12-12 scoped construction release note stating that owner-approved vertical-slice construction may proceed, while authentication/protected writes, final local validation, HML/PRD, delivery and Q10 sign-off remain gated. The note explicitly says it prevails over conflicting statements in the later retained gate reassessment.
  - The same `domain-closure-proposal.md` still contains a later section headed “Implementation gate — NOT released” with broad prohibitions that are not consistently qualified by the scoped release note. This is internally confusing even though the note establishes precedence.
  - `AGENTS.md` says the implementation gate is not released and warns against EF mappings/migrations until release, without restating the scoped construction authorization or its per-slice approval/CI limits.
  - PRs #148/#150 propose byte-identical `AGENTS.md` files that retain the closed-gate wording. PR #150's proposed README instead says the gate is partially released, so the proposal preserves the contributor-instruction contradiction.
  - The current `PROJECT_MEMORY.md` at master has a stale current-state snapshot; PR #152's branch-local handoff is a proposed synchronization, not yet integrated.
- **Impact:** Contributors may either block owner-approved vertical-slice work or mistake the scoped release for blanket authorization. The allowed scope and remaining security/production gates are not presented consistently at the entry points contributors are instructed to follow.
- **Required follow-up:** Reconcile `AGENTS.md`, the decision register's retained reassessment text, README and repository memory to one precise statement: construction is permitted only in explicitly owner-approved vertical slices with green exact-SHA CI before merge; this does not authorize unrelated scope, bypass the inventory/audit-first instruction currently in force, enable production authentication/protected writes, or release deployment/HML/PRD/Q10 gates. Preserve the explicit precedence of the 2026-12-12 scoped-release decision. Do not interpret this documentation correction as new implementation authorization.

### DOC-019 — Genre classification document predates the approved hierarchy and alias model

- **Area:** Domain architecture / Genre taxonomy
- **Status:** Confirmed stale proposal statements; current domain decision and implementation supersede them.
- **Evidence:**
  - `docs/architecture/genre-classification.md` (blob `381202fbb051a3d21634e0deb220e5aef7dec8db`) says not to require a parent Genre in V1, defers hierarchy and alias support, and describes a no-Recording/studio-only boundary in its closing section.
  - The later owner decision in `docs/architecture/domain-closure-proposal.md` §3.3 approves a flat-plus-one-level taxonomy (root plus subgenre), maximum depth two, cycle prevention, Genre aliases, and include-subgenres filtering by default. `docs/architecture/catalog-search-and-rankings.md` also describes subgenre-aware query semantics.
  - Current `Genre.cs` (blob `555ae7c8f074c83fbde380fc865b00ef0b2e2105`) has `ParentGenreId` and enforces the two-level design; `GenreConfigurations.cs` (blob `7ffdb7c111c3d52a2da5317d1427a2ead29bc5f9`) maps the self-reference; `GenreUseCases.cs` (blob `c1acad53d11b779dac8ed441cee843e51c1e5540`) enforces parent/child rules, restore ordering and include-subgenres query behavior; `CatalogGenreEndpoints.cs` (blob `17bba88366b9e9f7ec4c97bb4b415e37a2cfc40e`) exposes parent assignment; `GenresEditor.razor` (blob `ec6e5c67f210e1b403d1ec645488dee73aa52870`) displays and edits parent Genre.
- **Impact:** Contributors may design or remove behavior contrary to the later approved taxonomy and duplicate existing hierarchy/alias/filter work.
- **Required follow-up:** Mark the earlier no-hierarchy/no-alias text as superseded and add a current implementation summary referencing the owner decision register. Retain the historical rationale; do not reopen the approved max-depth-two model.

### DOC-015 — Repository PROJECT_MEMORY is stale relative to current master

- **Area:** Repository memory / current-state handoff
- **Status:** Confirmed stale repository-level status snapshot.
- **Evidence:** `PROJECT_MEMORY.md` (blob `84abfa97e80213ee64e797ca88dd758669ddee50`) declares its last update as 2026-12-27 and identifies `master` at `db7ed044efba7d173350cd7e86a31d024d865345`. Its latest branch-cleanup section still describes PR #151 as open/unmerged and its current PR summary omits the later merge into `master` at `6d2e82f2db4450122dd73aa6a59373f5b682e504`. It therefore does not reflect the current default-branch head or PR #151's integrated state.
- **Impact:** Future work that trusts the repository memory without checking live GitHub state can use a stale baseline and misreport PR/branch status.
- **Proposed correction:** PR #152 updates the `PROJECT_MEMORY.md` header and appends a dated Rockpedia-only audit handoff with the current master baseline, merged PR #151 state, canonical inventory link and verified queue. The handoff must also record PR #153's follow-up cleanup-workflow lookup fix (merge `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`, exact post-merge validation #52593576981). This is still branch-local; `master` remains stale until PR #152 is explicitly reviewed and merged.
- **Required follow-up:** After integration, verify the merged memory header/section against live master and refresh any exact branch/PR status that changed. Preserve dated history; do not rewrite historical snapshots as if they were current.

### AUTH-001 — Auth-Gateway BFF is the approved architecture but is not implemented in the current Rockpedia runtime

- **Area:** Authentication / authorization / user capabilities
- **Status:** Confirmed implementation gap; Production fails closed for mutations and user-specific reads while intended public read endpoints remain available.
- **Evidence:**
  - `src/Rockpedia.Api/Program.cs` (blob `d1a0353dad1d3f9c53be41edbb363865df4cff96`) has no authentication middleware registration/use. Outside Development, its guard returns 404 for all API mutations and for user-specific data paths; public reads remain available.
  - `src/Rockpedia.Api/Endpoints/Catalog/CatalogEndpointSupport.cs` (blob `0c3de3bc4371edc91f7db671cc75d25b2a11c730`) creates a hard-coded `development-admin` actor for writes in Development. Catalog reads become Admin only when `includeUnpublished=true` is requested in Development; otherwise they use Visitor.
  - `src/Rockpedia.Application/Common/ActorContext.cs` (blob `1a6d167b125d3fc3de87d6bbaee79152ac33e400`) explicitly says the actor is supplied by the caller and the BFF will derive it from the authenticated local user when Auth-Gateway integration lands.
  - `src/Rockpedia.AppHost/Program.cs` (blob `e61334668798d31766d035c75732fa4e11aad55d`) forces Development for the local scaffold and explicitly warns that unauthenticated mutations are reachable in this mode and must never be promoted to HML/PRD.
  - Repository searches for `AddAuthentication`, `UseAuthentication` and `RequireAuthorization` returned no code matches. `ApiEndpoints.MapEndpoints(app)` is called unconditionally in `Program.cs`, so the legacy API routes are mapped in every environment without endpoint-level authentication. In Production, the middleware blocks every `/api` mutation and blocks GETs under `/api/ratings`, `/api/usercollection` and `/api/community/collection`. The remaining legacy public GETs include `/api/artists`, `/api/titles`, `/api/songs` and `/api/releases`; `src/Rockpedia.Api/Endpoints/ApiEndpoints.cs` (blob `7d327ce57e76f28648e3b211b59d11351569dffd`) reads these directly from the separate legacy `RockpediaDbContext` using unfiltered list/detail queries, not the current catalog's Published-only query handlers. `/api/sync/pull` is only a placeholder response and does not return catalog data. The legacy DB is separate from `rockpedia-db`, and `DataSeeder.SeedAsync` has no current call site; therefore the source proves an unauthenticated/unfiltered legacy read surface, but does not prove that populated legacy records are present or externally exposed in the current deployment.
  - Current product decisions select a Rockpedia-owned BFF; see `local-user-lifecycle.md` (blob `7bc5e9062a58bdaca9f73dfe85dc755651058175`) and `product-workflows.md` (blob `ea4c0621a0fb7c5e979c0682819bb91f92d32ce7`).
- **Impact:** Production currently offers a public read-only surface; authenticated voting, collections, comments/reports and catalog administration are not operational through the intended BFF. Development write paths use a development actor rather than a validated user identity and must not be treated as production security.
- **Required follow-up:** Preserve the non-Development fail-closed guard. When the authorized integration phase is reached, implement the selected BFF/session boundary, derive ActorContext server-side from validated OIDC/local-user state, enforce local roles/ownership at the Application/API boundary, and validate cookie/CSRF/session/logout behavior with exact-SHA browser and API tests. No other repository was inspected as part of this Rockpedia-only audit.

### DOC-014 — Target architecture contradicts the owner-approved BFF selection

- **Area:** Architecture decision consistency
- **Status:** Confirmed documentation mismatch.
- **Evidence:** `docs/architecture/target-architecture.md` (blob `5e69254c91013d16fa49930cff62f42eda10c70a`), around line 138, says the browser integration is “not yet selected” and presents BFF, token-mediating backend and public Blazor WebAssembly as alternatives. Current `local-user-lifecycle.md` (blob `7bc5e9062a58bdaca9f73dfe85dc755651058175`), around lines 179 and 234, and `product-workflows.md` (blob `ea4c0621a0fb7c5e979c0682819bb91f92d32ce7`), around lines 632–637, state that the Rockpedia-owned BFF is owner-approved/selected. `local-user-lifecycle.md` also retains conditional “If BFF is selected” / token-mediating alternatives in its earlier lifecycle section despite the later explicit selection.
- **Impact:** Normative architecture documents disagree about a settled browser security boundary and could lead future work toward rejected alternatives.
- **Required follow-up:** Update target-architecture to state that the BFF choice is accepted while implementation and exact consumer contract remain pending validation. Reconcile the conditional alternative text in local-user-lifecycle without erasing its historical decision trail.

### DOC-024 — ADR-003 retains a superseded SignalR design question

- **Area:** Accepted architecture decision / realtime transport
- **Status:** Confirmed stale statement in an older accepted ADR; superseded by ADR-006.
- **Evidence:**
  - docs/decisions/ADR-003-ui-and-javascript-policy.md (blob 7a820810114f6caf409901ccae63812cb140b3c9) §“Not decided by this ADR” still lists “the precise PostgreSQL change-capture/outbox and SignalR dispatch design” as open.
  - Later accepted docs/decisions/ADR-006-live-ui-updates-sse.md (blob 004971ed4dd27144729ab548145e786c33425e21) rejects SignalR as primary/fallback/optional transport and specifies SSE + HTTP exclusively. It records the current Rockpedia implementation, merged SignalR removal and exact-SHA CI/soak evidence.
  - Current master has the PostgreSQL outbox/listener and SSE client; no SignalR runtime registration, hub route, client package or negotiate endpoint remains. ARCH-001 records only the residual Nginx proxy block.
- **Impact:** An accepted ADR appears to leave SignalR dispatch design open, contrary to the later explicit rejection and implementation. This can invite an invalid transport proposal.
- **Required follow-up:** Update ADR-003's “Not decided” list to refer to ADR-006 as the later authoritative live-update decision; retain only dashboard metrics/layout and JavaScript/component choices as genuinely open. Do not reopen SignalR.


### DOC-020 — Intelligent-ingestion document incorrectly says no ingestion implementation exists

- **Area:** Architecture / ingestion implementation status
- **Status:** Confirmed stale implementation boundary; the full future ingestion program remains incomplete, but an initial working vertical slice is already integrated.
- **Evidence:**
  - `docs/architecture/intelligent-catalog-ingestion.md` (blob `024660f906394dbfad5e475d3bb5d48a78041086`) says implementation is explicitly deferred and §10 says no ingestion entities, migrations, endpoints, agents, queue infrastructure or UI should be introduced before the core CRUD phase is complete.
  - Current master contains `AgentDefinition` and version history in `src/Rockpedia.Domain/Ingestion/AgentDefinition.cs` and `src/Rockpedia.Application/Agents/AgentDefinitionUseCases.cs` (blob `dbb7efb810f10e500f036a59363154463daa5c07`), persisted through `AgentDefinitionStore` and migration `20261213130801_AgentDefinitions`.
  - It also contains `IngestionRun`, `IngestionProposalItem`, event persistence and migration `20261213144100_IngestionRuns`; Application execution/promotion handlers are in `IngestionExecutionService.cs` (blob `6fbf5caa30ef760b5ce168934ed3da4f39db3e57`) and `IngestionHandlers.cs` (blob `da241292697357bc1edf20b422a99942d0dba34b`).
  - `CatalogIngestionEndpoints.cs` (blob `e52b17e6628d3226c2d32e3287f95290db2a0d54`) maps start, poll, promote and cancel routes. `IngestionRunWorker.cs` (blob `9c9892d49789ca8953fefb2aacd094d47c76866f`) provides an in-process background queue/worker. The endpoint returns 503 when AI-Gateway LLM configuration is absent and is Development-only/fail-closed elsewhere pending authentication.
  - `Agents.razor` (blob `6c54d8461c34833261f96f5409aa9baa8a4f834f`) provides Admin agent-definition editing/version history; `IngestionDialog` and the target detail editors provide the run/review interaction. `IngestionTests.cs` (blob `77a5e811bfb632ae9e4c0554944dc0cf52971136`) covers proposal validation, tool execution, batched duplicate searches, selected-only Draft promotion with Source/Evidence, idempotent retry and cancellation.
- **Impact:** The current document can cause contributors to duplicate already-integrated foundations or misunderstand the current roadmap phase. Conversely, it would also be inaccurate to call the complete future criteria-driven ingestion program finished.
- **Required follow-up:** Rewrite the status/sequencing section to say that the initial robot-button ingestion vertical slice is implemented for the current Artist/Person/Title/Song-oriented workflow, with agent definitions/versioning, persisted runs/events/proposals, read-only catalog search/source fetch tools, duplicate matching, Admin review and explicit Draft promotion. Keep broader research providers, criteria governance, full source/evidence scope, additional entity types, robust durable/distributed worker execution and operational policy as future design/work where not already implemented. Do not remove the future-phase boundary or claim that agents publish directly.


### DOC-021 — Ratings/rankings proposals still mark approved and implemented tier policy as open

- **Area:** Architecture / ranking eligibility / administrative settings
- **Status:** Confirmed stale and internally contradictory proposal text.
- **Evidence:**
  - `docs/architecture/ratings-and-collection-proposal.md` (blob `1dd68e96293ff6875a91dc1f754ca391f4ab5c8c`) still says in §§8–10 and lines 238–248 that exact tier values and tie-break remain open and that schema/UI are not authorized, despite later owner decisions and current implementation.
  - `docs/architecture/catalog-search-and-rankings.md` (blob `a02e2db09cf1e3014a53f4187d9508ef06ea0be1`) is internally inconsistent: its opening paragraph says initial tier values and deterministic tie-break are approved and §174–184 lists the defaults, while §4, §7 and §171 still say exact values/tie-break are open or not prescribed.
  - Current migration `20261216150000_RankingThresholdTiers.cs` (blob `eaa577f05c4a886292fb4540de7b232dc3c51d7d`) creates the persisted five-tier table and seeds the owner-approved defaults: (0 users, 0 votes, 1 item vote), (50, 100, 2), (200, 500, 3), (500, 1500, 5), (1000, 5000, 10).
  - `RankingThresholdTier.cs` (blob `015a3f512906aae50555d79120d794ed2f6cbd45`), `RankingThresholdTierConfiguration.cs` (blob `44ead48926b7dfccc99a83d210af348089204e51`) and `RankingSettingsUseCases.cs` (blob `5b9120b60d66ef0301fa991736eabe6389906883`) implement tier validation, persistence mapping, Admin read/save and unsaved preview logic.
  - `CatalogRankingSettingsEndpoints.cs` (blob `a979d96d1b8d2322f87700b78b4852a35b2c129e`) exposes GET/PUT/preview routes; `RankingSettings.razor` (blob `25834c9824b19dee995f63c3fd5bbc298ca01799`) provides the editor and preview comparison. Application tests `RankingSettingsHandlerTests.cs` (blob `de9262ed08ca3e6a49621a717fb1f5d2bcd8310e`) cover tier validation, saving and preview without persistence.
  - The same ratings/collection proposal also says in §222 that no Rating, CollectionEntry or CommunityComment schema/endpoints/UI should be created. Those capabilities are already on master: Community.cs (blob b5109012a97c4700f3aa6eb075879667b01badf9) defines collection/rating/comment domain types; migration 20261213010000_RatingCollectionComments.cs (blob de1a19927837b58040da28aa2c755ac352f09800) creates their persistence; CommunityUseCases.cs (blob 89a3948f8e8ea1ac601ce6169df59ecc228b1b08) and CommunityEndpoints.cs (blob 721e23362e4c79a50ae26d9ff3c7f8de56d24f51) implement rating/collection/comment operations; TitleCommunityPanel.razor (blob ef766e0f2a55a13f5ce2aa1eee035beb77546994), SongCommunityPanel.razor (blob b449f443df45cf55712be051c873737f186e3d9a), CommentsSection.razor (blob aa6f95229f441f142cfdafdc6ccc715ebbe69337) and MyCollection.razor (blob 6b8fcf4cb5b1ba9c3b1d9e0157fe029ac91ef072) provide the corresponding UI. The 1–5 scale was applied by migration 20261216120000_SongRatingsAndFivePointScale.
- **Impact:** Contributors may reopen closed owner decisions, implement duplicate settings or mistakenly believe the feature is only a proposal. Conflicting prose also makes it unclear which ranking rules are normative.
- **Required follow-up:** Reconcile both documents to one current statement: Title/Song ratings, private collection and basic comments are implemented on master; five initial ranking tiers and deterministic tie-break are owner-approved and implemented; Admin can edit and preview unsaved settings. Keep genuinely open items (report workflows, full production identity/authorization, any unapproved Artist-rating target, rating lifecycle details and other query dimensions) clearly separate. Preserve historical proposals without presenting them as current status.


### DOC-022 — Product-workflows document still marks the approved catalog lifecycle as open

- **Area:** Product workflow / catalog publication lifecycle
- **Status:** Confirmed stale decision-status statement; current Domain lifecycle behavior is implemented.
- **Evidence:**
  - docs/architecture/product-workflows.md (blob ea4c0621a0fb7c5e979c0682819bb91f92d32ce7), at the end of its owner-approved lifecycle section, says the transition graph, public visibility of Draft/Archived, Published edit/revision behavior and restore semantics remain open.
  - README.md (blob 321811aea609260892d8ccaf58e620fa6849be8a) and docs/architecture/domain-closure-proposal.md record these lifecycle decisions as owner-approved under P2-13/P2-18.
  - CatalogStatus.cs (blob 830a34dc9a73fab0dde9c96c956f0a782e9f0616) defines Draft, Published and Archived.
  - CatalogEntity.cs (blob 66feadaf6713c11d4bfdf41cb6a18a3e1bd6fc2a) implements the approved transitions: new records start Draft; Draft can Publish; Published can Archive; Archived can Republish; direct unpublish and Draft-to-Archived are disallowed; soft-delete is orthogonal and Restore preserves the pre-delete status; merged records cannot be restored.
  - Current catalog list stores filter public reads to Published and allow Admin visibility of unpublished records through the existing Development Admin actor boundary.
- **Impact:** The design document may prompt contributors to reopen closed lifecycle decisions or assume the current state machine has not been implemented.
- **Required follow-up:** Replace the stale “remain open” sentence with the owner-approved transition matrix and a current implementation/test summary. Keep Published edit/revision behavior separate if it has a distinct, still-open policy; do not imply the entire lifecycle graph remains undecided.



### DOC-023 — Membership, credits and discography documents retain pre-implementation status text

- **Area:** Domain architecture / membership / credits / discography / provenance
- **Status:** Confirmed stale or internally contradictory implementation-status statements.
- **Evidence:**
  - docs/architecture/artist-membership-and-credits.md (blob 6237292354c9f1ca8da9dccb81b96b88d265e7b9) still labels the relational design as proposed and says no persistence schema is approved. Its §10 implementation boundary says no schema/entities/migrations/endpoints/UI are approved. Current master already has Person, LineUp, LineUpMember, LineUpMemberRole, Role, TitleCredit, SongCredit, PersonActivityType/Period, PersonDefaultRole, Person/Artist aliases, EF mappings, migrations, API endpoints and admin editors. The current CatalogDbContext (blob 678f26f841750459686184557cfff0a14a514bfe) exposes these DbSets; Credits.cs (blob 838de5f644c6478f605cc96af907c7d78c901fb3) and PersonActivity.cs (blob 976659a999cf5b0c9f4bec8af3729cd404e5e6e7) contain the corresponding domain types. The same document still uses old Artist identity examples (duo/trio/other) and should point to the accepted Band/SoloArtist/Project values.
  - docs/architecture/discography-and-songbook.md (blob f10d879882cb9af219c92242e348cc9cb4f973c8) has contradictory statuses: its opening says Line-up reads are merely ready for a future slice; §8 says no endpoint/code is implemented; §11 describes the implemented Line-up Discography/Songbook slice. Current LineUpCatalogQueries.cs (blob 3f53d10c433c4f50fb129e2fda89f6c876851e79), CatalogLineUpCatalogEndpoints.cs (blob 5b5219e5f6060d5138e56c380caf40bc6d5f3d62) and LineUpDetail.razor (blob 512a378935dba7eb5fffb4926ab950a39ba5d0f5) implement paginated Discography/Songbook tabs.
  - Person Songbook is implemented in PersonCatalogReadStore.cs (blob b42434cb4bbae665c2df5ae09e4b577c96855062), CatalogPersonCatalogEndpoints.cs (blob 763047c226b09c4e7f9f801c7671d5c0db35a55f) and PersonDetail.razor (blob 84d03045e21946968f612f9d75af487c1be85ce7), which exposes paginated Discography and Songbook tabs. The current association model is a nullable Title.LineUpId (Title.cs blob 75b074721faccc9bb91f729e98716d3f76dfabc5; migration 20261216090000_AddTitleLineUpAssociation.cs blob e3cbecc796c6f8d9dab7abd521484303eab099cf), not the old many-to-many TitleLineUp/TitleLineUpSong proposal. The roadmap records Person Discography/Songbook as delivered by PR #45 and Line-up Discography/Songbook by PR #48.
  - docs/architecture/source-evidence-model.md (blob 33fb62e9ddd17a0db21dd088baa42379b706be12) already has §10 explicitly superseding earlier statements that no implementation exists and correctly describes current Source/Evidence/CatalogReference behavior and remaining gaps. Its document-level status at line 3 still says exact schema and implementation remain open, contradicting its own §10.
  - docs/architecture/catalog-bibliographic-references.md (blob 870e333de24588dcd25cdc93011e88a786d74908) still labels itself only an implementation design for RP-001.4 and says the issue scope is not complete, while source-evidence-model §10 records the implementation merged in commit b7a281acc7a9d47e21335a6a32c427dcda8c85f0 and PostgreSQL test evidence.
- **Impact:** Readers may duplicate implemented vertical slices, believe the approved domain model has no persistence, or misunderstand which gaps remain. The contradictions also make the architecture document set unsuitable as a current capability map without classification.
- **Required follow-up:** Update document-level status and implementation sections, preserving historical design rationale. For membership/credits, distinguish implemented core entities from remaining policy/UX gaps such as Person activity-period editing and alias recovery. For Discography/Songbook, mark Artist/Person/Line-up read models as implemented and identify any actual remaining contract gaps. For Source/Evidence, make the header consistent with §10 and preserve its explicitly listed unimplemented assertion-level fields and research workflow. For CatalogReference, mark RP-001.4 implemented and retain only genuine residual scope.


### DOC-026 — Community report proposal needs a current implementation-status addendum

- **Area:** Community capabilities / architecture documentation
- **Status:** The document is explicitly a proposal, so its statement that the proposal itself creates no code is valid. Its current-state mapping is incomplete, and its final catalog-lifecycle statement is stale.
- **Evidence:**
  - docs/architecture/community-comments-and-catalog-reports.md (blob a262b0c397a16e741c2263efb0753cad4c0a23f6) is dated 2026-12-06, targets foundation/architecture, and says its persistence/workflow details are recommendations, not approved schema or implementation. Its statement that no implementation has been created by the proposal is not a claim that no later implementation exists.
  - CommunityComment is already implemented on master: Comment domain model in Community.cs (blob b5109012a97c4700f3aa6eb075879667b01badf9); comments table and typed target FKs in migration 20261213010000_RatingCollectionComments.cs (blob de1a19927837b58040da28aa2c755ac352f09800); Application handlers in CommunityUseCases.cs (blob 89a3948f8e8ea1ac601ce6169df59ecc228b1b08); API routes in CommunityEndpoints.cs (blob 721e23362e4c79a50ae26d9ff3c7f8de56d24f51); and UI in CommentsSection.razor (blob aa6f95229f441f142cfdafdc6ccc715ebbe69337). The implementation is Development-only pending the BFF; Production user-specific endpoints fail closed (AUTH-001).
  - No CommentReport or CatalogInformationReport domain entity, DbSet, migration or endpoint exists on master. Draft PR #65 contains candidate report workflows, but remains unmerged and materially diverged from current master (COMM-002).
  - The proposal's closing paragraph says exact catalog state transitions and visibility/revision/restore semantics remain open. The owner decision register and CatalogEntity implementation have since approved and implemented the Draft/Published/Archived state machine (DOC-022). Report-specific moderation transitions and notifications remain open.
- **Impact:** Without a current status addendum, readers may confuse a proposal's scope with current master capabilities or reopen an already-approved catalog lifecycle decision.
- **Required follow-up:** Keep the proposal's original design rationale. Add a dated implementation-status section distinguishing CommunityComment (implemented for Development), CommentReport/CatalogInformationReport (not on master; candidate in PR #65), production identity/authorization (BFF pending), and report notification/transition policy (still open). Replace only the stale catalog-lifecycle statement with a reference to the owner-approved P2-13/P2-18 decision.


### DOC-025 — Person, membership and credit decision table still presents implemented design as proposal-only

- **Area:** Domain/architecture status and decision traceability
- **Status:** Confirmed stale implementation boundary and unresolved-status table; individual remaining product questions still require decision-register reconciliation.
- **Evidence:**
  - `docs/architecture/artist-membership-and-credits.md` (blob `6237292354c9f1ca8da9dccb81b96b88d265e7b9`) declares at the top that the relational design is proposed and “no persistence schema approved”; §10 says no EF entities, mappings, migrations, endpoints or UI are authorized. The current repository contains the Person, LineUp, membership, Role, credit and activity-period domain entities, EF configurations, migrations, Application handlers, API endpoints and editor/detail UI.
  - The same document's §9 table continues to label PC-01 (Person biographical fields), PC-07 (Role applicability) and PC-08 (credit detail/credited-as fields) as Open/Proposed, although the current model implements these fields and relationships. The owner decision register in `docs/architecture/domain-closure-proposal.md` records the later approved Q/P1/step-3 decisions and must be used to determine which old PC rows are superseded versus still genuinely open.
  - Current implementation evidence includes `Person.cs` (blob `958444fda33940551c8f54c1a659c5eb146f9064`), `Role.cs` (blob `ad69a93ec384087741a319e1a08d00ae95eb6ae3`), `PersonCreditConfigurations.cs` (blob `980df40f7662fc37a36de21157f144b0eb805fc4`), and the current CatalogDbContext model/migrations.
- **Impact:** The document can cause contributors to treat existing schema and functionality as unauthorized or incomplete, while its stale decision table may reopen settled semantics.
- **Required follow-up:** Mark the old proposal/implementation-gate statements as historical and superseded by the current approved register and integrated implementation. Reconcile each PC row individually against the latest owner decisions; retain only questions that remain genuinely open (for example, scope choices not covered by existing implementation). Do not infer that implementation itself settles every future product-policy question.

### DOC-027 — Domain-refinement and entity-catalog proposals retain superseded open decisions

- **Area:** Domain decision register / conceptual entity catalog
- **Status:** Confirmed stale proposal documents; later owner decisions and current implementation supersede many listed open items.
- **Evidence:**
  - docs/architecture/domain-refinement-proposal.md (blob 13f7ad8c651b6cff45107d0717f65ca1466704f5) still lists DM-02 through DM-09 as proposed/open: LineUp/membership, credits, multi-Artist Titles, Song vs Recording, Genre, provenance, rating target and collection target.
  - The later owner decision register in docs/architecture/domain-closure-proposal.md closes these topics: LineUp is the official membership fact; TitleCredit/SongCredit are separate; a Title has exactly one Artist; Recording/RecordingVersion are part of the approved model; Genre uses a controlled hierarchy and aliases; Source/Evidence is typed; ratings target canonical Title and Song; personal collection is Title-based.
  - Current master implements these concepts in LineUp/Credits/PersonActivity domain types (Credits.cs blob 838de5f644c6478f605cc96af907c7d78c901fb3; PersonActivity.cs blob 976659a999cf5b0c9f4bec8af3729cd404e5e6e7), Title.cs (blob 75b074721faccc9bb91f729e98716d3f76dfabc5), Recording/RecordingVersion in ReleaseRecording.cs (blob e95ca354ef3d0739bebcdc51ed89cf3e67251ae8), Genre hierarchy/aliases in Genre.cs (blob 555ae7c8f074c83fbde380fc865b00ef0b2e2105), and Source/Evidence in SourceEvidence.cs (blob 4e9129ce3b1b19a02e84ff6061fbc1632d47396a). Community.cs and its migration/UI implement canonical Title/Song ratings and Title collection.
  - docs/architecture/domain-entity-catalog.md (blob 0d896220d08cb1b357f71d1a7fdfad144ef9469f) still presents ArtistKind as a candidate with Band, Solo, Project, Other; it is a conceptual proposal, not the current authority, and conflicts with the accepted Band/SoloArtist/Project values.
- **Impact:** Contributors can reopen settled decisions or build against obsolete alternatives. The documents are useful historical rationale but not reliable current status or schema guidance.
- **Required follow-up:** Mark both proposals as historical/superseded by the owner decision register, retain useful rationale, and replace old “open” tables with links to current implementation/status. Keep only genuinely unresolved questions; do not re-open closed DM items.

### DOC-028 — Roadmap RP-001 passes 11–16 retain false-positive findings after their own correction

- **Area:** Roadmap audit history / current backlog integrity
- **Status:** Confirmed historical findings that are superseded by current source; the roadmap needs an explicit dated supersession note.
- **Evidence:**
  - docs/project-roadmap.md lines 512–528 preserve RP-001 passes 11–16. Passes 11, 15 and 16 claim Source/Evidence visibility and Evidence edit/restore are missing; pass 16 also says general CatalogReference tabs are absent. Current CatalogApiClient automatically injects includeUnpublished for Development Admin catalog GETs; SourcesEditor/EvidenceSection expose deleted-record toggles; EvidenceSection supports Note/Locator edit/save and Restore; ArtistDetail, PersonDetail, TitleDetail and SongDetail contain CatalogReferencesSection. These claims are superseded (VIS-001, DOC-011, DOC-013).
  - Passes 13–14 claim Genre, Role, TitleType, PersonActivityType and ReleaseFormat cannot be rediscovered for restoration, and Genre/Role aliases have the same limitation. Current stores support includeDeleted and the corresponding editors expose “Show deleted records” toggles for these auxiliary catalogs and Genre/Role aliases. These claims are superseded by the current store/editor crosswalk; do not reopen them.
  - Pass 15 correctly withdraws the Source/Evidence/image metadata visibility premise, but still repeats the false claims that Evidence cannot edit/restore and general bibliography is missing. Pass 16 then repeats those same claims after pass 15, so the roadmap's latest historical audit note remains misleading.
- **Impact:** Readers may reintroduce already-resolved work into the active backlog or treat a historical audit note as more authoritative than current code.
- **Required follow-up:** Preserve passes 11–16 as chronology, but append a dated supersession note referencing DOC-011/DOC-013 and the current inventory. Explicitly withdraw the auxiliary-catalog restore, Source/Evidence edit/restore, general CatalogReference and image metadata visibility false positives. Keep only genuinely open gaps such as Person/Artist alias recovery, primary/child recovery, image restore and the unbounded comment list.

### DOC-029 — Historical catalog-closure audit violates the repository English-only documentation policy

- **Area:** Repository documentation language policy
- **Status:** Confirmed policy inconsistency; the file is historical, but no localization exception is recorded.
- **Evidence:**
  - README.md states that all code, comments, documentation, roadmaps, project memory, commit messages, issues and pull requests must be written in English, with exceptions only for explicitly localized user-facing content and proper names.
  - docs/architecture/catalog-closure-audit.md (blob c848a931b025f6f80c716d7e5f47650c727f23e2) contains extensive Portuguese headings and prose in its historical RP-001 audit chronology.
  - The later catalog-closure-audit-reconciliation.md and current-state-inventory.md are in English and preserve the audit's relevant findings/evidence.
- **Impact:** The repository's own historical audit record is inconsistent with the stated language policy and is harder to maintain alongside the current English documentation set.
- **Required follow-up:** Translate the historical audit chronology into English without deleting decisions, dates, source evidence or links. Preserve it as historical; do not treat it as a current capability matrix. If the owner wants a language exception instead, record it explicitly in the repository policy.

### DOC-030 — CI omits the adopted local Markdown-link validation workflow

- **Area:** Documentation validation / pull-request quality gates
- **Status:** Confirmed local implementation gap against the adopted Repo-Governance v1.5.0 baseline.
- **Normative requirement:** The adopted [Documentation Validation](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/DOCUMENTATION-VALIDATION.md) document specifies `.github/workflows/docs-validation.yml` on pull requests targeting `master` and pushes to `master`, invoking `scripts/validate_docs.py` using the Python standard library. The validator checks repository-local Markdown file/directory targets only; it deliberately does not crawl external URLs or claim to validate heading anchors, Markdown style or spelling.
- **Local evidence:**
  - The current `.github/workflows` directory contains only `cleanup-merged-branches.yml`, `dashboard-sse-soak.yml` and `validate-dev-scaffold.yml`; `docs-validation.yml` is absent.
  - The expected `scripts/validate_docs.py` path is absent from the repository.
  - `validate-dev-scaffold.yml` runs .NET build/test partitions and conditional Docker/runtime checks; it does not implement the adopted local Markdown-link validator.
  - A manual link-target pass fetched 39 Markdown files (the 29 `docs/architecture/*.md` files plus README, CONTRIBUTING, roadmap, development guide and six ADRs) and found no missing relative file targets. This manual result is not an automated CI gate and does not cover every Markdown file, heading anchors, external URLs or Markdown rendering.
- **Impact:** The project has adopted the shared documentation-validation baseline but has not implemented its prescribed local-link validation workflow. Documentation-only changes can therefore pass CI without the required automated repository-relative link check.
- **Required follow-up:** Implement the dependency-free `scripts/validate_docs.py` and `.github/workflows/docs-validation.yml` as specified by the adopted standard, triggering on PRs to `master` and pushes to `master`. Keep the scope to repository-local Markdown file/directory links; do not add external-link crawling, heading-anchor validation or Markdown linting unless a later project decision establishes that need. Preserve the docs-only Docker skip. Do not add the workflow during the current inventory pass.


### DEC-001 — Evidence target scope beyond current typed facts remains a product decision

- **Area:** Domain scope / provenance model
- **Status:** Open decision; not an implementation defect until scope is approved.
- **Evidence:** domain-closure-proposal.md §“Source / Evidence — domain closure status” records owner approval on 2026-12-12 for typed Evidence targets LineUp, LineUpMember, TitleCredit and SongCredit, plus assertion-aspect semantics. Current EvidenceTargetType implements LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod but omits the approved LineUp target (SourceEvidence.cs, blob 4e9129ce3b1b19a02e84ff6061fbc1632d47396a).
- **Distinction:** CatalogReference is general bibliography attached to Artist, Person, Title and Song; Evidence is provenance for a specific typed fact. Current general references do not satisfy the approved LineUp assertion evidence target.
- **Open scope:** Whether Evidence should additionally target direct Artist/Person/Title/Song identity or biographical assertions remains a product decision. Do not expand into those targets by inference; implement the already-approved LineUp target separately from this open scope.

### PROV-001 — Owner-approved Source/Evidence assertion and publication semantics are not implemented

- **Area:** Domain provenance / publication integrity / intelligent-ingestion promotion
- **Status:** Confirmed implementation gap against owner-approved domain decisions; no implementation authorization implied.
- **Decision evidence:** docs/architecture/domain-closure-proposal.md §“Source / Evidence — domain closure status” records owner approval on 2026-12-12 for:
  - Typed FK-backed Evidence targets: LineUp, LineUpMember, TitleCredit and SongCredit.
  - An assertion aspect identifying the exact fact: formation existence/name/start/end; membership and individual start/end/role; Title/Song credit participation/role/detail.
  - Retaining conflicting evidence and routing it to editorial review.
  - Manual CRUD publication as a warning with an internal unverified flag; agent-ingested facts require Evidence before approval.
- **Current implementation evidence:**
  - src/Rockpedia.Domain/Catalog/SourceEvidence.cs (blob 4e9129ce3b1b19a02e84ff6061fbc1632d47396a) defines current targets LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod. Evidence stores SourceId, one target FK, Note, Locator and lifecycle timestamps; it has no LineUp target, assertion aspect, supports/contradicts/qualifies/cannot-establish relation, conflict/review state, reviewer or review outcome.
  - src/Rockpedia.Infrastructure/Persistence/Configurations/SourceEvidenceConfigurations.cs (blob 2616c78963b0dfdf88eace8719002de6d30d834d) enforces exactly one of the five currently implemented target FKs, but that is not the owner-approved four-target set because LineUp is absent.
  - src/Rockpedia.Domain/Common/CatalogEntity.cs (blob 66feadaf6713c11d4bfdf41cb6a18a3e1bd6fc2a) contains Status, IsDeleted and publication timestamps, but no internal unverified flag. Current Publish handlers in Artist, Person, Title, Song and Release/Recording do not inspect Evidence or return an evidence warning.
  - src/Rockpedia.Application/Ingestion/IngestionHandlers.cs (blob da241292697357bc1edf20b422a99942d0dba34b) automatically creates typed Evidence for LineUpMember and Title/Song Credit promotions. ArtistDetails, Person, LineUp, Title and Song promotion branches do not create Evidence; the explicit Evidence proposal path accepts only a selected LineUpMember or Credit target. Proposal validation requires an HTTP(S) Source URL, but a proposal Source URL alone is not a persisted typed Evidence link to the promoted fact.
  - tests/Rockpedia.Application.Tests/Sources/SourceHandlerTests.cs (blob c4717fc7a46d8bea7f3903128dc71b1d772d0877) covers current Source/Evidence CRUD, visibility and restore behavior, not the missing assertion/review/publication semantics.
- **Impact:** The current system can publish a manually maintained fact without the approved warning/unverified indicator and can promote several agent-researched fact kinds without attaching the required typed Evidence or enforcing an Evidence prerequisite at publication. Conflicting sources cannot be represented as distinct relation/review states.
- **Required follow-up:** Keep the approved LineUp target and assertion-aspect semantics distinct from DEC-001's still-open additional identity/biographical target scope. After the audit, prepare a focused implementation proposal covering model/migration/API/UI, publication warnings and unverified state, conflict/review lifecycle, and per-kind ingestion evidence enforcement. Do not implement in this inventory pass.

### GEO-001 — Approved Person birth/death country codes and normalized place search are absent

- **Area:** Person biographical data / geographic reference data
- **Status:** Confirmed implementation gap against the owner-approved 2026-12-12 Person decision.
- **Decision evidence:** docs/architecture/domain-closure-proposal.md §3.1 explicitly approves optional birth_place_text/death_place_text, normalized search keys (case- and diacritic-insensitive), and optional birth_country_code/death_country_code as ISO 3166-1 alpha-2. It also explicitly states there is no Place entity in V1; free text plus country code is sufficient, with a place catalog extractable later.
- **Current implementation evidence:**
  - src/Rockpedia.Domain/Catalog/Person.cs (blob 958444fda33940551c8f54c1a659c5eb146f9064) exposes BirthPlace and DeathPlace only; no BirthCountryCode, DeathCountryCode or normalized search-key properties.
  - src/Rockpedia.Infrastructure/Persistence/Configurations/PersonCreditConfigurations.cs (blob 980df40f7662fc37a36de21157f144b0eb805fc4) maps birth_place/death_place only. Migration 20261213020000_DescriptiveFields.cs (blob ccff1a6165bc32cb761f11b04c2d9d3ac1fd32e2) adds those place-text columns but no country-code or normalized-search columns.
  - CatalogPersonEndpoints.cs (blob a479851a07b01129a48304b68cac6af73596c502), PersonUseCases.cs (blob 8fda9bcf56580de975fe8c07c82c26bb9606a25f) and PersonsEditor.razor (blob fac40f3916ac55ea60c49ffb3825a97b00331093) accept, return and edit only BirthPlace/DeathPlace text.
  - Artist already stores OriginCountryCode as ISO alpha-2 and free-text OriginCity; this is not a normalized geographic catalog.
- **Impact:** The Person model cannot record the separately approved birth/death country values or perform the approved normalized place matching; free-text place names alone are ambiguous across countries and historical spellings.
- **Required follow-up:** After the audit, prepare a focused slice for the already-approved Person country-code and normalized-search fields, with migration/API/UI/tests. Keep the broader Country/Region/City catalog question separate; the domain decision explicitly excludes a Place entity in V1.


### TEST-012 — Community ownership isolation is unit-tested but lacks persistence-boundary and authenticated endpoint coverage

- **Area:** Collection/rating privacy / authorization regression coverage
- **Status:** Confirmed test-evidence gap; no current data-leak defect is asserted.
- **Implementation evidence:**
  - `CommunityCommandHandlers` requires `ActorContext.LocalUserId` for rating and collection writes and routes collection reads/removals through the actor's local user ID (`src/Rockpedia.Application/Community/CommunityUseCases.cs`).
  - `CommunityStore` scopes rating lookups by `UserId + TitleId/SongId`, and collection lookup/list queries by `UserId` in the database query (`src/Rockpedia.Infrastructure/Catalog/CommunityStore.cs`).
  - `CommunityEndpoints` currently creates one fixed Development local identity (`https://development.rockpedia.local` / `development-user`) for user operations. In non-Development environments, the Program.cs guard returns 404 for community collection and other user-specific endpoints until real authentication is integrated.
- **Test evidence:**
  - `CommunityHandlerTests.Collection_SetListAndRemove_IsPrivateToOwner` verifies owner-vs-stranger behavior at Application level, but its `FakeCommunityStore` is an in-memory list implementation.
  - `CatalogEndpointTests.Community_DevelopmentUserRatesCollectsAndComments` exercises the HTTP path with one fixed Development identity, and `CommunityWrite_InProduction_FailsClosedWithNotFound` verifies the current production guard. The test factory explicitly replaces both EF contexts with EF InMemory; these tests do not validate PostgreSQL query behavior or distinct authenticated principals.
  - The complete `tests/Rockpedia.Infrastructure.Tests` tree contains no CommunityStore/PostgreSQL ownership-isolation test; `tests/Rockpedia.Browser.Tests` contains Dashboard SSE tests only, not authenticated multi-user collection/rating flows.
- **Impact:** The application contract and SQL predicates are owner-scoped, but there is no regression test proving that the real EF/PostgreSQL query boundary preserves isolation between two persisted users, nor a browser/API test proving identity resolution and authorization across distinct authenticated principals.
- **Required follow-up:** After Auth-Gateway/BFF implementation is authorized, add PostgreSQL tests with two local users covering list/get/update/delete isolation for collection and ratings, plus API/browser tests proving each authenticated principal maps to its own local user. Keep the existing Development-only and non-Development fail-closed behavior until then. Do not treat this evidence gap as proof of a current cross-user leak.

### TEST-013 — Search and public catalog navigation lack browser regression coverage

- **Area:** Browser acceptance / search, pagination and detail navigation
- **Status:** Confirmed browser-test coverage gap; server-side functional tests and UI components exist.
- **Evidence:**
  - The complete tests/Rockpedia.Browser.Tests directory contains only DashboardLiveUpdatesLifecycleTests.cs and DashboardSseBrowserTests.cs; neither covers GlobalSearch, public list pagination or catalog detail navigation.
  - tests/Rockpedia.Infrastructure.Tests/GlobalSearchReadStoreTests.cs (blob 954b7c52a01f1cd2735749d93b221fbf5c51348b) verifies alias matching, publication/merge visibility and deterministic per-group pagination at the read-store layer.
  - src/Rockpedia.Web/Pages/GlobalSearch.razor (blob fc0166d0c8e49e9c8c9800af7b164b49fa536512) renders independent paged result groups and canonical links; public Artists/Persons/Titles/Songs/Releases pages use CatalogPagination.
  - tests/Rockpedia.Api.Tests/CatalogEndpointTests.cs (blob 9b3fe9d5f0813fb59e39cc96edcde21aeb2f0871) has no GlobalSearch endpoint assertion; its paging examples exercise Artist API reads only.
- **Impact:** The 100% Phase 4 criterion explicitly requires browser-validated search/navigation. Read-store tests do not verify Blazor interaction, URL transitions, per-group page state, detail links or public list pagination in a real browser.
- **Required follow-up:** Add browser tests for global search across all four groups, alias results, independent group paging, visibility, canonical detail navigation and at least one public list pagination flow. Keep UI-003 Admin paging and PERF request-fan-out tests separate.

### ING-001 — Ingestion dispatch is volatile and has no restart recovery path

- **Area:** Intelligent ingestion / background execution reliability
- **Status:** Confirmed implementation limitation; durable/distributed execution remains incomplete.
- **Evidence:**
  - `CatalogIngestionEndpoints` persists a new run through `IngestionHandlers`, then enqueues its ID in `IIngestionRunQueue` after the database commit.
  - `IngestionRunQueue` is an in-process `Channel<Guid>` created with `Channel.CreateUnbounded<Guid>()`; the channel contents are not persisted.
  - `IngestionRunWorker.ExecuteAsync` only consumes IDs from that channel. Its startup path does not query persisted Pending/Running runs or re-enqueue them.
  - `IIngestionStore` exposes `FindRunAsync`, Add/list methods for one run's events/items and save operations, but no list-pending/running or claim/lease operation.
  - `IngestionRun` persists Pending and Running states. A process termination after the run is committed but before the worker completes can therefore leave a persisted Pending/Running run without any restart dispatch mechanism in the current host.
- **Test evidence:** `IngestionTests` covers start validation, execution, duplicate detection, promotion, idempotent promotion and cancellation using in-memory fakes. `IngestionDuplicateSearchPostgresTests` covers batched duplicate queries. No worker restart/recovery, durable dispatch, lease or multi-worker concurrency test was found.
- **Impact:** The current single-process robot-button slice works as a development foundation, but it does not guarantee that queued/running work resumes after API process restart or supports safe multi-instance worker execution.
- **Required follow-up:** Before treating ingestion as durable, design a persisted dispatch state/claim lease and startup recovery/retry policy, including idempotent execution and stale-running handling; add PostgreSQL restart/recovery and concurrency tests. Keep the current feature described as an initial single-process slice. Do not implement this during the inventory pass.

### SEC-002 — Forwarded headers are accepted from every peer despite the trust-nothing-by-default decision

- **Area:** API proxy trust / client-IP and scheme integrity
- **Status:** Confirmed configuration defect; deployment exploitability depends on whether untrusted clients can reach the API process directly or through a path that preserves attacker-controlled forwarding headers.
- **Evidence:**
  - `src/Rockpedia.Api/Program.cs` (blob `d1a0353dad1d3f9c53be41edbb363865df4cff96`) enables `X-Forwarded-For` and `X-Forwarded-Proto`, then explicitly clears both `KnownProxies` and `KnownNetworks`.
  - The adjacent comment says forwarded headers from untrusted peers are ignored. That statement is contradicted by ASP.NET Core's documented behavior: clearing both trusted-proxy lists disables proxy allow-list enforcement and permits forwarded headers from any source. See [Microsoft's ASP.NET Core 8.0.17/9.0.6 security change](https://learn.microsoft.com/aspnet/core/breaking-changes/8/forwarded-headers-unknown-proxies?view=aspnetcore-11.0) and [ASP.NET Core 11 proxy guidance](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer?preserve-view=true&view=aspnetcore-11.0).
  - `src/Rockpedia.Web/nginx.conf` forwards `X-Forwarded-For` and `X-Forwarded-Proto`; no API-side trusted proxy or CIDR configuration is present in the inspected Program.cs.
  - The owner-approved Q10 rule in `docs/architecture/domain-closure-proposal.md` (blob `17fae102e33a384dd383b65566d9b219a8b0091a`) is explicit: use the TCP peer address unless that peer belongs to the configured trusted-proxy CIDR list; that list is empty by default and untrusted forwarding headers are ignored for resolution.
- **Impact:** The implementation does not enforce the approved trust boundary. A peer that can reach the API can supply spoofed forwarded client-IP/proto values that ASP.NET Core will process. Whether this is externally exploitable in a deployed topology is not established by repository source and must not be assumed; the configuration is unsafe regardless because it accepts every peer rather than the approved allow-list.
- **Required follow-up:** Restore trust-nothing-by-default behavior; only add verified proxy addresses/CIDRs when the actual topology is known, and test that untrusted peers cannot change the effective client IP or scheme while a configured trusted proxy can. Do not invent proxy CIDRs or weaken the owner-approved rule. Keep this as an inventory finding; no runtime configuration was changed.

### SEC-003 — Access logging violates approved Q10 retention, anonymization and production privacy gates

- **Area:** Access-log privacy, data minimization and operational controls
- **Status:** Confirmed partial implementation and privacy-control gap; production privacy/legal sign-off is not evidenced.
- **Owner-approved baseline:** Q10 in `docs/architecture/domain-closure-proposal.md` (blob `17fae102e33a384dd383b65566d9b219a8b0091a`) requires raw identifiable rows to be retained for 90 days by default (Admin-configurable from 30–180 days), authentication/security events for 180 days, anonymized daily aggregates for five years, a daily retention/anonymization job, legal holds, rotating daily HMAC visitor keys, defined unique-visitor/page-view metrics, and privacy/legal review before production full-IP logging. The proxy CIDR values are the only Q10 subpoint deferred to the final topology.
- **Implementation evidence:**
  - `src/Rockpedia.Api/AccessLoggingMiddleware.cs` (blob `4bc3298170f6c4949a3cc2f50da2bb33bc37d17c`) records API request metadata, including the peer IP, raw `X-Forwarded-For`, User-Agent and Referer. It has no environment/configuration gate for full-IP logging.
  - `src/Rockpedia.Api/Program.cs` (blob `d1a0353dad1d3f9c53be41edbb363865df4cff96`) registers the middleware whenever `rockpedia-db` is configured, including non-Development environments.
  - `AccessLogEntry` and migration `20261213122900_AccessLog` (blobs `8ec665a47f54336e7d347d9fcc5443af8a593dac` and `2a8279806fdd02911a0bb3d904ca48d13334320b`) store raw forwarding header, IP, User-Agent and Referer, but have no retention/anonymization state, resolved-IP method, trusted-hop count, visitor key or aggregate storage.
  - `AccessLogEntryConfiguration.cs` (blob `ac7672c80b85b3f20d16b61b80ddd7b72c9ebe60`) explicitly leaves retention/anonymization jobs and restricted database privileges as final-phase hardening.
  - `AccessQueryHandlers.StatisticsAsync` in `src/Rockpedia.Application/Auditing/AuditAccessUseCases.cs` (blob `6d6d103ff962335ea271d1fc1492083ffe26241c`) computes request/error/duration totals, daily counts, top paths and status counts only. It does not implement the approved unique visitors, authenticated users, page views, sessions, bot exclusion, origin/context filters or reporting-timezone metrics.
  - The Admin UI masks IP/User-Agent by default and audit-logs explicit reveals; the access endpoints are Development-only. These are implemented safeguards, but they do not replace raw-data retention, anonymization or the production privacy gate.
  - The current test tree contains no focused access-log middleware, trusted-proxy, retention/anonymization or Q10 aggregate-metric test suite.
- **Impact:** With the catalog database configured, raw IP and forwarding-header data can be accumulated without the approved 90-day deletion/anonymization lifecycle, and the middleware is not gated on the required privacy/legal sign-off. This creates an indefinite identifiable access-history risk and leaves important approved statistics semantics unimplemented.
- **Required follow-up:** Before enabling production full-IP logging, record the required privacy/legal sign-off and implement the approved Q10 retention configuration, daily purge/anonymization and legal hold; enforce restricted DB privileges; implement trusted-proxy resolution and its metadata; and add PostgreSQL-backed retention, anonymization, metric and middleware tests. Until then, production logging must remain disabled or minimized as the owner-approved decision requires. Do not implement this during the current-state inventory pass.

### AUDIT-001 — Q9 audit integrity and retention controls are only partially operationalized

- **Area:** Change-audit integrity, retention and database-level immutability
- **Status:** Confirmed implementation gap against owner-approved Q9; the core transactional append and hash-chain mechanism is implemented.
- **Owner-approved baseline:** Q9 in `docs/architecture/domain-closure-proposal.md` (blob `17fae102e33a384dd383b65566d9b219a8b0091a`) requires successful catalog/Admin/account-lifecycle events to be retained for the life of the catalog; failed/rolled-back attempts to be retained for one year; monthly range partitioning; a daily chain-verification job and external checkpoint; application DB role restricted to INSERT/SELECT; and a separate privileged retention job that purges only expired whole monthly segments after writing a checkpoint manifest. Partitions older than 24 months may be archived to immutable object storage.
- **Implemented evidence:**
  - `CatalogUnitOfWork` (blob `7de6d7c7d59f25033104cae7fd22d161ab8a75cb`) writes the mutation and audit row in one PostgreSQL transaction and uses `pg_advisory_xact_lock` to serialize sequence allocation/hash chaining. This portion matches Q9.
  - `AuditEvent` (blob `8ec665a47f54336e7d347d9fcc5443af8a593dac`) stores the monotonic sequence, hash algorithm version, previous hash and SHA-256 row hash; Domain tests cover hash creation/validation.
  - `AccessQueryHandlers.VerifyIntegrityAsync` in `AuditAccessUseCases.cs` (blob `87c73f65d0bee516e1e9d942c83a3634e899951a`) can verify the complete chain when an Admin invokes the endpoint. This is an on-demand operation, not the approved daily verification job.
- **Missing operational evidence:**
  - `AuditEventConfiguration.cs` (blob `c5dcfb79028b6939a7506d9d7e9db0b0bdf3f5aa`) explicitly states that partitioning and restricted database privileges remain later hardening; the current table mapping does not define monthly partitions or grants/revokes.
  - The current `Program.cs` registers the dashboard listener, dashboard outbox maintenance and ingestion worker, but no daily audit-chain verifier, external checkpoint exporter, audit retention worker or archival service.
  - No external checkpoint/manifest storage path or database-role provisioning for the audit schema was found in the inspected migrations/AppHost configuration.
  - The complete test tree contains `AuditEventTests` and `AuditAccessHandlerTests`, but no PostgreSQL-backed audit-chain concurrency, checkpoint, partition, retention-purge or least-privilege test suite. Application handler tests use a fake store.
- **Impact:** The hash chain is present, but integrity verification is only manually triggered and there is no independent checkpoint outside PostgreSQL. A privileged database actor able to rewrite all audit rows could recompute the chain without an external checkpoint detecting the rewrite. The table also lacks the approved partition/retention lifecycle, and application-level append-only behavior is not backed by restricted database privileges.
- **Required follow-up:** Implement the approved daily verification and external checkpoint, monthly partitioning/archival, separate one-year failed/rolled-back retention job with checkpoint manifests, and database role restrictions; add PostgreSQL tests for concurrent chain append, tamper detection against external checkpoints, partition retention and privilege enforcement. Preserve the already-implemented transaction-scoped writer lock. Do not implement this during the current-state inventory pass.


### TEST-014 — PostgreSQL dashboard listener reconnection is not fault-injection tested

- **Area:** Dashboard SSE / PostgreSQL listener resilience
- **Status:** Confirmed test-coverage gap; the retry implementation exists, and no runtime defect is inferred.
- **Evidence:**
  - `DashboardPostgresListener.ExecuteAsync` catches connection/listener exceptions, marks health disconnected, retries after a delay starting at one second, and doubles the delay up to 30 seconds. A successful LISTEN resets the delay and emits a snapshot invalidation.
  - `DashboardPostgresListenerTests.CommittedChangesReachBothReplicasAndRollbackDoesNotPersist` verifies two listeners receive committed notifications and that a newly constructed listener invalidates its snapshot after missing notifications while stopped. The test calls `StopAsync` and creates a new listener; it does not sever an active PostgreSQL connection or observe the hosted listener's automatic retry loop.
  - `DashboardPostgresListenerHealthTests` calls the health-state methods directly. It does not exercise connection loss/recovery through the listener.
  - Repository search found PostgreSQL backend-termination tests in other Infrastructure suites, but no such fault injection targeting `DashboardPostgresListener`.
- **Impact:** The central reconnect/recovery behavior is relied upon by the per-replica SSE invalidation architecture but is not directly regression-tested against a transient live connection failure. Existing restart invalidation coverage must not be described as automatic reconnect coverage.
- **Required follow-up:** Add a deterministic PostgreSQL-backed fault-injection test that terminates or interrupts an active listener connection, verifies disconnected health and eventual automatic reconnect, then confirms a change committed during the outage is reflected after the reconnect invalidation. Prefer a controllable time/backoff seam or bounded eventual assertions to avoid timing-sensitive tests. Keep this as a test-coverage item; do not change runtime code during the inventory pass.

### TEST-015 — Full CatalogDbContext migration chain is not exercised by PostgreSQL validation

- **Area:** Persistence deployment / schema migration validation
- **Status:** Confirmed validation gap; no successful full-chain execution evidence was found in the inspected CI/test/runtime paths. A separate migration-discovery defect is recorded as MIG-001.
- **Evidence:**
  - `src/Rockpedia.Infrastructure/Persistence/Migrations` contains 19 migration source classes plus `CatalogDbContextModelSnapshot.cs`; source review found that one class, `AddTitleLineUpAssociation`, is not decorated for EF discovery (MIG-001).
  - `src/Rockpedia.Api/Program.cs` registers CatalogDbContext persistence but does not invoke `Migrate`, `MigrateAsync` or `EnsureCreated`; `src/Rockpedia.AppHost/Program.cs` provisions PostgreSQL and the API resource but no migration runner.
  - `docs/development/docker-aspire.md` explicitly says no database migration is automatically applied by AppHost and schema/migration execution is a separately controlled development task.
  - The Docker smoke in `.github/workflows/validate-dev-scaffold.yml` explicitly notes that its smoke database has no catalog migrations.
  - PostgreSQL integration suites such as `TitleSongPostgresTests`, `ReleaseTracklistBatchPostgresTests` and `EvidenceVisibilityBatchPostgresTests` create schemas with `EnsureCreatedAsync`, which builds from the current EF model rather than executing migration history.
  - `CatalogReferencePostgresTests` also uses `EnsureCreatedAsync`, drops the CatalogReference table and manually applies only `20261220120000_CatalogReferences`; its source comment says the historical full migration chain has unrelated legacy failures. This test therefore does not validate the complete chain or identify/reproduce those failures.
  - `CatalogDbContextTests.Model_has_no_pending_changes_against_snapshot` verifies model/snapshot parity, not that the migration sequence upgrades a real PostgreSQL database.
- **Impact:** Passing PostgreSQL-backed tests and model-snapshot parity do not establish that a fresh database can be created or an existing database upgraded through the ordered migration history. The manually controlled migration policy is documented, and the separate MIG-001 discovery defect further means the Title.LineUp schema step would be omitted from EF's discovered migration sequence.
- **Required follow-up:** Reproduce and isolate the reported historical migration-chain failures against a disposable PostgreSQL database; add a CI test that applies the complete discovered migration chain to an empty database and, where supported, upgrades a prior schema. Validate that the Title.LineUp migration is discovered before treating the sequence as complete. If the intended operator workflow remains a generated SQL script, validate that exact script against a disposable PostgreSQL instance. Do not change runtime migration policy or run migrations against a shared/production database during this inventory pass.

### TEST-016 — Community comment and catalog image constraints lack PostgreSQL violation tests

- **Area:** Persistence integrity / Community comments and catalog images
- **Status:** Confirmed PostgreSQL test-coverage gap; no current constraint failure or invalid persisted row is asserted.
- **Implementation evidence:**
  - `CommunityConfigurations.cs` declares `ck_comments_exactly_one_target`, requiring exactly one of TitleId, ArtistId or SongId; moderation state limited to visible/hidden; body length 1–4000; and RESTRICT FKs to the selected catalog target and author LocalUser.
  - `ImageConfigurations.cs` declares exactly one Title/Artist/Person owner; supported JPEG/PNG/WebP content types; size 1–10 MiB; positive optional dimensions; bounded credit note/caption; positive position; typed RESTRICT owner FKs; and partial unique indexes allowing one live primary image per owner.
- **Test evidence:**
  - `CommunityHandlerTests` exercises handlers through fake stores. `CatalogEndpointTests` exercises a Community HTTP flow, but its test factory replaces both EF contexts with EF InMemory; it does not execute PostgreSQL CHECK/FK/index enforcement.
  - `ImageHandlerTests` exercises upload, replace, gallery, reorder, promotion and delete using `FakeImageStore` and `FakeImageStorage`; it is not a PostgreSQL persistence test.
  - The complete Infrastructure test tree contains no Community- or CatalogImage-specific PostgreSQL negative-write suite. `CatalogDbContextTests` verifies selected EF metadata (including RESTRICT delete behavior and partial-index filters), not live database enforcement.
  - `CatalogReferencePostgresTests` exercises a separate CatalogReference target CHECK and is not coverage for Community comments or CatalogImage constraints.
- **Impact:** The EF model declares the intended constraints, but current tests do not demonstrate that PostgreSQL rejects comments with zero/multiple targets, invalid author/target FKs, invalid moderation states or invalid body lengths; nor images with zero/multiple owners, invalid owner FKs, unsupported content types, out-of-range size/dimensions/metadata/position or a second live primary image for the same owner.
- **Required follow-up:** Add PostgreSQL-backed negative-write tests for all listed Comment CHECK/FK constraints and CatalogImage owner/FK/content-type/size/dimension/credit/caption/position/one-live-primary constraints. Include Title, Artist and Person owners, and verify soft-deleting the current primary permits a replacement. Keep these tests distinct from TEST-015: model-generated schema tests can verify the constraints, while a full migration-chain test is separately required to establish deployed-schema upgrade behavior. Do not change runtime or migration code during this inventory pass.


### TEST-017 — LineUp, membership, credit, activity and genre constraints lack PostgreSQL violation tests

- **Area:** Catalog persistence integrity / LineUp, Person, membership, credits and Genre associations
- **Status:** Confirmed PostgreSQL test-evidence gap; no current invalid row or failed constraint is asserted.
- **Implementation evidence:**
  - `LineUpConfiguration.cs` declares differentiator length and partial-date shape/precision CHECKs, an Artist FK, the composite (Id, ArtistId) alternate key and live (ArtistId, Name, Differentiator) uniqueness. `PersonCreditConfigurations.cs` (blob `980df40f7662fc37a36de21157f144b0eb805fc4`) declares RESTRICT FKs and partial unique indexes for live LineUpMember (LineUpId, PersonId), LineUpMemberRole (LineUpMemberId, RoleId), TitleCredit/SongCredit (target, PersonId, RoleId, normalized detail), and PersonDefaultRole (PersonId, RoleId). It also constrains Role category/display order, RoleContext values and live (RoleId, Context) uniqueness; LineUpMember partial-date shape/precision; credit length/display order; PersonActivityPeriod partial-date shape/precision and ongoing/end-date; and PersonDefaultRole display order.
  - `GenreConfigurations.cs` (blob `7ffdb7c111c3d52a2da5317d1427a2ead29bc5f9`) declares the Genre parent FK, unique normalized canonical name/slug, and TitleGenre/SongGenre target FKs and live pair uniqueness.
- **Test evidence:**
  - `PersonCreditIntegrationTests.cs` (blob `b10293df7d5659c43e91ea2084dc0013c6830063`) uses EF Core InMemory while exercising membership, role, credit, alias and activity-period use cases.
  - `GenreIntegrationTests.cs` (blob `166d2f1e509bfc4a10df19be066aeab3e5fec89a`) also uses EF Core InMemory for hierarchy, tagging, alias and search behavior.
  - The PostgreSQL suites inspected for this family are narrower: `PersonSoloArtistPostgresTests.cs` tests the Person/SoloArtist one-to-one constraint; `RoleRestorePostgresTests.cs` tests Role/RoleAlias uniqueness and restore collision; `GenreRestorePostgresTests.cs` tests Genre/GenreAlias uniqueness and restore collision. They do not exercise the LineUp differentiator/date checks, LineUpMember date/unique constraints, membership-role pairs, credit length/order and uniqueness, Role category/RoleContext checks, PersonActivityPeriod date/ongoing checks, PersonDefaultRole constraints or TitleGenre/SongGenre assignment constraints listed above.
  - `CatalogDbContextTests` checks selected EF model metadata and seed contents, not PostgreSQL enforcement of these relationship constraints.
- **Impact:** The intended relational constraints are declared, but the current test suite does not prove PostgreSQL rejects invalid LineUp/LineUpMember dates or differentiator collisions, duplicate live membership/role/credit/default-role/genre-assignment pairs, invalid relationship FKs, invalid role/context values, non-positive credit/default-role ordering, or an ongoing activity period with a non-null end date. This is an evidence gap, not proof of a schema defect.
- **Required follow-up:** Add focused PostgreSQL tests for LineUp differentiator/date checks, LineUpMember membership/date constraints, member-role pairs, Title/Song credit checks and uniqueness, Role/RoleContext checks, Person activity/default-role checks and Title/Song Genre constraints. Cover duplicate pairs, invalid FKs, allowed-value/positive-order constraints and the partial-date/ongoing CHECKs; keep lifecycle restore-conflict tests (TEST-005/008/009) distinct. Do not change runtime or migration code during this inventory pass.

### TEST-018 — Artist and Person descriptive-field CHECK constraints lack PostgreSQL violation tests

- **Area:** Catalog persistence integrity / Artist and Person descriptive fields
- **Status:** Confirmed PostgreSQL test-evidence gap; no current invalid row or failed constraint is asserted.
- **Implementation evidence:**
  - `ArtistConfiguration.cs` declares `ck_artists_origin_country_code`, `ck_artists_formed_date` and `ck_artists_ended_date` CHECK constraints.
  - `PersonCreditConfigurations.cs` declares `ck_persons_birth_date`, `ck_persons_death_date` and `ck_persons_birth_name_length` CHECK constraints.
  - Migration `20261213020000_DescriptiveFields.cs` creates these checks; the current `CatalogDbContextModelSnapshot.cs` records them.
- **Test evidence:**
  - `DescriptiveFieldTests.cs` verifies domain normalization, rejection of an invalid Artist country code and chronology warnings; `ArtistHandlerTests` and `CatalogEndpointTests` exercise valid/application paths.
  - `CatalogDbContextTests.cs` configures the Npgsql provider but only inspects EF model metadata; it does not connect to PostgreSQL or attempt invalid writes.
  - `PersonSoloArtistPostgresTests.cs` exercises the Person/solo-Artist one-to-one constraint, not the descriptive-field CHECK constraints. No test search result or test source exercised the named descriptive checks against PostgreSQL.
- **Impact:** The checks are declared in configuration and migration source, but PostgreSQL enforcement is not independently demonstrated for invalid ISO alpha-2 codes, malformed/precision-mismatched partial dates or invalid birth-name length. This is a test-evidence gap, not proof that the schema is defective.
- **Required follow-up:** Add focused PostgreSQL-backed negative-write tests for the Artist country-code and formed/ended date checks, and Person birth/death date/precision and birth-name-length checks. Include valid/null boundary cases and invalid combinations; keep this separate from relationship constraint coverage (TEST-017) and full migration-chain execution (TEST-015). Do not change runtime or migration code during this inventory pass.

### TEST-019 — AgentDefinition and ingestion persistence constraints lack PostgreSQL violation tests

- **Area:** Catalog persistence integrity / agent definitions, immutable versions and ingestion runs/events/proposals
- **Status:** Confirmed PostgreSQL test-evidence gap; no current invalid row or failed constraint is asserted.
- **Implementation evidence:**
  - `AgentDefinitionConfigurations.cs` declares target/key/name/current-version checks, unique definition key, version-number and Markdown/content-hash checks, a RESTRICT parent FK and unique (definition, version).
  - `IngestionConfigurations.cs` declares run status/target/agent-version checks; event positive-sequence check, Run FK and unique (RunId, Sequence); and proposal kind/status checks, Run FK and unique (RunId, ClientRef).
  - Migrations `20261213130801_AgentDefinitions` and `20261213144100_IngestionRuns` and the model snapshot carry these declarations.
- **Test evidence:**
  - `AgentDefinitionHandlerTests.cs` and `IngestionTests.cs` use fake stores for handler behavior and versioning/promotion flows.
  - `IngestionDuplicateSearchPostgresTests.cs` uses PostgreSQL and `EnsureCreatedAsync` for batched duplicate-search behavior; it does not attempt invalid AgentDefinition/version/run/event/proposal writes.
  - `CatalogDbContextTests.cs` inspects EF model metadata without proving PostgreSQL constraint enforcement.
- **Impact:** The intended relational checks, unique indexes and FKs are declared, but no inspected PostgreSQL test demonstrates rejection of invalid target/status/kind values, duplicate definition keys or version numbers, invalid version content/hash, duplicate event sequences or proposal client references, or invalid Run FKs. This is an evidence gap, not proof of a schema defect.
- **Required follow-up:** Add focused PostgreSQL-backed negative-write tests for the AgentDefinition key/target/current-version constraints, AgentDefinitionVersion parent/version/content/hash constraints, IngestionRun status/target/version constraints, IngestionRunEvent sequence/FK/uniqueness, and IngestionProposalItem kind/status/FK/clientRef uniqueness. Keep the in-process queue restart/recovery gap (ING-001) and full migration-chain gap (TEST-015) separate. Do not change runtime or migration code during this inventory pass.

### TEST-020 — AuditEvent and AccessLog constraints lack PostgreSQL violation tests

- **Area:** Audit/access-log persistence integrity (Q9/Q10)
- **Status:** Confirmed PostgreSQL test-evidence gap; no current invalid row or failed constraint is asserted.
- **Implementation evidence:**
  - `AuditEventConfiguration.cs` declares positive sequence, allowed actor type/outcome, 64-character previous/row hash and failure-reason CHECK constraints, plus unique sequence and history/actor/correlation/time indexes.
  - `AccessLogEntryConfiguration.cs` declares HTTP status range (100–599) and non-negative duration CHECK constraints, with time/path/status indexes.
  - Migration `20261213122900_AccessLog.cs` and the current model snapshot carry these declarations.
- **Test evidence:**
  - `AuditEventTests.cs` validates domain sequence/hash creation; `AuditAccessHandlerTests.cs` uses a fake store for Admin access, masking, export logging and chain-verifier behavior.
  - PostgreSQL-backed Infrastructure integration paths persist valid audit rows and verify sequence/hash chaining, and `CatalogReferencePostgresTests` checks a valid audit record. They do not attempt invalid AuditEvent CHECK/unique writes.
  - No PostgreSQL-backed AccessLog append/query or invalid status/duration write test was found; AccessLog handler tests use the fake store. `CatalogDbContextTests` inspects model metadata only.
- **Impact:** The database declarations exist, but PostgreSQL enforcement is not independently demonstrated for invalid actor/outcome, non-positive/duplicate sequence, malformed hash lengths, invalid failure-reason combinations, or out-of-range status/negative duration. This is an evidence gap, not proof that the schema is defective.
- **Required follow-up:** Add PostgreSQL-backed negative-write tests for each AuditEvent CHECK and sequence uniqueness, plus AccessLog status/duration checks and append/query behavior. Keep application hash-chain verification, external daily checkpoint/retention/privilege controls (AUDIT-001), and access-log privacy lifecycle (SEC-003) as distinct acceptance outcomes. Do not change runtime or migration code during this inventory pass.

### TEST-022 — Selected catalog association and Person activity routes lack HTTP-level regression tests

- **Area:** API composition / TitleSong, Genre assignment, Song credits and Person activity/default-role endpoints
- **Status:** Confirmed API test-evidence gap; no current route failure or missing implementation is asserted.
- **Implementation evidence:**
  - CatalogTitleEndpoints.cs maps TitleSong list/add, position update, restore and delete operations through TitleSong query/command handlers.
  - CatalogGenreEndpoints.cs maps TitleGenre and SongGenre list/add/restore/delete operations through Genre query/command handlers.
  - CatalogCreditEndpoints.cs maps SongCredit list/add/update/restore/delete operations through Credit query/command handlers.
  - CatalogPersonEndpoints.cs maps Person activity-period list/add/update/restore/delete and default-role list/add/remove operations through PersonActivity query/command handlers.
- **Test evidence:**
  - The 31 scenarios in CatalogEndpointTests.cs exercise Title, Song, Genre, Person and some Credit behavior, but no request-level route invocation was found for the TitleSong collection/position/restore routes, TitleGenre/SongGenre assignment routes, SongCredit routes, or Person activity-period/default-role routes.
  - TitleSongPostgresTests.cs exercises persistence-level TitleSong behavior; it does not exercise HTTP route binding or API authorization/serialization.
  - GenreIntegrationTests.cs and PersonCreditIntegrationTests.cs use EF InMemory for their Application/Infrastructure workflows. Existing narrower PostgreSQL tests for Genre/Role aliases or Person/SoloArtist do not establish API coverage for these association routes.
  - The existing TEST-001/008/009 findings already track focused update/restore test gaps for Person activity periods and relationship records; this finding is specifically the missing HTTP-level boundary coverage.
- **Impact:** The handlers and routes exist, but their request DTO binding, response codes, Development/production guards, public/Admin visibility and serialization can regress without endpoint tests. This is a test-evidence gap, not proof that the underlying features are absent.
- **Required follow-up:** Add API tests for TitleSong add/list/position/delete/restore; TitleGenre/SongGenre assignment and restore; SongCredit list/create/update/delete/restore; and Person activity-period/default-role list/create/update/delete/restore. Cover valid and invalid requests, public/Admin visibility where applicable, and non-Development fail-closed behavior. Keep PostgreSQL relational enforcement tests separate. Do not change runtime code during this inventory pass.

### TEST-023 — GlobalSearch and successful ingestion workflow lack HTTP-level regression tests

- **Area:** API composition / catalog search and agent-driven ingestion
- **Status:** Confirmed API test-evidence gap; no current endpoint failure or missing implementation is asserted.
- **Implementation evidence:**
  - CatalogSearchEndpoints.cs maps GET /api/catalog/search to SearchCatalogQuery through GlobalSearchQueryHandlers and IGlobalSearchReadStore.
  - CatalogIngestionEndpoints.cs maps POST /api/catalog/ingestion/runs, GET run detail, POST promote and POST cancel through IngestionHandlers; a successful start enqueues the persisted run for IngestionRunWorker.
- **Test evidence:**
  - No request-level route invocation for /api/catalog/search was found in CatalogEndpointTests or the other API test files. GlobalSearchReadStoreTests exercises the read-store behavior below the HTTP boundary.
  - The only ingestion API scenarios in CatalogEndpointTests are the Development 503 response when LLM configuration is absent and the Production fail-closed response. No API scenario configures a fake LLM/fetcher and exercises successful run creation, polling, promotion or cancellation.
  - IngestionTests exercises Application handlers/execution with test doubles; IngestionDuplicateSearchPostgresTests covers PostgreSQL batch duplicate search. Neither validates the complete HTTP route contract or successful API-to-worker flow.
- **Impact:** Query binding, paging/type filters, HTTP error/serialization behavior for GlobalSearch and the start/poll/promote/cancel contract for ingestion can regress without endpoint-level coverage. This is separate from TEST-013 browser acceptance, ING-001 volatile queue/recovery, and TEST-019 relational constraint evidence.
- **Required follow-up:** Add API tests for GlobalSearch query/type/page/pageSize binding, empty/invalid input and public/Admin visibility; add a deterministic ingestion API test host with fake LLM/web-fetcher services to cover successful start/202 response, persisted run polling, selected-item promotion, cancel/reject behavior and fail-closed configuration/environment cases. Keep PostgreSQL persistence and worker durability tests separate. Do not change runtime code during this inventory pass.


### TEST-024 — Line-up and credit mutation lifecycles lack focused integration coverage

- **Area:** Application/Infrastructure integration tests / LineUp membership and catalog credits
- **Status:** Confirmed focused test-coverage gap; the underlying handlers and API routes exist.
- **Implementation evidence:**
  - `LineUpCommandHandlers` exposes create, rename, set-dates, set-differentiator, publish, archive, republish, soft-delete and restore commands.
  - `CreditCommandHandlers` exposes add/update/soft-delete/restore operations for TitleCredit and SongCredit, plus add/update-dates/soft-delete/restore for LineUpMember and add/remove role operations.
  - `CatalogLineUpEndpoints.cs` and `CatalogCreditEndpoints.cs` map these operations to the corresponding handlers; writes are guarded to Development and use the development Admin actor.
- **Existing test evidence:**
  - `tests/Rockpedia.Infrastructure.Tests/PersonCreditIntegrationTests.cs` contains one broad `FullPersonCreditFlow_PublishesAndListsWithVisibility` scenario. It creates and publishes a LineUp, adds a member, checks duplicate-member conflict, adds a valid role and rejects an invalid role, and creates/lists TitleCredit and SongCredit while checking duplicate and invalid credit outcomes.
  - That scenario does not exercise LineUp rename/date/differentiator/archive/republish/delete/restore; LineUpMember date update/delete/restore; member-role removal; or TitleCredit/SongCredit update/delete/restore. Its `CreateContext()` explicitly uses EF Core `UseInMemoryDatabase`, so despite the test class name it does not provide PostgreSQL relational-constraint or transaction evidence.
  - Repository search for the corresponding command types found only the Application implementation and API endpoint files, not focused test invocations. The API test suite also has no LineUp/member/credit HTTP route invocation (TEST-021/022).
- **Impact:** Core lifecycle operations can regress in domain/application-to-persistence behavior without a focused regression test. The existing end-to-end integration scenario proves a useful create/visibility subset, but should not be interpreted as coverage of the full command surface.
- **Required follow-up:** Add focused integration tests grouped by LineUp lifecycle, membership lifecycle/roles, and TitleCredit/SongCredit lifecycle. Cover successful update/delete/restore, invalid chronology/role combinations, duplicate/idempotent behavior, public visibility and audit events. Add HTTP-level route tests separately under TEST-021/022. Do not alter runtime code during this inventory pass.
### TEST-025 — Title and Song core operations lack focused Application and HTTP regression coverage

- **Area:** Application lifecycle and API boundary / Title and Song catalog operations
- **Status:** Confirmed test-evidence gap; the handlers and routes exist, and no current route failure is asserted.
- **Implementation evidence:**
  - `TitleCommandHandlers` exposes create, rename, descriptive-field update, TitleType change, LineUp assignment, publish, archive, republish, soft-delete and restore. `SongCommandHandlers` exposes create, rename, descriptive-field update, publish, archive, republish, soft-delete and restore.
  - `CatalogTitleEndpoints.cs` and `CatalogSongEndpoints.cs` map search/detail and these mutation operations. All write routes use the Development-only write guard and construct the Development Admin actor.
- **Application test evidence:**
  - `CatalogReplicationIntegrationTests` uses EF Core InMemory and covers Title/Song create/publish, TitleSong visibility and Title.LineUp same-Artist assignment/clear behavior.
  - `ReleaseRecordingIntegrationTests` and `GenreIntegrationTests` also use EF InMemory; Title/Song creation and publication are setup steps for other workflows.
  - No focused test invocation was found for Title rename/details/TitleType change, Song rename/details, or Title/Song archive/republish/soft-delete operations and their failure/audit cases. The Title.LineUp path has only the InMemory scenario; Title/Song restore remains separately tracked by TEST-006.
- **HTTP test evidence:**
  - `CatalogEndpointTests.cs` creates and publishes Title/Song records within Release, Community and Source/Credit scenarios. It does not directly invoke Title/Song search/detail, rename/details, TitleType/LineUp mutation, archive, republish or soft-delete routes.
  - TitleSong and relationship route coverage is separately tracked by TEST-022; restore endpoint coverage is separately tracked by TEST-006.
- **Impact:** Domain/application lifecycle behavior and HTTP request binding, response mapping, visibility and Development/production guards for the remaining Title/Song operations can regress without focused tests. Existing create/publish setup scenarios do not prove the full operation contract. This is a coverage gap, not proof of defective or missing implementation.
- **Required follow-up:** After inventory completion, add focused Application tests for the uncovered Title/Song mutations, including validation, authorization, state transitions and audit snapshots; add API tests for search/detail and each mutation route, including invalid input and non-Development fail-closed behavior. Keep PostgreSQL enforcement/migration tests separate. Do not change runtime code during this inventory pass.

### TEST-026 — Release and Recording API operation coverage is limited to one happy-path flow

- **Area:** HTTP integration test coverage / Release and Recording API surface
- **Status:** Confirmed route-level test-evidence gap; the routes and handlers exist, and no current route failure is asserted.
- **Implementation evidence:** `CatalogReleaseRecordingEndpoints.cs` maps read and mutation routes for Recordings, RecordingArtists, RecordingVersions, RecordingCredits, ReleaseFormats, Releases, ReleaseTitles, ReleaseMedia, Tracks and TrackArtists. The mutation routes inspected use the Development-only `WritesAllowed` guard.
- **Current HTTP test evidence:**
  - `CatalogEndpointTests.ReleaseRecordingEndpoints_DevelopmentWriteThenPublicRead` exercises one integrated path: ReleaseFormat listing; Recording creation, blocked publication without an Artist, Artist addition, publication and version listing; Release creation, Medium creation, Track creation, Release publication and Track listing.
  - `CatalogEndpointTests.ReleaseWrite_InProduction_FailsClosedWithNotFound` verifies Release creation is hidden in Production and public ReleaseFormat listing remains available.
  - These tests do not directly invoke Recording detail/descriptive update/archive/republish/delete/restore, RecordingArtist removal, RecordingVersion create/update/set-default/delete/restore, RecordingCredit create/update/delete/restore, Song-to-Recording listing, Release search/detail/update/archive/republish/delete/restore, ReleaseTitle list/add/remove, ReleaseMedium list/update/delete/restore, Track update/delete/restore or TrackArtist add/remove routes. Nor do they exercise the Production fail-closed behavior across the remaining write-route families.
- **Impact:** The API route binding, validation, serialization, status/error mapping, visibility and Development/Production write guard behavior for these operations can regress without focused HTTP regression tests. The existing integrated flow establishes only its exercised success/failure path; it does not establish the whole module's contract.
- **Required follow-up:** Add focused API tests grouped by Recording, ReleaseFormat, Release/Title association, ReleaseMedium/Track and TrackArtist lifecycle. Cover representative valid and invalid payloads, not-found/duplicate/parent-consistency failures, public/Admin visibility, and Production fail-closed behavior for every mutation family. Keep Application lifecycle tests (TEST-006/007), PostgreSQL relational enforcement (TEST-004), full migration-chain execution (TEST-015) and query-count tests (PERF-003/006/007) as separate acceptance gates. Do not change runtime or test code during this inventory pass.

### TEST-027 — Community rating, collection and ranking-tier constraints lack PostgreSQL violation tests

- **Area:** Community persistence integrity / LocalUser, ratings, collection and ranking settings
- **Status:** Confirmed PostgreSQL test-evidence gap; Domain and fake-store/Application validation exist, but no dedicated PostgreSQL constraint-violation suite was found.
- **Implementation evidence:**
  - `CommunityConfigurations.cs` declares the LocalUser issuer/subject both-or-neither CHECK and partial unique live identity index; TitleRating and SongRating integer score 1–5 CHECKs, required User/Title-or-Song FKs and partial unique live (UserId, targetId) indexes; and CollectionItem allowed status CHECK, required User/Title FKs and partial unique live (UserId, TitleId) index.
  - `RankingThresholdTierConfiguration.cs` declares tier order 1–5, minimum registered users and global votes >= 0, minimum item votes 1–10 and unique tier order.
  - Migrations `20261213010000_RatingCollectionComments.cs`, `20261216120000_SongRatingsAndFivePointScale.cs` and `20261216150000_RankingThresholdTiers.cs` declare the corresponding schema operations. The title-rating scale migration/rollback transformation remains MIG-002.
- **Test evidence:**
  - Domain `CommunityTests` validates whole-number rating ranges, CollectionItem status parsing and LocalUser issuer/subject pairing.
  - `CommunityHandlerTests` uses a fake store for rating and collection behavior/owner isolation; `RankingSettingsHandlerTests` uses fake stores for threshold validation, save/audit and preview.
  - `CatalogEndpointTests.Community_DevelopmentUserRatesCollectsAndComments` exercises one fixed Development identity with EF InMemory; it does not prove PostgreSQL constraints or distinct persisted-user isolation.
  - No focused PostgreSQL suite was found that attempts invalid LocalUser identity pairs, duplicate live identities/ratings/collection entries, invalid score/status values, invalid rating/collection FKs, out-of-range ranking thresholds or duplicate tier order.
- **Impact:** Domain/Application validation and EF metadata do not prove that PostgreSQL enforces identity-pair, score, status, FK, uniqueness and ranking-tier invariants against direct or concurrent writes.
- **Required follow-up:** Add Npgsql negative-write tests for LocalUser identity-pair/unique constraints; TitleRating/SongRating score/FK/live uniqueness; CollectionItem status/FK/live uniqueness; and RankingThresholdTier range/order/unique constraints. Add concurrent duplicate-writer coverage where uniqueness is part of the race-sensitive contract. Keep distinct-user authenticated isolation (TEST-012) and the current Development-only identity boundary (AUTH-001) separate. Do not change runtime or migration code during this inventory pass.

### MIG-001 — Title.LineUp migration is not discoverable by EF Core

- **Area:** PostgreSQL schema migration / Title-LineUp relationship integrity
- **Status:** Confirmed migration metadata defect in current master.
- **Evidence:**
  - `src/Rockpedia.Infrastructure/Persistence/Migrations/20261216090000_AddTitleLineUpAssociation.cs` (blob `e3cbecc796c6f8d9dab7abd521484303eab099cf`) declares `AddTitleLineUpAssociation : Migration`, but the class has no `[DbContext(typeof(CatalogDbContext))]` or `[Migration("20261216090000_AddTitleLineUpAssociation")]` attributes.
  - The migration directory contains no `20261216090000_AddTitleLineUpAssociation.Designer.cs`; repository search found no second declaration of the migration ID or its `MigrationAttribute`.
  - Other manually-authored migrations without a generated Designer file (`SongRatingsAndFivePointScale`, `RankingThresholdTiers` and `DashboardChangeOutbox`) carry both attributes inline. The standard generated migrations carry them in their corresponding Designer files.
  - The migration's Up operation adds `titles.line_up_id`, the LineUp (Id, ArtistId) alternate key, index and composite FK. The initial `InitialCatalogCore` migration (blob `aaa0ccb723a85cf76343664ba58eea279122c6c6`) creates `titles` without `line_up_id`, while `TitleConfiguration` (blob `edd1f11d9404b0043c339b1d941270afc9f7fb52`) and the current `CatalogDbContextModelSnapshot` (blob `dd0a9705560501170150863827bd79e4aca1c2ca`) include it and the composite relationship.
- **Impact:** EF Core's migration assembly discovers migrations through their migration metadata. With no discoverable metadata or Designer declaration, this source class is not included in the discovered migration sequence; a database upgraded through EF migrations will not receive the Title.LineUp column and same-Artist FK from this migration. This is a schema/runtime mismatch, not merely missing test coverage.
- **Required follow-up:** Add the correct CatalogDbContext and migration-ID metadata to the migration class (or restore its Designer file), then verify the migration assembly enumerates it and that a disposable PostgreSQL database upgraded through the ordered chain contains `line_up_id`, the alternate key and composite FK. Do not modify migration source or execute schema changes during this inventory-only pass.

### MIG-002 — Song-rating scale migration cannot restore original half-point values on rollback

- **Area:** PostgreSQL data migration / rollback semantics
- **Status:** Confirmed intentionally lossy rollback, explicitly documented in migration source; operational acceptance/backup policy not verified.
- **Evidence:**
  - `20261216120000_SongRatingsAndFivePointScale.Up` converts legacy `title_ratings.score` values from the 0–10 half-point scale to whole 1–5 values using `LEAST(5, GREATEST(1, ROUND(score / 2.0)))`.
  - Its `Down` method explicitly comments that reversing the conversion cannot restore original half-point values. It restores the old numeric type and old 0–10 half-point CHECK constraint but retains the normalized whole 1–5 values; it does not multiply them back or recover the prior score.
  - Repository search found no test that applies this migration with representative existing rating data and verifies the documented Up/Down semantics.
- **Impact:** A rollback restores schema compatibility but not the pre-migration rating data. Operators must not interpret the presence of a `Down` method as a lossless rollback or expect historical score values to be reconstructed.
- **Required follow-up:** Confirm and document the accepted data-loss/rollback policy, require a verified pre-migration backup or forward-fix plan before deployment, and add PostgreSQL migration tests with representative whole and half-point legacy scores that assert the approved Up and Down outcomes. Do not change the migration during this inventory pass.


### DOC-032 — Canonical project history and decision index are missing

- **Area:** Documentation structure / adopted governance conformance
- **Status:** Confirmed documentation-structure gap against the adopted Repo-Governance v1.5.0 baseline.
- **Evidence:**
  - The adopted [Shared Project Documentation Standard](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/PROJECT-DOCUMENTATION-STANDARD.md) §2 defines `docs/project-history.md` as the canonical record for significant completed events and `docs/decisions/README.md` as the decision index.
  - The current `master` `docs/` directory contains `architecture/`, `decisions/`, `development/`, `governance/`, `ingestion/` and `project-roadmap.md`, but no `project-history.md`.
  - `docs/decisions/` contains ADR-001 through ADR-006 but no `README.md` index. The README links to the decision directory and to `docs/architecture/domain-closure-proposal.md`, but there is no canonical index that identifies the current status and supersession relationships of all decision records.
  - The root-level `STATUS.md`, `IMPLEMENTATION_SUMMARY.md`, quick-start snapshots and `PROJECT_MEMORY.md` are not substitutes: the README explicitly marks several as superseded historical snapshots, while the shared standard assigns working memory a separate handoff role.
  - The README and roadmap contain chronological PR/activity narratives, but neither is designated or maintained as the canonical project-history record.
  - Open PRs #148 and #150 both add `docs/project-history.md` with 420 lines; their proposed file content is shared, but both PRs remain unmerged and are based on an older master ancestor. Neither PR adds `docs/decisions/README.md`. The same history file must not be independently recreated in PR #152 or another branch.
- **Impact:** Significant completed events and decision status are dispersed across documents with different purposes. Readers lack the canonical navigation point for decisions and cannot reliably distinguish current decision status from historical activity without reconstructing it from multiple files. The duplicate open history proposals also create a reconciliation dependency before integration.
- **Required follow-up:** Reconcile the byte-identical `docs/project-history.md` proposals in PRs #148 and #150 against current master and the audit evidence; preserve one canonical history artifact rather than creating a third copy. Add the missing `docs/decisions/README.md` index in the owning documentation change, covering the six ADRs and the domain decision register with current/superseded status. Do this after the current inventory is complete and preserve source evidence; do not turn the README or roadmap back into chronological logs.

### DOC-033 — Audit progress methodology incorrectly treats the adopted formula as undecided

- **Area:** Roadmap progress calculation / audit methodology
- **Status:** Confirmed audit-register inconsistency; corrected in this inventory update.
- **Evidence:**
  - Rockpedia's `docs/governance/SHARED-GOVERNANCE.md` adopts Repo-Governance v1.5.0 at exact commit `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
  - The adopted [Shared Project Documentation Standard](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/PROJECT-DOCUMENTATION-STANDARD.md) §§4.2 and 6 require equal-weight active criteria, Completed = 1, Partial = 0.5, Pending = 0, and exclusion of parked/deferred/cancelled/exploratory work. It also defines phase progress and direct overall aggregation across all active criteria, one-decimal rounding and numerator/denominator disclosure.
  - The adopted [Roadmap Maintenance Process](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/ROADMAP-MAINTENANCE.md) §7 repeats the same mandatory calculation.
  - Earlier text in this inventory §5.7 and its change log incorrectly described the formula, status credits, equal weighting, aggregation and deferred-work exclusion as awaiting owner approval. Those statements conflicted with the exact adopted normative baseline.
- **Impact:** The audit could incorrectly defer or apply a project-specific formula where the shared adopted standard already governs. It also obscured the real blocker: the active criteria, status/evidence mapping and complete denominator are not yet reproducible.
- **Correction:** The formula is normative and does not require another owner decision. Remaining work is to decompose the roadmap into atomic non-overlapping criteria, reconcile each criterion's status and exact evidence, identify the active denominator, and calculate phase/global progress using the adopted formula. No percentage is calculated by this correction.
- **Required follow-up:** Apply this formula consistently when the roadmap-to-codebase reconciliation is complete; update README and tracking issue together, with exact numerator/denominator and evidence. Do not average phase percentages or silently alter the active scope.

### DOC-034 — Active instructions and integration documentation use the incorrect Rockpedia product casing

- **Area:** Repository-wide contributor/agent instructions, architecture documentation and canonical naming
- **Status:** Confirmed active-documentation inconsistency on `master`.
- **Evidence:**
  - Current root `AGENTS.md` identifies the project correctly in its title, but repeatedly uses `RockPedia` in the cross-repository memory rules (lines 7, 9 and 10), the MudBlazor/architecture instructions (lines 51 and 60), and the ecosystem scope statement (line 130).
  - Current `docs/architecture/auth-gateway-integration-contract.md` also uses `RockPedia` in its status, scope and browser-integration sections.
  - Current `docs/development/github-codespaces.md` repeatedly uses `RockPedia` and documents `/workspaces/RockPedia` as the primary folder, although the canonical repository slug is `Rockpedia`; verify/correct the case-sensitive workspace path rather than assuming the mixed-case path exists. PR #150 modifies this guide but retains the incorrect product/path casing.
  - The owner-established canonical product/repository spelling is `Rockpedia`; the incorrect capitalization is not a separate product or repository.
  - The proposed `AGENTS.md` content in PRs #148 and #150 has the same incorrect spellings (the files have identical blob SHAs), so integrating either proposal unchanged would preserve this inconsistency.
- **Impact:** Active instructions and architecture documentation create avoidable naming drift in future documentation, code comments and cross-repository references, and undermine consistent project identity.
- **Required follow-up:** Normalize active Rockpedia-owned references to `Rockpedia` in the single consolidated documentation proposal. Preserve literal historical repository/file names only where they are exact identifiers. Recheck active instructions and architecture documents for product-name casing without mechanically rewriting historical provenance or proper repository names.

### DOC-035 — Rockpedia's Auth-Gateway contract links to a deleted source branch

- **Area:** Cross-repository architecture reference / documentation navigation
- **Status:** Confirmed stale external branch reference; only Rockpedia-owned documentation requires correction.
- **Evidence:**
  - `docs/architecture/auth-gateway-integration-contract.md` links to Auth-Gateway's `foundation/identity-architecture` branch for `docs/architecture/oidc-authentication-authorization-lifecycle.md`.
  - A read-only lookup of that exact path on Auth-Gateway ref `foundation/identity-architecture` returned no commit for the ref.
  - The same document exists on Auth-Gateway `master` at blob `3fe34e6446eeeec0349f7d3073f70e659805e3b3`.
  - Auth-Gateway's current `PROJECT_MEMORY.md` identifies `master` as its canonical implementation branch at the time of this check; no Auth-Gateway files or branches were changed.
- **Impact:** Readers following the Rockpedia integration contract reach a nonexistent branch reference and may miss the current Auth-Gateway protocol/decision status.
- **Required follow-up:** Update the Rockpedia-owned link to the current Auth-Gateway `master` document (or a stable commit permalink after the target content is reviewed). Do not edit Auth-Gateway from this Rockpedia workstream; recheck the target ref before finalizing the link.

### DOC-036 — PR #148's memory-delta audit is based on a stale master snapshot

- **Area:** Project memory consolidation / proposal evidence integrity
- **Status:** Confirmed stale comparison baseline; no memory consolidation is approved.
- **Evidence:**
  - PR #148's `docs/project-memory-audit.md` section “Master-to-proposal memory delta audit — 2026-12-28” explicitly compares master `PROJECT_MEMORY.md` blob `17401b7cd5639a3d3708f4c2d2a51f4db495e8c5` against proposal blob `18e982a0b9ffab03d6bbaa49ba436fee9977335e`, and claims 234 source headings, 223 proposal headings, 18 removed headings and 7 added headings.
  - The current audited master `PROJECT_MEMORY.md` is blob `84abfa97e80213ee64e797ca88dd758669ddee50` and has 236 headings. PR #148's current proposal blob `18e982a0b9ffab03d6bbaa49ba436fee9977335e` has 223 headings; a direct heading comparison finds 20 current-master headings absent from the proposal.
  - Two current-master headings absent from the older delta list are “Validated merged-branch cleanup harmonization” and “Branch cleanup PR validation” (2026-12-29). The PR #148 delta table does not account for these later source additions, so its “all removed headings” conclusion is not current.
  - A separate exact-line comparison against the current master snapshot found 478 master line occurrences absent from PR #148's proposal (403 distinct line values), with 37 proposal-only line occurrences. These are structural counts, not a semantic classification of every removed statement.
- **Impact:** The proposed audit cannot establish preservation/completeness of the current owner decisions or recent branch-lifecycle instructions. Treating its 2026-12-28 delta as exhaustive risks dropping later authoritative project context.
- **Required follow-up:** Re-run the memory heading and line-delta audit against the live current master SHA, account for every removed and added heading, and semantically trace each owner decision, long-lived engineering rule, unresolved gate and cross-project constraint to an authoritative destination. Do not merge PR #148's memory reduction or treat its current delta report as complete until this review passes.

### Corrections to prior findings

- **UI-002 (Person/Artist aliases):** Still confirmed. The current `AliasUseCases.cs` blob `47df72a2f97d9170da01bad77dbcfc452e80d542` defines list queries without an `includeDeleted` parameter; the store list contract likewise has no such parameter. The editors' Restore controls do not make deleted aliases discoverable.
- **UI-003 (admin pagination):** The finding remains limited to the inspected five administrative editors. Public catalog pages do have `CatalogPagination`; do not generalize this limitation to public pages.
- **PERF-002 (ReleaseDetail):** Confirmed directly in current `ReleaseDetail.razor` (blob `79b1cbe2700e8209f719eea65e40e73f02f4f52a`): the page loops over `_media` and issues one `/api/catalog/release-media/{medium.Id}/tracks` request per medium. `ReleasesEditor.razor` (blob `4cb9d937b2c5b2785d22221b8f7a8165a571d7d3`) does the same in `ReloadSelectedAsync` and also issues one RecordingVersion request per Recording after loading the Song's recordings. The fan-out is confirmed; runtime latency impact has not been benchmarked.
- **General references:** Do not list the absence of Artist/Person/Title/Song CatalogReference UI as an open gap; current detail pages contain the section. RecordingDetail has no `CatalogReferencesSection` in the inspected source, but no accepted requirement for general Recording references has yet been established.

## 8. Change log

- **2026-12-29:** Added a read-only inventory of all 21 remote branches, correlated current branch tips with PR lifecycle and master ancestry, and evaluated each against the exact-SHA automated cleanup workflow. No branch was deleted; zero branches currently meet the demonstrated cleanup eligibility conditions.
- **2026-12-29:** Added OPS-001 after verifying that `/health/ready` checks only the legacy database although AppHost configures both legacy and catalog databases; clarified that the two DbContexts target separate databases and have separate migration histories.

- **2026-12-29:** Extended the persistence invariant crosswalk to Community, image, ingestion, agent-version, AuditEvent and AccessLogEntry mappings. Distinguished declared PostgreSQL constraints from negative-write tests and from application/operational controls; linked existing TEST-004/011/012/015, ING-001, AUDIT-001 and SEC-002/003. No code, migration or runtime changes.


- **2026-12-29:** Initial consolidated register created from the Rockpedia-only audit findings recorded in Issue #149 and prior code/document inspections. Initial baseline was `master` commit `6d2e82f2db4450122dd73aa6a59373f5b682e504`.
- **2026-12-29:** Added source-backed cross-checks for Person activity-period update test coverage, relational test fidelity, and corrections to stale/contradictory Evidence and CatalogReference audit statements. Withdrawn the apparent Source/Evidence visibility defect after verifying automatic query injection in CatalogApiClient. Reconciled additional superseded RP-001 findings against current editors/stores.
- **2026-12-29:** Completed the targeted SignalR search and verified the remaining `/hubs/` Nginx block is stale configuration; directly confirmed ReleaseDetail/ReleasesEditor request fan-out; identified a broader admin recovery gap for soft-deleted primary and child catalog records while excluding auxiliary catalogs that already support recovery.
- **2026-12-29:** Completed a test-directory crosswalk for existing PostgreSQL suites, corrected the persistence-coverage finding to distinguish InMemory behavioral tests from already-present Npgsql integration tests, and verified that ReleaseTracklistBatchPostgresTests bounds SQL query count per medium while the UI still fans out HTTP requests across media.
- **2026-12-29:** Verified the CI provider wiring: the test matrix provisions PostgreSQL 17 and sets `ROCKPEDIA_TEST_POSTGRES` for all five test projects; noted that PostgreSQL test methods return early when that variable is absent, so local green runs without it do not execute those assertions.
- **2026-12-29:** Verified that the legacy Postman routes remain mapped but do not test the current `/api/catalog/*` surface; confirmed that the legacy API is mapped in all environments, uses a separate legacy context, and retains public read routes in Production while mutations/user-data routes fail closed. Recorded the selected-but-not-implemented BFF boundary plus the stale target-architecture statement that BFF selection remains open. Also identified the repository-level `PROJECT_MEMORY.md` as stale relative to the current master head and PR #151 integration, then added a proposed branch-local memory synchronization in PR #152.
- **2026-12-29:** Enumerated 50 CatalogDbContext DbSets, 21 persistence configuration files and 19 migration classes plus the model snapshot; the full entity/configuration/migration/test matrix remains open. Refined Artist.Type backfill uncertainty and admin pagination findings; marked ReleaseDetail and targeted SignalR searches complete.
- **2026-12-29:** Completed the first SSE/outbox implementation-to-test crosswalk, including listener reconnect behavior, bounded retention cleanup, public invalidation endpoint semantics, PostgreSQL integration coverage, and the scheduled 128-client soak workflow. Operational production evidence remains separate. The DashboardStore's fixed 17-query full-snapshot materialization is separately tracked as PERF-005, not misclassified as N+1.
- **2026-12-29:** Completed the Person activity-period test-directory crosswalk across Domain, Application, Infrastructure and API projects; confirmed that creation/validation and the ongoing/end-date domain invariant are tested, but the update command and API route are not.
- **2026-12-29:** Completed the Person/Artist alias lifecycle test crosswalk. Delete/restore handlers and API routes exist, but the relevant Application/Infrastructure/API suites cover alias creation, ambiguity and list batching only; recorded TEST-005, including the partial-unique-index restore-collision case.
- **2026-12-29:** Extended the lifecycle test crosswalk to primary catalog entities: Artist restore has a focused Application test, but no focused restore invocation was found for Person, Title, Song, Release or Recording; TitleSong association restore coverage does not substitute for entity restore. Recorded TEST-006.
- **2026-12-29:** Extended the Release/Recording child lifecycle crosswalk: RecordingVersion soft-delete is covered, but restore for RecordingVersion, ReleaseMedium and Track has no focused lifecycle regression test or dedicated PostgreSQL restore suite. Recorded TEST-007.
- **2026-12-29:** Extended the lifecycle regression crosswalk to Person activity periods. Delete/restore handlers and API routes exist, but no focused test invocation was found; recorded TEST-008 separately from the update-command gap in TEST-001 and the deleted-row discoverability gap in UI-004.
- **2026-12-29:** Extended restore lifecycle test crosswalk to relationship records: TitleGenre, SongGenre, LineUp, LineUpMember, TitleCredit and SongCredit have Application commands and API routes, but no focused test invocations were found. Recorded TEST-009; existing Genre/GenreAlias and TitleSong tests are not substitutes.
- **2026-12-29:** Completed the auxiliary catalog restore test crosswalk. TitleType, PersonActivityType and ReleaseFormat have restore handlers/routes and deleted-record toggles but no focused restore tests; existing Source/Evidence, Genre/Role and CatalogReference coverage was preserved. Recorded TEST-010.
- **2026-12-29:** Identified the unreferenced legacy `DataSeeder` in the API project. It seeds `Rockpedia.Shared.Models.Entities` through the separate legacy `RockpediaDbContext`, has no call site in current `Program.cs` or code search, and cannot establish a backfill for current Catalog `Artist.Type`. Recorded LEGACY-005 without removing the legacy code.
- **2026-12-29:** Refined DOM-001 backfill evidence: current Catalog model seed data includes reference catalogs but not Artist; the only sample Artist seeder is the unreferenced legacy `RockpediaDbContext` routine (LEGACY-005). No deployed Catalog Artist row inventory can be inferred from repository source.
- **2026-12-29:** Cross-checked roadmap Phase 6 against current master and its own later delivery history; recorded the remaining stale SignalR/branch-local SSE narrative as DOC-016.
- **2026-12-29:** Rechecked the dashboard PostgreSQL listener tests against the implemented retry/backoff loop. Confirmed that existing tests cover manual listener restart and health-state methods, but not fault injection against an active listener connection; recorded TEST-014 without inferring a runtime defect.
- **2026-12-29:** Corrected the governance-source audit note: the adopted Repo-Governance v1.5.0 normative baseline at its pinned commit was consulted; a separate line-by-line conformance audit of the local adoption record remains outside this product-state pass.
- **2026-12-29:** Refreshed the PR interpretation section to include the open canonical inventory PR #152 and explicitly distinguish it from merged PR #151 and deferred branch-cleanup scope.
- **2026-12-29:** Compared the Docker/Aspire development guide with the current path-classified validation workflow and separate scheduled soak; recorded the stale all-PR Docker-smoke description as DOC-017.
- **2026-12-29:** Reconciled Person/Line-up Discography and Songbook as implemented despite stale proposal text, documented CommunityComment as implemented while reports remain proposed, and restored the separate ReleaseMedia database N+1 finding (PERF-003).
- **2026-12-29:** Compared README, AGENTS.md, the domain decision register and PROJECT_MEMORY.md; recorded the contradictory implementation-gate statements as DOC-018 and kept the scoped-release boundary explicit.
- **2026-12-29:** Cross-checked the intelligent-ingestion design against current Domain/Application/API/Infrastructure/UI and tests; recorded the initial integrated robot-button ingestion slice and the still-deferred broader program as DOC-020.
- **2026-12-29:** Completed an initial classification pass over the early domain/source/vertical-slice architecture documents, separating owner decision authority, current design references, non-runtime BFF decisions, structural examples and historical/superseded proposals; full 27-document classification remains open.
- **2026-12-29:** Cross-checked the core Title/LineUp, TitleSong, Release/ReleaseMedium/Track, TrackArtist/RecordingArtist and RecordingVersion invariants against EF configurations and Application publication handlers; recorded the verified subset while leaving full test/constraint reconciliation open.
- **2026-12-29:** Identified an additional stale Person/Membership/Credits architecture status table and implementation-gate statement; recorded DOC-025 for a row-by-row reconciliation against the later owner decision register.
- **2026-12-29:** Enumerated the Domain/Catalog file set, 50 EF DbSets, 50 entity configuration registrations, 19 migrations and 50 snapshot table mappings; semantic constraint/relationship/seed reconciliation remains open.
- **2026-12-29:** Completed a PostgreSQL constraint-coverage crosswalk for the recording-aware model; recorded TEST-004 for Release/Recording/Track relational invariants not exercised by the existing PostgreSQL suites, distinguishing model-metadata checks and InMemory workflow tests.
- **2026-12-29:** Completed the directory-level test crosswalk for the newly identified Application N+1 paths; recorded TEST-003 because no dedicated bounded-query regression coverage was found for PERF-003, PERF-004, PERF-006 and PERF-007; PERF-005 is a separate dashboard scale risk, while preserving the existing ReleaseTracklistBatchPostgresTests coverage.
- **2026-12-29:** Extended the Application-layer N+1 scan to RecordingArtist, RecordingCredit, ReleaseTitle and TrackArtist result mapping, and to per-ID validation loops in Recording/Release/Track create commands; recorded PERF-006 and PERF-007 pending bounded-query test crosswalk.
- **2026-12-29:** Reconciled the pre-approval Genre taxonomy proposal against the approved two-level hierarchy/alias decision and current Domain/Application/Infrastructure/API/UI implementation; recorded DOC-019.
- **2026-12-29:** Reconciled the ranking proposal documents against the current five-tier migration, Application/API settings flow, Admin preview UI and tests; recorded the stale and internally contradictory tier-status statements as DOC-021.

- **2026-12-29:** Cross-checked current master community endpoints/store/UI against Draft PR #65. Recorded unbounded master comment reads (PERF-008), the stale Community comments/reports proposal status (DOC-026), and missing report workflows; captured PR #65's 235-ahead/117-behind diverged history, 58-file scope, overlapping migration/runtime files and stale exact-head CI as a post-audit review requirement.

- **2026-12-29:** Verified the CatalogEntity Draft/Published/Archived state machine against the owner-approved P2-13/P2-18 decision and recorded the stale open-decision statement in product-workflows.md as DOC-022.

- **2026-12-29:** Reconciled Person/Artist membership, credits, Discography/Songbook, Source/Evidence and CatalogReference architecture documents against current master; recorded stale headers and contradictory implementation-boundary statements as DOC-023.

- **2026-12-29:** Reconciled ADR-003's stale SignalR open question against the later accepted SSE-only ADR-006 and current master; recorded DOC-024.

- **2026-12-29:** Checked the no-JavaScript policy against the current Blazor host: no direct application IJSRuntime/JSImport usage was found, but MudBlazor.min.js is still included. Recorded the component-level interop audit requirement as ARCH-002.

- **2026-12-29:** Reconciled the 2026-12-04 domain-refinement/entity-catalog proposals against later owner decisions and current Domain implementation; recorded superseded open-decision tables as DOC-027.
- **2026-12-29:** Added a preliminary phase 0–9 roadmap-to-current-evidence crosswalk; legacy phase/global percentages remain unchanged pending atomic acceptance criteria, status/evidence reconciliation and reproducible phase/global denominators under the already-adopted v1.5.0 equal-weight formula.

- **2026-12-29:** Refined UI-004 after checking LifecycleButtons and child editor controls: primary Restore is unreachable because active-only lists never set IsDeleted; child Restore buttons are shown for active rows while deleted rows are filtered out.

- **2026-12-29:** Corrected the structural persistence inventory after counting the current model snapshot: it has 67 `ToTable` calls but only 50 unique physical table names; the unique table-name count matches the 50 DbSets. A direct name-level comparison also confirmed that the 50 unique table names map one-to-one to the 50 DbSet properties after snake_case-to-PascalCase normalization; this does not prove semantic configuration or migration coverage. This supersedes the earlier incorrect statement that 67 represented distinct physical tables. The 19 migration classes remain confirmed.

- **2026-12-29:** Withdrawn the apparent Draft/Archived image metadata/gallery visibility defect after verifying CatalogApiClient automatically injects includeUnpublished for all authorized Development Admin catalog GETs; retained the separate image-byte persistence concern.

- **2026-12-29:** Expanded the executive summary to include the confirmed community, authentication/legacy API and image-storage gaps, the MudBlazor JS review, and the false-positive corrections; no implementation or roadmap percentage was claimed.

- **2026-12-29:** Added the confirmed image soft-delete recovery gap (IMG-002) and corrected the preliminary Phase 3 roadmap crosswalk to state that UI-005 is withdrawn; IMG-001 remains the separate persistence concern.
- **2026-12-29:** Completed the image lifecycle test crosswalk: API integration and Application handler suites cover image creation/update/removal but no image restore scenario; storage tests do not establish restart durability or multi-replica visibility.
- **2026-12-29:** Refreshed PR #148/#150 against current master: both are based on the same 5-commit-old ancestor, are diverged (125/67 commits ahead), and overlap the README/roadmap/memory/architecture documents under audit; documented the exact file sets and deferred integration pending reconciliation.
- **2026-12-29:** Completed source-level MudBlazor v9.15.0 interop verification: MudFileUpload, MudPopoverProvider, MudDatePicker and MudDialog use the library's JavaScript interop; ARCH-002 now records the exact dependency paths and leaves explicit exception-vs-replacement approval open.
- **2026-12-29:** Manually checked relative file links in 39 Markdown documents (all 29 architecture files, README, CONTRIBUTING, detailed roadmap, Docker/Aspire guide and six ADRs) against the tracked master tree; no missing relative targets were found. Heading anchors and external URLs were not validated.
- **2026-12-29:** Refreshed the default-branch baseline after PR #153 advanced master to `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`; compare confirms the only change from `6d2e82f...` is `.github/workflows/cleanup-merged-branches.yml`. Product/code evidence remains unchanged; PR #152 is now one commit behind and was not rebased.
- **2026-12-29:** Compared PR #152 directly with current master `36dc85e...`: the branch is 135 commits ahead/1 behind due incremental documentation updates, but its net diff is limited to the inventory and `PROJECT_MEMORY.md`; no source, test, workflow or runtime files are changed.

- **2026-12-29:** Corrected DOC-026: the community document is a proposal and does not falsely claim that its proposal created no code; the actual gap is a missing current implementation-status addendum and a stale catalog-lifecycle sentence.

- **2026-12-29:** Extended the documentation classification to include root historical/superseded runbooks, embedded runtime agent prompts and the local shared-governance adoption record; no sibling repository was inspected.

- **2026-12-29:** Enumerated all 29 docs/architecture Markdown files and added a first-pass classification table with current-state notes and linked finding IDs.

- **2026-12-29:** Extended ARCH-002 with the actual MudBlazor providers/components used by Rockpedia and the official installation reference; the component-level JS requirement review remains open.

- **2026-12-29:** Added first-pass classification for ADRs, shared-governance adoption record, embedded ingestion prompts and development setup guides; explicitly retained the Codespaces guide as optional, not an active prerequisite.

- **2026-12-29:** Compared RP-001 passes 11–16 in docs/project-roadmap.md against current stores, editors, CatalogApiClient and detail pages; recorded remaining false-positive historical backlog statements as DOC-028.

- **2026-12-29 (superseded by DOC-033):** An earlier note incorrectly treated equal weighting as unapproved. The adopted v1.5.0 documentation standard is normative and requires equal-weight criteria.
- **2026-12-29 (superseded by DOC-033):** An earlier note incorrectly treated Completed=1/Partial=0.5/Pending=0 and deferred-work exclusion as unapproved. These rules are normative in the adopted v1.5.0 documentation standard.

- **2026-12-29:** Added the English-only documentation-policy inconsistency for the historical Portuguese catalog audit and confirmed no Markdown lint/link validation in the three-workflow inventory (DOC-029/DOC-030).
- **2026-12-29:** Completed a focused Q10 security/privacy cross-check. Confirmed that Program.cs clears both forwarded-header trust lists (allowing headers from any peer, contrary to its comment and the owner-approved trust-nothing-by-default rule) and that access logging lacks the approved retention/anonymization lifecycle, production privacy gate, trusted-IP resolution metadata and full Q10 metric definitions. Added SEC-002 and SEC-003; no runtime changes were made.

- **2026-12-29:** Corrected the catalog-closure-audit.md blob SHA in DOC-029 after re-fetching the exact master file.

- **2026-12-29:** Completed a repository-wide Supabase reference cross-check: no active application-source/package dependency was found; remaining references are historical documentation, setup scripts, Postman and Copilot instructions.
- **2026-12-29:** Reconciled Phase 2 provenance against the owner-approved 2026-12-12 decision register. Added PROV-001 for the missing LineUp target, assertion-aspect/conflict-review semantics, manual publish warning/unverified flag and incomplete per-kind ingestion evidence enforcement; narrowed DEC-001 to additional identity/biographical target scope. Added TEST-011 for missing PostgreSQL Evidence CHECK/FK violation tests and decomposed the Phase 2 acceptance items.
- **2026-12-29:** Cross-checked RP-002 against the owner-approved Person biographical decision: V1 explicitly has no Place entity, but Person's approved birth/death ISO country codes and normalized place search keys are absent from Domain/configuration/API/UI. Added GEO-001 and DOC-031 to separate this concrete gap from the conflicting broader Country/Region/City roadmap requirement.
- **2026-12-29:** Decomposed Phase 3 image acceptance into manual upload/read/replace/gallery tests, restore gap, runtime persistence, backup/retention and agent-suggested image workflow. Added IMG-003 because IngestionItemKind has no Image proposal kind; this is a roadmap-pending workflow, not a manual CRUD defect.
- **2026-12-29:** Decomposed Phase 4 search/pagination/navigation against GlobalSearchReadStore, GlobalSearch.razor, public CatalogPagination pages and the complete Browser.Tests directory. Added TEST-013 because no browser regression tests cover global search, public pagination or catalog detail navigation; existing read-store tests cover aliases/visibility/per-group pagination only.
- **2026-12-29:** Decomposed Phase 5 against Community Domain/Application/API/Infrastructure/UI and tests. Confirmed Title/Song ratings and Title collection with private PersonalNote are implemented; CommunityStore scopes queries by UserId, but current API identity is a fixed Development user and production user-specific endpoints fail closed. TEST-012 covers the missing PostgreSQL and authenticated multi-principal isolation proof; COMM-002 and PERF-008 remain separate report/pagination gaps.
- **2026-12-29:** Added Phase 6/7 item-level acceptance matrices. Phase 6 distinguishes tested SSE reconnect/multi-replica soak evidence from production-scale benchmarking and owner-deferred redesign. Phase 7 distinguishes the implemented AI-Gateway adapter/read-only proposal-review/promotion slice from live provider validation, per-kind evidence gaps (PROV-001), and the volatile in-process dispatch limitation (ING-001).
- **2026-12-29:** Added Phase 8/9 acceptance matrices using Rockpedia repository evidence only. Confirmed no OIDC/BFF runtime, no MusicHub provider-link model/API/UI and no Sentinel integration code; AI-Gateway support is limited to the ingestion adapter. Phase 9 crosswalks existing CI/health/fail-closed behavior with AUTH-001, SEC-002/003 and AUDIT-001; no production readiness is claimed.
- **2026-12-29:** Added Phase 0/1 acceptance matrices. Confirmed CI builds AppHost and direct Docker smoke validates API/Web plus Nginx SSE flush, but no complete Aspire/browser/restart-persistence cycle is recorded. AppHost creates separate legacy/catalog databases and a PostgreSQL data volume but no dedicated Rockpedia database role/grants (ARCH-003). Phase 1 maps existing CRUD to Artist.Type, Person field, recovery, activity-period UI, admin pagination, relationship test and browser acceptance gaps.

- **2026-12-29:** Extended the executive summary and Phase 9 acceptance crosswalk with SEC-002/SEC-003 so the security findings are reflected in the phase-level assessment; no percentages or runtime configuration were changed.

- **2026-12-29:** Refined AUTH-001 after enumerating every legacy `ApiEndpoints` route: Production guards `/api/ratings` and `/api/usercollection`, while the remaining legacy catalog GETs are unauthenticated and query the separate legacy context without current Published-only filtering. Clarified that `/api/sync/pull` is a placeholder and actual legacy data exposure is unproven because the legacy context is separate and its seeder has no current call site.

- **2026-12-29:** Completed a focused Q9 audit-operationalization cross-check. Confirmed the transactional advisory-lock/hash-chain writer is implemented, but the approved daily verifier/external checkpoint, monthly partitioning/archival, failed-attempt retention purge and database-level append-only privileges are not. Added AUDIT-001 and mapped it to Phase 9; no runtime changes were made.

- **2026-12-29:** Reconciled Release/Recording/Track and Title.LineUp relational mappings against Domain, EF configurations, migrations, snapshot and tests. Confirmed the composite FKs, unique indexes and checks are declared; refined TEST-004 to distinguish schema declarations from missing negative PostgreSQL regression tests. Added TEST-015 because CI/PostgreSQL tests use EnsureCreated or isolated migration application and no inspected path executes the complete 19-migration chain; the documented manual migration boundary remains unchanged.

- **2026-12-29:** Audited migration discovery metadata across all 19 CatalogDbContext migration source classes. Found `AddTitleLineUpAssociation` is the sole class without `[DbContext]`/`[Migration]` metadata and has no Designer file, while the model snapshot/configuration already include its schema change; recorded MIG-001 and qualified TEST-015. No migration source or database was changed.

- **2026-12-29:** Completed a focused PostgreSQL constraint-test cross-check for Community comments and catalog images. The EF model declares exact-target/exact-owner checks, target/owner FKs and live-primary partial unique indexes, but existing handler/API tests use fakes or EF InMemory and no matching Infrastructure PostgreSQL suite exists. Added TEST-016 as a test-evidence gap only; no current database defect is asserted and no runtime/schema code was changed.

- **2026-12-29:** Mapped TEST-016 explicitly into the Phase 3 image/media and Phase 5 community acceptance matrices so the PostgreSQL constraint-test gap is visible at both feature boundaries; no roadmap percentage or implementation status was changed.

- **2026-12-29:** Extended the PostgreSQL relational-constraint crosswalk to LineUp membership/roles, Title/Song credits, Person activity/default roles and Genre hierarchy/assignments. The main handler suites use EF InMemory; the existing PostgreSQL suites cover only narrower Person/SoloArtist, Role/RoleAlias and Genre/GenreAlias cases. Added TEST-017 as a constraint-test evidence gap, distinct from restore lifecycle findings; no schema/runtime code changed.

- **2026-12-29:** Completed an initial API composition-root and public-detail UI trace against `master` `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`: all 21 `MapCatalog...` endpoint modules plus four Community/Dashboard/Audit modules (25 new endpoint modules total) are conditionally mapped with the catalog connection; the application registers 47 scoped handlers and Infrastructure registers 28 store adapters. Confirmed the existing Artist/Release per-child HTTP fan-out (PERF-001/PERF-002), distinguished GlobalSearch's fixed four-category parallel calls from N+1, and found no additional per-item request loop in the inspected Person/Title/Song/Recording detail loaders. Full per-operation handler/store/test and remaining admin/component UI trace remains open.

- **2026-12-29:** Refreshed the remote-branch inventory against the live GitHub branch API: 22 branches total (`master` plus 21 non-master), with only `master` protected. Corrected the earlier arithmetic in the snapshot summary and cleanup classification; the 21 non-master rows comprise two tips contained in `master` (one retained by name and one failing the workflow's exact-merge-SHA/target requirements) and 19 tips not contained in `master` (five current open-PR heads and fourteen closed-unmerged/unassociated branches). PR #152 is at `3b85a0f879d66ca69671f7e6ee26e76725bd2674`; no branch is eligible for cleanup on the evidence checked, and no deletion was performed.

- **2026-12-29:** Extended the UI request scan across the main Admin editor families. No new per-item HTTP fan-out was found beyond the existing Artist/Release patterns in PERF-001/PERF-002; the fixed per-selected-record reads and one-list reads in the other inspected editors were distinguished from N+1. The UI crosswalk remains open for remaining pages/components, loading/error states, role/authorization boundaries and browser acceptance.

- **2026-12-29:** Extended the PostgreSQL CHECK-constraint audit to Artist/Person descriptive fields. EF configuration, migration source and model snapshot declare country-code, partial-date/precision and birth-name-length checks, but existing domain/API/model-metadata tests do not attempt invalid writes against PostgreSQL. Added TEST-018 as an evidence gap only; no current database defect or schema change is asserted.

- **2026-12-29:** Extended the PostgreSQL constraint-test audit to AgentDefinition, immutable AgentDefinitionVersion, IngestionRun, IngestionRunEvent and IngestionProposalItem. The current PostgreSQL ingestion test covers batch duplicate search, while handler suites use fake stores and model tests inspect metadata only; no negative writes prove the declared key/version/run/event/proposal constraints. Added TEST-019 as an evidence gap only; no current schema defect or runtime change is asserted.

- **2026-12-29:** Completed a further PostgreSQL constraint-test pass over Q9/Q10 persistence. AuditEvent has valid-row PostgreSQL integration coverage, but no negative CHECK/unique violation tests; AccessLog has fake-store tests but no PostgreSQL append/query or status/duration violation tests. Added TEST-020 as a database-enforcement evidence gap, separate from AUDIT-001/SEC-003 operational controls. No code or schema changes.

- **2026-12-29:** Completed a structured API composition/handler registration crosswalk against master 36dc85e5b9b75872d2d0c7acd96eb0e64d31632c. All 47 registered Application handler classes are referenced by the 21 catalog route modules plus supporting modules; the 48th scoped registration is IngestionExecutionService, resolved by IngestionRunWorker. Infrastructure has 28 store adapters plus ICatalogUnitOfWork. Counted 31 HTTP-level scenarios in CatalogEndpointTests.cs; its test factory uses EF InMemory for both contexts, so relational PostgreSQL evidence remains separate. Extended the UI loop scan to verify ReleasesEditor RecordingVersion requests per Recording and distinguish SourcesEditor per-selection evidence loading from per-row fan-out. Added §5.25; operation-level route-to-validator/store/query/UI/test tracing remains open. No code or test changes.

- **2026-12-29:** Completed the API composition-registration crosswalk: all 47 Application handler types are referenced by mapped endpoint modules; all 29 Application store/unit-of-work ports have exact parity with Infrastructure registrations; IngestionExecutionService is resolved by the scoped background worker. The HTTP test inventory has 31 catalog endpoint scenarios, but no request-level tests for LineUp lifecycle, Artist/Person/LineUp Discography/Songbook, or ranking-settings routes. Added TEST-021 as an endpoint-coverage gap only; no runtime/DI defect or feature absence is inferred.

- **2026-12-29:** Compared every CatalogEndpointTests route literal with the TitleSong, Genre association, SongCredit and Person activity/default-role endpoint modules. No HTTP-level test invocation was found for these relationship routes; lower-layer InMemory/PostgreSQL tests do not prove HTTP binding or environment guards. Added TEST-022 and §5.27 as an API-boundary evidence gap only, separate from existing relational/lifecycle findings. Corrected the UI fan-out summary to include ReleasesEditor track requests per medium and RecordingVersion requests per Recording. No runtime or test code changed.

- **2026-12-29:** Completed a route-string comparison for GlobalSearch and ingestion against the five API test files. No HTTP-level /api/catalog/search scenario was found; ingestion API tests cover only unconfigured-LLM 503 and Production 404, not a successful start/poll/promote/cancel lifecycle. Added TEST-023 and §5.28; existing read-store, Application, PostgreSQL duplicate-search and worker tests remain distinct evidence levels. No runtime or test code changed.

- **2026-12-29:** Extended the UI request-count review to PrimaryImageEditor. Multi-select image upload loops over files and awaits one single-IFormFile API upload per file; no batch upload route exists. Added PERF-009 as user-triggered sequential request fan-out with explicit follow-up to decide per-file versus bounded multipart batch semantics. No latency claim or runtime defect is asserted; no code changed.

- **2026-12-29:** Added §5.29 to trace Sources/Evidence, CatalogReference, image/gallery, Community, Dashboard, Merge, Audit/Access and AgentDefinition API families through handlers, stores, UI consumers and existing test evidence. Confirmed collection rendering is not per-row HTTP fan-out in the inspected components; user-triggered actions remain separate. The remaining global gap is the operation-level matrix for every route/verb, validator, SQL projection, response semantics and test. No runtime or test code changed.

- **2026-12-29:** Added §5.30 migration inventory: counted 19 Catalog migration classes, distinguished three hand-authored migrations with embedded discovery attributes from the single AddTitleLineUpAssociation class lacking both attributes and Designer metadata, and checked source-level Up/Down presence. Kept MIG-001 and TEST-015 separate: discovery metadata is missing on one class, while full ordered PostgreSQL chain execution/rollback remains unproven. No migration or database changed.

- **2026-12-29:** Verified the two isolated PostgreSQL migration tests directly: CatalogReferencePostgresTests starts from EnsureCreated, drops only catalog_references and applies only CatalogReferences through IMigrationsAssembly; DashboardPostgresListenerTests applies only DashboardChangeOutbox. Neither executes the ordered migration chain. Refined §5.30/TEST-015 with this exact evidence; no database or migration changed.

- **2026-12-29:** Re-fetched all four overlapping PR #148/#150 files and confirmed byte identity for AGENTS.md as well as README, project-history and project-roadmap. Recomputed PROJECT_MEMORY line comparisons against current master and both branches: PR #152 omits one master line occurrence and adds 42 new nonblank lines; PR #148 omits 478 master line occurrences (403 distinct line values) and adds 37 new lines. Counts are snapshot-specific structural evidence only; semantic review remains mandatory.

- **2026-12-29:** Added §5.31: compared all 50 CatalogDbContext DbSets with the 50 snapshot entity types (exact set parity after namespace normalization), cross-checked the 50 explicit entity configurations, and verified the separate catalog migration-history table. Confirmed the snapshot contains Title.LineUpId composite index/FK while AddTitleLineUpAssociation lacks EF discovery attributes; the next three inspected migrations have metadata. TEST-015 remains open for full PostgreSQL chain execution. No runtime or migration files changed.

- **2026-12-29:** Compared PR #148's project-memory delta audit baseline (`17401b7...`) with the live current master memory (`84abfa...`). The proposal audit reports 18 removed headings, but the current master has 236 headings versus 223 in PR #148 and 20 current headings are absent; two 2026-12-29 branch-lifecycle headings postdate its source baseline. Added DOC-036; no memory content was removed or consolidated.

- **2026-12-29:** Extended the Application N+1 scan to the multi-item ingestion promotion path. Although the initial duplicate-candidate search is batched, IngestionPromoter still executes per-item SearchCatalog/Find/Exists queries (up to 200 proposal items), with source URL caching as a bounded exception. Added PERF-010 and expanded TEST-003; no query-count benchmark or runtime change was made.

- **2026-12-29:** Extended the Infrastructure scan to MergeStore. Both merge preview and execution load every row from 28 catalog/community/evidence tables into one tracked workspace before planning; no PostgreSQL scale/query-count test exists. Added PERF-011 as full-table materialization (not N+1) and expanded TEST-003; no code or database changes.

- **2026-12-29:** Cross-matched migration CreateTable operations against the CatalogDbContext model snapshot: 50 distinct tables are created by migration source and exactly match the 50 unique snapshot table names/50 DbSets. Clarified that 67 snapshot ToTable calls are mapping occurrences, not distinct tables, and that the undiscoverable AddTitleLineUpAssociation adds schema present in the snapshot but absent from the discovered migration sequence. No migration/database changed.

- **2026-12-29:** Reviewed SongRatingsAndFivePointScale Up/Down SQL. Up rounds legacy 0–10 half-point ratings to whole 1–5; Down explicitly cannot restore original half-point values and only restores the legacy type/constraint. Added MIG-002 as an intentional lossy-rollback/data-recovery gate and extended TEST-015; no migration or data changed.

- **2026-12-29:** Expanded operation-level test review for LineUp, membership and credits. Existing PersonCreditIntegrationTests covers create/visibility and selected conflict/role validation, but not the remaining lifecycle commands; API-level gaps are tracked separately in TEST-021/022. Added TEST-024; no implementation or tests changed.

- **2026-12-29:** Compared AppHost's two separately named PostgreSQL databases with both CI runtime workflows. `validate-dev-scaffold.yml` and `dashboard-sse-soak.yml` each inject the same single `rockpedia_test` connection string into both `DefaultConnection` and `rockpedia-db`; AppHost explicitly provisions separate databases to prevent same-named table collisions. Added OPS-002; no workflow or database changed.
- **2026-12-30:** Completed the Title/Song property, application, HTTP and query review in §§5.35–5.37. Confirmed that TitleSong has a dedicated PostgreSQL constraint/soft-delete/restore test on an `EnsureCreatedAsync` schema; Title/Song create/publish scenarios otherwise use EF InMemory or API setup flows. Added TEST-025 for the uncovered Title/Song mutation and search/detail boundary tests, while keeping restore (TEST-006), TitleSong/relationship routes (TEST-022), migration discovery (MIG-001) and full-chain execution (TEST-015) separate. Reviewed TitleStore, SongStore, GenreFilterExpansion and TitleSongStore; no additional per-item I/O/N+1 was found in those paths. No source, test, schema or migration changes.

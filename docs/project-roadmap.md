# Rockpedia — Master Roadmap

> **Project control panel.** Snapshot date: 2027-01-02. Status snapshot taken against canonical `master` at `b9b8ef5` (PR #196 documentation closeout, following UI-03 implementation PR #195) — a dated snapshot baseline, not the current `master` tip: it records the `master` commit observed on the snapshot date, before the change carrying this note, so it lags the live tip by at least that change's merge commit. Context recovery must fetch the live `master` SHA separately and never treat this baseline as the current tip. **Audit: closed** (2026-12-31). Current state lives in [Project Status](project-status.md), the single entry point; audit documents are closed historical snapshots. This does not claim runtime validation. Percentages use the adopted Repo-Governance v1.5.0 equal-weight method (Completed = 1, Partial = 0.5, Pending = 0, Parked excluded) over atomic criteria counted exactly once in exactly one phase. **All Phases 0–9 are included; overall progress is 131/235 = 55.7%.** Undecided owner scope counts as Pending decision criteria, not as an exclusion. The interim 66.5% (82.5/124) and the closed-denominator subtotal 71.1% (77.5/109) remain superseded. Draft/open PRs do not count as delivered on master.

## Repository language policy

All repository artifacts must be written in English. Conversation language is independent of repository language. Preserve explicitly localized user-facing content and proper names. Historical records must be translated without losing decisions or evidence.

## Project autonomy and README synchronization

This project owns its scope, architecture, priorities, roadmap, acceptance criteria and releases independently. Other projects are integration partners, not governance authorities. Record cross-project dependencies as versioned contracts, risks and integration status; each owner validates its own deliverables with repository evidence. Contract changes require coordination, not unilateral changes to another project's priorities.

After each completed activity, update this roadmap and its tracking issue. Keep the master README's compact progress summary and roadmap link synchronized with this document; do not duplicate task details there. Update the README through a PR, respecting branch protection. Progress percentages must use the adopted equal-weight acceptance-criteria calculation; withhold them whenever the criteria or supporting evidence are insufficient.

## Repository documentation and governance remediation

**Status: Closed — audit closed 2026-12-31; tracked historically by [Issue #149](https://github.com/marcosbrandi/Rockpedia/issues/149) (administrative closure follow-up only, not an audit in progress), with repository inventory integrated in [PR #148](https://github.com/marcosbrandi/Rockpedia/pull/148), progress/history corrections integrated in [PR #150](https://github.com/marcosbrandi/Rockpedia/pull/150), README governance clarification integrated in [PR #122](https://github.com/marcosbrandi/Rockpedia/pull/122) and consolidated current-state inventory integrated in [PR #152](https://github.com/marcosbrandi/Rockpedia/pull/152) (all merged 2026-12-30).** This was a corrective workstream discovered by the 2026-12-28 repository-state audit; remaining Partial items below (GOV-01, GOV-02/DOC-05) are tracked follow-ups and do not reopen the audit. It does not supersede or reorder RP-001/RP-002 product priorities. The findings, dependencies and acceptance gates are maintained in [the current project status and remediation plan integrated in PR #148](https://github.com/marcosbrandi/Rockpedia/pull/148/files).

### Ordered queue

1. **DOC-01 — Reconcile progress arithmetic.** **Completed (integrated in PR #187, merge `f1f6a3c`):** Phases 2, 6, 7, 8 and 9 were decomposed into atomic criteria from owner decisions and code evidence; all Phases 0–9 now enter the overall 130/235 = 55.3%. See the final recomputation register.
2. **DOC-02 — Reconcile README with current master.** **Integrated in PR #150 (merged 2026-12-30), refreshed again in the 2026-12-31 documentation synchronization (PRs #185–#188):** legacy estimates removed; main/detail/Agents tabs, RP-001.01–.04, recomputed all-phase percentages and integration gates summarized without duplicating roadmap detail.
3. **DOC-03 — Reconcile README PR #122.** **Integrated (merged 2026-12-30).**
4. **DOC-04 — Separate roadmap and project history.** **Integrated in PR #150 (merged 2026-12-30):** dated delivery narratives moved to `docs/project-history.md`. Normalize the roadmap structure and move chronological completed-event narratives to `docs/project-history.md`, preserving all evidence and concise roadmap status.
5. **GOV-01 — Repair branch protection.** **Partial:** the active `master` ruleset is effective (PR required, required checks, deletion/force-push blocked, no bypass); protection for active unintegrated/unvalidated work branches remains a proposal requiring owner review and cleanup compatibility. No settings change before review.
6. **BR-01 — Verify branch-retirement candidates.** **Completed:** manifest and per-branch disposition recorded (PRs #155–#156, #160).
7. **BR-02/03 — Governed retirement.** **Completed:** allowlisted dry-run-first workflow integrated (PR #161); dry-run #52944846728 and owner-authorized LIVE #52945124553 deleted 14/14 allowlisted branches including `main`; closeout PR #162. Merged-PR cleanup remains separate.
8. **GOV-02/DOC-05 — Prevent recurrence.** **Partial:** non-destructive drift-report workflow integrated (PR #164, manual + weekly); deterministic documentation consistency check integrated in PR #189 but initially never ran due to a workflow YAML indentation defect; indentation fix plus strengthened baseline-ancestor/base-tip and issue-reference checks integrated in PR #190; dated-snapshot baseline semantics, PROJECT_MEMORY.md coverage and volatile-inventory labeling follow in the next documentation change.

### Completion rule

This workstream is complete only when the README, roadmap, project history, status snapshot and tracking issue agree; progress is reproducible from active criteria and code evidence; branch-protection policy is effective and compatible with cleanup; every retirement candidate has a documented disposition; and all changes pass exact-SHA CI and post-merge validation. The branch-retirement workflow was tested by dry-run before the authorized LIVE deletion.

## Current architectural decision

### Ecosystem-wide SSE-only live updates — owner accepted (2026-12-25)

**Status: Architecture decision Accepted. Rockpedia's SSE operational maintenance and SignalR retirement are integrated and post-merge validated on `master` (PR #138); the 30-minute soak workflow is integrated and post-merge validated (PR #137). Project-owned ADR adoption is integrated on the default branches of Auth-Gateway, MusicHub, Sentinel and AI-Gateway. AI-Gateway's separate `integration/consolidated` branch adoption remains open in PR #114 because its Build check is blocked by the YamlDotNet 18.1.0 NU1903 security audit finding.**

- SSE is the exclusive approved transport for server-to-browser live updates across Rockpedia, Auth-Gateway, MusicHub, AI-Gateway, Sentinel and future active components. HTTP remains authoritative for client commands and reads.
- SignalR is rejected: it is not a default, exception, fallback or rollback path. Rockpedia's dashboard hub, API registration/mapping, Web client package and SignalR-specific negotiation test have been removed from `master`.
- Rockpedia PR [#138](https://github.com/marcosbrandi/Rockpedia/pull/138) merged as `1b6842dbc6c4f88f820c561649dc6277f981f7f6`. Exact-SHA post-merge validation [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) passed all three jobs; automated cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded and deleted `feat/dashboard-outbox-operations`.
- Rockpedia PR [#137](https://github.com/marcosbrandi/Rockpedia/pull/137) merged as `588dbf382841e3e9fdaae6f9aaf1c3dd8daf8ddd`. Exact-SHA post-merge validation [#51857809620](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857809620) passed all three jobs; automated cleanup [#51858442486](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858442486) succeeded and deleted `test/dashboard-sse-soak-2026-12-25`.
- The 30-minute CI soak [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) passed with 128 streams across two replicas and 30 notification rounds delivered to every client. Resource measurements are GitHub-runner observations, not production sizing guarantees.
- Companion-project ADR adoption was merged and post-merge validated: Auth-Gateway PR #79, MusicHub PR #31, Sentinel PR #23 and AI-Gateway PR #115. AI-Gateway's master ADR adoption is complete; PR #114 separately targets `integration/consolidated` and remains blocked by the existing high-severity YamlDotNet 18.1.0 audit finding.
- No functional roadmap percentage change is claimed by this architecture decision or documentation work.

## Historical deliveries

Dated delivery records and validation evidence are preserved in [Project History](project-history.md). Current scope, acceptance criteria and remaining work are tracked below.

## 1. Executive summary

Progress percentages were recomputed on 2027-01-02 from atomic criteria only, including every phase. **Method:** Completed = 1, Partial = 0.5, Pending = 0; Parked work is excluded and undecided owner scope counts as Pending decision criteria; every counted criterion belongs to exactly one phase; umbrella/candidate rows that merely restate itemized atomic criteria are not counted again. The interim 82.5/124 = 66.5% remains superseded because its denominator omitted owner-decision criteria and hid divergences under Completed rows.

| Phase | Completed / Partial / Pending | Numerator / denominator | Progress |
|---|---:|---:|---:|
| 0 — Technical foundation and architecture | 12 / 1 / 1 | 12.5 / 14 | **89.3%** |
| 1 — Main catalog and administrative CRUD | 39 / 4 / 10 | 41 / 53 | **77.4%** |
| 2 — Sources, evidence and reference data | 5 / 1 / 6 | 5.5 / 12 | **45.8%** |
| 3 — Images and media | 4 / 0 / 2 | 4 / 6 | **66.7%** |
| 4 — Query, search and navigation | 12 / 5 / 3 | 14.5 / 20 | **72.5%** |
| 5 — Collection, ratings and user participation | 5 / 5 / 6 | 7.5 / 16 | **46.9%** |
| 6 — Dashboard and statistics | 16 / 11 / 7 | 21.5 / 34 | **63.2%** |
| 7 — Intelligent ingestion and agents | 9 / 5 / 5 | 11.5 / 19 | **60.5%** |
| 8 — External integrations | 5 / 1 / 14 | 5.5 / 20 | **27.5%** |
| 9 — Security, runtime and production | 4 / 7 / 30 | 7.5 / 41 | **18.3%** |
| **Overall (all Phases 0–9)** | **111 / 40 / 84** | **131 / 235** | **55.7%** |

Parked work (PR #65 / Issue #71 reports and moderation, RP-002 geographic normalization) and owner-sequenced Issue #66 visual redesign remain outside active denominators until reprioritized; every other active phase is included. Contract/direction criteria in Phase 8 are Completed as decisions only and must not be read as runtime integration.

No new feature work is started by this recomputation. Per owner direction on 2026-12-31, Phase 7/8/9 work starts only after the Rockpedia UI and basic functionality are complete; recording their atomic criteria now does not authorize starting them early.

## 2. Product phases — detailed progress

### Phase 0 — Technical foundation and architecture

**Atomic reconciliation:** 14 active criteria; 12 Completed, 1 Partial and 1 Pending. Score: `(12 × 1 + 1 × 0.5 + 1 × 0) / 14 = 12.5 / 14 = 89.3%`. The phase score is reproducible from the criteria below and enters the overall percentage in the final register.

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| P0-01 | All production and test projects in the solution target .NET 11, with the repository's accepted C# 15 language version. | **Completed** | `global.json`, `Directory.Build.props` and solution project files; exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024) passed build and tests. |
| P0-02 | Project references enforce the accepted Clean Architecture dependency direction: Application → Domain; Infrastructure → Application/Domain; API composes Application/Infrastructure; Web does not reference server persistence. | **Completed** | `ADR-004`; `Rockpedia.Application.csproj`, `Rockpedia.Infrastructure.csproj`, `Rockpedia.Api.csproj` and `Rockpedia.Web.csproj`; exact-source build [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P0-03 | Application use cases and API endpoints are organized by business capability rather than only by global technical layer. | **Completed** | `ADR-004`; examples: `Application/Artists/ArtistCommandHandlers.cs`, `Application/Titles/TitleUseCases.cs` and `Api/Endpoints/Catalog/CatalogArtistEndpoints.cs`. |
| P0-04 | The API exposes HTTP endpoints through the ASP.NET Core Minimal API composition boundary. | **Completed** | `src/Rockpedia.Api/Program.cs` and feature endpoint mappings; exact-source build/tests [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P0-05 | Catalog persistence uses EF Core with the PostgreSQL provider, a dedicated catalog DbContext and versioned migrations. | **Completed** | `Infrastructure/Persistence/DependencyInjection.cs`, `CatalogDbContext`, `Persistence/Migrations/` and `CatalogDbContextTests`; infrastructure tests passed in [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P0-06 | The client is Blazor WebAssembly and uses MudBlazor as its standard component library. | **Completed** | `Rockpedia.Web.csproj`, `Web/Program.cs`, `ADR-003`; exact-source build [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P0-07 | The API and Web Dockerfiles each produce their intended runtime image. | **Completed** | `src/Rockpedia.Api/Dockerfile` and `src/Rockpedia.Web/Dockerfile`; `docker-build` passed in [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P0-08 | The development AppHost composes PostgreSQL, API and Web as Docker resources, with health checks and dependency ordering. | **Completed** | `src/Rockpedia.AppHost/Program.cs` defines PostgreSQL, both Dockerfiles, `/health/live` checks and `WaitFor` dependencies. This verifies composition configuration, not a complete runtime cycle. |
| P0-09 | CI restores/builds the API, Web and AppHost, runs the solution test partitions and builds both Docker images for the current application-source baseline. | **Completed** | All required build/test jobs and `docker-build` passed in exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024), on merge SHA `fae1d9324964ae61eaec9c09d0529f8ae2dc65ea`. Current `master` `5f59b46974cbe1455c7ad44d8cb4298558aadf03` contains documentation-only changes after that source baseline; its exact-SHA run [#52299580237](https://github.com/marcosbrandi/Rockpedia/actions/runs/52299580237) also passed build/tests (Docker correctly skipped for documentation-only changes). |
| P0-10 | The central catalog write unit of work persists mutation and audit events atomically; a failed multi-entity write leaves no partial entity or audit rows in PostgreSQL. | **Completed** | `CatalogUnitOfWork.cs` and `PersonSoloArtistPostgresTests.CreateSolo_RollsBackArtistWhenPersonInsertFails`; exact-SHA PostgreSQL integration validation [run #50675135550](https://github.com/marcosbrandi/Rockpedia/actions/runs/50675135550). |
| P0-11 | Catalog entities use PostgreSQL optimistic-concurrency tokens and stale-write failures are translated to an application conflict. | **Partial** | `CatalogEntityConfiguration.ConfigureConcurrencyToken`, `CatalogUnitOfWork` and `ArtistUseCaseIntegrationTests.Model_MapsXminConcurrencyTokenOnCatalogTables` prove mapping and translation code exists. A PostgreSQL-backed competing-writer regression proving stale-write behavior is still missing. |
| P0-12 | The project has an accepted MudBlazor UI standard and documented dashboard/visual references. | **Completed** | `ADR-003`, `solution-boundaries.md`, and merged PRs [#67](https://github.com/marcosbrandi/Rockpedia/pull/67), [#68](https://github.com/marcosbrandi/Rockpedia/pull/68) and [#69](https://github.com/marcosbrandi/Rockpedia/pull/69). |
| P0-13 | The repository provides an on-demand Codespaces devcontainer with .NET 11, Docker access, private forwarded ports and explicitly scoped sibling-repository permissions. | **Completed** | `.devcontainer/devcontainer.json` and merged PR [#64](https://github.com/marcosbrandi/Rockpedia/pull/64). The documented 2026-12-17 smoke check is limited evidence; it does not satisfy P0-14. |
| P0-14 | A complete development runtime cycle is demonstrated: healthy PostgreSQL, API and Web, same-origin browser/proxy behavior, main workflow checks and persistence after application restart. | **Pending** | The AppHost and smoke scaffolding exist, but no reproducible evidence currently demonstrates the complete acceptance sequence. CI image builds and a limited Codespaces smoke check are not substitutes. |
**Scope placement correction:** integrated multi-application PostgreSQL composition is cross-service DEV/runtime integration, not a single-project Phase 0 foundation criterion. It is moved to Phase 9 as P9-01 below; it is not removed from the backlog or counted twice.

**100% criterion:** all 14 active Phase 0 criteria are Completed with their stated evidence, including the full development runtime cycle and a PostgreSQL stale-write regression. Integrated multi-application PostgreSQL/user composition is tracked separately as Phase 9 P9-01. CI image builds alone do not satisfy runtime acceptance.

### Phase 1 — Main catalog and administrative CRUD
**Progress: 41/53 = 77.4%** (39 Completed, 4 Partial, 10 Pending; closed atomic denominator in the final recomputation register).

**Verified implemented slices on master**

The following acceptance slices are implemented on the audited application-source baseline. They are an implementation inventory and evidence index; the closed Phase 1 denominator is the atomic register in the final section (38 decomposed outcomes + RP-001.01–.14 + shared lifecycle/visibility = 53), not these candidate rows.

**Denominator reconciliation findings:** the candidate slices are useful evidence indexes, but they are not yet countable, non-overlapping criteria. P1-D04 currently bundles Title identity with TitleSong, TitleCredit and TitleGenre workflows that also appear in P1-D06, P1-D13 and auxiliary-catalog scope. P1-D08 combines Recording, Release, formats/media and Track workflows while Recording credits also appear in P1-D13. P1-D09 groups five separately administered catalogs; P1-D10 groups five public list pages; P1-D11 groups two alias types; and P1-D13 groups three credit contexts. These must be decomposed only where they represent independently verifiable outcomes, and overlapping behavior must be counted once. P1-D15–D17 remain separate bounded-read performance outcomes, not replacements for functional workflows. The cross-cutting P2-13/P2-18 shared catalog lifecycle and public-visibility behavior is another candidate outcome that is currently not represented separately in P1-D01–D17: `CatalogEntity`, `CatalogStatus`, the shared EF mapping and query filters implement Draft/Published/Archived transitions, soft-delete separation and public visibility, with domain and Artist application tests. Include this once in the Phase 1 crosswalk rather than duplicating it under every entity CRUD criterion; verify the breadth of regression coverage across the query surfaces.

The crosswalk below maps the candidate slices to the 38 decomposed outcomes counted in the final register. RP-002, the unresolved Evidence target decision, intelligent ingestion and parked community moderation stay outside this phase unless explicitly admitted.

| Candidate criterion | Acceptance outcome | Status | Implementation / exact validation evidence |
|---|---|---|---|
| P1-D01 — Artist core lifecycle | Admin can create, edit and publish Artist records with the approved descriptive fields; public reads respect publication state. Artist.Type and deleted-alias recovery are excluded and tracked separately below. | **Completed** | src/Rockpedia.Domain/Catalog/Artist.cs, src/Rockpedia.Application/Artists/ArtistCommandHandlers.cs, src/Rockpedia.Web/Components/Editors/ArtistsEditor.razor; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P1-D02 — Person core lifecycle | Admin can create, edit and publish Person records with birth name, partial dates, places and biography; link, unlink and replace the optional individual-Artist association under the one-to-one invariant; public reads respect publication state. | **Completed** | src/Rockpedia.Application/Persons/PersonUseCases.cs, PersonsEditor; PersonCreditIntegrationTests; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P1-D03 — Atomic solo Person/Artist creation | The Solo Artist flow creates the Person and linked solo Artist in one unit of work; failure leaves neither record nor audit rows. | **Completed** | Merged PR [#84](https://github.com/marcosbrandi/Rockpedia/pull/84), merge 123dce72e6a624133ab64b36c3ea419b199b4fec; PostgreSQL rollback test and exact-SHA validation [run #50675135550](https://github.com/marcosbrandi/Rockpedia/actions/runs/50675135550). |
| P1-D04 — Title core workflow | Admin can create/edit/publish Titles with exactly one Artist and TitleType, optional same-Artist LineUp, original release date and description; TitleType collection/rating eligibility and TitleSong, TitleCredit and TitleGenre workflows are exposed by the editor. | **Completed** | src/Rockpedia.Application/Titles/TitleUseCases.cs, TitlesEditor; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P1-D05 — Song core workflow | Admin can create, rename, edit and publish a canonical Song composition independently of a Recording; SongCredit and SongGenre relationships are maintained independently of Recording/Track performance data. | **Completed** | src/Rockpedia.Application/Songs/SongUseCases.cs, SongsEditor; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P1-D06 — TitleSong relationship lifecycle | Admin can add/reorder/remove/restore a TitleSong association; active pair and position uniqueness are enforced by PostgreSQL constraints. | **Completed** | TitleSongPostgresTests.TrackUniquenessSoftDeleteAndRestoreUsePostgresConstraints; PR [#97](https://github.com/marcosbrandi/Rockpedia/pull/97), exact-SHA CI [run #50939914198](https://github.com/marcosbrandi/Rockpedia/actions/runs/50939914198). |
| P1-D07 — LineUp and member-period editing | Admin can edit LineUp and LineUpMember periods and role associations, including existing records. | **Completed** | Merged PR [#92](https://github.com/marcosbrandi/Rockpedia/pull/92), exact-SHA validation [run #50777471522](https://github.com/marcosbrandi/Rockpedia/actions/runs/50777471522). |
| P1-D08 — Recording and Release editing workflow | Admin can maintain Recording/RecordingVersion and Release/Format/Medium/Track workflows; editing an existing Track retains its Song and RecordingVersion selection, and Release date is prefilled. | **Completed** | src/Rockpedia.Application/ReleaseRecording/ReleaseRecordingUseCases.cs; merged PR [#86](https://github.com/marcosbrandi/Rockpedia/pull/86), exact-SHA CI [run #50675824988](https://github.com/marcosbrandi/Rockpedia/actions/runs/50675824988). Relational PostgreSQL coverage is a separate pending criterion below. |
| P1-D09 — Auxiliary catalog lifecycle | Admin can maintain Genre, Role, TitleType, ReleaseFormat and PersonActivityType records and use the supported restore flows for those catalog records. | **Partial** | Merged PR [#88](https://github.com/marcosbrandi/Rockpedia/pull/88), exact-SHA CI [run #50678145310](https://github.com/marcosbrandi/Rockpedia/actions/runs/50678145310); PostgreSQL restore-conflict coverage includes PRs [#96](https://github.com/marcosbrandi/Rockpedia/pull/96) and [#97](https://github.com/marcosbrandi/Rockpedia/pull/97). Focused lifecycle tests are identified for Genre and Role; equivalent TitleType, ReleaseFormat and PersonActivityType lifecycle assertions remain unverified. |
| P1-D12 — Duplicate-record merge | Admin can preview and execute merges for supported catalog identities using the same plan; the survivor remains authoritative, relationships are repointed/deduplicated, conflicts block unsafe merges, and the operation is audited transactionally. | **Completed** | src/Rockpedia.Application/Merge/MergeUseCases.cs, MergePlanner.cs, src/Rockpedia.Infrastructure/Catalog/MergeStore.cs, tests/Rockpedia.Application.Tests/Merge/MergeHandlerTests.cs; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P1-D14 — Person default-role assignments | Admin can maintain a Person's default Role assignments independently of factual LineUp membership and target-specific Title/Song/Recording credits. | **Completed** | PersonCreditIntegrationTests.ActivityPeriodsAndDefaultRoles_FollowP1D; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P1-D13 — Contextual catalog credits | Admin can maintain Person credits and role assignments for Title, Song and Recording contexts; handlers validate the applicable context and role rules. | **Completed** | PersonCreditIntegrationTests and ReleaseRecordingIntegrationTests; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). These integration suites use EF Core InMemory; PostgreSQL relational coverage remains separately pending below. |
| P1-D10 — Public catalog pagination | Public Artist, Person, Title, Song and Release lists support server-side paging and retain search/filter state while navigating. | **Completed** | Merged PR [#94](https://github.com/marcosbrandi/Rockpedia/pull/94); exact-SHA validation [run #50793160964](https://github.com/marcosbrandi/Rockpedia/actions/runs/50793160964); CatalogPagination is present on all five list pages. |
| P1-D11 — Alias administration and ambiguity | Admin can create/manage Artist and Person aliases, apply collision rules and expose ambiguity information in search/selection. | **Completed** | src/Rockpedia.Application/Persons/AliasUseCases.cs, AliasAmbiguityBatchPostgresTests, PersonCreditIntegrationTests; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). Restoring deleted Artist/Person aliases was completed separately as RP-001.02/.03 (PR #176). |

| P1-D15 — Bounded TitleSong display reads | The Title tracklist returns Song display names in its own projection; the UI does not issue one Song-detail HTTP request per TitleSong row. | **Completed** | PR [#111](https://github.com/marcosbrandi/Rockpedia/pull/111), merge `fdc1ece205db8bb1cb94f1aa1287ec7a9d7ab989`; exact-SHA post-merge validation [run #51962343739](https://github.com/marcosbrandi/Rockpedia/actions/runs/51962343739). |
| P1-D16 — Bounded Release Tracklist database reads | Each Release-medium Track-list query projects Track, RecordingVersion and Recording together; query count is fixed for the covered Tracklist read rather than growing per Track. | **Completed** | PR [#127](https://github.com/marcosbrandi/Rockpedia/pull/127), merge `a7f0bc0613149d383c55c6a02602d429aeda4f16`; PostgreSQL query-count regression and exact-SHA validation [run #51962391815](https://github.com/marcosbrandi/Rockpedia/actions/runs/51962391815). This does not close RP-001.06's separate per-ReleaseMedium HTTP request fan-out. |
| P1-D17 — Bounded alias-ambiguity reads | Admin alias lists obtain ambiguity information in a bounded batch across Artist, Person, Genre and Role aliases, rather than issuing one count query per alias. | **Completed** | PR [#128](https://github.com/marcosbrandi/Rockpedia/pull/128), merge `3048298fd189c4c84e1884168448f103d29d2284`; PostgreSQL query-count regression and exact-SHA validation [run #51983785443](https://github.com/marcosbrandi/Rockpedia/actions/runs/51983785443). |

These criteria intentionally separate implemented feature workflows from the remaining cross-cutting gaps. In particular, implementation-level integration tests using EF Core InMemory do not prove PostgreSQL constraints; those missing relational tests remain explicit pending criteria.

**Verified outstanding RP-001 closure criteria**

The following are concrete gaps confirmed by the focused static reconciliation at `master` `256812754aebb7d72cd7351dd43ef6ee85a4172f`. The comparison to current `master` `5f59b46974cbe1455c7ad44d8cb4298558aadf03` shows only documentation/workflow changes after that audit baseline; no application source changed. See [the full reconciliation and evidence](architecture/catalog-closure-audit-reconciliation.md).

| Criterion | Status | Verifiable closure condition |
|---|---|---|
| RP-001.01 — Artist.Type | **Completed** | Implemented end-to-end (`Band`/`SoloArtist`/`Project`, no inference; database was empty so no backfill) in PR [#175](https://github.com/marcosbrandi/Rockpedia/pull/175), merge `f02b176`, CI green on the exact head before merge. |
| RP-001.02 — Artist alias recovery | **Completed** | Admin include-deleted alias read path and editor toggle implemented in PR [#176](https://github.com/marcosbrandi/Rockpedia/pull/176), merge `da9bd74`; public reads continue excluding deleted aliases. |
| RP-001.03 — Person alias recovery | **Completed** | Admin include-deleted alias read path and editor toggle implemented in PR [#176](https://github.com/marcosbrandi/Rockpedia/pull/176), merge `da9bd74`; public reads continue excluding deleted aliases. |
| RP-001.04 — Person activity-period editing | **Completed** | Editor selection/edit/save flow for dates, activity type, ongoing state and note, plus update-path validation and focused tests, implemented in PR [#177](https://github.com/marcosbrandi/Rockpedia/pull/177), merge `fd1e0eb`. |
| RP-001.05 — Artist LineUp member reads | Pending | Replace per-LineUp member requests in Artist detail/editor with a bounded batch/aggregate read; assert request count does not grow with LineUp count. |
| RP-001.06 — Release track reads | Pending | Replace the remaining per-ReleaseMedium HTTP Track-list requests in Release detail/editor with a bounded batch/aggregate API read; assert HTTP request count does not grow with medium count. PR #127 reduced database work inside each Track-list read by joining Track, RecordingVersion, Recording and Artist data, and its PostgreSQL query-count regression passed; it did not remove the one-HTTP-request-per-medium fan-out. Do not count the database-query optimization as closure of this separate UI/API request criterion. |
| RP-001.07 — Recording version reads | Pending | Batch RecordingVersion reads in ReleasesEditor; assert request count does not grow with Recording count. |
| RP-001.08 — Artist admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Artist, not only the first 50. |
| RP-001.09 — Person admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Person, not only the first 50. |
| RP-001.10 — Title admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Title, not only the first 50. |
| RP-001.11 — Song admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Song, not only the first 50. |
| RP-001.12 — Release admin editor reachability | Pending | Provide server-side pagination or bounded search so Admin can reach every Release, not only the first 50. |
| RP-001.13 — Person-credit relational tests | Pending | Add PostgreSQL-backed tests for the remaining Person-credit constraints/transactions not proven by the current EF Core InMemory tests. |
| RP-001.14 — Release/Recording relational tests | Pending | Add PostgreSQL-backed tests for the remaining Release/Recording constraints/transactions not proven by the current EF Core InMemory tests. |

This is the verified RP-001 gap set, counted in the closed Phase 1 denominator in the final recomputation register. Geographic normalization remains RP-002; the Evidence target/aspect scope decision remains in the Sources/Evidence workstream. Do not duplicate either in RP-001.

**Scope guard for previously merged work:** do not use adjacent feature delivery as evidence that a distinct RP-001 gap is closed. PR [#88](https://github.com/marcosbrandi/Rockpedia/pull/88) restores Genre, Role, TitleType, ReleaseFormat, PersonActivityType, Source and Evidence records, but does not add include-deleted recovery for ArtistAlias or PersonAlias. PR [#92](https://github.com/marcosbrandi/Rockpedia/pull/92) edits LineUp and LineUpMember periods, not PersonActivityPeriod. PR [#94](https://github.com/marcosbrandi/Rockpedia/pull/94) paginates the five public catalog list pages, not the five embedded Admin CRUD editors. PRs [#96](https://github.com/marcosbrandi/Rockpedia/pull/96) and [#97](https://github.com/marcosbrandi/Rockpedia/pull/97) add PostgreSQL coverage for Role/Genre restore constraints and TitleSong track constraints; they do not replace the still-missing Person-credit and Release/Recording relational suites. These distinctions were checked against the merged PR file lists and patches during this reconciliation.

**Phase 1 crosswalk — initial decomposition (28 of the 38 decomposed outcomes)**

The following separates the overlapping candidate groups. These are proposed acceptance outcomes, not additional delivered points. The source and test references in the candidate inventory remain evidence indexes; each outcome still needs an individual owner-scope and test-evidence check before it is counted.

| Source candidate | Distinct outcome | Counting boundary |
|---|---|---|
| P1-D04 | Title identity, core details and publication | Excludes track associations, credits, genres and LineUp membership editing. |
| P1-D04 / P1-D06 | TitleSong association lifecycle | Count once under P1-D06; includes ordering, removal and restoration. |
| P1-D04 / P1-D13 | TitleCredit lifecycle | Count once in contextual credits, not Title core. |
| P1-D04 | TitleGenre association lifecycle | Separate from Title identity and from the Genre catalog. |
| P1-D05 / P1-D13 | SongCredit lifecycle | Count once in contextual credits, not Song core. |
| P1-D05 | SongGenre association lifecycle | Separate from Song identity and from the Genre catalog. |
| P1-D08 | Recording lifecycle | Separate from RecordingVersion, Release, Medium and Track. |
| P1-D08 | RecordingVersion lifecycle | Separate from Recording identity and RecordingCredit. |
| P1-D08 | Release lifecycle | Separate from format, medium and track association maintenance. |
| P1-D08 | Release format and medium assignment | Distinguish assignment from the independently administered ReleaseFormat catalog. |
| P1-D08 | Track association lifecycle | Includes retaining the selected Song and RecordingVersion on edit. |
| P1-D08 / P1-D13 | RecordingCredit lifecycle | Count once in contextual credits, not Recording core. |
| P1-D11 | Artist alias administration | Deleted-alias recovery is the separate completed RP-001.02 criterion (PR #176). |
| P1-D11 | Person alias administration | Deleted-alias recovery is the separate completed RP-001.03 criterion (PR #176). |
| P1-D01 | Artist core identity and lifecycle | Count Artist descriptive fields and create/edit/publish workflow once; exclude Artist.Type (separate completed RP-001.01), alias recovery and the shared lifecycle/visibility outcome. |
| P1-D02 | Person core identity and lifecycle | Count Person birth-name, partial-date, place and biography fields plus core create/edit/publish; optional Artist association management is separate. |
| P1-D02 | Person-to-solo-Artist association management | Count link/unlink/replace of the optional individual-Artist association separately from Person identity and atomic solo creation. |
| P1-D03 | Atomic solo Person/Artist creation | Count the single transactional creation/rollback outcome once; do not duplicate it under the general Person and Artist lifecycles. |
| P1-D04 | Title-to-LineUp association | Count the optional same-Artist LineUp association separately from Title identity, LineUp identity and LineUpMember membership. |
| P1-D04 | TitleType eligibility rules | Count collection/rating eligibility behavior separately from TitleType catalog administration and Title core fields. |
| P1-D05 | Song core composition identity and lifecycle | Count canonical Song creation/edit/publication independently of Recording performances, SongGenre and SongCredit. |
| P1-D07 | LineUp core identity and lifecycle | Count LineUp record maintenance independently of member-period and role-assignment workflows. |
| P1-D07 | LineUpMember membership, period and role workflow | Count member association and period/role editing as one relationship workflow; shared Draft/Published/Archived visibility remains the separate cross-cutting outcome. |
| P1-D12 | Duplicate-record merge | Count preview, conflict detection and transactional execution as one end-to-end merge outcome because they use the same merge plan; do not count preview and execution twice. |
| P1-D14 | Person default-role assignments | Count default Role assignment maintenance separately from factual LineUp membership and contextual Title/Song/Recording credits. |
| P1-D15 | Bounded TitleSong display reads | Count the bounded UI/API display projection separately from TitleSong association CRUD and restore. |
| P1-D16 | Bounded Release Tracklist database reads | Count the fixed database-query projection separately from the remaining per-ReleaseMedium HTTP request fan-out in RP-001.06. |
| P1-D17 | Bounded alias-ambiguity reads | Count batched ambiguity lookup separately from alias administration, collision policy and deleted-alias recovery. |


The expanded rows above decompose the P1-D01–D17 candidate slices into distinct counting boundaries. Together with the five auxiliary catalogs and five public list pages below they form the 38 decomposed outcomes counted in the final register; RP-001.01–.14 are counted once as their own atomic criteria (alias recovery, admin reachability, fan-out and PostgreSQL evidence are distinct acceptance outcomes from the workflows above), and shared lifecycle/visibility is counted once. Candidate rows P1-D01–P1-D17 are not recounted.

**Phase 1 crosswalk — auxiliary catalogs and public navigation**

These are separate candidate outcomes, not newly awarded completion points. PR [#88](https://github.com/marcosbrandi/Rockpedia/pull/88) and its [exact-merge-SHA validation](https://github.com/marcosbrandi/Rockpedia/actions/runs/50678145310) provide implementation/CI evidence for deleted-record recovery. PR [#94](https://github.com/marcosbrandi/Rockpedia/pull/94) and its [exact-merge-SHA validation](https://github.com/marcosbrandi/Rockpedia/actions/runs/50793160964) provide implementation/CI evidence for public pagination. The public browser behavior still requires targeted runtime validation; build success alone does not establish it.

| Source | Distinct outcome | Evidence / boundary |
|---|---|---|
| P1-D09 | Genre administration | `GenresEditor.razor`, `GenreUseCases.cs`, `GenreStore.cs`; include deleted records, restore and live-name/alias collision protection. Genre assignments to Titles/Songs are separate. |
| P1-D09 | Role administration | `RolesEditor.razor`, `RoleUseCases.cs`, `CatalogStores.cs`; include deleted records, restore and live-name/alias collision protection. Contextual credit assignments are separate. |
| P1-D09 | TitleType administration | `TitleTypesEditor.razor`, `TitleTypeUseCases.cs`; include deleted records and restore with live-code collision protection. |
| P1-D09 | ReleaseFormat administration | `ReleaseFormatsEditor.razor`, `ReleaseRecordingUseCases.cs`; include deleted records and restore with live-code collision protection. Release assignment is separate. |
| P1-D09 | PersonActivityType administration | `ActivityTypesEditor.razor`, `PersonActivityUseCases.cs`; include deleted records and restore with live-code collision protection. Person activity-period editing is the separate completed RP-001.04 criterion (PR #177). |
| P1-D10 | Public Artist list navigation | `Pages/Artists.razor` and `Components/CatalogPagination.razor`; server-side paging and total count, search resets page. Admin reachability remains RP-001.08. |
| P1-D10 | Public Person list navigation | `Pages/Persons.razor` and shared pagination; preserve applied search/filter while paging and reset on search. Admin reachability remains RP-001.09. |
| P1-D10 | Public Title list navigation | `Pages/Titles.razor` and shared pagination; preserve applied search/filter while paging and reset on search. Admin reachability remains RP-001.10. |
| P1-D10 | Public Song list navigation | `Pages/Songs.razor` and shared pagination; preserve applied search/filter while paging and reset on search. Admin reachability remains RP-001.11. |
| P1-D10 | Public Release list navigation | `Pages/Releases.razor` and shared pagination; preserve applied search/filter while paging and reset on search. Admin reachability remains RP-001.12. |

Before counting, verify each outcome against the current source, applicable owner decisions and required tests. The current infrastructure test inventory includes Genre and Role restore suites, including PostgreSQL restore-conflict regressions; no dedicated TitleType, ReleaseFormat or PersonActivityType restore test file was identified. Inspect broader existing suites for equivalent assertions before treating those three catalog workflows as test-verified. Shared pagination mechanics are not a sixth public-list outcome. Catalog recovery is not evidence of alias recovery for Artist or Person. The exact-SHA CI links above establish automated validation, not browser acceptance or independent proof of every catalog invariant. The inspected test-project inventory contains only the infrastructure slice suites plus smoke tests in Application/Domain; `GenreIntegrationTests` directly covers Genre soft-delete listing and restore collision, and `RoleRestoreIntegrationTests` covers the corresponding Role behavior (with separate PostgreSQL restore suites). `ReleaseRecordingIntegrationTests` consumes seeded ReleaseFormat values but does not test its administrative lifecycle; `GenreIntegrationTests` consumes seeded TitleType values but does not test TitleType administration; `PersonCreditIntegrationTests` exercises Person activity-period behavior but does not establish PersonActivityType create/update/deactivate/restore coverage. Therefore the five auxiliary-catalog candidate outcomes are not uniformly test-verified: Genre and Role have focused lifecycle coverage, while TitleType, ReleaseFormat and PersonActivityType need focused assertions or an identified equivalent suite before being marked Completed.

**Phase 1 crosswalk — RP-001 gap mapping (not additional points by default)**

The 14 RP-001 findings must be mapped into the distinct outcomes above before any denominator is accepted. A gap is not automatically another point: alias recovery and editor reachability are separate acceptance outcomes; relational PostgreSQL suites are evidence gates attached to the relevant feature outcomes; gated work is excluded until explicitly authorized.

| RP-001 gap | Candidate outcome mapping | Counting treatment |
|---|---|---|
| RP-001.01 — Artist.Type | Owner-approved Artist.Type decision | **Completed** in PR #175 (empty database, no backfill, no inference from names or line-ups). Count once as its own criterion. |
| RP-001.02 — Artist alias recovery | P1-D11 Artist alias administration | Include-deleted read path and editor toggle implemented in PR #176. Separate UI/read-path criterion; completed. |
| RP-001.03 — Person alias recovery | P1-D11 Person alias administration | Include-deleted read path and editor toggle implemented in PR #176. Separate UI/read-path criterion; completed. |
| RP-001.04 — Person activity-period editing | Person activity-period workflow; not P1-D14 default-role assignments | Editor selection/edit/save flow implemented in PR #177. Separate UI workflow criterion; completed. Do not treat PersonActivityType catalog CRUD as activity-period editing. |
| RP-001.05 — Artist LineUp member reads | P1-D07 LineUpMember relationship area | Replace the per-LineUp HTTP requests in Artist detail/editor with a bounded batch/aggregate read; separate from membership/period/role editing; pending. |
| RP-001.06 — Release Track reads | P1-D08 Track/Release workflow | Replace one Track-list HTTP request per ReleaseMedium with a bounded batch/aggregate API read. Separate from P1-D16 database-query-count optimization; pending. |
| RP-001.07 — RecordingVersion reads | P1-D08 RecordingVersion/Release workflow | `ReleasesEditor.LoadVersionsAsync` issues one RecordingVersion list request per Recording; batch/aggregate this read and assert bounded request count; pending. |
| RP-001.08 — Artist Admin editor paging/search | P1-D01 Artist administration | Separate Admin editor paging/search criterion from P1-D10 public Artist pagination; the editor is fixed to the first 50 records; pending. |
| RP-001.09 — Person Admin editor paging/search | P1-D02 Person administration | Separate Admin editor paging/search criterion from P1-D10 public Person pagination; the editor is fixed to the first 50 records; pending. |
| RP-001.10 — Title Admin editor paging/search | P1-D04 Title administration | Separate Admin editor paging/search criterion from P1-D10 public Title pagination; the editor is fixed to the first 50 records; pending. |
| RP-001.11 — Song Admin editor paging/search | P1-D05 Song administration | Separate Admin editor paging/search criterion from P1-D10 public Song pagination; the editor is fixed to the first 50 records; pending. |
| RP-001.12 — Release Admin editor paging/search | P1-D08 Release administration | Separate Admin editor paging/search criterion from P1-D10 public Release pagination; the editor is fixed to the first 50 records; pending. |
| RP-001.13 — Person-credit relational tests | P1-D13 contextual Person credits | Required PostgreSQL evidence gate attached to the relevant credit outcome, not a separate feature point; currently pending. |
| RP-001.14 — Release/Recording relational tests | P1-D08 Release/Recording and P1-D13 RecordingCredit | Required PostgreSQL evidence gate attached to the relevant outcomes, not a separate feature point; currently pending. |

This mapping distinguishes public-list paging from Admin editor reachability, database query-count optimization from HTTP request fan-out, and catalog administration from related period/credit workflows. The remaining denominator review must still verify that every owner-approved active requirement maps to exactly one criterion and that no approved workflow is missing from P1-D01–D17 or this gap map.

**Phase 1 crosswalk — shared lifecycle and visibility (P2-13 / P2-18)**

Count the shared behavior once, not once per entity. This is a candidate outcome, not an additional completed point until the required coverage is reconciled.

- **Lifecycle:** `src/Rockpedia.Domain/Common/CatalogEntity.cs` implements Draft → Published → Archived → Published, preserves first publication, and treats soft deletion separately. Restore rejects merged records. `CatalogEntityConfiguration.cs` maps the status constraint, timestamps, deletion flag and concurrency token.
- **Visibility:** `ArtistQueryHandlers.cs` excludes deleted records and restricts non-admin access to Published; `ArtistStore.cs` and `CatalogStores.cs` show the corresponding list filters. These examples establish implementation, not exhaustive proof across all public query surfaces.
- **Test evidence:** `tests/Rockpedia.Domain.Tests/Common/CatalogLifecycleTests.cs` covers initial Draft, publish/archive/republish, invalid transitions and orthogonal soft deletion. `tests/Rockpedia.Application.Tests/Artists/ArtistHandlerTests.cs` covers public/admin visibility of Draft, Archived, Published and deleted Artists. Current source baseline validation: [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024).
- **Remaining verification:** reconcile public list/detail visibility tests for each other applicable entity against current source and exact-SHA validation. Check admin access and merged redirects separately. Domain tests and Artist-only application tests do not establish complete coverage across all query surfaces.
- **Additional implementation check:** `PersonUseCases.cs`, `TitleUseCases.cs` and `SongUseCases.cs` apply Published-only non-admin detail access, exclude deleted records, and pass admin visibility to searches; merged redirects check the survivor. This is static source evidence, not proof of equivalent automated coverage.
- **Release/Recording verification:** `RecordingQueryHandlers` and `ReleaseQueryHandlers` enforce Published-only public detail/list/search access and exclude deleted parent records. `ReleaseRecordingIntegrationTests.RecordingAndRelease_FullFlowWithInvariants` exercises a published Release/Recording public path, but the suite uses EF Core InMemory and does not prove PostgreSQL relational constraints or a Draft/Archived/deleted visibility matrix. `ReleaseTracklistBatchPostgresTests.TracklistReadUsesFixedQueryCountAndPreservesPublicAndAdminVisibility` verifies PostgreSQL tracklist filtering for unpublished Recording, Title and Artist rows, but not direct Release/Recording detail and list/search visibility. Add focused regression coverage for those parent-query surfaces, or identify equivalent existing tests, before counting the shared visibility outcome as fully covered.
- **Cross-cutting regression inventory (current master `5f59b46974cbe1455c7ad44d8cb4298558aadf03`):** `ArtistUseCaseIntegrationTests.CreatePublishSearch_CommitsAuditChainAndVisibility` covers Artist public search before/after publication; `PersonCatalogReadStoreTests.Handlers_HideUnpublishedPersonAndRejectInvalidPaging` and `Discography_UnionsTitleAndSongCredits_DeduplicatesTitles_AndAppliesVisibility` cover Person visibility and related projections; `CatalogReplicationIntegrationTests.FullCatalogFlow_PublishesAndListsWithVisibility` covers Title/Song visibility through TitleSong projections and public Title search. `ReleaseRecordingIntegrationTests.RecordingAndRelease_FullFlowWithInvariants` exercises a published Recording credit, Release search and public Track list, but uses EF Core InMemory; `ReleaseTracklistBatchPostgresTests.TracklistReadUsesFixedQueryCountAndPreservesPublicAndAdminVisibility` adds PostgreSQL coverage for Tracklist filtering of unpublished Recording/Title/Artist rows. The infrastructure test directory has no separate Release/Recording query-visibility test suite. Therefore the shared lifecycle/visibility candidate remains **Partial**: direct Release/Recording detail and paged list/search negative cases for Draft, Archived and soft-deleted parents are not evidenced by the inspected tests. Do not mark it Completed until these surfaces have focused regression coverage (PostgreSQL where relational behavior is relevant) or equivalent existing tests are identified.
- **Remaining test reconciliation:** inspect public detail, list/search and relationship-query tests for every applicable entity, including Release/Recording, and distinguish source enforcement from automated regression proof. A source filter alone is not test evidence.
- **Boundary:** PostgreSQL competing-writer behavior remains P0-11; entity-specific CRUD, merge and relationship behavior remain their own criteria. Do not count those outcomes again here.

**Denominator-repair record (closed for Phase 1 by the 2026-12-31 recomputation register):**

1. Validate the expanded decomposition against every owner-approved active catalog invariant/workflow; add any missing outcome, split any remaining compound criterion, and ensure each requirement maps to exactly one criterion.
2. Cross-check the resulting criteria against the owner decision register (including Q decisions and P1-A to P1-D), current Domain/Application/Infrastructure/API/UI code, EF mappings/migrations and both unit and PostgreSQL tests.
3. Mark domain-approved but not yet authorized implementation as gated rather than silently counting it as active delivery; record explicit owner authorization before admitting each new implementation slice.
4. Assign every active criterion to one phase only, retain exact evidence for Completed/Partial states, and exclude parked/deferred work until explicitly re-scoped.
5. Reconcile the final denominator with README and Issue #149, then calculate only when a second reviewer can reproduce it.

**Phase 1 closure condition:** every approved entity, relationship and invariant has an atomic acceptance criterion; all criteria are Completed with integrated implementation and required tests, and the administrative workflows can reach and maintain all applicable records.

### Phase 2 — Sources, evidence and reference data
**Progress: 5.5/12 = 45.8%** (5 Completed, 1 Partial, 6 Pending; atomic register in the final section). P2-P01/P2-P02 undecided owner scope counts as Pending decision criteria.

**Verified implemented slices on master**

| Candidate criterion | Acceptance outcome | Status | Implementation / exact validation evidence |
|---|---|---|---|
| P2-D01 — Source catalog lifecycle | Admin can create/edit Sources, activate/deactivate them, soft-delete and restore them; public reads exclude inactive/deleted Sources and evidence backed by inactive Sources. | **Completed** | src/Rockpedia.Domain/Catalog/SourceEvidence.cs, src/Rockpedia.Application/Sources/SourceUseCases.cs, src/Rockpedia.Infrastructure/Catalog/SourceStore.cs; SourceHandlerTests covers admin-only creation, visibility and restore; current master exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P2-D02 — Typed claim-specific Evidence | Evidence links one Source to exactly one typed target: LineUpMember, TitleCredit, SongCredit, RecordingCredit or PersonActivityPeriod. Note/Locator are optional; the domain and database enforce one target; evidence remains optional for manual catalog CRUD. This criterion covers the five implemented target types only; any additional V1 assertion aspects remain separately gated by P2-P01/P2-P02. | **Completed** | src/Rockpedia.Domain/Catalog/SourceEvidence.cs and migration 20261213040358_SourceEvidence; SourceEvidenceTests and SourceHandlerTests; current master exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P2-D03 — Evidence administration and visibility | Admin can add, edit, soft-delete, locate deleted Evidence and restore it; public reads expose only Evidence attached to visible facts and active Sources. | **Completed** | CatalogSourceEndpoints, SourceUseCases, SourceStore, EvidenceSection; SourceHandlerTests.SoftDeletedEvidenceAndSource_AreVisibleOnlyToAdminWhenRequested_AndRestorable and EvidenceVisibilityBatchPostgresTests; current master exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P2-D04 — General bibliographic CatalogReference | Artist, Person, Title and Song detail pages support general Source references independently of claim-specific Evidence; exactly one typed target FK is enforced, with audited Admin add/edit/delete/restore and public visibility rules. | **Completed** | CatalogReference, CatalogReferenceUseCases, CatalogReferencesSection and the four detail pages; PostgreSQL typed-FK/active-uniqueness test CatalogReferencePostgresTests; merged PR [#90](https://github.com/marcosbrandi/Rockpedia/pull/90), exact-SHA CI [run #50688320835](https://github.com/marcosbrandi/Rockpedia/actions/runs/50688320835). |
| P2-D05 — Bounded Evidence visibility reads | Evidence target visibility is resolved in bounded batch queries across the five supported target types, rather than one database lookup per Evidence row. | **Completed** | PR [#129](https://github.com/marcosbrandi/Rockpedia/pull/129), merge `1c313a6e93ad350af13da43f63fce53e6f550d59`; PostgreSQL query-count regression and exact-SHA validation [run #52019577588](https://github.com/marcosbrandi/Rockpedia/actions/runs/52019577588). |

**Pending — owner scope and acceptance gates**

| Candidate criterion | Status | Verifiable closure condition |
|---|---|---|
| P2-P01 — Evidence assertion coverage | **Pending — owner scope decision** | Decide whether V1 requires Evidence for LineUp existence/name and formation dates, and direct Artist/Person/Title/Song identity or biographical assertions, in addition to the five currently implemented relationship targets. Define the required assertion aspects for each approved target before changing schema or contracts. A generic CatalogReference does not prove an individual fact. |
| P2-P02 — Provenance review metadata | **Pending — scope reconciliation** | Reconcile the owner-approved direction for assertion aspect, stance, categorical confidence, review status/reviewer and disputed/rejected evidence with the simpler current Evidence model (Source + one typed target + optional Note/Locator). Do not add fields or tables until the exact V1 acceptance scope is approved and mapped. |
| P2-P04 — Evidence relational-constraint regression | **Pending** | Add a PostgreSQL-backed regression that deliberately violates the Evidence exactly-one-target check and each typed FK, proving the migration constraints reject invalid targets. The migration has the check/FKs, but the current test inventory does not identify this direct constraint test. |
| P2-P03 — Architecture documentation | **Partial** | Replace stale claims that Source/Evidence implementation is still open with the verified current model, implementation limits and the explicit unresolved decisions; preserve the original proposal as historical context. |

**Parked dependency:** RP-002 geographic normalization remains behind RP-001 and is not an active Phase 2 criterion. Issue #71 and PR #65 remain parked; do not resume or count geographic-catalog work without explicit reprioritization. The approved Person V1 model uses place text plus ISO country codes and explicitly has no Place entity; do not infer a different domain model from the parked RP-002 label.

**100% criterion:** all owner-approved V1 provenance assertions and aspects are represented by typed relationships, the Source/Evidence/CatalogReference CRUD and visibility workflows meet their acceptance tests, and the architecture documentation matches the integrated implementation. Parked RP-002 work is excluded from the active Phase 2 denominator.

### Phase 3 — Images and media
**Progress: 4/6 = 66.7%** (4 Completed, 0 Partial, 2 Pending). Gallery restore is explicitly gated/undecided and excluded until the owner admits it as an active criterion.

**Verified implemented slices on master**

| Candidate criterion | Acceptance outcome | Status | Implementation / exact validation evidence |
|---|---|---|---|
| P3-D01 — Image ownership and metadata | Catalog images belong to exactly one supported owner type (Artist, Person or Title) and retain content type, size, dimensions, credit, upload identity/time and content-derived ETag. | **Completed** | CatalogImage domain model, ImageConfigurations and CatalogImages migration; current master exact-source build/test validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P3-D02 — Upload and replacement | Admin upload validates image bytes/type/size, generates a content-addressed storage key, audits metadata without embedding image bytes, and replacement soft-deletes the previous live primary image. | **Completed** | ImageUseCases; ImageHandlerTests.Upload_AdminOnly_StoresBytesAndAuditsMetadata, Upload_RejectsNonImageMismatchedTypeAndOversize and Replace_SoftDeletesPrevious_KeepsOneLive; current master exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P3-D03 — Gallery management | Admin can add images, update captions/credit, reorder, select the primary image and soft-delete entries; public reads respect owner publication state. | **Completed** | CatalogImage domain methods and CatalogImageEndpoints; ImageHandlerTests.Gallery_AddReorderSetPrimaryUpdateAndRemove and Gallery_ListHiddenWhileOwnerUnpublished; current master exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |
| P3-D04 — Local disk storage adapter | Image bytes are stored through the IImageStorage abstraction using validated content-addressed keys; identical bytes are idempotent and path traversal is rejected. | **Completed** | LocalDiskImageStorage and LocalDiskImageStorageTests.SaveOpenDelete_RoundTrips / InvalidKeys_AreRejected; current master exact-source validation [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). |

**Pending operational acceptance**

| Candidate criterion | Status | Verifiable closure condition |
|---|---|---|
| P3-P01 — Runtime upload/download and persistence | **Pending** | Execute the actual Aspire application workflow: upload through the API/UI, retrieve the image through the public content endpoint, restart the application/container without deleting the persistent data location, and verify the same bytes/ETag remain available. Unit tests and image builds alone do not prove this runtime sequence. |
| P3-P02 — Image backup and recovery | **Pending** | Document the accepted image-data backup/retention policy and demonstrate restoration of image bytes together with the matching CatalogImage metadata. Keep this as an operational acceptance item, not a provider-selection task. |

**Scope note:** the domain entity exposes a Restore method, but no restore command/endpoint was identified in the current application API. Gallery restore is therefore not counted as delivered; confirm whether it is an approved V1 requirement before adding an active acceptance criterion.\n\n**Dependency boundary:** image suggestions originating from ingestion/agents belong to Phase 7's proposal/review/approval workflow. They are not required for completion of the already-delivered manual Admin image CRUD and must not introduce ingestion-specific work into this phase.

**100% criterion:** all manual image CRUD and gallery operations pass their tests; actual upload/download and persistence survive the runtime restart test; image bytes and metadata are recoverable under the accepted backup policy.

### Phase 4 — Query, search and navigation
**Progress: 14.5/20 = 72.5%** (12 Completed, 5 Partial, 3 Pending; closed atomic denominator in the final recomputation register).

**Verified implemented slices on master**

| Candidate criterion | Acceptance outcome | Status | Implementation / exact validation evidence |
|---|---|---|---|
| P4-D01 — Global catalog search | Server-side search covers Artist, Person, Title and Song, includes Artist/Person aliases, respects publication visibility, groups results by type and pages each type independently. | **Partial** | GlobalSearchQueries, GlobalSearchReadStore, GlobalSearch.razor; merged PR [#53](https://github.com/marcosbrandi/Rockpedia/pull/53). Reconciled 2027-01-02: Search remains a standalone `/search` page until UI-03; the entity-type filter and per-group counts are integrated in PR #194 (UI-04); expandable previews remain UI-05. |
| P4-D02 — Artist Discography and Songbook | Server-side, separately paginated Artist Title discography and Songbook projections, with public visibility rules and relevant appearances. | **Partial** | ArtistCatalogQueries, ArtistCatalogReadStore, ArtistDetail; merged PR [#39](https://github.com/marcosbrandi/Rockpedia/pull/39), exact-SHA validation [run #49679786060](https://github.com/marcosbrandi/Rockpedia/actions/runs/49679786060). |
| P4-D03 — Person Discography and Songbook | Server-side, separately paginated Person discography and Songbook projections, including contextual credit roles and Title appearances. | **Partial** | PersonCatalogQueries, PersonCatalogReadStore, PersonDetail; merged PR [#45](https://github.com/marcosbrandi/Rockpedia/pull/45), exact-SHA validation [run #49695738781](https://github.com/marcosbrandi/Rockpedia/actions/runs/49695738781). |
| P4-D04 — LineUp Discography and Songbook | Server-side, separately paginated LineUp discography and Songbook projections based on the approved LineUp/LineUpMember model and explicit Title association. | **Partial** | LineUpCatalogQueries, LineUpCatalogReadStore, LineUpDetail and Title.LineUpId; merged PR [#48](https://github.com/marcosbrandi/Rockpedia/pull/48), exact-SHA validation [run #49814119751](https://github.com/marcosbrandi/Rockpedia/actions/runs/49814119751). |
| P4-D05 — Multi-genre ranked filters | Dashboard/ranking filters support multiple Genres, OR/AND semantics and optional inclusion of subgenres, using server-side filtering. | **Partial** | Merged PR [#56](https://github.com/marcosbrandi/Rockpedia/pull/56), exact-SHA validation [run #49920132611](https://github.com/marcosbrandi/Rockpedia/actions/runs/49920132611). |

Core public Artist/Person/Title/Song/Release list pagination is tracked under Phase 1 (P1-D10); it is not counted a second time here.

**Pending browser and cross-screen reconciliation**

| Candidate criterion | Status | Verifiable closure condition |
|---|---|---|
| P4-P01 — Search/filter/navigation consistency | **Pending** | Audit each relevant screen for consistent filter semantics, sort order, pagination reset/preservation, canonical links, visibility rules, URL/back-button state and drill-down context. Record the screen-by-screen matrix and add regression tests only for confirmed gaps. |
| P4-P02 — Browser acceptance | **Pending** | Validate the complete search, filter, detail, Discography and Songbook journeys in a real browser, including narrow viewport behavior and navigation/back-button behavior. CI build/unit tests do not satisfy this gate. |

**100% criterion:** all approved search and navigation workflows are consistent across screens, server-side and independently paginated where applicable, with confirmed gaps closed and browser acceptance evidence recorded.

### Phase 5 — Collection, ratings and user participation
**Progress: 7.5/16 = 46.9%** (5 Completed, 5 Partial, 6 Pending; closed atomic denominator in the final recomputation register).

**Verified implemented slices on master**

| Candidate criterion | Acceptance outcome | Status | Implementation / exact validation evidence |
|---|---|---|---|
| P5-D01 — Title ratings | A user can create/update one current 1–5 rating for an eligible canonical Title; summaries expose average, count and the caller's own score, and visitors cannot submit ratings. | **Completed** | CommunityUseCases, Community domain model and TitleCommunityPanel; CommunityHandlerTests covers score validation, TitleType eligibility, summary and visitor denial; merged PR [#19](https://github.com/marcosbrandi/Rockpedia/pull/19), exact-SHA validation [run #49058025833](https://github.com/marcosbrandi/Rockpedia/actions/runs/49058025833). |
| P5-D02 — Independent Song ratings | Song ratings use the canonical Song identity independently of Title ratings, with the same 1–5 scale and separate summary/ownership behavior. | **Completed** | SongRating domain/use cases, SongCommunityPanel and SongRating migration; merged PR [#62](https://github.com/marcosbrandi/Rockpedia/pull/62), exact-SHA validation [run #49934780018](https://github.com/marcosbrandi/Rockpedia/actions/runs/49934780018). |
| P5-D03 — Private Title collection | A user can add a canonical Title to Owned or Wishlist, maintain a personal note, list their collection and remove an entry; reads and writes are scoped to the owner. | **Partial** | CollectionItem, CommunityUseCases and MyCollection; CommunityHandlerTests.Collection_SetListAndRemove_IsPrivateToOwner; PR [#19](https://github.com/marcosbrandi/Rockpedia/pull/19). Downgraded 2026-12-31: personal-note limit is 1,000 characters in code vs the approved 2,000 (COM-04). |
| P5-D04 — Community comments | Users can add and edit their own comments on supported catalog targets; Admin can hide/unhide; public lists exclude hidden comments and comments on unpublished targets are not exposed. | **Partial** | Comment domain/use cases and community components; PR [#19](https://github.com/marcosbrandi/Rockpedia/pull/19). Downgraded 2026-12-31: no one-current-comment-per-user/target guarantee, body limit 4,000 vs approved 2,000, ordering/pagination/URL rules incomplete (COM-01–COM-03). |
| P5-D05 — Ranking thresholds and preview | Admin can maintain ordered threshold tiers and preview ranking results using unsaved threshold values without persisting them. | **Partial** | RankingSettingsUseCases, RankingThresholdTier, RankingSettings page and PR [#62](https://github.com/marcosbrandi/Rockpedia/pull/62). Downgraded 2026-12-31: approved explanatory copy, current counts and named effective tier are missing, and the page lives under `/admin/settings/rankings`, contradicting the same-routes rule (DASH-11/DASH-12). |
| P5-D06 — Local identity mapping foundation | The application can idempotently map an issuer/subject pair to one local user record, without implementing a parallel local password system. | **Completed as a local foundation only** | LocalUser and CommunityUseCases.GetOrCreateLocalUser; CommunityHandlerTests.GetOrCreateLocalUser_ReturnsExistingForSameIdentity. This does not mean Auth-Gateway is integrated or that production identity is validated. |

**Pending identity and authorization gates**

| Candidate criterion | Status | Verifiable closure condition |
|---|---|---|
| P5-P01 — Auth-Gateway-backed user identity | **Pending — Phase 8 dependency** | Integrate the approved Auth-Gateway contract, validate issuer/subject and map them to LocalUser; verify session/logout/revocation behavior against the current Auth-Gateway implementation. |
| P5-P02 — Real per-user isolation | **Pending** | Prove with real authenticated users that each User can read/write only their own ratings, collection entries and personal notes; Admin moderation must not grant access to another user's private collection. Application unit tests with synthetic ActorContext are not an end-to-end identity test. |
| P5-P03 — Reports and expanded moderation | **Parked** | Related implementation remains in Draft PR [#65](https://github.com/marcosbrandi/Rockpedia/pull/65) and Issue #71. It is not integrated on master and must not count as delivered or resume without explicit reprioritization. Basic comment create/edit/hide/unhide is already delivered by PR #19. |

**100% criterion:** Title/Song ratings and private collections pass end-to-end tests with Auth-Gateway-backed identities and verified ownership isolation. Parked reports/moderation scope remains excluded until explicitly reprioritized.

### Phase 6 — Dashboard and statistics

**Progress: 21.5/34 = 63.2%** (16 Completed, 11 Partial, 7 Pending; delivered core D6-01–D6-16 plus DASH/D6 gap criteria in the final register).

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
- Additional visual redesign, dashboard component and profile work from Issue #66 is sequenced after RP-001 and UI/basic-functionality completion; evaluate the Maanfee MudBlazor dashboard template then (reference PR #178 remains open/unmerged).

**Architecture constraint:** SSE is the exclusive approved server-to-browser live-update transport. SignalR is rejected and must not be reintroduced as a fallback, optional adapter or rollback path. See [ADR-006](decisions/ADR-006-live-ui-updates-sse.md).

**Important:** the Dashboard's functional foundation is integrated on master. It is incorrect to describe the Dashboard as not yet existing.

### Phase 7 — Intelligent ingestion and agents
**Progress: 11.5/19 = 60.5%** (9 Completed, 5 Partial, 5 Pending; UI-02, P7-01–P7-14 and ING-01–ING-04 in the final register).

**Delivered on master**
- Duplicate-candidate search for Person, Title and Song is batched by entity type, preserving per-term limits and explicit duplicate references; this is a bounded-query improvement, not completion of the ingestion approval workflow (PR [#130](https://github.com/marcosbrandi/Rockpedia/pull/130), merge `a21fec53821ee3dbf0005cd68a68a77c85e3c893`, exact-SHA post-merge validation [run #52142919014](https://github.com/marcosbrandi/Rockpedia/actions/runs/52142919014)).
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
**Progress: 5.5/20 = 27.5%** (5 Completed, 1 Partial, 14 Pending; Auth-Gateway/MusicHub/AI-Gateway/Sentinel criteria in the final register). Completed rows are contract/direction/adapter criteria, not runtime integration.

**Auth-Gateway**
- Architectural decision and integration contract documented.
- Runtime authentication integration, token/issuer/subject validation and local identity mapping are still pending. Rockpedia-local roles, permissions and authorization are owned and enforced by Rockpedia; they are not Auth-Gateway responsibilities or dependencies.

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
**Progress: 7.5/41 = 18.3%** (4 Completed, 7 Partial, 30 Pending; P9/ADM-10/AUD criteria in the final register).

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| P9-01 | The integrated local DEV composition uses one shared PostgreSQL container with a separate database and least-privilege database user for each participating application (AI-Gateway, Auth-Gateway and Rockpedia). | **Pending** | Rockpedia's current AppHost defines two Rockpedia databases; the integrated cross-repository resource composition and isolated per-application users are not yet established. See [ADR-005](decisions/ADR-005-aspire-docker-development.md) and the target architecture. This criterion was moved from Phase 0 because it is a cross-service runtime integration, not a single-project foundation criterion. |


**Delivered**
- CI for build, tests and Docker image construction.
- Health endpoints and Docker/Aspire scaffold.
- Change auditing and access logs/administrative screens.
- Documented policy not to use the Development scaffold as production configuration.

**Pending**
- Auth-Gateway authentication integration and Rockpedia-local authorization by roles/ownership.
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
| 9 | RP-009 | Auth-Gateway authentication integration and Rockpedia-local authorization | 9 | Pending | Large |
| 10 | RP-010 | Integrated runtime and HML/PRD preparation with shared architecture | 9 | Pending | Large |
| 11 | RP-011 | Future Sentinel integration for Title/Release | 8 | Planned | Large |
| 12 | RP-012 | Dashboard visual redesign — Issue #66 | 6 | Deferred | Medium |

The order above is the pre-reconciliation proposal, retained for the owner priority review after this synchronization; it is not the current execution order and does not override the owner sequencing for UI/basic functionality, Issue #66, or Phases 7/8/9.

**RP-001 current-state checkpoint (2026-12-28).** The focused static reconciliation is documented in [catalog-closure-audit-reconciliation.md](architecture/catalog-closure-audit-reconciliation.md). PR [#145](https://github.com/marcosbrandi/Rockpedia/pull/145) merged at `fae1d9324964ae61eaec9c09d0529f8ae2dc65ea`. Exact PR-head validation [run #979](https://github.com/marcosbrandi/Rockpedia/actions/runs/52167211455) passed all eight jobs; exact-SHA post-merge validation [run #980](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024) passed all eight jobs; automated cleanup [run #37](https://github.com/marcosbrandi/Rockpedia/actions/runs/52169061480) succeeded and the source branch was confirmed absent. The audit was static: it changed no application code, schema or migration and did not perform browser/runtime validation. No functional progress percentage changed.

The application-code audit baseline was `256812754aebb7d72cd7351dd43ef6ee85a4172f`. At the time of that static audit, `master` was `db7ed044efba7d173350cd7e86a31d024d865345`; the intervening commits to the current audited `master` `5f59b46974cbe1455c7ad44d8cb4298558aadf03` changed documentation, project memory and GitHub Actions workflows only, with no application-code changes. The findings therefore remain applicable to the current application code.

The RP-001 implementation queue is decomposed into criteria RP-001.01–RP-001.14 in Phase 1 above. RP-001.01–.04 are completed (PRs #175–#177). Execute the remainder in dependency order: the three bounded-read fixes (.05–.07); then the five administrative reachability fixes (.08–.12); finally the two PostgreSQL relational-test gaps (.13–.14). Each completed criterion requires its own integrated code/test evidence and exact-SHA validation. The Evidence target/aspect decision is tracked under Phase 2, not RP-001.

RP-001 remains **In progress**. PR #145 reconciled the static audit; it did not authorize any implementation work above. RP-002 remains behind RP-001 in the project queue.

## 4. Parked or deferred work — excluded from the active backlog

| Item | Status | Notes |
|---|---|---|
| PR #65 — comments and reports | **Parked / Draft / not merged** | Implementation and CI exist on the PR branch, but they do not count as delivered on master. Do not resume without explicit reprioritization. |
| Issue #71 — moderation completion | **Backlog / no active work** | Related to PR #65. Preserve the pending work; do not move it into the main queue. |
| Issue #66 — Dashboard redesign | **Sequenced** | Owner direction 2026-12-31: after RP-001 and UI/basic-functionality completion (Issue #180); evaluate the Maanfee MudBlazor dashboard template then. The functional Dashboard already exists; this is its visual/fidelity evolution. |
| Codespaces runtime | **Deferred for targeted validation** | Configuration/documentation exists; do not claim that the environment was successfully executed. |

## 5. Delivery history

See [Project History](project-history.md) for the chronological record of merged deliveries. Historical deliveries do not establish completion of the active acceptance criteria.

## 6. Measurement and governance rules

1. A percentage only increases when a verifiable deliverable is completed; documentation or build CI alone does not close functionality.
2. Functionality in an open/Draft PR does not count as completed on master.
3. Each activity must have acceptance criteria and evidence: merge, tests, CI on the exact SHA and, where applicable, runtime/browser validation.
4. **A green build does not mean runtime has been validated.** Local runtime does not mean production readiness.
5. One main activity at a time; do not open parallel workstreams without need.
6. Do not resume PR #65 or Issue #71 without explicit reprioritization.
7. Execute the Dashboard redesign (#66) only in its owner-sequenced position: after RP-001 and UI/basic-functionality completion.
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

- [Project history](project-history.md) — dated deliveries and validation records.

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

## Historical updates

Dated roadmap updates are preserved in [Project History](project-history.md).

## Owner-decision reconciliation (2026-12-31)

A full reconciliation of owner decisions in `PROJECT_MEMORY.md` and `docs/architecture/*` against this roadmap and the code on `master` `5d663fa`, refreshed against `dd0518f` after PR #184 found a systemic failure: this roadmap was never a decomposition of the owner's decisions. Conceptual decisions from 2026-12-06/08/11/12 lived in project memory and architecture documents but many never became atomic roadmap criteria, so they were absent from every denominator and percentage. Three failure classes were confirmed: (1) decided but not in the roadmap and not implemented; (2) implemented but still listed Pending/Missing here; (3) marked Completed while silently diverging from the approved requirement. Tracked by [Issue #180](https://github.com/marcosbrandi/Rockpedia/issues/180).

**Counting rule:** each criterion below is counted exactly once, in exactly one phase, assigned before any percentage is recomputed. Parked work (PR #65 / Issue #71) stays excluded until explicitly reprioritized. Recording a final-phase criterion here does not authorize starting Phase 7/8/9 work before the UI and basic functionality are complete (owner direction, 2026-12-31).

### Implemented since the stale snapshot (class 2 — corrected above)

| Item | Status | Evidence |
|---|---|---|
| RP-001.01 Artist.Type | **Completed** | PR #175, merge `f02b176` |
| RP-001.02/.03 Artist/Person alias recovery | **Completed** | PR #176, merge `da9bd74` |
| RP-001.04 Person activity-period editing | **Completed** | PR #177, merge `fd1e0eb` |
| UI-01 Main form tabs shell (Phase 4; Home = Dashboard, Artist, Person, Title, Song, Search above detail content, same routes for Visitor/User/Admin) | **Completed** | PR #181, merge `460d0d4`; `MainFormTabs.razor`. Search content is integrated in the Home-level Search tab by UI-03 |
| UI-02 Agents tab, Admin-only (Phase 7) | **Completed** | PR #182, merge `5d663fa`; visible only in admin mode |
| UI-06–UI-10 Entity detail tabs and role visibility (Phase 4) | **Completed** | PR #184, merge `dd0518f`; Artist/Person/Title/Song detail tabs, bounded Title Releases/Formats, Song Titles and Person Artists reads; ordinary users hide empty relationship tabs, Admin sees all tabs |
| Responsive application shell and shared Artist/Person/Title/Song form layout | **Completed** | PR #192, squash merge `56be912`; exact-SHA post-merge validation [run #1738](https://github.com/marcosbrandi/Rockpedia/actions/runs/53151570563); responsive browser checks at 320px, 375px and 600px. Layout coverage only; no full CRUD/editor-interaction claim. |

### Atomic criteria — UI, navigation, search (Phase 4 unless noted)

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| UI-03 | Search is the Home-level Search tab inside the single tabbed wireframe, not a standalone page or modal; top-bar submission lands on that tab with the query preserved. | **Completed** | PR [#195](https://github.com/marcosbrandi/Rockpedia/pull/195), squash merge `b9b8ef5bcf88544801641d4b66677d27a5bac8e5`; exact-SHA post-merge validation [#53296528843](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528843), drift [#53296528819](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528819), governed cleanup [#53296983059](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296983059). Header and legacy `/search` query preserved; dashboard data/SSE inactive on Search tab |
| UI-04 | Search results can be filtered by entity type (Artist/Person/Title/Song), with per-group counts. | **Completed** | PR [#194](https://github.com/marcosbrandi/Rockpedia/pull/194), merge `448712e88928142ef22caa6d47e3e42b56ead67c`; exact-SHA post-merge validation [#53288016853](https://github.com/marcosbrandi/Rockpedia/actions/runs/53288016853); governed cleanup [#53288487043](https://github.com/marcosbrandi/Rockpedia/actions/runs/53288487043) |
| UI-05 | Every record list uses the global expandable-list standard: at most one row expanded, compact read-only preview, expand control distinct from navigation, canonical name opens the full detail page. Applies to catalog lists, detail-tab lists and search results. | **Pending** | No row-expansion component anywhere in the Web project; lists are plain tables |
| UI-06 | Artist detail tabs: Info, Line-up, People/Roles, Titles, Songbook, References. | **Completed** | Integrated in PR #184, merge `dd0518f` |
| UI-07 | Person detail tabs: Info, Artists, Titles, Songbook, References. | **Completed** | Integrated in PR #184, merge `dd0518f` |
| UI-08 | Title detail tabs: Info, Songs, Line-up, Credits, Releases/Formats, References. | **Completed** | Integrated in PR #184, merge `dd0518f` |
| UI-09 | Song detail tabs: Info, Titles where it appears, Credits, References. | **Completed** | Integrated in PR #184, merge `dd0518f` |
| UI-10 | Role-based tab visibility: ordinary users do not see empty relationship tabs (Info always visible); Admin always sees every tab with its create action or empty-state guidance. | **Completed** | Integrated in PR #184, merge `dd0518f` |
| UI-11 | Canonical Artist/Person/Title/Song names always link to their detail pages, consistently across lists, tables, credits, memberships, search and drill-downs. | **Partial** | Implemented in details/search/dashboard; inert names remain (e.g. dashboard Artist names, track artists, Title's Artist) |
| UI-12 | Tag Box multi-select filter pattern where approved: removable chips, option search, multi-select without closing, clear-all; server-side filtering. | **Partial** | Genre filter is a plain multi-select without chips |
| UI-13 | Discography/Songbook lists support filter and sort in addition to server-side pagination. | **Partial** | Pagination exists; filter/sort do not. Downgrades P4-D02–P4-D04 |
| UI-14 | Main catalog lists support sort UI, URL-preserved list state and consistent empty states. | **Partial** | Not uniform across the five lists |
| UI-15 | Public detail pages show only "Last updated {date}" (no actor), derived from the last successful change; seed/imported records show "Imported". | **Pending** | No occurrence in the Web project (P2-16) |
| UI-16 | Admin detail header shows last-modified/created timestamp and typed actor (human display name, `Agent: {name}`, `Integration: {name}`, `System job: {name}`, "Former user"), linking to a History tab. | **Partial** | History is a section, not a tab; actor shown as a raw ID |

### Atomic criteria — dashboard (Phase 6)

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| DASH-01 | Dashboard filter by Artist. | **Partial** | Query/API accept `artistId`; UI control and URL state missing |
| DASH-02 | Dashboard year-range filter (not only a single decade). | **Partial** | Query/API accept `yearFrom/yearTo`; UI has decade only |
| DASH-03 | Every dashboard indicator drills down to its filtered record set, preserving active filters and ranking context; sections expand in place and to a full page. | **Partial** | Cards link to unfiltered lists or nowhere; no full-page drill-down |
| DASH-04 | Full ranked pages for Artists/Titles/Songs sortable by average, VoteCount, name and year. | **Partial** | Ranking page covers Titles only, without the approved sorts |
| DASH-05 | Authenticated users' dashboard preferences persist; Visitors keep URL/session state only. | **Pending** | No persistence (depends on real identity, Phase 8/9) |
| DASH-06 | Real charts (MudBlazor chart components) instead of CSS bars. | **Pending** | No `MudChart` in the Web project; evaluate the Maanfee dashboard template (owner reference, 2026-12-31) when UI work resumes |
| DASH-07 | Covers/photos in dashboard rankings. | **Pending** | Rankings render text only |
| DASH-08 | Live refresh never reorders a list mid-interaction. | **Pending** | SSE live updates exist; the anti-reorder guard is not evidenced |
| DASH-09 | Top Songs metric and labels match the approved independent Song rating; one consistent rating scale across panels, dashboard and rankings. | **Partial** | Home labels Songs "pooled from Titles", contradicting independent SongRating; scale presentation is inconsistent |
| DASH-10 | Contextual Genre dimension for Song rankings behaves as approved (direct vs contextual, OR/AND, subgenres). | **Partial** | Verify against step-3.4 semantics and record evidence |
| DASH-11 | Ranking Settings shows the approved explanatory copy, current community counts and the named effective tier. | **Partial** | Tiers/preview exist; guidance/counts/effective-tier naming missing. Downgrades P5-D05 |
| DASH-12 | Ranking Settings obeys the same-pages/routes rule for Admin/User/Visitor (no separate `/admin` area). | **Partial** | Page is `/admin/settings/rankings`, contradicting the owner rule |

### Atomic criteria — Admin, users, permissions (ADM-01–ADM-07 assigned to Phase 5; ADM-08–ADM-09 to Phase 8; ADM-10 to Phase 9; final-phase sequencing applies)

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| ADM-01 | Local user-administration area for Admin, entered via the upper-right user-administration icon, distinct from Sign in/Register; manages Rockpedia-local profiles only, never Auth-Gateway credentials. | **Pending** | Decided 2026-12-06; no UI, endpoint or roadmap item existed before this section |
| ADM-02 | Admin role assignment (User/Admin) with audit; no custom roles; Visitor is anonymous with no persisted profile. | **Pending** | Only a boolean `ActorContext.IsAdmin` exists; no persisted role/status |
| ADM-03 | Admin suspend/reactivate of local users with reason and audit; suspension removes writes, keeps Visitor-level read, and never suspends the central Auth-Gateway account. | **Pending** | Not implemented |
| ADM-04 | First-Admin bootstrap via configured `Bootstrap:AdminEmail`: email is only a bootstrap selector, identity remains the validated `(iss, sub)` pair, no promotion by email afterwards, no account linking/merging by email. | **Pending** | Decided and documented; not implemented |
| ADM-05 | Persisted local user role/status/email model supporting ADM-01–ADM-04 and the Active/Pending/Suspended/Deleted lifecycle. | **Partial** | `LocalUser` identity mapping exists (P5-D06); role/status persistence does not. Open lifecycle decisions RUL-02/05/06/07/08/09/11 must be closed first |
| ADM-06 | P2-14 permission matrix enforced end-to-end: User writes only own ratings/collection/comments/reports; Admin additionally owns catalog CRUD, moderation, report review, audit/access logs, settings and role assignment; no impersonation; ownership violations answer as not-found. | **Partial** | Checks are diffuse and the actor is fabricated in Development; comment ownership returns Forbidden instead of NotFound; reports/suspension do not exist |
| ADM-07 | Admin edit/action buttons appear in each form only for Admin and are hidden from User/Visitor, on the same pages/routes. | **Partial** | Current Development-only toggle is temporary scaffolding, not the product Admin role. Owner clarification (2027-01-01): Admin authorization and visibility must be environment-independent; real role-based visibility awaits Rockpedia-local persisted roles/permissions and server-side authorization; Auth-Gateway supplies authentication only and does not decide Rockpedia permissions |
| ADM-08 | Sign in/Register through the BFF/Auth-Gateway hosted flow, with the logged-in user icon/menu at the top-right. | **Pending** | Final phase; no sign-in UI today |
| ADM-09 | Idempotent auto-provisioning of a local `User` profile on first validated login, race-safe. | **Partial** | Local mapping exists; real issuer validation does not |
| ADM-10 | Session, back-channel logout and revocation behavior per the Auth-Gateway contract; local logout distinct from central logout. | **Pending** | Final phase; decompose BFF/PKCE/cookie/CSRF/redirect criteria before Phase 8/9 starts so this failure does not repeat |

### Atomic criteria — community divergences (Phase 5)

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| COM-01 | Exactly one current comment per user per target, guaranteed by constraint/check, with the moderated-slot rule. | **Pending** | No unique index or handler check |
| COM-02 | Comment body limit is the approved 2,000 characters. | **Partial** | Code enforces 4,000 (`Comment.BodyMaxLength`) |
| COM-03 | Comment ordering (newest-first, oldest option), page size 20 cursor pagination, edited marker, max 3 auto-linked URLs, plain text. | **Partial** | Oldest-first without cursor pagination; URL rule absent |
| COM-04 | Collection personal note (`observations`) limit is the approved 2,000 characters, trimmed, empty stored as NULL. | **Partial** | Code enforces 1,000 (`PersonalNoteMaxLength`). Downgrades P5-D03 |
| COM-05 | Reports and expanded moderation (CommentReport, CatalogInformationReport, My reports, in-app notifications, rate limits, reconsideration). | **Parked** | PR #65 / Issue #71; excluded from denominators until reprioritized (P5-P03) |

### Atomic criteria — audit and access log (Phase 9)

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| AUD-01 | Q9 redaction registry with default-redacted audit payloads. | **Partial** | Append-only hash-chained audit core exists; registry/default-redaction not evidenced |
| AUD-02 | Q9 audit retention policy enforced. | **Pending** | Not implemented |
| AUD-03 | Q9 external checkpointing of the audit hash chain. | **Pending** | Not implemented |
| AUD-04 | Audit table database privileges restricted to INSERT/SELECT for the application role; partitioning if adopted. | **Pending** | Not evidenced |
| AUD-05 | Audit export as a background job for large exports; every export audit-logged. | **Partial** | Synchronous export capped at 10k rows exists |
| AUD-06 | Q10 access-log retention, anonymization and approved metric definitions. | **Pending** | Append-only log with raw forwarded-for separation exists; retention/anonymization/metrics do not |
| AUD-07 | Privacy/retention settings screen within approved bounds; raw-log export reason-bound and audit-logged; trusted-proxy CIDRs only from decided HML/PRD topology. | **Pending** | Not implemented |
| AUD-08 | Production access logging stays disabled or minimized until owner LGPD sign-off; full IP/User-Agent/Referer are not collected in production before that gate. | **Pending** | Access-logging middleware runs outside Development whenever a catalog database exists, storing IP/forwarded-for/User-Agent/Referer before the LGPD gate — active divergence |

### Atomic criteria — ingestion denominator repair (Phase 7)

| ID | Atomic acceptance criterion | Status | Evidence / remaining work |
|---|---|---|---|
| ING-01 | Ingestion proposal kinds cover the approved target set, or the excluded kinds (Release/Recording/Genre/Image/alias) are explicitly gated. | **Partial** | Current kinds are narrower; Phase 7 text understates existing code while overstating completeness |
| ING-02 | Evidence per assertion is enforced in proposals, with explicit conflicts. | **Partial** | Source/Evidence structure exists; per-assertion enforcement not proven |
| ING-03 | Ingestion idempotency and concurrency handling proven by tests. | **Partial** | Promotion/seed idempotency and stale-version conflict tested; concurrent promotion and stale-proposal revalidation not proven |
| ING-04 | Real execution through AI-Gateway validated end-to-end; agents never write canonical records directly. | **Pending** | Proposal/review/Draft-promotion exists; runtime gateway validation does not |

### Documentation contradictions to synchronize

| ID | Contradiction | Required synchronization |
|---|---|---|
| DOC-06 | `docs/architecture/local-user-lifecycle.md` §12/13 marked lifecycle items Open and gated bootstrap-by-email, while its §3/§5 and `PROJECT_MEMORY.md` record auto-provisioning and `Bootstrap:AdminEmail` as approved. | **Synchronized (integrated in PR #185, merged 2026-12-31):** RUL-01–RUL-04/RUL-10 marked Approved; RUL-05–RUL-09/RUL-11/RUL-12 remain genuinely open |
| DOC-07 | `docs/architecture/community-comments-and-catalog-reports.md` presented limits/workflows as proposals, while P2-17 approved them. | **Synchronized (integrated in PR #185, merged 2026-12-31):** P2-17 limits, states, workflows, target coverage and feedback marked approved; proposal history retained and superseded where P2-17 completed it |
| DOC-08 | Architecture documents described open registration as undecided; project memory records it as decided on 2026-12-12. | **Synchronized (integrated in PR #185, merged 2026-12-31):** local-user lifecycle, product workflows and Auth-Gateway integration contract now record open registration through Auth-Gateway; upstream providers remain an Auth-Gateway usage/configuration decision |
| DOC-09 | Roadmap, README, project status, project history, `PROJECT_MEMORY.md` and Issue #180 must agree on criteria, statuses and percentages. | **Partial:** repository surfaces carry the recomputed percentages (integrated in PRs #185–#189); Issue #180 still needs the same update after integration, and Issue #149 needs its administrative closure comment |

### Downgrades applied in this reconciliation (class 3)

P4-D01–P4-D05 (search/discography/songbook/genre filters) and P5-D03/P5-D04/P5-D05 (collection, comments, ranking settings) move from Completed to **Partial** for the divergences itemized above. Detail-page completeness claims are superseded by UI-06–UI-10. The recomputation below counts the itemized atomic divergences once and does not recount the downgraded umbrella rows.

### Percentage recomputation register (2026-12-31, master `10429c8`, all phases)

**Method.** Equal weight: Completed = 1, Partial = 0.5, Pending = 0. Parked work is excluded; undecided owner scope counts as Pending decision criteria. Each criterion is assigned to exactly one phase; umbrella/candidate rows are evidence indexes only and are not counted again over their atomic decomposition. The interim 66.5% (82.5/124) and closed-denominator subtotal 71.1% (77.5/109) are superseded.

#### All phases

| Phase | Counted atomic criteria (exactly once) | C / Pa / Pe | Score |
|---|---|---:|---:|
| 0 | P0-01–P0-14 as listed in Phase 0. | 12 / 1 / 1 | **12.5/14 = 89.3%** |
| 1 | 38 decomposed catalog outcomes (35 Completed, 3 Partial); RP-001.01–RP-001.14 (4 Completed, 10 Pending); 1 shared lifecycle/visibility Partial. P1-D01–P1-D17 not recounted. | 39 / 4 / 10 | **41/53 = 77.4%** |
| 2 | P2-D01–P2-D05 Completed; P2-P03 Partial; P2-P01, P2-P02, P2-N01, P2-N02, P2-P04, P2-N03 Pending (table below). | 5 / 1 / 6 | **5.5/12 = 45.8%** |
| 3 | P3-D01–P3-D04 Completed; P3-P01–P3-P02 Pending. Gallery restore gated/undecided, excluded until admitted. | 4 / 0 / 2 | **4/6 = 66.7%** |
| 4 | UI-01, UI-03, UI-04, UI-06–UI-10 and P4-D01–P4-D04 cores Completed (12); UI-11–UI-14, UI-16 Partial (5); UI-05, UI-15, P4-P02 Pending (3). | 12 / 5 / 3 | **14.5/20 = 72.5%** |
| 5 | Rating/collection/comments/identity cores Completed (5); COM-02–COM-04, ADM-05, ADM-07 Partial (5); COM-01, ADM-01–ADM-04, P5-P02 Pending (6). COM-05 Parked. | 5 / 5 / 6 | **7.5/16 = 46.9%** |
| 6 | D6-01–D6-16 Completed; D6-17–D6-19 and DASH-01–DASH-04, DASH-09–DASH-12 Partial (11); DASH-05–DASH-08 and D6-20–D6-22 Pending (7). P4-D05/P5-D05 cores counted here as D6-10/D6-12/D6-13, not recounted. | 16 / 11 / 7 | **21.5/34 = 63.2%** |
| 7 | UI-02 and P7-01–P7-08 Completed (9); P7-09, P7-10, ING-01–ING-03 Partial (5); P7-11–P7-14 and ING-04 Pending (5). | 9 / 5 / 5 | **11.5/19 = 60.5%** |
| 8 | P8-AUTH-01, P8-MH-01, P8-AI-01, P8-AI-02, P8-SE-01 Completed (5); ADM-09 Partial; ADM-08 and remaining P8-* Pending (14). P5-P01 umbrella decomposed here, not recounted. | 5 / 1 / 14 | **5.5/20 = 27.5%** |
| 9 | P9-02, AUD-C1, AUD-C2, AUD-05b Completed (4); AUD-01b, AUD-06c, P9-08, P9-10, P9-13–P9-15 Partial (7); remaining P9/ADM-10/AUD criteria Pending (30). | 4 / 7 / 30 | **7.5/41 = 18.3%** |
| **Overall** | **All Phases 0–9.** | **111 / 40 / 84** | **131/235 = 55.7%** |

#### Phase 2 atomic criteria

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P2-D01 | Source lifecycle and public visibility | **Completed** | SourceEvidence/SourceUseCases/SourceStore; SourceHandlerTests |
| P2-D02 | Typed Evidence, exactly one of five targets, optional for manual CRUD | **Completed** | SourceEvidence, migration check/FKs, SourceEvidenceTests |
| P2-D03 | Evidence administration, deleted recovery and visibility | **Completed** | CatalogSourceEndpoints, EvidenceSection, handler/PostgreSQL tests |
| P2-D04 | General CatalogReference for Artist/Person/Title/Song | **Completed** | PR #90; CatalogReferencePostgresTests |
| P2-D05 | Bounded batch Evidence visibility reads | **Completed** | PR #129; query-count regression |
| P2-P03 | Architecture documentation matches current model and open decisions | **Partial** | source-evidence-model reconciled; domain-model still claims no implementation |
| P2-P01 | Owner decision: V1 Evidence assertion coverage and aspects per target | **Pending** | Only five target types implemented |
| P2-P02 | Owner decision: provenance metadata (aspect/stance/confidence/review and rich Source metadata) | **Pending** | Current model is Source + target + Note/Locator |
| P2-N01 | Publish without evidence warns with explicit confirmation and internal unverified flag; manual CRUD never blocked | **Pending** | Approved in register; absent from code |
| P2-N02 | Contradictory/rejected evidence retained and marked disputed until Admin resolution | **Pending** | Depends on P2-P02 |
| P2-P04 | PostgreSQL regression violating Evidence exactly-one-target check and typed FKs | **Pending** | Constraints exist; direct test absent |
| P2-N03 | Browser/runtime acceptance of Source/Evidence/References flows | **Pending** | Handler/domain/PostgreSQL tests only |

#### Phase 6 atomic criteria

Completed D6-01–D6-16: catalog totals and Titles by type (Published-only); most-collected with five-collector privacy minimum; most-commented; latest additions; Titles by decade; Top Genres; Top 10 Titles, Artists (pooled Title votes) and Songs (independent SongRating) with exact VoteCount and approved tie-breaks; multi-Genre OR/AND/include-subgenres server-side filtering (P4-D05 core); TitleType/decade/min-votes/text filters with URL state and in-place expansion to 25; configurable ranking threshold tiers with approved defaults; unsaved-threshold preview with current-vs-proposed comparison; SSE-only timestamp invalidation with HTTP refetch, bounded queues and heartbeat; PostgreSQL outbox/LISTEN-NOTIFY multi-replica fan-out with SignalR removed (PR #138, 30-minute/128-stream soak); SSE reconnection/lifecycle/disposal browser coverage (PRs #140/#142). Evidence: DashboardUseCases, Home.razor, DashboardEventStream, DashboardLiveUpdates, DashboardHandlerTests.

Partial: D6-17 community totals (Title/Song ratings combined; approved separation and registered-user presentation missing); D6-18 rating distribution (Title+Song combined); DASH-01 Artist filter (API only); DASH-02 year range (API only); DASH-03 filtered drill-down; DASH-04 full ranked pages/sorts; DASH-09 Top Songs label and rating-scale consistency; DASH-10 contextual Song Genre dimension; DASH-11 Ranking Settings guidance/counts/effective tier; DASH-12 same-routes rule for Ranking Settings; D6-19 database-bounded aggregation (store currently loads tables and aggregates server-side in memory).

Pending: DASH-05 persisted authenticated preferences; DASH-06 real MudBlazor charts; DASH-07 covers/photos in rankings; DASH-08 live-refresh anti-reorder guard; D6-20 external SSE health monitoring; D6-21 extended lifecycle/navigation/disposal race coverage; D6-22 browser/runtime validation with real catalog data. Issue #66 visual redesign remains owner-sequenced outside this denominator.

#### Phase 7 atomic criteria

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| UI-02 | Agents tab, Admin-only | **Completed** | PR #182 |
| P7-01 | Artist/Person/Song/Title research criteria files | **Completed** | docs/ingestion/agents/*.md |
| P7-02 | Versioned AgentDefinitions with Admin management and stale-version conflict | **Completed** | AgentDefinition use cases/endpoints and tests |
| P7-03 | Persisted ingestion run lifecycle: start/poll/cancel, ordered events, agent version | **Completed** | IngestionHandlers/endpoints |
| P7-04 | Read-only tools only, guarded URL fetching, no write tools | **Completed** | IngestionExecutionService, GuardedWebFetcher |
| P7-05 | Server-side structured-proposal validation with mandatory source | **Completed** | IngestionProposalValidator and tests |
| P7-06 | Batched duplicate detection with explicit duplicate references | **Completed** | PR #130; PostgreSQL tests |
| P7-07 | Item-by-item Admin review, selected-only, cancel rejects all | **Completed** | IngestionDialog and handler tests |
| P7-08 | Transactional Draft promotion in dependency order with audit snapshot | **Completed** | IngestionPromoter and tests |
| P7-09 | Single canonical criteria source, explicit and versionable | **Partial** | Database copy is editable in-app; repository is seed only, diverging from the approved direction |
| P7-10 | Approval record and post-promotion report | **Partial** | Audit snapshot exists; final report and real approver absent |
| ING-01 | Proposal kinds cover approved target set or exclusions are gated | **Partial** | Release/Recording/Genre/Image/alias and new-Artist creation absent |
| ING-02 | Evidence per assertion enforced, conflicts explicit | **Partial** | Typed Evidence only for some credit/membership kinds |
| ING-03 | Idempotency and concurrency proven | **Partial** | Promotion/seed idempotency tested; concurrent promotion unproven |
| P7-11 | Ingestion as default onboarding for a not-yet-existing entity | **Pending** | Start requires an existing target; currently enrichment only |
| P7-12 | Artist-to-Person orchestration and independent audit stage | **Pending** | Single-agent runs only |
| ING-04 | Real AI-Gateway execution validated end-to-end | **Pending** | Adapter exists; tests use a fake LLM, no live validation |
| P7-13 | Durable dispatch, restart recovery, multi-worker concurrency | **Pending** | In-process channel, one worker |
| P7-14 | API/browser acceptance of the complete ingestion cycle | **Pending** | Only unconfigured/fail-closed API coverage |

#### Phase 8 atomic criteria

| ID | Criterion | Status | Evidence / gap |
|---|---|---|---|
| P8-AUTH-01 | Auth-Gateway/BFF contract and boundary approved | **Completed** | Integration contract and ADR-002; contract only, not runtime |
| ADM-08 | Sign in/Register via BFF/Auth-Gateway with user menu | **Pending** | No sign-in UI |
| ADM-09 | Idempotent race-safe local provisioning on first validated login | **Partial** | Local mapping and unique index exist; issuer validation and race handling absent |
| P8-AUTH-02 | OIDC client registration with exact redirects, audience and scopes | **Pending** | Contract gates open; no OIDC code |
| P8-AUTH-03 | Server-side BFF session, token custody, CSRF defense | **Pending** | Session detail also decomposed in Phase 9 ADM-10.* without recounting identity |
| P8-AUTH-04 | Token/issuer/subject validation with local roles and ownership enforced | **Pending** | Actor is fabricated in Development |
| P8-AUTH-05 | Open registration and provider allowlist configured/validated | **Pending** | Decision recorded; runtime configuration absent |
| P8-MH-01 | MusicHub scope/boundary decided | **Completed** | Direction only |
| P8-MH-02 | Rockpedia-MusicHub consumer contract | **Pending** | RP-007 queued; no code |
| P8-MH-03 | External ID association/persistence | **Pending** | No provider-link model |
| P8-MH-04 | Provider icons/links UI on Song | **Pending** | Absent |
| P8-MH-05 | MusicHub runtime validation and graceful failure | **Pending** | Nothing to validate yet |
| P8-AI-01 | AI-Gateway boundary decided | **Completed** | Direction only |
| P8-AI-02 | Configurable OpenAI-compatible adapter, fail-closed, secrets outside repo | **Completed** | AiGatewayLlmClient; live validation is ING-04 |
| P8-AI-03 | Runtime orchestration beyond the single ingestion client | **Pending** | Routing/models/quotas scope unconfirmed |
| P8-SE-01 | Sentinel direction decided: Title/Release monitoring only | **Completed** | Direction only |
| P8-SE-02 | Sentinel technical contract and identifier mapping | **Pending** | Explicitly undesigned |
| P8-SE-03 | Monitoring request lifecycle and synchronization | **Pending** | Absent |
| P8-SE-04 | Listings/alerts consumed in Rockpedia UI | **Pending** | Absent |
| P8-SE-05 | Webhooks, API scopes and rate limits | **Pending** | Design open |

#### Phase 9 atomic criteria

Completed: P9-02 fail-closed non-Development mutations/user-data endpoints; AUD-C1 transactional append-only hash-chained audit core with integrity verification; AUD-C2 masked access-log capture with audited per-row reveal; AUD-05b every audit export audit-logged.

Partial: AUD-01b default-redacted audit payloads (read-time masking only); AUD-06c Q10 metrics (basic statistics, approved definitions incomplete); P9-08 production secrets management (external configuration and fail-closed behavior, no secret manager/rotation); P9-10 controlled HML/PRD migrations (no automatic production startup migration, no job/runbook/rollback); P9-13 production observability (logging/health/access log, no external metrics/traces/alerts); P9-14 readiness (legacy database only, not CatalogDbContext); P9-15 production image hardening (multi-stage images, floating tags, no non-root user/healthcheck evidence).

Pending: P9-01 integrated DEV PostgreSQL with per-application databases/users; P9-03 legacy surface removal/production protection; ADM-10.1 confidential BFF Authorization Code + PKCE with tokens never reaching WASM; ADM-10.2 exact redirect/post-logout URIs; ADM-10.3 Secure/HttpOnly/host-only session cookie; ADM-10.4 explicit CSRF and CORS/origin policy; ADM-10.5 durable session mapped to issuer/audience/sid/sub with idle/absolute expiry; ADM-10.6 local vs central logout semantics; ADM-10.7 Back-Channel Logout validation and durable revocation; AUD-01a Q9 redaction registry; AUD-02 audit retention; AUD-03 external audit checkpoint; AUD-04 audit-table INSERT/SELECT privileges; AUD-05a background large-export job; AUD-06a access-log retention; AUD-06b access-log anonymization; AUD-07a privacy/retention settings screen; AUD-07b reason-bound raw access-log export; AUD-07c trusted-proxy CIDRs and forwarded-header correctness; AUD-08 LGPD production access-logging gate (active divergence: full collection outside Development); P9-04 HML/PRD topology decision and implementation; P9-05 domain/DNS/TLS/reverse proxy and security headers; P9-06 image registry/publication policy; P9-07 deploy CI/CD with approval, promotion and rollback; P9-09 durable/shared Data Protection key ring; P9-11 full migration chain from empty database and upgrade; P9-12 database backup/restore drill; P9-16 dependency/image/secret vulnerability gate; P9-17 operational security review and sign-off; P9-18 deployed-environment release smoke/E2E.

Therefore **overall progress is 131/235 = 55.7%**, reproducible from the atomic criteria above with Parked work excluded. Recording Phase 7/8/9 criteria does not authorize starting them before the UI and basic functionality are complete.

## Owner priority (2026-12-31)

1. UI skeleton with design/layout first; basic navigation/routes reachable by browsing; basic forms working without errors.
2. Then fill pages, tabs and forms.
3. Dashboard only after basic UI works. RP-001, community, Admin/Auth and Phases 7/8/9 after UI basics.

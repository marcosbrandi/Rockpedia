# Rockpedia — Project History

Historical delivery records and dated reconciliation notes moved from the roadmap. These records describe the state at the time of each entry; the [current roadmap](project-roadmap.md) and current repository evidence govern present status.

## Latest completed deliveries

### Search type filtering (2027-01-02)

- UI-04 integrated in PR [#194](https://github.com/marcosbrandi/Rockpedia/pull/194), squash merge `448712e88928142ef22caa6d47e3e42b56ead67c`: catalog search now filters by Artist, Person, Title and Song and shows per-group counts.
- Exact-SHA post-merge validation [run #53288016853](https://github.com/marcosbrandi/Rockpedia/actions/runs/53288016853) passed build, all test partitions and Docker/browser smoke.
- Governed cleanup [run #53288487043](https://github.com/marcosbrandi/Rockpedia/actions/runs/53288487043) removed source branch `feat/search-type-filter-2027-01-01` after validation; a subsequent lookup confirmed it absent.
- UI-03 (Home Search tab integration) was completed in PR [#195](https://github.com/marcosbrandi/Rockpedia/pull/195), squash merge `f4d53a9bcf88544801641d4b66677d27a5bac8e5`; exact-SHA post-merge validation, drift/consistency and governed source-branch cleanup all succeeded. UI-05 expandable lists remain separate and Pending.


### Owner-decision reconciliation and tabbed wireframe (2026-12-31)

- RP-001.01 Artist.Type integrated in PR #175 (merge `f02b176`): `Band`/`SoloArtist`/`Project`, no inference and no backfill because the database was empty.
- RP-001.02/.03 Artist/Person deleted-alias recovery integrated in PR #176 (merge `da9bd74`): Admin include-deleted reads/editor toggle; public reads still exclude deleted aliases.
- RP-001.04 Person activity-period editing integrated in PR #177 (merge `fd1e0eb`).
- The UI navigation reconciliation was recorded in PR #179 (merge `89d3178`) and tracked by Issue #180. It found that the 2026-12-06 main/detail tab requirements and other owner decisions had not been decomposed into roadmap denominators.
- Main form tabs integrated in PR #181 (merge `460d0d4`): Home = Dashboard, Artist, Person, Title, Song and Search above detail content, same routes for Visitor/User/Admin. Search content remains the standalone `/search` route (UI-03 pending).
- Admin-only Agents tab integrated in PR #182 (merge `5d663fa`).
- Atomic owner-decision criteria UI/DASH/ADM/COM/AUD/ING and DOC-06–DOC-09 were recorded in PR #183 (merge `5a97093`); divergent Completed criteria were downgraded to Partial.
- Entity detail tabs and role visibility integrated in PR #184 (merge `dd0518f`): Artist/Person/Title/Song tabs, bounded Title Releases/Formats, Song Titles and Person Artists reads; ordinary users hide empty relationship tabs and Admin sees all tabs.
- The interim DOC-01 overall score 82.5/124 = 66.5% (PR #174) is superseded. It omitted owner-decision criteria, counted divergences as Completed and predates the deliveries above. Only Phase 0 remains publishable at 12.5/14 = 89.3%; all other phase and overall percentages are withheld until overlapping rows are merged into complete denominators with row-level evidence.
- Branch retirement completed earlier in this audit cycle: dry-run #52944846728 and owner-authorized LIVE #52945124553 deleted 14/14 allowlisted branches including `main`; closeout PR #162.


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


### GitHub Codespaces multi-repository devcontainer — PR #64 (2026-12-17)

**Status: Integrated and Rockpedia DEV runtime validated.** Codespaces remain deferred/on-demand for future use under the owner's quota-conscious policy.

- PR [#64](https://github.com/marcosbrandi/Rockpedia/pull/64) merged on 2026-12-17 as `deb7e92c0fe47fed103718e185fd8f9aa133d8a2`; final PR head `ac6ba78b598516c8037fe7167f2aaed5147d9477`.
- Exact-head GitHub Actions run [#50179916940](https://github.com/marcosbrandi/Rockpedia/actions/runs/50179916940) passed `dotnet-build`, `dotnet-test` and `docker-build` (3/3 jobs).
- On 2026-12-17, Codespace `special-halibut-579qjg55rjf9qq` built the solution with zero errors and started the Rockpedia AppHost; Web returned HTTP 200, the API responded, and PostgreSQL plus the Aspire dashboard were healthy.
- Runtime validation covered Rockpedia's DEV environment only. The sibling repositories were not cloned or runtime-integrated; this did not validate cross-service integration, HML/PRD or production readiness.
- The configuration supports an optional multi-root workspace for Auth-Gateway, MusicHub and AI-Gateway with scoped repository permissions. Future Codespaces use remains on-demand and quota-conscious; see the [Codespaces guide](development/github-codespaces.md).


### Roadmap and progress-governance baseline — PR #73 (2026-12-20)

**Status: Integrated; initial estimates are historical.**

- PR [#73](https://github.com/marcosbrandi/Rockpedia/pull/73) introduced the first versioned `docs/project-roadmap.md` and the roadmap tracking Issue #72, establishing a shared criteria-based progress record. Merge: `436816899709a1f4148ba61449332ebdf0c503fc`; PR head: `0cac264c1124fc51031743bd995bc044d5a806d1`.
- Exact PR-head workflow [#50671689039](https://github.com/marcosbrandi/Rockpedia/actions/runs/50671689039) succeeded. No workflow run was found for the merge SHA itself in the available Actions records.
- The initial roadmap carried an 83.3% / 15-criterion Phase 0 estimate and related early phase tables. Those values are historical and were withdrawn because the active denominator/evidence was not reproducible. The current criteria-based correction is proposed in PR #150 and is not integrated on master.
- Issue #72 still contains old tables and a stale statement that PR #73 is awaiting checks/merge; synchronize that tracking issue only after the current README/roadmap proposals are reviewed and integrated.

## Initial architecture foundation — PR #4 (2026-12-12)

- PR [#4](https://github.com/marcosbrandi/Rockpedia/pull/4) merged 2026-12-12 as `5f48cfb8a54050e10948e0fafb348775848d7e91`; validated PR head `bcd7be01c92e48b492f71853de2e147db17a9160`.
- Exact-head workflow [#48976545471](https://github.com/marcosbrandi/Rockpedia/actions/runs/48976545471) passed `dotnet-build` and `docker-build` (2/2). This workflow did not run a test job; no test-pass claim is made.
- Established the initial .NET 11 / Clean Architecture / Vertical Slices / Blazor WebAssembly / MudBlazor / Docker + Aspire scaffold and architecture/domain documentation. The PR body is a historical snapshot and still contains Draft/implementation-gate wording despite the merged PR state; current repository evidence and later approved implementation decisions govern.
- This foundation PR did not authorize production deployment, domain migrations or later feature work by itself. Later approved domain decisions and implementation gates are recorded separately.


## Initial slice-2 scaffold and public repository baseline — PRs #7–#9 (2026-12-12)

**Status: Integrated.** These changes established the compiling catalog-slice project structure, executable test-project CI, public-repository license and pull-request validation trigger. They did not implement catalog entities or runtime behavior.

- PR [#7](https://github.com/marcosbrandi/Rockpedia/pull/7) added the Domain, Application and Infrastructure projects plus their three xUnit test projects and registered them in `Rockpedia.slnx`. Merge: `a4a1f9a58e5dac476906408c94301e5018400abb`; exact PR-head validation [#49005984647](https://github.com/marcosbrandi/Rockpedia/actions/runs/49005984647) and exact merge-SHA validation [#49008471294](https://github.com/marcosbrandi/Rockpedia/actions/runs/49008471294) succeeded.
- PR [#9](https://github.com/marcosbrandi/Rockpedia/pull/9) removed the `paths` filter from the `pull_request` trigger so required validation runs for every PR targeting `master`, including documentation-only changes. Merge: `688cbf91236834d12ab9a392fc0ed6c2b4a20333`; exact merge-SHA validation [#49011323768](https://github.com/marcosbrandi/Rockpedia/actions/runs/49011323768) succeeded.
- PR [#8](https://github.com/marcosbrandi/Rockpedia/pull/8) added the owner-selected MIT license before the repository was made public. Merge: `25b640ba4efac91eb7cacb6aeefa8eb849ce52c7`; exact PR-head validation [#49011350353](https://github.com/marcosbrandi/Rockpedia/actions/runs/49011350353) succeeded.
- These are repository/bootstrap milestones, not catalog feature deliveries. The later domain decisions and implementation slices are recorded separately; do not infer runtime capability from the scaffold PR.

## Earlier catalog delivery closeouts — 2026-12-16

### Artist Discography and Songbook — PR #39

- PR [#39](https://github.com/marcosbrandi/Rockpedia/pull/39) merged 2026-12-16 as `b37d9e548a5e3d3f93d5fa7e9d8ead55f6870c41`.
- Validated PR head `8cb611720d37ea73d5ef2add8245b34e6a38ef01`; exact-head workflow [#49677381580](https://github.com/marcosbrandi/Rockpedia/actions/runs/49677381580) passed `docker-build`, `dotnet-build` and `dotnet-test` (3/3).
- Added read-only Artist Discography/Songbook queries, paginated endpoints, independent server-side pagination, canonical Song deduplication, Title appearance context and public/Admin visibility filtering. No persisted view entities, schema migration, write endpoint or JavaScript.

### Person Discography and Songbook — PR #45

- PR [#45](https://github.com/marcosbrandi/Rockpedia/pull/45) merged 2026-12-16 as `c6e47608daed9483e8439f6f351d9919abda62f0`.
- Validated PR head `5e1c56898737cc0bb3622e4b72f30f26e3426cad`; exact-head workflow [#49695259121](https://github.com/marcosbrandi/Rockpedia/actions/runs/49695259121) passed `docker-build`, `dotnet-build` and `dotnet-test` (3/3).
- Added read-only Person Discography/Songbook queries and paginated endpoints. Discography is the distinct union of explicit TitleCredit and SongCredit → Titl## Recent repository and process closeouts — 2026-12-27–28

### Mandatory batch-query / no-N+1 standard — PR #112

- PR [#112](https://github.com/marcosbrandi/Rockpedia/pull/112) merged 2026-12-28 as `47f8bd6280cf8bdc265e0f30fb7ab8abe89c08a4`.
- Validated PR head `28e76045c9510f49735d57d74ed4aa0285e0b4d0`; exact-head workflow [#52287396386](https://github.com/marcosbrandi/Rockpedia/actions/runs/52287396386) passed build, all five test partitions, aggregate tests and Docker (8/8).
- The PR records the project-wide rule: avoid N+1 requests and database queries, prefer batch contracts/set-based reads, and verify bounded query/request counts. This is a process/engineering rule, not a new product feature.

### Dashboard SSE navigation lifecycle documentation — PR #143

- PR [#143](https://github.com/marcosbrandi/Rockpedia/pull/143) merged 2026-12-27 as `78361733047b58e5f9145c6ec451f051e41f1cec`.
- Validated PR head `48ab56552c72a6454bcadc6b35e255ec7f6beac0`; exact-head workflow [#52169773098](https://github.com/marcosbrandi/Rockpedia/actions/runs/52169773098) passed build, all five test partitions and Docker (8/8).
- Documentation-only closeout of PR #142, recording exact merge-SHA validation and governed branch cleanup. No application-code change or roadmap percentage change.

### RP-001 catalog closure audit reconciliation — PR #145

- PR [#145](https://github.com/marcosbrandi/Rockpedia/pull/145) merged 2026-12-27 as `fae1d9324964ae61eaec9c09d0529f8ae2dc65ea`.
- Validated PR head `50379778611e5825c2649685b5aaa6db99d23561`; exact-head workflow [#52167211455](https://github.com/marcosbrandi/Rockpedia/actions/runs/52167211455) passed build, all five test partitions and Docker (8/8).
- Reconciled the RP-001 historical audit against current master code and exact-SHA evidence; corrected stale resolved findings, recorded remaining CRUD/pagination/N+1/PostgreSQL gaps, and clarified CatalogReference versus claim-specific Evidence. Documentation only; no application code, schema, migration or percentage change.

### CI validation tiers and SSE capacity separation — PR #146

- PR [#146](https://github.com/marcosbrandi/Rockpedia/pull/146) merged 2026-12-28 as `db7ed044efba7d173350cd7e86a31d024d865345`.
- Validated PR head `cf2bd48cfd87bdaeca25332540c79b1212c355f7`; exact-head workflow [#52292282901](https://github.com/marcosbrandi/Rockpedia/actions/runs/52292282901) passed all nine jobs: changes, build, five test partitions, aggregate tests and Docker.
- Routine PR validation retains build/tests and conditionally runs Docker/SSE/browser tiers by changed paths. The 128-client/30-minute SSE capacity soak is separated into a weekly scheduled/manual workflow; it is not part of routine PR validation. No application/runtime behavior or branch-protection rule changed.

eSong → Title membership; Songbook requires explicit SongCredit and preserves Roles and Title/Artist appearances. Public visibility excludes deleted/merged identities. No migrations, persisted view entities, write endpoints or JavaScript.

### Line-up Discography and Songbook — PR #48

- PR [#48](https://github.com/marcosbrandi/Rockpedia/pull/48) merged 2026-12-16 as `382a82ba4e643da005a3c91ea90d7b5d1b3dbe25`.
- Final implementation/test head `34f9faf6b3e280960762fa251bef8fa3c35de7d5`; exact-head workflow [#49813038679](https://github.com/marcosbrandi/Rockpedia/actions/runs/49813038679) passed `dotnet-build`, `dotnet-test` and `docker-build` (3/3). The subsequent PR head `d0ced666583d6210f8b1eae15792f9f6b9b37b33` changed only project memory. Post-merge master workflow [#49814119751](https://github.com/marcosbrandi/Rockpedia/actions/runs/49814119751) also passed all three jobs.
- Added nullable `Title.LineUpId`, same-Artist validation and composite foreign key, explicit Admin assign/clear with audit, paginated Line-up Discography/Songbook reads, canonical Song deduplication, visibility filters and independent detail tabs. No automatic template assignment, per-Song Line-up attribution, Person-credit propagation or JavaScript.

### Global Catalog Search — PR #53

- PR [#53](https://github.com/marcosbrandi/Rockpedia/pull/53) merged 2026-12-16 as `54da88f39874b432287fd8b6ef0a1bade56fef55`.
- Validated PR head `c377b9c0c43379ecc02053969c6ff53511ede230`; exact-head workflow [#49899444029](https://github.com/marcosbrandi/Rockpedia/actions/runs/49899444029) passed `dotnet-build`, `dotnet-test` and both Docker image builds (3/3 jobs).
- Added server-side global search for Artist, Person, Title and Song, alias resolution to canonical identities, public/Admin visibility, independent category pagination, AppBar entry point and grouped `/search` page. No schema changes, migrations, write endpoints, JavaScript or Auth-Gateway changes. No separate post-merge CI run is claimed.

### Dashboard multi-genre filters — PR #56

- PR [#56](https://github.com/marcosbrandi/Rockpedia/pull/56) merged 2026-12-16 as `3b041c75c4caad1aeb303157c4c30ce1ec241d8d`.
- Validated PR head `96aa8fd480acade54be1d207cd675b136fa479f2`; exact-head workflow [#49919648178](https://github.com/marcosbrandi/Rockpedia/actions/runs/49919648178) passed `dotnet-build`, `dotnet-test` and `docker-build` (3/3).
- Replaced the single-genre Dashboard filter with MudBlazor multi-select, OR/AND matching, include-subgenres and URL-persisted selections. Title/Artist ranking filters use TitleGenre; Song ranking uses direct SongGenre. No schema/migration or JavaScript. A runtime screenshot and separate post-merge CI run were not captured.

### Independent Song Ratings and Configurable Ranking Settings — PR #62 (2026-12-16)

**Status: Integrated and exact-head validated on `master`.**

- PR [#62](https://github.com/marcosbrandi/Rockpedia/pull/62) was merged on 2026-12-16 as `d0ca9a8c8db31e095589df6361fd8bc695c21b7d`.
- Final PR head: `4cb7159f47175fa140ac41cdb221559590b08b08`; exact-head workflow [#49934094388](https://github.com/marcosbrandi/Rockpedia/actions/runs/49934094388) passed `dotnet-build`, `dotnet-test` and `docker-build` (3/3 jobs). The preceding implementation commit `8e0471f4757a2b7a00199c607d0e246974428e1d` also passed all three jobs in run #49933713278.
- The delivery adds independent SongRating persistence/API/application/UI, converts TitleRating to integer scores 1–5 with the approved legacy-value migration, adds five persisted ranking threshold tiers, and provides audited Administration → Settings → Rankings save plus an unsaved comparative preview using the Dashboard aggregation.
- Song merge planning repoints/deduplicates SongRating rows; regression tests cover the rating, API, ranking and merge behavior.
- Earlier implementation attempts PRs #58–#61 were superseded and closed without merge. No local test result is claimed; the validation evidence is GitHub Actions on the exact final PR head.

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

### Responsive application shell and form layout — PR #192 (2027-01-01)

**Status: Integrated and post-merge validated on `master`.**

- PR [#192](https://github.com/marcosbrandi/Rockpedia/pull/192) delivered logo-only header branding, de-duplicated secondary navigation, Admin-only secondary navigation entries, responsive global-search sizing, compact scrollable primary tabs and narrow-screen wrapping/width constraints for shared Artist, Person, Title and Song form controls.
- The final PR head was `b4f9f763038595a4562a75e0de1dd93a4000c49f`; exact-head validation [run #1737](https://github.com/marcosbrandi/Rockpedia/actions/runs/53148006405) passed all nine jobs. Drift/consistency [run #54](https://github.com/marcosbrandi/Rockpedia/actions/runs/53148006407) passed.
- Owner-authorized squash merge commit: `56be91202d67bd577433895d3a504540908e73a1`.
- Exact-SHA post-merge validation [run #1738](https://github.com/marcosbrandi/Rockpedia/actions/runs/53151570563) passed all nine jobs: solution build, all five test partitions, aggregate test gate, Docker build/smoke, direct/proxied SSE checks, two-replica invalidation and browser smoke. Drift/consistency [run #55](https://github.com/marcosbrandi/Rockpedia/actions/runs/53151570583) passed.
- Governed cleanup [run #143](https://github.com/marcosbrandi/Rockpedia/actions/runs/53152024719) verified the exact merge SHA and deleted `feat/ui-shell-layout-2026-12-31`; a subsequent branch lookup confirmed it absent. No manual branch deletion was performed.
- Responsive browser coverage checks shell overflow and Artist/Person/Title/Song form layout at 320px, 375px and 600px. It is layout coverage only, not full CRUD/editor-interaction acceptance or visual review beyond the automated checks.
- Owner clarification: Auth-Gateway authenticates and supplies validated identity only. Rockpedia exclusively owns local profiles, roles, permissions and authorization. Development/Testing/Production are runtime environments and must not grant or remove Admin privileges. The Development-only switch/fabricated actor remains temporary test scaffolding.
- No functional roadmap percentage change is claimed; the atomic denominator remains 129/235 = 54.9%. Issue #180 remains open for remaining UI reconciliation and basic form usability.


### Home-level Search tab — PR #195 (2027-01-02)

**Status: Integrated and post-merge validated on `master`.**

- PR [#195](https://github.com/marcosbrandi/Rockpedia/pull/195) moved catalog search into the Home-level Search tab within the single tabbed wireframe. Header submission and legacy `/search` links preserve the query; dashboard aggregate loading and SSE subscriptions stay inactive while Search is selected.
- Owner-authorized squash merge: `f4d53a9bcf88544801641d4b66677d27a5bac8e5`.
- Exact-SHA post-merge validation [CI #1787](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528843) passed all jobs, including API, Browser unit, Domain, Application, Infrastructure, solution build and Docker/browser smoke. Drift/consistency [#104](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528819) passed.
- Governed source-branch cleanup [#149](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296983059) succeeded and a subsequent branch lookup confirmed `feat/search-home-tab-2027-01-02` absent. No manual branch deletion was performed.
- UI-03 is Completed; UI-05 remains separate and Pending. Phase 4 is 14.5/20 = 72.5%; overall progress is 131/235 = 55.7%. No other roadmap criteria changed.

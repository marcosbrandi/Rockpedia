# Project Status and Branch Inventory

## Current snapshot — 2027-01-02 (master `b9b8ef5`)

This is the single current-state entry point for the repository. It supersedes every dated inventory below and every document under `docs/audit/`, which are closed historical snapshots. **Audit: closed** (2026-12-31) — roadmap, code, documentation and memory are synchronized; the audit is not in progress and must not be resumed from historical snapshots.

- Snapshot date: 2027-01-02. Documented baseline: canonical `master` at `b9b8ef5`, squash merge of PR #196 (UI-03 documentation closeout), following PR #195 (Home-level Search tab), following PR #194 (search entity-type filtering and per-group counts) and PR #193 (documentation/authentication-authorization boundary reconciliation) and PR #192 (responsive application shell and shared form-layout delivery). Baseline semantics: this is a dated snapshot baseline, not the current `master` tip: it records the `master` commit observed on the snapshot date, before the change carrying this note, so it lags the live tip by at least that change's merge commit. Context recovery must fetch the live `master` SHA separately and never treat this baseline as the current tip. The consistency check verifies it is a real ancestor of `HEAD` and, on pull requests, exactly the base `master` tip at PR time, so a stale or divergent baseline fails CI instead of silently lagging.
- Integrated since the 2026-12-29 snapshot: audit/governance PRs #122/#148/#150/#152–#174; UI-03 Home Search tab (PR #195), UI-04 search type filtering (PR #194); RP-001.01 Artist.Type (PR #175), RP-001.02/.03 alias recovery (PR #176), RP-001.04 activity-period editing (PR #177); UI reconciliation record (PR #179); main form tabs (PR #181), Admin-only Agents tab (PR #182), atomic owner-decision criteria (PR #183) and detail tabs (PR #184).
- Volatile inventory — dated observation (2026-12-31), not current state; re-check live GitHub before relying on it: open PRs #178 (Maanfee dashboard template reference, not merged) and #65 (Draft, parked reports/moderation); open issues #180 (UI reconciliation), #72 (roadmap tracking), #71 (parked moderation) and #66 (dashboard redesign, sequenced after RP-001 and UI/basic functionality); #149 (historical audit tracker — audit closed 2026-12-31, issue closed administratively, not an audit in progress).
- Volatile inventory — dated observation (2026-12-31), not current state; re-check live refs before relying on it: remote branches `master`, `docs/maanfee-template-2026-12-31`, `feature/comment-reports-2026-12-17`, `copilot/featurescaffold-rockpedia` and `copilot/featurescaffold-rockpedia-again`. Governed cleanup may remove merged-PR branches at any time, and no branch deletion is authorized by this snapshot.
- Branch retirement BR-01–BR-03 is complete: dry-run #52944846728, owner-authorized LIVE #52945124553 deleted 14/14 allowlisted branches including `main`, closeout PR #162. The `master` ruleset is effective; work-branch protection remains GOV-01 Partial. Drift reporting is integrated (PR #164). The deterministic current-state consistency check was integrated in PR #189 but its workflow YAML indentation defect meant the job never ran; the indentation fix and the strengthened baseline/issue-reference checks integrated in PR #190, whose consistency job ran and passed; dated-snapshot semantics and PROJECT_MEMORY.md coverage follow in the next documentation change.
- Percentages recomputed 2027-01-02 from atomic criteria only, **including all Phases 0–9** (Completed = 1, Partial = 0.5, Pending = 0; Parked excluded; undecided scope counts as Pending decision criteria; each criterion in exactly one phase): Phase 0 12.5/14 = 89.3%, Phase 1 41/53 = 77.4%, Phase 2 5.5/12 = 45.8%, Phase 3 4/6 = 66.7%, Phase 4 14.5/20 = 72.5%, Phase 5 7.5/16 = 46.9%, Phase 6 21.5/34 = 63.2%, Phase 7 11.5/19 = 60.5%, Phase 8 5.5/20 = 27.5%, Phase 9 7.5/41 = 18.3%. **Overall: 131/235 = 55.7%** (111 Completed, 40 Partial, 84 Pending). The interim 66.5% and closed-denominator subtotal 71.1% remain superseded.
- Owner priority (2026-12-31): UI skeleton with design/layout first; basic navigation/routes reachable by browsing and basic forms working without errors; then fill pages, tabs and forms; dashboard only after basic UI works. RP-001, community, Admin/Auth and Phases 7/8/9 come after UI basics.
- The responsive application shell/navigation and shared form-layout delivery is integrated by PR #192. See the post-snapshot integration update below for the exact merge SHA, post-merge validation, drift check and governed cleanup evidence. Broader UI reconciliation and basic form usability remain in scope; dashboard work follows only after basic UI functionality is complete.


## PR #195 integration — 2027-01-02

- PR [#195](https://github.com/marcosbrandi/Rockpedia/pull/195) was squash-merged into `master` as `b9b8ef5bcf88544801641d4b66677d27a5bac8e5`. Search now renders inside the Home-level Search tab; header submissions and legacy `/search` links preserve the query. Dashboard aggregates and SSE subscriptions remain inactive while Search is selected.
- Exact-SHA post-merge validation [run #53296528843](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528843) passed all jobs, including API, Browser unit, Domain, Application, Infrastructure, solution build and Docker/browser smoke. Drift/consistency [run #53296528819](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528819) passed.
- Governed source-branch cleanup [run #53296983059](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296983059) succeeded; a subsequent branch lookup confirmed `feat/search-home-tab-2027-01-02` is absent. No manual deletion was performed.
- UI-03 is Completed; UI-05 remains Pending and separate. Phase 4 is now 14.5/20 = 72.5%; overall progress is 131/235 = 55.7%. No other criteria changed.

## PR #194 integration — 2027-01-02

- PR [#194](https://github.com/marcosbrandi/Rockpedia/pull/194) was squash-merged into `master` as `448712e88928142ef22caa6d47e3e42b56ead67c`. It adds the entity-type filter (Artist/Person/Title/Song) and per-group counts to catalog search (UI-04).
- Exact-SHA post-merge validation [run #53288016853](https://github.com/marcosbrandi/Rockpedia/actions/runs/53288016853) completed successfully: build, all test partitions and Docker/browser smoke passed.
- Governed source-branch cleanup [run #53288487043](https://github.com/marcosbrandi/Rockpedia/actions/runs/53288487043) succeeded; a subsequent branch lookup confirmed `feat/search-type-filter-2027-01-01` is absent.
- UI-03 remains pending/in progress in PR #195; UI-05 remains separate. The UI-04 integration changes Phase 4 to 13.5/20 = 67.5% and overall progress to 130/235 = 55.3%.

## PR #192 integration — 2027-01-01

- PR [#192](https://github.com/marcosbrandi/Rockpedia/pull/192) was squash-merged into `master` as `56be91202d67bd577433895d3a504540908e73a1`. It delivers the responsive application shell/navigation and shared Artist, Person, Title and Song form-layout refinements.
- Exact-SHA post-merge validation [run #1738](https://github.com/marcosbrandi/Rockpedia/actions/runs/53151570563) passed all nine jobs: solution build, five test partitions, aggregate tests and Docker/SSE/two-replica/browser smoke. Drift/consistency [run #55](https://github.com/marcosbrandi/Rockpedia/actions/runs/53151570583) passed.
- Governed source-branch cleanup [run #143](https://github.com/marcosbrandi/Rockpedia/actions/runs/53152024719) succeeded. It verified the exact merge SHA and deleted `feat/ui-shell-layout-2026-12-31`; a subsequent branch lookup confirmed the branch is absent.
- Responsive browser coverage checks shell overflow and Artist/Person/Title/Song form layout at 320px, 375px and 600px. It does not establish full CRUD/editor-interaction acceptance or visual review beyond the automated checks.
- Owner boundary: Auth-Gateway provides authentication and validated identity only. Rockpedia exclusively owns local profiles, roles, permissions and authorization. Runtime environments do not grant or remove Admin privileges; the Development-only switch/fabricated actor remains temporary test scaffolding.
- PR #194 adds the UI-04 search type filter and counts. PR #195 completes UI-03; current progress is 131/235 = 55.7%. Issue #180 remains open for UI-05 and other remaining UI reconciliation work.

---

## Historical inventory — 2026-12-29 (superseded)

<!-- sealed-closed-snapshot -->
> **Closed historical snapshot — audit closed 2026-12-31.** Everything below this heading is frozen audit history, not current state. Use the current snapshot above.


**Audit date:** 2026-12-29  
**Repository:** `marcosbrandi/Rockpedia`  
**Default branch:** `master`  
**Audited master SHA:** `6d2e82f2db4450122dd73aa6a59373f5b682e504`  
**Adopted governance baseline:** Repo-Governance v1.5.0 tag target `40defd73fb4fbb11e5aa0f53969fd5989dab745b`  
**Current governance source:** Repo-Governance `master` HEAD `71a37ce3ec58b254114facec2807eb74c7f87708` (PR #28 updates the adoption registry only; normative process files checked against v1.5.0 are byte-identical)  
**Normative branch lifecycle:** [Repo-Governance Branch Lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/71a37ce3ec58b254114facec2807eb74c7f87708/docs/governance/BRANCH-LIFECYCLE.md)

This is a replaceable snapshot of the implementation and branch state. The detailed roadmap remains the authority for planned work, priorities, acceptance criteria and progress. Code on the audited implementation ref and exact-SHA validation evidence determine what is actually delivered.

## 1. Audit result

- GitHub reports `master` as the default branch. Its current tip is `6d2e82f2db4450122dd73aa6a59373f5b682e504`, the merge commit for PR #151.
- The original inventory baseline contained **19 branches** (`master` plus 18 non-default refs). The refreshed live GitHub list on 2026-12-29 contains **22 branches**: `master` plus **21 non-default branches**. Three post-baseline proposal refs are recorded individually in the inventory table: PR #148, PR #150 and PR #151.
- Only `master` is marked protected by GitHub. All 21 other current branch refs report `protected: false`.
- The live open PR heads are #65 (Draft), #122, #148 and #150 (Draft). PR #151 merged into `master`; its source branch remains present because the first post-merge cleanup run failed before branch eligibility evaluation. Preserve the four open PR heads.
- One closed, unmerged branch is explicitly documented as retained historical provenance: `docs/record-pr37-merge-2026-12-15` (PR #38).
- Fourteen other branches are stale/abandoned candidates for owner-authorized retirement, subject to the individual notes below. They are not eligible for the current merged-PR cleanup workflow because their associated PRs were closed without merging or no merged PR association was established.
- The separate `main` branch is 850 commits behind `master`, has no commits absent from `master`, and is explicitly excluded by the cleanup workflow. Its retirement is a separate owner decision.
- The branch `automation/validated-branch-cleanup-2026-12-29` is the source of merged PR #151 and is eligible for the adopted post-merge cleanup path in principle: exact merge SHA `6d2e82f2db4450122dd73aa6a59373f5b682e504` passed post-merge validation run #52585842448. However, cleanup run #52586167744 failed before eligibility evaluation because it could not resolve the required validation workflow; no branch deletion occurred. This is an automation defect to fix and revalidate. The other 14 closed-unmerged retirement candidates remain outside this workflow.

No branch was deleted or rewritten during this audit.

## 2. Validation and cleanup evidence on current master

PR #151 merged as `6d2e82f2db4450122dd73aa6a59373f5b682e504`.

- Exact-SHA post-merge validation: [run #52585842448](https://github.com/marcosbrandi/Rockpedia/actions/runs/52585842448) succeeded on the exact merge SHA. The build and all five test partitions passed; `docker-build` was skipped by the successful documentation-only classifier.
- Governed branch cleanup: [run #52586167744](https://github.com/marcosbrandi/Rockpedia/actions/runs/52586167744) failed before eligibility evaluation. Its log reports that the required validation workflow could not be found or was disabled, despite the workflow existing and being active (`validate-dev-scaffold.yml`, workflow ID `442133106`). No branch was deleted.
- The source branch for PR #151, `automation/validated-branch-cleanup-2026-12-29`, is still present pending repair and successful cleanup validation.

The current cleanup workflow is `.github/workflows/cleanup-merged-branches.yml`. It only considers same-repository PRs merged into `master`, requires a successful `Validate Rockpedia development scaffold` push run for the exact merge SHA, requires no open PR on the source branch, and deletes only when the current source ref still equals the PR's recorded head SHA. It excludes `master`, `main` and `integration/consolidated`.

This matches the adopted shared branch lifecycle: a merge alone, a PR-head check alone, age, or a similar branch name is not sufficient for deletion. The cleanup workflow currently has a defect in resolving the active validation workflow; no deletion is authorized until that is repaired and exact-SHA cleanup succeeds. Closed-unmerged branches require separate assessment and authorization.

## 3. Complete branch inventory

Commit distance is measured against the audited `master` SHA using GitHub's compare API. “Ahead” is the number of commits on the listed branch not reachable from `master`; “behind” is the number of `master` commits not reachable from that branch. A diverged branch may contain old work that is already superseded; distance alone does not establish that its content should be merged.

| Branch | Current tip SHA | Ahead | Behind | GitHub protected | PR / current disposition |
|---|---|---:|---:|---|---|
| `master` | `6d2e82f2db4450122dd73aa6a59373f5b682e504` | 0 | 0 | Yes | Default branch; retain |
| `automation/validated-branch-cleanup-2026-12-29` | `cb912512c1af890b7e8bb3d835331ef9553b1371` | 4 | 1 | No | PR #151 merged; exact-SHA post-merge validation passed; cleanup run #52586167744 failed before eligibility evaluation; preserve until automation is repaired |
| `docs/repository-state-and-branch-inventory-2026-12-28` | Tracked by live PR metadata | n/a | n/a | No | PR #148 merged 2026-12-30 |
| `docs/withdraw-unverified-roadmap-percentages-2026-12-28` | `7ec8a17ee68819d84eef1547264a2abda34eca22` | 67 | 0 | No | PR #150 merged 2026-12-30 |
| `copilot/complete-implementation-plan` | `59385ba709e2c174f0254b5de54997b30b2c2c23` | 0 | 851 | No | No unique commits relative to master; retirement candidate |
| `copilot/featurescaffold-rockpedia` | `38203bfd6f77fe803346ac9aa83865c86eb85714` | 1 | 859 | No | One branch-only commit; compare reports no changed files; retirement candidate |
| `copilot/featurescaffold-rockpedia-again` | `fa12253096028f8f8f5f7c22c842b9ec024158ef` | 1 | 859 | No | One branch-only commit; compare reports no changed files; retirement candidate |
| `docs/auth-gateway-bff-contract-sync-2026-12-14` | `e225c22adafa92dfd160ca7e93f431e9a91bbe35` | 2 | 160 | No | PR #32 closed unmerged; superseded by later Auth-Gateway contract reconciliation; retirement candidate |
| `docs/auth-gateway-bff-contract-sync-rebased-2026-12-14` | `7040ade230bef343d1d7582fdb3624a3fde0949a` | 3 | 158 | No | PR #35 closed unmerged; superseded by merged PR #36 from a different source branch; retirement candidate |
| `docs/project-memory-sync-2026-12-18` | `5d08deaa15059b773ed54e56f63741ebd9d4bc30` | 2 | 112 | No | PR #70 closed unmerged; later project-memory/roadmap synchronization supersedes this snapshot; retirement candidate |
| `docs/readme-ecosystem-governance-clarification-2026-12-23` | `ad024903e362ca205a406f7c7191d44a0f173518` | 1 | 32 | No | PR #122 merged 2026-12-30 |
| `docs/record-pr37-merge-2026-12-15` | `d044db7f2f0f5ad297eb60abc44a6a79bde500c7` | 1 | 155 | No | PR #38 closed unmerged; its description explicitly says to retain this branch as historical provenance; preserve |
| `docs/record-pr-52-and-53-2026-12-16` | `3a7f5e6a6ccd0e62c7a3b065bc080abeacc7d53d` | 1 | 140 | No | PR #54 closed unmerged; later PR #55 merged from a different `-v2` source branch; retirement candidate |
| `docs/record-ranking-settings-merge-2026-12-16` | `ce04346dd550a1bfd4c326d5c9dddc5888052d26` | 1 | 136 | No | PR #63 closed unmerged; retirement candidate after confirming its memory update is represented on master |
| `docs/rp001-7-postgres` | `d7a6632d99dbf93ddbbb63e274c309aca1d1a654` | 3 | 57 | No | PR #98 closed unmerged; its README/roadmap/memory snapshot is superseded by later RP-001 reconciliation; retirement candidate |
| `feature/admin-ranking-settings-2026-12-16` | `441f66cdea9e1f01c3ed8de0fef0768c5d779805` | 27 | 137 | No | PR #58 closed unmerged; superseded by later attempts and merged PR #62; retirement candidate |
| `feature/admin-ranking-settings-2026-12-16-ci` | `958f8a5a3977ed49bd785ca1b560eff2571d1d84` | 31 | 137 | No | PR #60 closed unmerged; superseded by later attempts and merged PR #62; retirement candidate |
| `feature/admin-ranking-settings-2026-12-16-final` | `580ad39b0757457157c30578398f4ac6ee3aea5b` | 28 | 137 | No | PR #59 closed unmerged; superseded by later attempts and merged PR #62; retirement candidate |
| `feature/admin-ranking-settings-2026-12-16-verified` | `8e0471f4757a2b7a00199c607d0e246974428e1d` | 33 | 137 | No | PR #61 closed unmerged; superseded by merged PR #62 from `feature/admin-ranking-settings-2026-12-16-final-check`; retirement candidate |
| `feature/comment-reports-2026-12-17` | `81469e0cb15fc64e2789b87ce9bab4b21ad3f81d` | 235 | 112 | No | PR #65 open Draft and parked by the roadmap; preserve |
| `main` | `42315469b2ddc22ed5e4bd1da4bbad1bd81ebf9e` | 0 | 850 | No | No unique commits relative to master; explicitly excluded by cleanup workflow; owner decision required before retirement |
| `test/81-lifecycle-aliases` | `a4adca28c41669636a42ef33878a86af54a488bb` | 1 | 57 | No | PR #99 closed unmerged; later PR #103 merged from a different `-current-master` source branch; retirement candidate |

### 3.1 Retirement candidates and branch-specific content review

The following **14 branches** remain retirement candidates. Their unique file deltas have been compared with the audited `master` baseline. The review below records whether their useful content is already integrated, superseded, or still requires preservation. This is a content disposition only; it is **not** deletion authorization.

| Branch | Branch-only delta and PR lineage | Verified disposition |
|---|---|---|
| `copilot/complete-implementation-plan` | 0 commits ahead of audited master; compare reports no changed files. | No unique file content. Retirement candidate. |
| `copilot/featurescaffold-rockpedia` | 1 commit ahead; tip is Copilot's `Initial plan` commit; compare reports no changed files. | No unique file content. Retirement candidate. |
| `copilot/featurescaffold-rockpedia-again` | 1 commit ahead; tip is Copilot's `Initial plan` commit; compare reports no changed files. | No unique file content. Retirement candidate. |
| `docs/auth-gateway-bff-contract-sync-2026-12-14` | PR #32 changed `PROJECT_MEMORY.md` and the Auth-Gateway integration contract; superseded by PR #35 and merged PR #36. | Contract blob is byte-identical to current master. Candidate BFF constraints remain in the canonical contract. No unique contract change remains. |
| `docs/auth-gateway-bff-contract-sync-rebased-2026-12-14` | PR #35 reapplied the contract update on newer master; then superseded by merged PR #36. | Contract blob is byte-identical to current master. No unique contract change remains. |
| `docs/project-memory-sync-2026-12-18` | PR #70 changed only `PROJECT_MEMORY.md`; closed unmerged and superseded by merged PR #108. | Its PR #62 merge correction is now in project history; its PR #63/#65 audit remains represented in current memory/status. No unique content remains. Retirement candidate. |
| `docs/record-pr-52-and-53-2026-12-16` | PR #54 changed only `PROJECT_MEMORY.md`; superseded by merged PR #55 from the v2 branch. | Current memory contains the PR #52/#53 records; PR #53 is summarized in project history. PR #54's patch contains malformed line joins and a large accidental deletion; do not merge it. Candidate. |
| `docs/record-ranking-settings-merge-2026-12-16` | PR #63 changed only `PROJECT_MEMORY.md`; closed unmerged. | Its unique PR #62 merge/head/CI evidence has been migrated to project history, and the stale “PR #62 open” memory status is corrected on this proposal branch. Candidate. |
| `docs/rp001-7-postgres` | PR #98 changed `PROJECT_MEMORY.md`, `README.md` and `docs/project-roadmap.md`; closed unmerged. | Superseded by merged PRs #96/#97 and later status reconciliation. Current memory/history record the successful post-merge run #50939914198; the branch's pending wording is stale. Candidate. |
| `feature/admin-ranking-settings-2026-12-16` | PR #58; 27 commits ahead. Intermediate implementation/test state. | Superseded by the subsequent #59–#62 attempts and merged PR #62. Its `MergeHandlerTests.cs` is an earlier, non-final version. Candidate; do not merge. |
| `feature/admin-ranking-settings-2026-12-16-ci` | PR #60; 31 commits ahead. Intermediate implementation/test state. | Superseded by #61 and merged PR #62. Its `MergeHandlerTests.cs` contains an intermediate duplicated/obsolete test state; the final file is in master. Candidate; do not merge. |
| `feature/admin-ranking-settings-2026-12-16-final` | PR #59; 28 commits ahead. Intermediate implementation/test state. | Superseded by #60/#61 and merged PR #62. Its `MergeHandlerTests.cs` is an earlier, non-final version. Candidate; do not merge. |
| `feature/admin-ranking-settings-2026-12-16-verified` | PR #61; 33 commits ahead. Final pre-merge validation attempt. | Superseded by merged PR #62. Sampled ranking use-case, ranking tests and merge-test files are byte-identical to master. Candidate; no implementation should be reintroduced. |
| `test/81-lifecycle-aliases` | PR #99; one added test file. Superseded by merged PR #103. | `CatalogLifecycleRegressionTests.cs` is byte-identical to current master. Candidate. |

The ranking branch review compared the 34 source/test files changed by PR #62 between the final pre-merge PR #61 branch and master: 25 blobs are byte-identical; the nine differences are later master changes, including the PR #138 SignalR-to-SSE replacement in `Api/Program.cs`, not unique ranking work. Across all four ranking branches, `RankingSettingsUseCases.cs` and `RankingSettingsHandlerTests.cs` are byte-identical to master. `MergeHandlerTests.cs` is the only ranking-specific file that differs: PR #58/#59 contain the earlier 23,984-character version, PR #60 contains a 42,242-character duplicated/intermediate version, and PR #61 contains the exact 24,779-character master version. PR #62 is the integrated source of truth. This is content comparison evidence, not a claim that every historical commit on those branches passed CI.

These are not merged-PR cleanup failures. The current automated workflow intentionally does not delete closed-unmerged branches. Do not delete them manually or infer authorization from age or PR closure. If retirement is approved, use a separate owner-authorized, auditable workflow path.

### 3.2 Separate owner decision: `main`

`main` is not a current integration branch: it is 850 commits behind `master` and contains no commits absent from `master`. GitHub reports it as unprotected, while the cleanup workflow explicitly excludes it. This is a policy exception, not an automatic-cleanup failure. Decide whether to retain it as a historical ref or formally retire it through an approved workflow change.

### 3.3 Branches to preserve

- `master`: default and protected.
- `feature/comment-reports-2026-12-17`: PR #65 is open Draft; the roadmap currently parks this work. Preserve it without rebasing or merging unless explicitly reprioritized.
- `docs/readme-ecosystem-governance-clarification-2026-12-23`: PR #122 remains open. Its useful README content is incorporated in the PR #148/#150 proposals with v1.5.0 and the RockCatalog historical-reference boundary. The original PR still cites v1.1.0; preserve it until the owner decides whether to close/supersede it.
- `docs/record-pr37-merge-2026-12-15`: PR #38 explicitly records that the branch is retained unchanged as historical provenance.

### 3.4 Temporary proposal branches (created after the baseline capture)

- Branch: `docs/repository-state-and-branch-inventory-2026-12-28`
- PR: [#148](https://github.com/marcosbrandi/Rockpedia/pull/148), open; documentation-only.
- GitHub currently reports this temporary branch as unprotected. Its live head SHA is tracked by PR #148 rather than embedded in this self-referential snapshot.
- This branch is the temporary vehicle for this status/roadmap/memory update. It is excluded from the 19-branch baseline inventory above because it did not exist when that baseline was captured. If merged, it must follow exact-merge-SHA post-merge validation and the governed cleanup workflow; it is not an abandoned-branch retirement candidate.
- A second temporary documentation branch is tracked by [PR #150](https://github.com/marcosbrandi/Rockpedia/pull/150), `docs/withdraw-unverified-roadmap-percentages-2026-12-28`. Its current head is tracked by the PR; it withdraws unsupported estimates, decomposes Phase 0, documents the Phase 1 denominator gap, corrects architecture/Codespaces documentation and incorporates PR #122's useful README boundary. It is open Draft and not integrated. Exact-head validation evidence is recorded in the PR and must be refreshed after any further push.
- A third proposal branch is tracked by [PR #151](https://github.com/marcosbrandi/Rockpedia/pull/151), `automation/validated-branch-cleanup-2026-12-29`. At this snapshot its exact head is `cb912512c1af890b7e8bb3d835331ef9553b1371` (4 commits ahead of `master`, 0 behind); exact-head PR CI [run #52579720090](https://github.com/marcosbrandi/Rockpedia/actions/runs/52579720090) passed. It proposes scheduled backfill for successful exact-SHA merged-PR validations and controlled manual verification with dry-run enabled by default. It is open, non-Draft and unmerged; it does not authorize or perform branch deletion before integration. Preserve it pending review.

## 4. What is already integrated on master

The application-code audit in PR #145 reviewed `master` at `256812754aebb7d72cd7351dd43ef6ee85a4172f`. PRs #145, #146 and #147 after that baseline changed documentation, project memory and GitHub Actions workflows only. No application-code changes landed after the audit baseline, so the static code findings remain applicable to current master `5f59b46974cbe1455c7ad44d8cb4298558aadf03`.


### Source and test project inventory

The audited tree contains 351 tracked files under `src/`, distributed as follows. Counts are repository files, not LOC or a measure of feature completeness.

| Source project | Tracked files |
|---|---:|
| `Rockpedia.Api` | 48 |
| `Rockpedia.AppHost` | 2 |
| `Rockpedia.Application` | 44 |
| `Rockpedia.Domain` | 29 |
| `Rockpedia.Infrastructure` | 82 |
| `Rockpedia.Shared.Models` | 15 |
| `Rockpedia.Shared.UI` | 5 |
| `Rockpedia.Web` | 126 |
| **Total** | **351** |

### Documentation inventory

The audited master contains 43 files under `docs/`:

| Documentation area | Files | Purpose |
|---|---:|---|
| `docs/architecture/` | 29 | Domain decisions, architecture, product workflows, source/evidence, assessments and historical audits |
| `docs/decisions/` | 6 | Accepted/proposed Architecture Decision Records (ADR-001 through ADR-006) |
| `docs/development/` | 2 | Docker/Aspire development and GitHub Codespaces |
| `docs/governance/` | 1 | Repo-Governance adoption record |
| `docs/ingestion/` | 4 | Artist, Person, Song and Title research-agent definitions |
| `docs/project-roadmap.md` | 1 | Detailed phase plan and acceptance criteria |
| **Total** | **43** | |

This is a file inventory, not a claim that all 43 documents are current. The stale/contradictory architecture and active-guidance documents are tracked separately in DOC-07/DOC-08 and Issue #149.

The five test projects contain 56 C# files plus five project files (61 tracked files total):

| Test project | C# files | Total tracked files | Primary scope |
|---|---:|---:|---|
| `Rockpedia.Api.Tests` | 5 | 6 | HTTP endpoint and API integration |
| `Rockpedia.Application.Tests` | 13 | 14 | Use cases, handlers and application workflows |
| `Rockpedia.Browser.Tests` | 2 | 3 | Browser-level Dashboard SSE lifecycle/reconnection |
| `Rockpedia.Domain.Tests` | 13 | 14 | Domain entities and invariants |
| `Rockpedia.Infrastructure.Tests` | 23 | 24 | Persistence, read stores, PostgreSQL and integration behavior |
| **Total** | **56** | **61** | **Five test projects** |

These counts describe the tracked tree only. They do not imply that every UI workflow has browser coverage or that every integration path has PostgreSQL-backed regression tests; the remaining evidence gaps are listed in the roadmap and Issue #149.

The following deliveries are present on master and have the validation evidence recorded in the roadmap/project memory:

- Person plus solo-Artist creation is implemented as one application operation with atomic persistence/audit behavior.
- Release date prefill and Track editing preserve the selected Song and RecordingVersion.
- Admin soft-delete recovery exists for the catalog types identified in the RP-001 audit; Evidence can be edited/restored.
- CatalogReference supports typed bibliography for Artist, Person, Title and Song.
- LineUp and LineUpMember periods can be edited.
- Public Artist, Person, Title, Song and Release lists use server-side pagination.
- Dashboard live updates use the accepted SSE-only architecture. SignalR has been removed from Rockpedia's dashboard path; PostgreSQL outbox retention and per-replica listener health are implemented.
- The 30-minute SSE soak passed with 128 streams across two replicas and 30 notification rounds. Browser lifecycle/navigation regression scenarios are integrated and validated.
- Batching improvements are integrated for Title-to-Song display data, Release tracklists, alias ambiguity counts, Evidence visibility checks and ingestion duplicate searches. These provide bounded-query regression evidence, not runtime latency/throughput benchmarks.
- Repo-Governance v1.5.0 is adopted and validated.
- The exact-merge-SHA branch cleanup workflow is implemented and has successful post-merge cleanup evidence for recent merged PRs, including PRs #145, #143, #112 and #146. PR #147's own post-merge cleanup is run #41.

See the [detailed roadmap](project-roadmap.md) and [RP-001 code reconciliation](architecture/catalog-closure-audit-reconciliation.md) for the complete delivery history and evidence.

## 5. Current roadmap position and remaining work

The roadmap remains the authority for priority and sequence. RP-001 is still **In progress**; the completed audit/reconciliation work does not mean RP-001 is complete.

The remaining RP-001 queue recorded by the current roadmap/code audit is:

1. Implement the already-decided `Artist.Type` enum (`Band`, `SoloArtist`, `Project`) only after the approved implementation/backfill gate is satisfied.
2. Add an Admin include-deleted read path and UI recovery control for soft-deleted Artist/Person aliases.
3. Add the missing Person activity-period edit workflow, using the existing update command/API.
4. Replace the identified per-LineUp, per-ReleaseMedium and per-Recording UI/API request fan-out with bounded batch/aggregate reads.
5. Add server-side pagination or bounded search to the five Admin editors: Artist, Person, Title, Song and Release.
6. Add focused PostgreSQL coverage for remaining Person-credit and Release/Recording relational invariants.
7. Decide whether Evidence must cover LineUp existence/dates or identity/biographical assertions before expanding its schema.

RP-002 geographic normalization remains behind RP-001. PR #65 and Issue #71 remain parked unless explicitly reprioritized.

### Database and catalog population stage

No persistent application catalog database has been created, and catalog population has not started, per the project owner's current clarification. PostgreSQL instances used by CI are ephemeral test infrastructure; they are not a populated Rockpedia catalog database. Do not run a catalog inventory/backfill or introduce a production data migration at this stage.

### Progress percentages

The README and roadmap still carry legacy estimates. They have not yet been recalculated from the equal-weight acceptance-criteria method required by adopted Repo-Governance v1.5.0. Do not treat those legacy percentages as reproducible completion metrics or change them without repairing the criteria and evidence.

## 6. Governance and configuration findings

1. **Branch protection:** GitHub currently marks only `master` as protected. Every non-default branch in the inventory reports `protected: false`. This should be reconciled with the project's owner preference to protect unintegrated/unvalidated work branches. The inventory PR does not change protection settings.
2. **`main` exclusion:** the cleanup workflow skips `main`, but GitHub does not mark it protected. The branch is stale and has no unique commits; the exception needs an explicit retain/retire decision.
3. **Closed-unmerged branches:** `.github/workflows/cleanup-merged-branches.yml` runs after a successful validation push to `master` (or manual `workflow_dispatch`), enumerates only closed PRs merged into `master`, preserves open PR heads, excludes `master`/`main`/`integration/consolidated`, requires a successful validation run for the exact merge SHA, and deletes only when the source branch tip still equals the merged PR head SHA. It does not delete closed-unmerged branches. The 14 candidates above need a separate owner-authorized retirement path; do not broaden automatic cleanup to all closed PRs.
4. **README synchronization:** PR #122 remains open, but its useful changes have been incorporated into the PR #148/#150 proposal README. The proposals correct the governance version and RockCatalog classification; neither is integrated on master. Do not close or rebase PR #122 without owner approval.
5. **Architecture-document drift:** `target-architecture.md` and `product-workflows.md` still described SignalR as pending and the BFF as unselected; the Codespaces guide also said runtime validation was still required despite the 2026-12-17 Rockpedia DEV validation. PR #150 corrects these records and documents the exact PostgreSQL trigger table boundary.
6. **Residual retired-transport configuration:** `src/Rockpedia.Web/nginx.conf` still contains a `/hubs/` reverse-proxy/WebSocket location, and `src/Rockpedia.Application/DependencyInjection.cs` has a stale SignalR-backed notifier comment. Search found no `AddSignalR`, `MapHub`, `HubConnection` or SignalR client package on master. Do not treat this as a live hub; assess and remove the unused config/comment in a separate focused code PR, not in the documentation proposals.

## 8. Remediation plan — ordered corrective work

**Execution tracker:** [Issue #149](https://github.com/marcosbrandi/Rockpedia/issues/149). The table below defines the findings and order; Issue #149 tracks completion checkboxes and evidence.

The inventory is not the completion of the task. The following remediation sequence converts each verified discrepancy into an auditable action. The detailed roadmap remains the execution authority; this section is a status-to-action index. No destructive branch operation or GitHub protection change is authorized by this plan alone.

| ID | Priority | Finding | Corrective action | Completion evidence / gate |
|---|---|---|---|---|
| DOC-01 | P0 | Audited master README still carries legacy estimates (68% overall and phase estimates). PR #148/#150 now expand the Phase 1 crosswalk across P1-D01–D17 and include the P2-13/P2-18 shared lifecycle/visibility outcome once, and the roadmap now maps all 14 RP-001 gaps to candidate outcomes with explicit counting treatment. The denominator remains uncountable until each candidate is reconciled against owner-approved active scope, code, required tests and exact-SHA evidence, and the gap mapping is validated for completeness. | **Proposed in PR #150:** withdraw unsupported legacy estimates, retain only Phase 0's reconciled 12.5 / 14 = 89.3%, move the shared multi-application PostgreSQL composition criterion to Phase 9 (P9-01), withhold other phase/overall values, and document Phase 1 denominator repair (decompose, deduplicate and crosswalk approved scope to code/tests). | Reproducible numerator/denominator per phase and overall; README and roadmap identical; exact-SHA code audit recorded. PR #150 is open Draft and not integrated. Its current head SHA and exact-head CI result are intentionally maintained in live PR metadata and [Issue #149](https://github.com/marcosbrandi/Rockpedia/issues/149), because any documentation update changes the branch head. |
| DOC-02 | P0 | README's recent-delivery summary is behind current master and does not summarize the latest merged PRs #140–#147. | Rewrite only the concise current-state summary from verified master history/code; retain dated narratives in project history rather than README. Add/repair navigation to roadmap, status and canonical topic/decision docs. | PR #150 removes the stale delivery log and replaces it with a current-capabilities summary; dated PR #140–#147 delivery evidence is in `project-history.md`; changed-document local links pass. This remains an unmerged proposal. |
| DOC-03 | P0 | PR #122's README/governance clarification branch cites Repo-Governance v1.1.0 although this repository adopted v1.5.0. | Preserve its useful Repo-Governance/RockCatalog boundary changes in the reviewed PR #148/#150 proposal README; leave PR #122 open until the owner decides whether to close or supersede it. | Proposal README uses v1.5.0 and places RockCatalog only under historical references; no close/rebase of PR #122 without approval. |
| DOC-04 | P1 | Master roadmap has duplicate top-level headings and a long chronological update-history tail; shared standard separates roadmap, history and working memory. | **Proposed in PR #150:** normalize roadmap to one title and active scope/criteria/status/evidence; move significant completed dated events into `docs/project-history.md`; preserve useful PR/SHA/CI links and concise evidence references. | Proposal roadmap has one H1 and links to separate history; PR #148/#150 history blobs are byte-identical and now record the PR #7–#9 repository baseline, PR #73 initial roadmap/governance baseline, and later delivery closeouts including PR #62/#64. Full memory-to-history mapping remains under DOC-06. |
| GOV-01 | P0 | The active repository ruleset `master protection` (ID `29373490`) targets only `refs/heads/master`; all 21 other branches report unprotected. It enforces deletion/non-fast-forward restrictions and requires a PR, but allows 0 approvals, does not dismiss stale reviews or require thread resolution, permits merge/squash/rebase, and has non-strict required checks (`dotnet-build`, `dotnet-test`, `docker-build`). No bypass actors are configured; current-user bypass is `never`. | Design protection for the five active unintegrated branches (PR #65, #122, #148, #150 and #151), while leaving closed-unmerged retirement candidates out of the active protection set. Review approval/thread-resolution and strict-check policy with the owner; preserve the governed cleanup workflow's authorized ability to delete only eligible merged source refs. Apply settings only after an approved plan and a disposable-branch test. | Effective ruleset API evidence recorded; settings changes still require owner approval, test evidence and verification that cleanup automation remains correctly scoped. |
| BR-01 | P1 | Fourteen closed-unmerged/unassociated branches are stale candidates, but age/PR closure alone does not prove safe deletion. | Per-branch content disposition is recorded in §3.1. The ranking variants were compared against master; PR #70's unique PR #62 closeout was moved to history, while its PR #63/#65 audit remains in current memory/status. | Content-level review and manifest complete for all 14; owner approval and a governed retirement path remain pending. No branch deletion authorized. |
| BR-02 | P1 | Approved retirement of closed-unmerged branches has no dedicated governed execution path; merged-PR cleanup correctly does not cover them. | Design a separate explicit, allowlisted, dry-run-first retirement workflow requiring owner approval and rechecking branch SHA/open PR/protection at execution time. Do not broaden the merged-PR cleanup workflow. | Workflow tests prove dry-run, approval, race protection, exclusions and auditable deletion; no branch deleted before approval. |
| BR-03 | P1 | `main` is 850 commits behind and excluded from cleanup, with no unique commits, but its retention purpose is undocumented. | Determine whether it is an intentional historical ref or obsolete default-branch remnant; record the decision and, only if retirement is approved, use the governed retirement workflow. | Explicit decision record and verified ref disposition. |
| GOV-02 | P1 | The inventory is a point-in-time snapshot; manual checks can drift as branches/PRs/settings change. The existing cleanup workflow is correctly destructive only for exact-head validated merged PR branches; it is not a repository-wide drift report. The validation workflow has no `issue_comment` trigger today. | Add a non-destructive repository-governance audit workflow that reports branch refs, protection, open/closed PR linkage, stale candidates, and missing post-merge cleanup evidence. It must report only and never delete. If a comment-command trigger is introduced later, authorize using the comment author's login/allowlist and inspect `github.actor`; do not reject solely because GitHub App performed the action. | Scheduled/manual report artifact or issue; deterministic output; no deletion permission; tests for branch/PR/ruleset drift and any authorized comment path. |
| GOV-03 | P1 | The no-N+1 rule is already present in Rockpedia and MusicHub `AGENTS.md` and is intended to apply across the Rockpedia ecosystem. The current Auth-Gateway, AI-Gateway and Sentinel `AGENTS.md` files do not contain it. Repo-Governance v1.5.0 is explicitly process-only and leaves technical standards to each project. | Do not add a technical standard to Repo-Governance. Track owner-approved adoption in each component's own `AGENTS.md` / project instructions, and verify the rule is consulted during work in every active ecosystem repository. No sibling repository is changed by this Rockpedia inventory. | Live `AGENTS.md` checks recorded for Rockpedia, MusicHub, Auth-Gateway, AI-Gateway and Sentinel; per-repository adoption is completed by the owning project; Repo-Governance remains process-only. |
| DOC-05 | P2 | Documentation validation currently checks local Markdown file paths but not semantic consistency between README, roadmap, governance pin and status snapshot. | Extend validation only for deterministic checks: canonical links, pinned governance version/commit, one README roadmap link, progress arithmetic once repaired, and status audit date/ref. Keep semantic code review separate. | Tests for valid/invalid fixtures and passing exact-SHA documentation workflow. |
| DOC-06 | P1 | Master `PROJECT_MEMORY.md` is 416,670 characters / 234 headings; the PR #148 proposal is 383,839 characters / 223 headings. Exact comparison found 18 source headings removed and 7 added (net −11 headings / −32,831 characters). The audit maps 116 + 106 = 222 retained section headings and contains an explicit source-to-proposal delta table for all 18 removed and 7 added headings. | Complete content-level verification of every retained owner instruction/decision and every removed section's destination. Preserve canonical domain decisions, current operating rules and cross-project boundaries; retain dated delivery evidence in project history; classify routine memory-sync PRs as GitHub history rather than product milestones. Do not reduce memory further until remaining cross-project and owner-decision checks are closed. | All 222 retained section headings match the source; all 18 removed and 7 added headings have explicit dispositions; PR #7–#9 bootstrap and PR #73 roadmap-governance history are recorded; explicit Verify rows are cleared; live Auth-Gateway, MusicHub, AI-Gateway and Sentinel status/contract references and per-repository engineering-rule adoption remain tracked as separate items. No additional memory reduction is authorized by this inventory. |
| DOC-07 | P1 | Architecture documents still contain conflicting status: `docs/architecture/README.md` says runtime implementation has not started, refers to the absent `foundation/architecture` branch and labels ADR-006 a prototype; `product-workflows.md` retains stale claims that the public read-first catalog, People/search/rankings, Recording, Title-LineUp and Person Songbook workflows are absent or still undecided, and says approved Genre/ranking/compilation/Role decisions and implementation remain open, although PR #150 corrected only its SSE section; `catalog-search-and-rankings.md` contains contradictory tier/tie-break status and stale SignalR refresh language; `ratings-and-collection-proposal.md` still broadly says no schema/implementation is authorized and retains outdated ranking-decision status; `domain-model.md` says Source/Evidence and Recording schema/implementation are absent despite current entities, mappings, migrations, endpoints and UI; `artist-membership-and-credits.md` still describes Duo/Trio as Artist identity categories, marks PC-06/PC-07 Role decisions pending and says no persistence schema is approved; `relational-model-proposal.md` has a stale implementation-gate header, references the absent `foundation/architecture` branch and retains old Duo/Trio examples; `source-evidence-model.md` already contains a 2026-12-27 implementation reconciliation on master and PR #150 adds a more detailed 2026-12-28 current-state section; `domain-closure-proposal.md` must be read with its later 2026-12-12 scoped-construction-release note, which authorizes approved vertical-slice construction with owner approval and green CI while full Auth-Gateway/runtime/legal gates remain closed; `auth-gateway-integration-contract.md` still links to the 303-commit-stale `foundation/identity-architecture` branch and, with `local-user-lifecycle.md`, still says public self-registration is undecided despite the owner-approved open-registration-via-Auth-Gateway decision; `source-capability-assessment.md` and `source-repository-assessment.md` are dated 2026-12-04 assessments without explicit historical banners; and ADR-003 still lists SignalR dispatch as an open design topic despite accepted ADR-006. PR #150 corrects some, but not all, of these documents. | Reconcile each document against the owner-approved domain closure register, current master code and accepted ADRs. Correct or explicitly mark superseded proposals; update the architecture index; align deployment-status wording with the already-settled project decision without reopening it. Preserve the unmerged PR #150 corrections as proposals until reviewed. | Every architecture index/status claim agrees with current master and owner decisions; ranking tiers match the migration seed; Role and Source/Evidence statuses are accurate; no contradictory deployment-status text; exact-head CI for the documentation proposal. |
| DOC-08 | P1 | Active contributor/agent/setup guidance remains stale: `CONTRIBUTING.md` and `.github/copilot-instructions.md` still describe old .NET 10/Supabase/branch conventions; `dev/dev-start.sh`, `dev/dev-stop.sh` and `dev/validate-setup.sh` still start/check Supabase and recommend the old SDK; the Postman collection still contains legacy API routes and `supabaseJwt`. | Reconcile active guidance with the current .NET 11/PostgreSQL/Aspire/API/branch baseline. Where an artifact is no longer supported, mark it clearly as historical/superseded rather than leaving it as active setup guidance. Preserve only current workflows and authentication assumptions. | Contributor and agent instructions match current architecture; scripts either work against the current stack or are clearly retired; Postman requests target current routes/auth; no stale Supabase setup is presented as current. |\n| XPROJ-01 | P1 | All five active repositories (Rockpedia, Auth-Gateway, MusicHub, AI-Gateway and Sentinel) record Repo-Governance v1.5.0 in `docs/governance/SHARED-GOVERNANCE.md`. Rockpedia's Auth-Gateway integration contract still links to `foundation/identity-architecture` (live branch `08e2767747674db237d7608d1b41983396e24829`, 303 commits behind master); the four linked contract documents differ from live Auth-Gateway master. Auth-Gateway `PROJECT_MEMORY.md` says master is `2d7a36aa505abcd57d24f86f9eb1ff1bd6dc52aa`, while live master is `847c7dfde2228e1318a1fd2e0d66ea831d9f2714`. The Rockpedia integration contract and `local-user-lifecycle.md` still say public self-registration is undecided and both link to the stale Auth-Gateway branch, despite the owner-approved open-registration-via-Auth-Gateway decision. Local account provisioning, activation defaults and role assignment remain separate open gates. MusicHub `PROJECT_MEMORY.md` has an earlier PR #14 proposed/unintegrated section (later line 225 records the merge) and still says SSE PR #31 is unintegrated despite its merge; its top snapshot omits the current PR #31/#32 state. AI-Gateway `CURRENT-STATE.md` still reflects the snapshot after PR #121, records master at `d64f46f133c2d6376796b5a3f89f8bf38f2512d1` and lists PR #122 open, although live master is `27a39c07f661f4d11d04d936493552f75d316517` and PR #122 is merged; PRs #123 and #125 are open. Sentinel `PROJECT_MEMORY.md` still says `docs/domain-decisions` is unmerged and its SSE adoption branch is unintegrated, although PR #2 and PR #23 are merged and `docs/domain-decisions` is absent from live branches. Sentinel Q16 uses Title only as an example and does not state the Rockpedia-approved Title/Release-only integration boundary. The no-N+1 instruction is absent from Auth-Gateway, AI-Gateway and Sentinel `AGENTS.md` (see GOV-03). | Update only Rockpedia-owned links and memory after inventory: point Auth-Gateway references to live master or immutable document SHAs; update Rockpedia registration wording; preserve the Title/Release-only Sentinel boundary in Rockpedia context until Sentinel adopts it; keep sibling repository status as live-verified pointers and do not change sibling repositories from this PR. Recheck cross-project status against each owning repository before reuse. | Cross-project links resolve to current master or immutable SHAs; status claims are live-verified; Sentinel's own contract explicitly records the agreed target boundary before the Rockpedia memory pointer is reduced; no sibling repository is modified by this workstream. |\n| DOC-10 | P1 | Roadmap tracking Issue #72 has a top banner withdrawing legacy percentages, but its body still contains the older 83.3% / 15-criterion Phase 0 calculation, outdated phase/backlog tables and stale PR #73 branch references. | After the canonical README/roadmap proposals are reviewed and integrated, synchronize Issue #72 to the current roadmap and README; move dated historical snapshots out of the active tracking body and preserve them in project history/comments. Do not create a third competing roadmap version before #148/#150 are resolved. | Issue #72's active summary and queue match integrated master README/roadmap; no legacy percentage is presented as current; historical evidence remains preserved. |\n| CODE-02 | P2 | `src/Rockpedia.Domain/Catalog/Artist.cs` XML documentation still lists Duo/Trio as identity categories even though the owner-approved Artist.Type values are Band, SoloArtist and Project. The current Artist.Type property/enum is not implemented. The `artist-membership-and-credits.md` and `relational-model-proposal.md` documents also retain Duo/Trio identity examples and have stale active status wording. | After inventory completion, update only the stale source comment and the current Artist membership design wording; clearly mark the superseded relational-model proposal as historical. Do not add Artist.Type, schema, migration or UI without explicit implementation authorization and a reviewed backfill decision. | Source comment/current design document reflect Band/SoloArtist/Project; historical proposal is explicitly historical; no implementation change is made. |\n| CODE-01 | P2 | SignalR retirement left a `/hubs/` Nginx proxy location and stale DI comment; no SignalR hub/client registration remains on master. | Review all references/consumers and remove only confirmed-unused configuration/comment in a separate focused code PR; keep this out of documentation-only PRs. | Source diff, exact-head CI, Docker/browser smoke and no live `/hubs/` consumer; no change made by this documentation audit. |

### Execution order and dependencies

1. **DOC-01 + DOC-02 + DOC-03** — establish truthful project status and governance-version consistency before any percentage or README claim is changed.
2. **DOC-04 + DOC-06** — reconcile roadmap/history structure and complete the memory source-to-proposal audit before any further reduction.
3. **DOC-07 + DOC-08 + XPROJ-01** — reconcile architecture documents, active contributor/setup guidance and cross-project references against current decisions and live owner repositories.
4. **GOV-01** — inspect and propose effective branch protection before changing GitHub settings; verify compatibility with exact-SHA cleanup.
5. **BR-01** — finish per-branch content review and produce a manifest. This is a prerequisite for BR-02.
6. **BR-02 + BR-03** — implement and validate the separately authorized retirement path; only then execute approved branch retirement. `main` remains a separate decision.
7. **GOV-02 + DOC-05 + GOV-03** — automate ongoing drift reporting and verify per-repository adoption of the existing no-N+1 rule after the canonical records are repaired.

### Scope boundaries

- Product implementation remains governed by the existing RP-001/RP-002 roadmap queue; this documentation/governance remediation does not reorder or silently replace product work.
- No database creation, catalog population, schema migration, Artist.Type backfill, branch deletion, branch protection change, PR closure, or merge is part of this documentation plan.
- No open PR branch is considered stale or eligible for retirement.
- A branch may be retired only after its unique content and references have been reviewed and the owner has authorized the governed workflow.

## 7. Audit method and limitations

- Branch refs and current tip SHAs were read from the GitHub branches API, not inferred from PR names.
- Commit distances and changed-file summaries were obtained by comparing every non-default branch against the audited `master` SHA.
- PR metadata was checked for the branches with identified PR associations, including merged-vs-closed status and actual source branch names. A merged PR's source branch is not assumed to have the same name as a superseded branch.
- Branch protection values are the GitHub API `protected` flags at audit time.
- This is a static repository/branch audit. It does not claim production runtime validation, a populated catalog database, or validation of every historical commit on every branch.
- No branch was deleted, rebased, merged, force-pushed or otherwise rewritten during the audit.

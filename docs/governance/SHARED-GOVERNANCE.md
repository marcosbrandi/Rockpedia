# Shared Governance Adoption

**Status:** Adopted and validated (v1.5.0).  
**Adoption date:** 2026-12-23  
**Governance repository:** https://github.com/marcosbrandi/Repo-Governance  
**Published release alias:** `v1.5.0`  
**Authoritative governance commit:** `40defd73fb4fbb11e5aa0f53969fd5989dab745b`

## v1.3.0 adoption evidence

- Adoption PR: [#123](https://github.com/marcosbrandi/Rockpedia/pull/123) (squash-merged into `master`).
- Merge commit: [`42ba4cef0248fdd322583f187ad417a5c9960d55`](https://github.com/marcosbrandi/Rockpedia/commit/42ba4cef0248fdd322583f187ad417a5c9960d55).
- Post-merge validation: [Validate Rockpedia development scaffold workflow run #51427949526](https://github.com/marcosbrandi/Rockpedia/actions/runs/51427949526) succeeded on the exact merge commit SHA above.
- Automated source-branch cleanup: [workflow run #51428357984](https://github.com/marcosbrandi/Rockpedia/actions/runs/51428357984) succeeded; a subsequent branch lookup confirmed that the adoption source branch is absent.

## Adopted v1.5.0 baseline

- **Adopted release:** [`v1.5.0`](https://github.com/marcosbrandi/Repo-Governance/releases/tag/v1.5.0).
- **Authoritative governance commit:** [`40defd73fb4fbb11e5aa0f53969fd5989dab745b`](https://github.com/marcosbrandi/Repo-Governance/commit/40defd73fb4fbb11e5aa0f53969fd5989dab745b).
- **Normative requirement:** [Decision 0007 — Verify GitHub workflow event identity](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/decisions/0007-github-workflow-event-identity.md), incorporated into [Normative Process Verification](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/PROCESS-VERIFICATION.md).
- **Adoption PR:** this repository's baseline-adoption PR has been merged into `master`.
- **Merge commit:** `01b2e850fd3211aba0dc19e3132e5d6631494eaa`.
- **Exact-merge-SHA validation:** [workflow run #51717051595](https://github.com/marcosbrandi/Rockpedia/actions/runs/51717051595) completed successfully against the merge commit above.
- **Source-branch cleanup:** [workflow run #51717261853](https://github.com/marcosbrandi/Rockpedia/actions/runs/51717261853) completed successfully; the adoption source branch was confirmed absent.
- **Status:** adopted and validated. This repository now records Repo-Governance v1.5.0 as its shared-process baseline.

## Applicable shared documents

All references below are pinned to the exact adopted governance commit:

- [Repository adoption policy](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/adoption/REPOSITORY-ADOPTION.md)
- [Shared roadmap-maintenance process](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/ROADMAP-MAINTENANCE.md)
- [Branch lifecycle](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/BRANCH-LIFECYCLE.md)
- [Normative process verification](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/PROCESS-VERIFICATION.md)
- [Versioning and publication policy](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/VERSIONING.md)

- [Roadmap-to-codebase reconciliation](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/ROADMAP-CODEBASE-RECONCILIATION.md)
- [Project documentation standard](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/PROJECT-DOCUMENTATION-STANDARD.md)
- [Documentation synchronization](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/DOCUMENTATION-SYNC.md)
- [Documentation validation](https://github.com/marcosbrandi/Repo-Governance/blob/40defd73fb4fbb11e5aa0f53969fd5989dab745b/docs/governance/DOCUMENTATION-VALIDATION.md)

## Project-owned artifact mapping

- **README summary:** `README.md`
- **Detailed roadmap:** `docs/project-roadmap.md`
- **Tracking issue:** the project roadmap's own tracking references

The master README already carries the compact progress table and roadmap link. Preserve its project-specific roadmap and priorities.

## Adoption boundaries

This repository explicitly adopted the v1.5.0 baseline through the project-owned adoption pull request recorded above. The adoption is integrated into `master` and passed the required post-merge validation against the exact merge commit SHA. This repository retains ownership of its product scope, architecture, technical standards, priorities, estimates, acceptance criteria, issues, release decisions and delivery history.

The shared process requires the project to keep its own detailed roadmap, concise README summary and tracking issue synchronized; distinguish proposed, in-progress, integrated and validated work; and record exact branch/SHA, PR, exact-SHA CI and validation evidence for completed activities.

No other repository is made a dependency or authority by this adoption. Local naming and workflow details may differ as long as the shared minimum evidence and state distinctions are preserved.

## Documentation mapping

The shared documentation standard applies to project history and decision records as well as the roadmap and README. Preserve project-owned content and use the existing canonical locations; reconcile any gaps through project-owned follow-up work. This adoption record does not claim that every project documentation-standard requirement is already implemented or validated; those remain subject to this project's own roadmap and delivery process.

## Previous adoption validation evidence

The evidence below applies to the v1.0.0 adoption, not to this proposed upgrade.

- Adoption PR: #114 (squash-merged)
- Merge commit: `29a025b7742a619529c49f5c1f96153a1292203e`
- Post-merge CI: successful on the exact merge commit SHA

## Deviations

No intentional deviation from the shared process is recorded by this reference. Project-specific mappings and branch ownership above are not deviations; they preserve this repository's existing structure.

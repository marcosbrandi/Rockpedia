# Branch retirement manifest — BR-01 (2026-12-30)

<!-- sealed-closed-snapshot -->
> **Closed historical snapshot — audit closed 2026-12-31.** This document is audit history, not current state. Its baselines, branch lists and percentages are frozen at capture time and must not be used as the current baseline. Current state, baseline, percentages, priority and next step live only in [Project Status](../project-status.md).

Live branch inventory verified 2026-12-30: 16 branches total including `master`.
Audit branches from PRs #122/#148/#150/#152/#154 were already removed by the
validated merged-branch cleanup workflow. No branch is deleted by this manifest;
retirement requires BR-02/03 governed workflow and explicit owner approval.

| Branch | Last update | Disposition |
|---|---|---|
| `master` | 2026-12-30 | Keep — default, protected |
| `test/81-lifecycle-aliases` | 2026-12-21 | Candidate — verify unique commits |
| `docs/rp001-7-postgres` | 2026-12-21 | Candidate — verify unique commits |
| `feature/comment-reports-2026-12-17` | 2026-12-19 | Keep — head of open Draft PR #65 |
| `docs/project-memory-sync-2026-12-18` | 2026-12-18 | Candidate — verify unique commits |
| `docs/record-ranking-settings-merge-2026-12-16` | 2026-12-16 | Candidate — verify unique commits |
| `feature/admin-ranking-settings-2026-12-16-verified` | 2026-12-16 | Candidate — superseded variant, verify |
| `feature/admin-ranking-settings-2026-12-16` | 2026-12-16 | Candidate — superseded variant, verify |
| `feature/admin-ranking-settings-2026-12-16-ci` | 2026-12-16 | Candidate — superseded variant, verify |
| `feature/admin-ranking-settings-2026-12-16-final` | 2026-12-16 | Candidate — superseded variant, verify |
| `docs/record-pr-52-and-53-2026-12-16` | 2026-12-16 | Candidate — verify unique commits |
| `docs/record-pr37-merge-2026-12-15` | 2026-12-15 | Candidate — verify unique commits |
| `docs/auth-gateway-bff-contract-sync-rebased-2026-12-14` | 2026-12-14 | Candidate — verify unique commits |
| `docs/auth-gateway-bff-contract-sync-2026-12-14` | 2026-12-14 | Candidate — superseded by rebased variant, verify |
| `main` | 2026-12-11 | Decide separately (BR-02/03) |
| `copilot/complete-implementation-plan` | 2026-02-14 | Candidate — verify unique commits |

## Unique-commit verification (2026-12-30)

Ahead-of-master commit counts and changed-file counts vs `master`:

- `test/81-lifecycle-aliases`: 1 commit, 1 file
- `docs/rp001-7-postgres`: 3 commits, 3 files
- `docs/project-memory-sync-2026-12-18`: 2 commits, 1 file
- `docs/record-ranking-settings-merge-2026-12-16`: 1 commit, 1 file
- `feature/admin-ranking-settings-2026-12-16-verified`: 33 commits, 35 files
- `feature/admin-ranking-settings-2026-12-16`: 27 commits, 34 files
- `feature/admin-ranking-settings-2026-12-16-ci`: 31 commits, 35 files
- `feature/admin-ranking-settings-2026-12-16-final`: 28 commits, 34 files
- `docs/record-pr-52-and-53-2026-12-16`: 1 commit, 1 file
- `docs/record-pr37-merge-2026-12-15`: 1 commit, 1 file
- `docs/auth-gateway-bff-contract-sync-rebased-2026-12-14`: 3 commits, 2 files
- `docs/auth-gateway-bff-contract-sync-2026-12-14`: 2 commits, 2 files
- `copilot/complete-implementation-plan`: 9 commits, 0 files

The four admin-ranking-settings variants carry substantial unintegrated or
superseded work and require content review before retirement. No deletion
is authorized by this verification.

## Owner decisions (2026-12-30)

- BR-02/03 design approved.
- `main` enters the retirement allowlist.
- Admin-ranking-settings variants reviewed: functionality already integrated
  on master (use cases, endpoints, UI, migration, tests); variants are
  superseded iterations and enter the allowlist.
- Phase 1 decomposition rule approved (DOC-01).

## Retirement executed (2026-12-31)

Dry-run run 52944846728 reported all 14 allowlisted branches with no open
PRs. Owner authorized LIVE; run 52945124553 deleted 14/14 with no failures.
Remaining branches: `master` and `feature/comment-reports-2026-12-17`
(head of open Draft PR #65). BR-01/BR-02/BR-03 closed.

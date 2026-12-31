# Governed branch retirement — BR-02/03 design proposal

<!-- sealed-closed-snapshot -->
> **Closed historical snapshot — audit closed 2026-12-31.** This document is audit history, not current state. Its baselines, branch lists and percentages are frozen at capture time and must not be used as the current baseline. Current state, baseline, percentages, priority and next step live only in [Project Status](../project-status.md).

Status: proposal, pending owner approval. No workflow is created and no
branch is deleted by this document.

## Principles

- Separate from merged-PR cleanup; never widen that workflow.
- Allowlist only: branches explicitly listed in the BR-01 manifest with a
  recorded disposition.
- Dry-run first: default mode reports candidates, unique commits and diffs,
  deleting nothing.
- Owner approval per run: LIVE mode requires explicit owner authorization
  naming the exact branches and head SHAs.
- Exact-SHA guard: abort if a branch head moved since approval.
- Protected always: `master`, `main` (separate decision), open-PR heads.
- Admin-ranking-settings variants require content review before allowlisting.

## Proposed flow

1. Manual dispatch with `mode=dry_run` and allowlist input.
2. Report per branch: head SHA, ahead count, changed files, open PR check.
3. Owner reviews report and approves LIVE run with exact SHAs.
4. LIVE run revalidates SHAs, deletes only allowlisted branches, reports.
5. Post-run verification: branch list and cleanup workflow health.

## Open decisions for owner

- Approve this design or amend.
- Disposition of `main`.
- Content review outcome for the four admin-ranking-settings variants.

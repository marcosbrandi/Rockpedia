# Drift prevention — GOV-02/DOC-05 proposal

<!-- sealed-closed-snapshot -->
> **Closed historical snapshot — audit closed 2026-12-31.** This document is audit history, not current state. Its baselines, branch lists and percentages are frozen at capture time and must not be used as the current baseline. Current state, baseline, percentages, priority and next step live only in [Project Status](../project-status.md).

Status: proposal, pending owner review. No workflow is created by this
document.

## Scope

Non-destructive reporting only, after canonical records are repaired:

- Branch/governance drift report: live branches vs BR-01 manifest,
  ruleset summary, cleanup workflow health.
- Documentation consistency checks: roadmap/README/status agreement,
  dated references to merged PRs, percentage reproducibility guard
  (no percentage without atomic denominator reference).

## Principles

- Report, never mutate: no deletion, no settings change, no auto-fix.
- Scheduled weekly plus manual dispatch.
- Findings filed as a single tracking issue comment, deduplicated.

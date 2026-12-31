# Drift prevention — GOV-02/DOC-05 proposal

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

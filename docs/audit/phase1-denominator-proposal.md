# Phase 1 denominator decomposition — DOC-01 proposal

<!-- sealed-closed-snapshot -->
> **Closed historical snapshot — audit closed 2026-12-31.** This document is audit history, not current state. Its baselines, branch lists and percentages are frozen at capture time and must not be used as the current baseline. Current state, baseline, percentages, priority and next step live only in [Project Status](../project-status.md).

Status: proposal, pending owner review. No percentage is calculated or
published by this document.

## Current candidates

P1-D01 to P1-D17: 16 Completed, 1 Partial (P1-D09 auxiliary catalogs).
Plus 14 RP-001 closure gaps and the cross-cutting P2-13/P2-18 lifecycle
and public-visibility outcome, not yet represented as its own criterion.

## Overlaps to resolve before counting

- P1-D04 bundles Title identity with TitleSong/TitleCredit/TitleGenre,
  overlapping P1-D06 and P1-D13.
- P1-D08 bundles Recording/Release/Format/Medium/Track; Recording credits
  overlap P1-D13.
- P1-D09 groups five auxiliary catalogs; P1-D10 groups five list pages;
  P1-D11 groups two alias types; P1-D13 groups three credit contexts.
- P1-D15 to P1-D17 are bounded-read outcomes, counted separately from
  functional workflows.
- P2-13/P2-18 shared lifecycle/visibility counted once, not per entity.

## Proposed decomposition rule

Split a candidate only where outcomes are independently verifiable
(separate workflow, separate evidence). Count overlapping behavior once,
in the most specific criterion. Classify each atomic criterion
Completed (1), Partial (0.5) or Pending (0) with exact-SHA evidence.
Exclude deferred/cancelled/exploratory scope from the denominator.

## Next step

Owner reviews decomposition boundaries; then atomic crosswalk table is
built criterion by criterion against master code/tests before any
Phase 1 percentage is published.

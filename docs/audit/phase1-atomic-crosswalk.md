# Phase 1 atomic crosswalk (DOC-01)

<!-- sealed-closed-snapshot -->
> **Closed historical snapshot — audit closed 2026-12-31.** This document is audit history, not current state. Its baselines, branch lists and percentages are frozen at capture time and must not be used as the current baseline. Current state, baseline, percentages, priority and next step live only in [Project Status](../project-status.md).

Status: crosswalk prepared under owner-approved decomposition rule
(2026-12-30). No Phase 1 percentage is published until every atomic
criterion below carries exact-SHA evidence.

## Decomposition applied

- P1-D04 split: Title core | TitleSong workflow (P1-D06) | TitleCredit
  (P1-D13) | TitleGenre (auxiliary) — counted once each.
- P1-D08 split: Recording core | Release/media/Track | RecordingCredit
  (P1-D13).
- P1-D09 split per catalog: TitleType, Genre, Role, Source, ActivityType.
- P1-D10 split per public list page (5).
- P1-D11 split: Artist alias | Person alias.
- P1-D13 split per credit context: Title | Song | Recording.
- P2-13/P2-18 lifecycle/visibility counted once as cross-cutting.
- P1-D15–D17 bounded reads remain separate performance outcomes.
- RP-001 gaps tracked as Pending criteria, not denominator proof.

## Next

Attach implementation/test/exact-SHA evidence per atomic row, classify
Completed/Partial/Pending, then compute with equal-weight formula.

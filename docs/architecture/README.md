![Rockpedia](../../assets/rockpedia-logo-final.png)

# Architecture documentation

This directory records the target architecture for the consolidated RockLib/Rockpedia codebase.

## Current baseline

- Repository: `marcosbrandi/Rockpedia`
- Default branch: `master`
- Architecture work: `foundation/architecture`
- Runtime implementation: not started as part of this foundation milestone

## Documents

- [Target architecture](target-architecture.md) — application boundaries, runtime topology, UI standards, dashboard and engineering conventions. Auth-Gateway provides the hosted sign-in experience through the OIDC authorization flow; Rockpedia does not embed or reimplement upstream provider login.
- [ADR-005: Aspire + Docker development](../decisions/ADR-005-aspire-docker-development.md) — mandatory DEV orchestration and container runtime; HML/PRD deferred.
- [ADR-006: Live UI updates with SSE](../decisions/ADR-006-live-ui-updates-sse.md) — proposed server-to-browser invalidation transport; prototype pending validation.
- [Docker + Aspire development guide](../development/docker-aspire.md) — current local development scaffold, resource model and validation checklist.

- [ADR-003: UI and JavaScript policy](../decisions/ADR-003-ui-and-javascript-policy.md) — MudBlazor, dashboard drill-down and the no-JavaScript rule.
- [ADR-004: Clean Architecture and Vertical Slices](../decisions/ADR-004-application-architecture.md) — accepted application architecture and lightweight CQRS.
- [Proposed domain entity catalog](domain-entity-catalog.md) — candidate attributes and invariants for the first-release domain concepts, separate from persistence mappings.
- [Domain closure proposal](domain-closure-proposal.md) — consolidated recommended first-release model, source-derived constraints, proposed defaults and remaining owner decisions required before schema design.
- [Domain model](domain-model.md) — canonical music-catalog concepts and their relationships.
- [Artist membership and musical credits](artist-membership-and-credits.md) — separates solo identity, band membership and work-specific contributions.
- [Title, Release, Song and Recording](title-release-song-recording.md) — clarifies canonical catalog items, editions, compositions and recorded performances.
- [Product workflows and capability mapping](product-workflows.md) — visitor, registered-user and administrator journeys, source gaps, dashboard drill-down and unresolved product decisions.
- [Product concept assessment](product-concept-assessment.md) — owner-defined Rockpedia product baseline, user capabilities and deferred scope.
- [Source capability assessment](source-capability-assessment.md) — what each source repository actually implements and its gaps.
- [Source repository assessment](source-repository-assessment.md) — what to retain, adapt or reject from the four source repositories.
- [Domain refinement proposal](domain-refinement-proposal.md) — proposed refinements to people, artists, credits, songs, recordings, releases and dates.
- [Ratings and personal collection proposal](ratings-and-collection-proposal.md) — alternatives and proposed Title-level identity/cardinality for public ratings and private album collections.
- [Solution boundaries](solution-boundaries.md) — project responsibilities, Clean Architecture dependency direction, Vertical Slice organization and first slice proposal.
- [Vertical slice example: Search Artists](vertical-slice-example.md) — worked example of a query across the solution boundaries.

## Decision status

Decisions explicitly agreed with the repository owner are marked **Accepted**. Items that still need a domain or implementation decision are marked **Open**. Recommendations that have not yet been approved are marked **Proposed**.

These documents describe the intended direction; they do not claim that the architecture has already been implemented or validated.

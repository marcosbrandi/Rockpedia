# Rockpedia — Persistent Project Memory

**Last updated:** 2026-12-30 (current-state inventory proposed in PR #152; master baseline includes merged PRs #151 and #153)
**Canonical location:** repository root, `PROJECT_MEMORY.md`
**Scope:** repository-wide status across all relevant branches, not a branch-local work log.

## RP-001 — catalog query batching integrated and validated (2026-12-27)

The five batching PRs are integrated into `master`. Each merge has a successful post-merge validation run against its exact merge SHA. These are bounded query-count regressions, not runtime performance benchmarks.

| PR | Delivery | Final PR head | Merge SHA | Exact-SHA post-merge validation |
|---|---|---|---|---|
| [#111](https://github.com/marcosbrandi/Rockpedia/pull/111) | Title tracklist Song display batching | `a53d08a72fd109530c335bff5c85ff592462b4f0` | `fdc1ece205db8bb1cb94f1aa1287ec7a9d7ab989` | [#51962343739](https://github.com/marcosbrandi/Rockpedia/actions/runs/51962343739) — success |
| [#127](https://github.com/marcosbrandi/Rockpedia/pull/127) | Release tracklist joined/batch reads | `3ee82e0bbceb28c1cbb3add628c592fc60fdee84` | `a7f0bc0613149d383c55c6a02602d429aeda4f16` | [#51962391815](https://github.com/marcosbrandi/Rockpedia/actions/runs/51962391815) — success |
| [#128](https://github.com/marcosbrandi/Rockpedia/pull/128) | Alias ambiguity batch counts | `1dbe746479ccba3f34894ed38ad06d6acc6c5efc` | `3048298fd189c4c84e1884168448f103d29d2284` | [#51983785443](https://github.com/marcosbrandi/Rockpedia/actions/runs/51983785443) — success |
| [#129](https://github.com/marcosbrandi/Rockpedia/pull/129) | Evidence target visibility batching | `8de587c51978794eae8834c58596501f7e27cfff` | `1c313a6e93ad350af13da43f63fce53e6f550d59` | [#52019577588](https://github.com/marcosbrandi/Rockpedia/actions/runs/52019577588) — success |
| [#130](https://github.com/marcosbrandi/Rockpedia/pull/130) | Ingestion duplicate-detection batching and partitioned test diagnostics | `769fce34a6e47ab6e9001feb26bf63b53877f493` | `a21fec53821ee3dbf0005cd68a68a77c85e3c893` | [#52142919014](https://github.com/marcosbrandi/Rockpedia/actions/runs/52142919014) — success |

PR #130's exact-head PR validation [#52142099657](https://github.com/marcosbrandi/Rockpedia/actions/runs/52142099657) passed all eight checks, including five test partitions and the required aggregate `dotnet-test`. Post-merge run #52142919014 passed the same eight jobs on the exact `master` merge SHA. Docker smoke verified direct/proxied SSE behavior, two-replica invalidation and browser reconnection. The source branch `perf/batch-ingestion-duplicate-detection` was confirmed absent after the governed cleanup workflow; no manual deletion was performed.

Issue #110 is closed. Its closeout does not mean the broader RP-001 domain/CRUD audit or runtime performance baseline work is complete. No functional roadmap percentage change is claimed. PR #112 (documentation of the no-N+1 standard) remains a separate open PR and is not represented as integrated.

## Dashboard SSE lifecycle race coverage — PR #140 integrated and validated (2026-12-26)

- PR [#140](https://github.com/marcosbrandi/Rockpedia/pull/140) added deterministic browser lifecycle regression tests for restart during stop, disposal while an SSE read is pending with concurrent restart rejected, and stop during disposal without opening another stream.
- Changed file: `tests/Rockpedia.Browser.Tests/DashboardLiveUpdatesLifecycleTests.cs` (48 additions, no deletions). No production code or runtime behavior changed.
- Source branch: `test/dashboard-sse-lifecycle-races`; PR-head commit: `7f1f65d21fa484c092d3bcb78fcc340257552372`.
- PR-head CI [#51937389722](https://github.com/marcosbrandi/Rockpedia/actions/runs/51937389722) passed `dotnet-build`, `dotnet-test` and `docker-build`.
- PR #140 was squash-merged into `master` as `f709dd49693fcc42750a48dbb7070b624e53561e`.
- Exact-SHA post-merge validation [#51939085139](https://github.com/marcosbrandi/Rockpedia/actions/runs/51939085139) completed successfully on that merge commit; all three jobs passed. Docker/browser checks covered direct SSE handshake, Nginx flush, two-replica invalidations, connection/resource sampling and browser reconnection.
- Automated cleanup [#51939713542](https://github.com/marcosbrandi/Rockpedia/actions/runs/51939713542) completed successfully. The source branch was removed by the governed workflow and confirmed absent; no manual branch deletion was performed.
- Current integrated state: the new tests are on `master`; the source branch is closed/deleted. Broader lifecycle/navigation/disposal race coverage remains a follow-up. Functional roadmap percentages are unchanged because this delivery adds regression coverage, not product functionality.
- No Auth-Gateway contract or other ecosystem repository was changed.


> **How to read this file (2026-12-12):** this memory is a chronological record. Earlier dated sections describe the state at their date and are retained as history; where a later section records a newer owner decision, the later section prevails and the earlier statement is superseded even when it is written in the present tense. Current status: Q1–Q11 (including all Q8/Q9/Q10 subpoints), the P1 proposals without a Q code (P1-A to P1-D), the P2 operational/UX items (P2-13 to P2-18) and the step-3 domain decisions are owner-approved (2026-12-11/2026-12-12); the domain-decision blockers are cleared. The implementation gate is **not fully released**, but on 2026-12-12 the owner granted a scoped release for construction in vertical slices (each with the owner's approval and green CI before merge, without depending on the owner's local machine); authentication/protected writes, final local validation, Auth-Gateway runtime validation, HML/PRD/delivery and the production-only dependencies remain grouped into a final phase after app construction (see the last section of this file). Registration is open via Auth-Gateway; enabled upstream providers are an Auth-Gateway usage/configuration decision, not a Rockpedia construction decision. Exact-SHA CI evidence (run #323 on `bcd7be01`), the formal comment review and the PR #4 ready/merge decision were closed on 2026-12-12; PR #4 was merged into `master` (merge commit `5f48cfb8`).

## Owner approval — Artist and Person aliases (2026-12-06)

The owner approved all three alias capabilities:
- Artist aliases cover former names, abbreviations and spelling variants.
- Person aliases cover stage names, pseudonyms and spelling/name variants.
- Catalog search resolves canonical names and aliases to the existing canonical Artist or Person; aliases never create separate identities or duplicate records.

Artist and Person aliases remain scoped to their respective identity types. Artist.Name remains the public/catalog name for a solo Artist and is not automatically copied to the linked Person's aliases, although a stage name may also be a Person alias when genuinely used as that person's alternate name. A source-specific printed credit name remains provenance and is not automatically an alias.

Alias storage shape, categories, temporal metadata, normalization, uniqueness/collision handling and administration UX remain open. Alias collision handling remains open; an alias match alone must never trigger automatic merging of canonical identities. This is domain behavior only: no schema, EF mapping, migration, endpoint, API or UI was authorized.

The decision is documented in:
- docs/architecture/artist-membership-and-credits.md
- docs/architecture/domain-closure-proposal.md
- docs/architecture/product-workflows.md

No shared Auth-Gateway identity/OIDC/BFF/session contract is affected; no Auth-Gateway update is required. No reference repository was modified.

## Consolidated community and user-contribution model (2026-12-06)

Added a consolidated conceptual recommendation to docs/architecture/domain-closure-proposal.md (documentation only; no schema approval or implementation):
- Rating: one row per ApplicationUser + exactly one canonical Title or Song; separate partial unique indexes; score 1–5. No comment/review body.
- CollectionEntry: private ApplicationUser + Title membership, recommended unique pair; nullable private Observations.
- CommunityComment: one current comment per author and Artist/Title/Song target; separate from Rating and CollectionEntry.
- CommentReport: report of a CommunityComment, FK-backed and distinct from catalog reports.
- CatalogInformationReport: report of one shared catalog record, never an edit; target FKs must be typed and constrained.
- CommentModerationAction: explicit Administrator hide/remove/restore audit.
- Separate typed CommentReportReviewAction and CatalogInformationReportReviewAction preserve report history without generic polymorphic IDs.
- Critical uniqueness refinement: partial comment uniqueness excludes only author-deleted comments (AuthorDeletedAt IS NULL), not administrator-hidden/removed comments. This prevents evading moderation by posting a replacement and preserves report references.
- Catalog report target set proposed: Artist, Person, Title, Song, LineUp, LineUpMember, TitleCredit, SongCredit, TitleFormat, Release and Track. Source/Evidence deferred until their public lifecycle is closed. A single table with many typed nullable FKs/check constraint is feasible but grows in complexity; validate against separate target-family report tables at schema design.
- Stable field/relationship locator must be server-allow-listed per target type; it is context only, never a dynamic write instruction.
- Rating aggregates exclude comments/reports/collections; public comment lists filter to visible/non-author-deleted and use deterministic ordering + server-side paging.
- Preserve report/action history; account deletion/anonymization and retention need explicit privacy policy.
- All model shapes and operational choices remain recommendations pending owner approval. No entity, mapping, migration, endpoint, contract, UI or implementation created.
- Auth-Gateway identity contract unchanged; no cross-repository update required.

## Community reports — proposed V1 operational rules (2026-12-06)

The latest proposal in `docs/architecture/community-comments-and-catalog-reports.md` now covers the operational workflow, in addition to relational recommendations.

Recommendations (not owner-approved requirements):
- Catalog report reasons: Incorrect information, Missing information, Duplicate record, Incorrect relationship/credit/membership, Outdated information, Other.
- Catalog report lifecycle candidates: Submitted, UnderReview, AcceptedForCorrection, Corrected, NotSubstantiated, Duplicate, UnableToVerify, OutOfScope, Closed. `Corrected` only after a separate administrator catalog edit is saved.
- Comment report reasons: Spam/advertising, Harassment/abusive language, Hate/discriminatory content, Personal/sensitive information, Off-topic/disruptive content, Copyright/attribution concern, Other.
- Comment report outcomes: NoAction, CommentHidden, CommentRemoved, Duplicate, Escalated; a report alone does not automatically hide a comment.
- Recommend private "My reports" tracking for the submitting user, with target/date/status/resolution summary; no access to others' reports or internal admin notes. In-app notifications are optional later; email is not assumed.
- Recommend administrator queues ordered oldest unreviewed first, with status/target/reason/date filters; preserve duplicates and allow linking to a primary report instead of deleting submissions.
- Recommend authenticated submissions only, server-derived reporter identity, rate limits, no public report counts, and no hard uniqueness constraint that could suppress distinct reports about different fields/evidence.
- Proposed starting text limits: comments 2,000 chars; catalog explanation 2,000; suggested correction 2,000; optional report details 1,000; resolution summary 2,000. All values need owner approval.
- Plain text only for V1; no arbitrary HTML/Markdown rendering. URLs optional, validated as HTTP/HTTPS, length-limited and untrusted; a URL is not automatically a Source/Evidence record.
- Recommend preserving reports/review actions for audit, no cascade deletion; account deletion/anonymization and retention remain policy decisions.
- Recommended catalog report target coverage includes Artist, Person, Title, Song, LineUp, LineUpMember, TitleCredit, SongCredit, TitleFormat, Release and Track, with Source/Evidence deferred until public data model is closed. Use typed FK integrity, never unconstrained polymorphic IDs.
- These are proposals, not owner-approved reason/status lists, retention policy, notification scope, UI or schema.
- No schema, code, EF mapping, migration, endpoint, API contract, UI, notification or moderation infrastructure was created.
- Auth-Gateway identity/OIDC/BFF/session contract remains unchanged.

## Community comments and catalog information reports — design continuation (2026-12-06)

The owner-approved capabilities are distinct:
- Public user-authored comments on Artist, Title and Song; one current comment per author/item; author edit/delete; comment reporting and Administrator moderation; maximum text length, ordering and pagination.
- Catalog information reports submitted by registered users to alert Administrators that a shared encyclopedia record may be incorrect. Administrators decide whether a correction is warranted and perform any catalog change. Reports never directly mutate catalog records.
- Reporting an inappropriate comment and reporting potentially incorrect encyclopedia information are different report purposes and must remain distinguishable.

A documentation-only relational design proposal was added:
- `docs/architecture/community-comments-and-catalog-reports.md`
- Recommended `CommunityComment`: one table with nullable typed ArtistId/TitleId/SongId FKs, a CHECK requiring exactly one target, and three partial unique indexes for one current comment per author/target.
- Recommended `CommentReport`: FK to CommunityComment, reporter FK, reason/details and review lifecycle.
- Recommended `CatalogInformationReport`: typed nullable FKs to reportable catalog records (initially Artist/Person/Title/Song), CHECK requiring exactly one target, reporter FK, explanation, optional suggested correction and supporting URL; a structured Source FK can follow when Source is closed.
- Recommend preserving review/moderation history with typed FK-backed action records rather than generic `TargetType + TargetId`.
- These persistence and lifecycle shapes are recommendations, not owner-approved schema. Exact payloads, report states, duplicate policy, user-visible tracking, notifications, moderation/deletion semantics, rate limits, audit/retention and EF/PostgreSQL implementation details remain open.
- No schema, EF entity/mapping, migration, endpoint, API contract, UI, notification or moderation infrastructure was created.
- Auth-Gateway identity/OIDC/BFF/session contracts are unaffected; no Auth-Gateway update is required.

## Owner clarification — incorrect encyclopedia information reports (2026-12-06)

- Registered ordinary users must be able to alert Administrators that information in a shared encyclopedia record may be incorrect.
- The report is associated with the relevant catalog record and is submitted for administrative review. Administrators decide whether a canonical correction is warranted and make any accepted change under the existing Administrator-only catalog CRUD policy.
- A report is not a direct edit and must never automatically mutate canonical Artist/Person/Title/Song or related catalog data.
- This is distinct from reporting an inappropriate community comment. The report purposes and target/review semantics must remain distinguishable even if the administrative interface later shares infrastructure.
- Exact payload (field/relationship, explanation, suggested correction, optional supporting Source/URL), duplicate handling, lifecycle/statuses, user-visible tracking, notifications, rate limits, retention/audit and implementation design remain open.
- No Auth-Gateway contract changes: reports use the existing authenticated local user context and Rockpedia Administrator authorization.
- No schema, entity, endpoint, API contract, UI, notification or report-management implementation was created.

Documentation updated on `foundation/architecture`:
- `docs/architecture/product-concept-assessment.md`
- `docs/architecture/product-workflows.md`
- `docs/architecture/domain-closure-proposal.md`
- `PROJECT_MEMORY.md`

## Owner clarification — community comment lifecycle (2026-12-06)

The owner resolved the comment policy questions:
- **Cardinality:** one current comment per user per target item, for Artist, Title or Song. A user may comment on many different items.
- **Author controls:** the author may edit or delete their own comment.
- **Reporting/moderation:** users may report comments; Administrators may review and moderate, including hide/remove actions.
- **Presentation/validation:** comment text has a maximum length; each item's comments list is ordered and paginated.
- Numeric maximum length, formatting rules, default sort, page size, report reasons, moderation states/notifications/appeals, rate limits, retention/audit and exact FK-backed schema remain open.
- The author is derived server-side from the authenticated local user. Comments remain independent of Ratings and private CollectionEntry Observations/Comments.
- Persistence must enforce one current comment per author/item and referential integrity to the selected Artist/Title/Song. Do not default to an unconstrained polymorphic EntityType + EntityId.
- This decision does not change Auth-Gateway identity/OIDC/BFF/session contracts; no Auth-Gateway update is needed.

Updated documentation on `foundation/architecture`:
- `docs/architecture/ratings-and-collection-proposal.md`
- `docs/architecture/product-workflows.md`
- `docs/architecture/domain-closure-proposal.md`
- `PROJECT_MEMORY.md`

No code, entity, EF mapping, migration, endpoint, API contract, UI or moderation infrastructure was implemented.

## Owner clarification — public community comments (2026-12-06)

The owner approved a public user-comment capability, separate from numeric Ratings and private collection observations:
- A registered ordinary user may add a personal/public comment about a specific Artist, canonical Title or canonical Song.
- Each Artist, Title and Song detail has its own associated comments list.
- Comments do not modify shared canonical catalog data, create/change a numeric vote, contribute to averages/Top 10 rankings, or imply a collection entry.
- Comment author identity is derived server-side from the authenticated local user mapped from `(iss, sub)`; clients cannot choose another author.
- This is user-generated community content and does not change the Administrator-only shared catalog CRUD or research-policy boundary.
- Private CollectionEntry Observations/Comments remain a separate owner-only field and must never be exposed as public community comments.

Still open: one-versus-many comments per user/item, author edit/delete lifecycle, text length/formatting, ordering/pagination/rate limits, reporting/moderation/removal authority, account deletion/disable behavior, retention/audit and exact FK-backed persistence shape. No implementation, entity, migration, endpoint, API contract or UI was created.

Reference comparison rechecked for this decision:
- Legacy Rockpedia `Rating.cs` (blob `ac814e597ebab53870dce90ac148b1e6d9797c9c`) has a nullable `Review` field attached to a Release-based Rating. This is useful prior art only; the target deliberately separates comments from ratings and attaches them to Artist/Title/Song.
- RockCatalog's current model is a musician/calendar research domain and provides no relevant public catalog-comment model.
- RockLib-V1, RockLibNew and RockLibV2 provide no applicable Artist/Title/Song community-comment model in the inspected source.
- Auth-Gateway remains the identity authority; Rockpedia derives local author/permission context. This capability does not alter OIDC, BFF, session, token, issuer or consumer contracts, so no Auth-Gateway documentation update is required.

Documentation updated on `foundation/architecture`:
- `docs/architecture/product-concept-assessment.md`
- `docs/architecture/product-workflows.md`
- `docs/architecture/ratings-and-collection-proposal.md`
- `docs/architecture/domain-closure-proposal.md`
- `PROJECT_MEMORY.md`

## Historical section — owner-confirmed authorization and research-policy boundary (2026-12-06)

- Shared encyclopedia/catalog CRUD is restricted to Administrators. This includes Artist, Person, Title, Song, Line-up/membership, credits, bibliographic Source and Evidence records.
- Ordinary users may browse, vote on eligible Titles and Songs, and maintain only their own personal collections. Their collection CRUD and ratings do not grant write access to shared catalog data.
- Only Administrators may refine the normative research criteria and workflow documents in the version-controlled Markdown files in the Rockpedia repository. Changes are reviewable through Git history/pull requests. This does not imply an in-app Markdown editor; ordinary users cannot modify criteria.
- Future criteria-driven intelligent ingestion is an administrator-operated catalog-maintenance capability. Agents may research and prepare proposals, but cannot write canonical records directly; explicit authorized approval precedes promotion.
- Research executions/proposals should retain the exact criteria version or commit used, preserving the decision basis after later criteria refinements.
- Administrator access to private user collections/ratings is not implied by catalog administration.

## Historical memory header (2026-12-06; superseded by the current header at the top of this file)

## Rockpedia target-model consistency correction — 2026-12-06

A focused consistency pass reconciled the current target model across `docs/architecture/domain-model.md`, `docs/architecture/artist-membership-and-credits.md` and `docs/architecture/domain-closure-proposal.md`:
- Legacy `TitleSong` is historical source behavior only. Target V1 uses `Title → TitleFormat → TitleFormatSong → Song`; `TitleFormatSong` has no sequence, and concrete order belongs to `Track` on a `Release` that belongs to one `TitleFormat`.
- Person Discography follows TitleCredit and SongCredit through `Song → TitleFormatSong → Title`; stale TitleSong traversal references were corrected.
- `LineUpMember → LineUp → Artist` is the preferred V1 official-membership path. A separate direct ArtistMembership is only an alternative if a distinct requirement cannot be represented by a formation; this remains proposed pending owner confirmation.
- TitleLineUp many-to-many and TitleLineUpSong explicit Song attribution remain recommendations pending owner confirmation, not accepted schema decisions.
- The domain closure now reflects owner-approved Title/Song rating targets, personal collection Observations/Comments, TitleFormat-owned Release identity, and the studio-only V1 exclusion of Recording/alternate-performance modeling. Public community comments on Artist/Title/Song are now owner-approved as a separate user-generated-content capability; private collection Observations/Comments remain distinct and owner-only.

This pass corrected stale earlier alternatives; it did not create new owner decisions. Source lineage was rechecked against legacy Rockpedia `TitleSong.cs` (`TitleId`, `SongId`, `TrackNumber`) and `Track.cs` (`ReleaseId`, `SongId`, `TrackNumber`), and RockCatalog's README (separate birthday-calendar domain, no TitleFormat discography model). No Auth-Gateway identity/OIDC/BFF/session/logout contract is affected. No code, EF mapping, migration, endpoint, UI or intelligent-ingestion component was created.

Documentation commits on `foundation/architecture` during this correction:
- `853ad89786a61259ac22183bacc39a0349065dd5` — initial domain-model consistency correction.
- `35419a6f1cc76d43aaf125013f97fccdf0c640c1` — Person/Artist membership and credit path corrections.
- `df216ad2077a00cbbb1ecb3f4d88a51e55b4d01b` — domain-closure model reconciliation.
- `36ea8044f97ed681b56e2639381578ffbcc926df` — domain-model membership and V1 Song semantics.
- `bb8746308fc640ad07b0be3e8329989d36ead31c` — domain-closure rating/collection/Release/Recording alignment.

## Rockpedia — historical Line-up and membership temporal proposal — 2026-12-06

Continued domain closure after rechecking both repositories' live memories, branches, PRs and reference source repositories. Auth-Gateway remains a separate identity authority; this work changes no issuer, OIDC, BFF, session, refresh, logout or consumer contract, so no Auth-Gateway change is required.

Live reference verification:
- RockCatalog `master` remains at `d4fbf8b98e532498581caff42cda0a959439a5cd`. `PersonArtistMembership.cs` contains only PersonId, ArtistId and CreatedAt; there is no membership interval. `Person.cs` stores birth/death dates as strings with unknown-date sentinels; Rockpedia must not copy this temporal representation.
- Legacy Rockpedia `master` remains at `59385ba709e2c174f0254b5de54997b30b2c2c23`. Artist and Title have no Line-up or membership history. Its Title date uses nullable Year/Month/Day, useful as prior art for partial dates but not a complete temporal model.
- RockLib-V1 `master` remains at `dc92d1fd03206a682fc482a251f56b7a4822f2df`; Person has DateTime? BirthDate but no membership/formation periods.
- RockLibV2 `main` `8bb5cbe761bf97774e813548df4014ba49a3115b`, RockLibNew `master` `ccccbec3e6a325b3dd05259f8e934a5450e81a25`, and AI-Gateway `main` `b501f75a924e857982564e590e13c7a4aad9a9cb` were branch-head checked; no relevant temporal membership implementation was found or needed for this domain pass.

New **proposal, pending owner confirmation** in `docs/architecture/artist-membership-and-credits.md`:
- `LineUp` represents one historical occurrence of an Artist formation and may carry its own optional overall StartDate/EndDate.
- `LineUpMember` may carry its own optional StartDate/EndDate for the Person's membership within that formation. The two periods are distinct; do not infer member dates from formation dates.
- Missing endpoints mean unknown, not active/current or inherited.
- A roster change closes the previous formation and creates a new LineUp occurrence. A later return is represented as a new historical occurrence; even a reconstituted roster later is a distinct occurrence. A stable display designation may be reused.
- A Person occurs at most once in a given LineUp occurrence under this recommendation. This is formation history, not a full employment/contract history.
- Partial dates preserve supported precision: Year required, Month/Day optional; never invent January 1 or use sentinel strings. When partial endpoints cannot establish chronology/overlap, preserve precision and flag for editorial review rather than asserting an exact interval.
- Provenance should attach to the specific temporal assertion it supports; conflicting evidence requires editorial review.
- No separate direct ArtistMembership table is added merely to store duplicate dates.

Updated `docs/architecture/domain-model.md` and `docs/architecture/domain-closure-proposal.md` to reflect the proposed temporal distinction and link to the detailed document. This remains a proposal; no temporal behavior was owner-approved by this continuation. Exact date type, comparison semantics, persistence constraints, provenance model, and whether the occurrence-based LineUp lifecycle matches the owner's intended catalog semantics remain open.

Reference-source observations reconfirm prior assessment; no source repository was modified. No application code, EF entity, mapping, migration, endpoint, UI or ingestion component was added.

## Rockpedia — contextual Role proposal and domain decision matrix — 2026-12-06

The domain-definition pass continued after the successful validation run for commit `d4ccef7`. Current documentation changes on `foundation/architecture`:
- `docs/architecture/artist-membership-and-credits.md`: added a proposed starter Role vocabulary by context (LineUpMemberRole, TitleCredit, SongCredit), with explicit applicability validation. Candidate roles include core performers/instruments, composer/lyricist, arranger, producer/co-producer and recording/mixing/mastering engineer. This is a proposal, not an owner-approved exhaustive taxonomy; add roles based on actual catalog needs. Role is contextual, never a global Person attribute. Persistence shape remains open.
- `docs/architecture/domain-closure-proposal.md`: marked DC-01 (rating targets canonical Title), DC-02 (collection target canonical Title with Album/Single/EP examples) and DC-06 (studio-only V1; defer Recording/alternate performances) as owner-approved. DC-08 now distinguishes approved TitleCredit/SongCredit relationships from the still-proposed Role vocabulary.
- `docs/architecture/domain-model.md`: corrected stale vocabulary: Song is canonical studio Song identity; Release belongs to TitleFormat and inherits Format; Title has one primary Artist in current V1, while multi-Artist collaborations remain open.

No new owner decision was inferred. PC-06/PC-07 Role vocabulary/applicability remain proposals. Membership periods, Title–Line-up cardinality and explicit Song attribution, Person biographical date precision, provenance, artist-level collaborations, Genre taxonomy, rating ranking policy and collection validation remain open as recorded. No code, schema, EF mapping, migration, endpoint or UI was added. No Auth-Gateway contract is affected.

Relevant documentation commits in this pass:
- `383950065e849efb165d80cf9de43bc8065238bf` — contextual Role starter proposal.
- `fb5bb5b1362ca723a0174c4a2455233161d089a9` — domain closure matrix aligned with approved decisions.
- `fc0d884deaaf033a0136d8dfadae3ccc262bb837` — core domain vocabulary corrections.

## Cross-repository working rule

Before work in either Auth-Gateway or Rockpedia, consult the latest `PROJECT_MEMORY.md` from both repositories. Auth-Gateway is actively evolving and its current memory must be checked before any Rockpedia authentication/identity/OIDC/BFF/session/logout integration work. Auth-Gateway work affecting consumer contracts must also consult Rockpedia's memory. Verify live branches, PRs and exact-SHA CI rather than treating memory statements as proof of current implementation. For shared-contract changes, update both repository memories and relevant docs on their owning branches; reconcile cross-project status at closeout. The root `AGENTS.md` makes this mandatory.

## Governing rule — memory follows the work across branches

This file is the durable project memory. It must be updated from whichever branch is being developed and must describe the state of the repository as a whole.

1. Every substantive architecture, implementation, test, CI, security, product-scope or documentation change updates `PROJECT_MEMORY.md` on the branch where that work occurs, in the same commit where practical or immediately afterward.
2. Record exact branch names and SHAs, ownership, open PR relationships, verified CI evidence, failures, unresolved decisions and next gates.
3. Distinguish work present only on a feature branch from work integrated into the default branch. Never imply a Draft/open PR is merged.
4. Keep a cross-branch map. When several branches are active, preserve each branch's relevant state instead of replacing it with the current branch's perspective.
5. When branches are consolidated, reconcile the memory from all participating branches and preserve the newest verified evidence and unresolved work.
6. The default branch receives the reconciled repository-wide memory through the normal reviewable consolidation path. Do not silently write to `master` by omitting a branch parameter.
7. Before reporting status or ending a work session, re-fetch the branch head and latest relevant CI run. CI evidence applies only to the exact SHA tested; running, cancelled, skipped or failed jobs are not passes.
8. Never store secrets, tokens, private keys or personal data in this file.
9. Keep detailed architecture rationale in the relevant ADR/design documents and link them here.

The root `AGENTS.md` makes these rules mandatory for future work.

## Auth-Gateway dependency snapshot — 2026-12-06 (live recheck)

The active Auth-Gateway executable POC branch is `poc/openiddict-dotnet11`, whose live branch ref at this recheck is `3e5e7c348b54a794ac4246a2fa70e4e4b2838d3b`. Its latest verified full successful run is workflow [#179](https://github.com/marcosbrandi/Auth-Gateway/actions/runs/47652267159) on exact implementation commit `877e75f3ed9f79c3f07d788e3d6e3d0f3ab91372`. The run passed AppHost/API/BFF builds, 24 PostgreSQL-backed protocol/security tests and Aspire smoke. The smoke covered networked OP-to-BFF Back-Channel Logout and shared session continuity/revocation across two independent BFF containers using the consumer-owned session database and Data Protection key ring. No workflow run was found for the current documentation-advanced branch head `d054914...`; #179 is evidence for its exact implementation SHA, not the current head.

Auth-Gateway's architecture branch currently points to `ea3e6c80eeb9a011cbe852404667917de5b9d030`; open Draft PR [#1](https://github.com/marcosbrandi/Auth-Gateway/pull/1) reports the same head and base `1c66d9541596971a9bde700d3bfea9b2a1682830`. PR #1 remains Draft/open. The Auth-Gateway memory and architecture contracts still require their own exact-head/CI reconciliation before integration. Auth-Gateway is still a separate POC/architecture effort; none of this is an integrated or production-ready Rockpedia authentication implementation.

Always consult the current Auth-Gateway `PROJECT_MEMORY.md`, live refs and PR before changing Rockpedia identity/authentication integration. The cross-repository rule in root `AGENTS.md` is mandatory.

## Owner clarification — personal collection observations (2026-12-06)

Each user's personal collection entry for a canonical Title includes an **optional user-authored free-text Observations/Comments field**. The user maintains this field through the collection entry's Update operation. The text belongs only to that user's CollectionEntry; it does not modify the shared encyclopedia Title, is not a public review/rating comment, and is not visible as another user's collection data. Maximum length and other validation constraints remain open. This decision refines the earlier statement that collection-entry fields were still undefined and supersedes any blanket instruction not to include Notes-like text: the approved field is specifically personal Observations/Comments, not physical-copy inventory metadata.

Applied to `docs/architecture/ratings-and-collection-proposal.md`, `docs/architecture/product-workflows.md` and `docs/architecture/domain-model.md` on `foundation/architecture`.

## Owner clarification — personal collection scope (2026-12-06)

The product owner clarified that a personal collection is **not limited to Albums**. A user may collect any eligible catalog item associated with an Artist, explicitly including **Album, Single and EP**. The collection references the canonical `Title`, not a concrete `Release`/edition. The initial eligibility policy must include Album, Single and EP; whether additional/future TitleTypes are eligible is a catalog/product rule. One membership per `(ApplicationUserId, TitleId)` remains the recommended cardinality.

**Additional owner decision (2026-12-06):** an authenticated user can add Titles to their personal collection and has CRUD resources to maintain their own collection data. This means create/add, read/list, update and delete/remove collection entries, strictly scoped to the authenticated owner. It does **not** grant permission to create or edit shared encyclopedia/catalog entities. The owner has since approved an optional user-authored free-text Observations/Comments field on each entry, maintained through Update. Its maximum length and other validation constraints remain open. Whether the collection should also represent physical-copy inventory remains to be defined; do not infer Format, Condition or copy-count fields.

This clarification has been applied to:
- `docs/architecture/product-concept-assessment.md` (owner-defined product baseline);
- `docs/architecture/domain-closure-proposal.md`;
- `docs/architecture/ratings-and-collection-proposal.md`;
- `docs/architecture/domain-model.md`;
- `docs/architecture/product-workflows.md`.

The previous Albums-only language is superseded. Collection CRUD ownership/scope is owner-approved; entry metadata and duplicate policy remain open/proposed. The canonical Title and Song rating targets and one-current-rating-per-user cardinalities have since been owner-approved (2026-12-06); ranking formulas and other domain decisions remain open. No EF Core entities, migrations, endpoints or UI were created. The foundation PR remains documentation-only.




## Owner decision — first-version studio catalog scope (2026-12-06)

The product owner explicitly approved the first-version domain scope: Rockpedia V1 is an encyclopedia of Artists and their works recorded in studio. Studio Albums, Singles, EPs and other supported studio TitleTypes are in scope. Live recordings and live releases are deferred to a possible future version.

Accepted V1 modeling consequences:
- No independent `Recording` entity in V1.
- `Song` is the canonical song identity; `Track` associates a Song with a concrete Release and carries edition-specific placement/metadata.
- `TitleCredit` records general Person/Role participation in a Title.
- `SongCredit` records Person/Role participation specific to a Song. The two levels are independent; neither is automatically copied into the other.
- SongCredit attaches directly to Song in V1 and does not distinguish alternate performances of the same Song.
- A future Recording/versioning extension is deferred until live material, alternate takes, remixes or other distinct recorded performances become product scope.
- Line-up is both a historical Artist formation and an editable initial template for creating Titles/Songs. Suggested People/Roles are not definitive credits and are never applied automatically.
- Discography lists Titles related to Artist, Person or Line-up; Songbook lists Songs related to Artist, Person or Line-up. Both are query projections, not persisted entities.

This decision and its consequences were documented on `foundation/architecture` in:
- `docs/architecture/product-concept-assessment.md`
- `docs/architecture/domain-model.md`
- `docs/architecture/title-release-song-recording.md`
- `docs/architecture/domain-closure-proposal.md`
- `docs/architecture/artist-membership-and-credits.md`
- `docs/architecture/product-workflows.md`

Remaining open: exact Role taxonomy and required fields, detailed membership history, multi-Artist/collaboration rules, rating/ranking formula and minimum-vote policy, genre taxonomy, date precision, provenance depth and catalog deletion/archive policy. Documentation only; no EF entities, migrations, endpoints or UI were created. The foundation PR remains Draft/open.



## Owner-supplied reference repositories — mandatory source review

The owner supplied `RockLib-V1`, `RockLibNew`, `RockLibV2`, legacy `Rockpedia`, `RockCatalog` and `AI-Gateway` as source/reference projects. Before designing or extending Rockpedia, inspect the relevant existing code, models, EF mappings/migrations, workflows and docs; do not treat the work as greenfield. Root `AGENTS.md` makes this mandatory, and `docs/architecture/reference-project-assessment.md` records the initial inspection (not an exhaustive audit).

Initial findings recorded on 2026-12-06:
- Legacy Rockpedia already contains Artist, Title, Song, TitleSong, Release, Track, Rating and UserCollection models plus EF mappings/migration. Its Release combines ReleaseType and Format; its TitleSong and Track both store track numbering for different levels; Rating and UserCollection target Release. These are source facts, not all accepted V1 decisions.
- RockLib-V1 has a basic Person model with Name, RealName, BirthDate, BirthPlace and DeathPlace, but no credits/membership/Line-up model in the inspected files.
- RockLibNew contains SharedUI and Blazor Server/MAUI hosting experiments; inspected components are mainly scaffolding/sample UI, not an implemented music domain.
- RockLibV2 contains reusable architecture experiments: Minimal API endpoint abstraction, feature handlers, Contracts separated from Domain, FluentValidation/decorator, Result/error types, logging decorator, Repository/UnitOfWork and an EF audit interceptor. These require critical review; they are not automatically mandated for Rockpedia.
- AI-Gateway is a backend/infrastructure reference, not a source for music-domain semantics; inspect its live memory and architecture before shared infrastructure decisions.

Inspected default refs for this first pass: RockLib-V1 `master`, RockLibNew `master`, RockLibV2 `main`, legacy Rockpedia `master`, AI-Gateway `main`. Re-fetch live refs before relying on this snapshot. No reference repository was modified. This initial pass is selective and must not be described as an exhaustive audit.

The reference assessment is at `docs/architecture/reference-project-assessment.md`. Future domain decisions should identify whether existing reference behavior is preserved, refined, replaced or deferred, and include migration/data-preservation implications where relevant.

## Owner clarification — intelligent catalog ingestion direction (2026-12-06)

The owner clarified the implementation sequence: RockCatalog-inspired intelligent catalog ingestion is a **future phase**, to be undertaken only after Rockpedia's complete product/domain structure, database, application architecture, UI and conventional CRUD operations have been defined and the app is ready for normal CRUD use.

Required sequence:
1. Complete product/domain definition and relationships.
2. Define technical architecture, persistence/database schema, APIs and contracts.
3. Define UI and operational workflows.
4. Implement and validate conventional CRUD so the application is operational on its finalized core model.
5. Only then design and implement criteria-driven intelligent ingestion, using RockCatalog as the principal reference and adapting its concepts to the finalized Rockpedia domain.

This supersedes any interpretation that intelligent ingestion should be implemented as an immediate first milestone or before CRUD. The strategic direction remains accepted: intelligent ingestion is intended to become the default onboarding paradigm for canonical catalog data in the future; CRUD remains useful for corrections and exceptional maintenance. Until the later phase, do not create ingestion-specific entities, migrations, endpoints, agents, queues, proposal stores or UI, and do not let speculative ingestion requirements prematurely determine the core schema or architecture.

This is a sequencing clarification only. No implementation was performed. Detailed ingestion design remains deferred until the CRUD-ready milestone.

## Rockpedia domain continuation — Person, Line-up, Role and credits (2026-12-06)

The current domain-design continuation focuses on the boundaries between Person, Artist, official membership, Line-up, Role, TitleCredit and SongCredit. The focused source review rechecked RockLib-V1's Person model and RockCatalog's Person, PersonArtistMembership and PersonRole entities.

Owner-approved semantics retained:
- Person is a human; Artist is a public musical identity. BirthName belongs to Person; optional Person.ArtistId identifies only the individual's solo Artist.
- Line-up is an Artist formation and an editable initial template for Titles/Songs. Suggested People/Roles are not definitive credits and never auto-create credits.
- TitleCredit and SongCredit are independent Person/Role relationships. SongCredit attaches directly to canonical Song in studio-only V1; no Recording, ReleaseCredit or TrackCredit.
- Discography lists Titles related to Artist, Person and Line-up; Songbook lists Songs related to Artist, Person and Line-up. Both are read-only query projections.

New design recommendations, not yet owner-approved:
- Use a controlled Role catalog referenced by contextual association rows; do not store global PersonRole attributes.
- Represent Line-up membership through LineUpMember and LineUpMemberRole, deriving Person–Artist membership through LineUp → Artist; avoid a duplicate direct ArtistMembership unless the product requires membership facts independent of a known Line-up.
- Person Discography derives from TitleCredit and SongCredit → Song → TitleSong, returning distinct Titles.
- An explicit Title–Line-up relationship is required for both Line-up Discography and Line-up Songbook; one-to-one vs many-to-many cardinality and lifecycle remain open.
- Keep Role taxonomy, membership/date precision, Person biography fields, credit metadata/provenance and artist-level collaboration credits open pending domain closure.

Documentation updated on `foundation/architecture`:
- `docs/architecture/artist-membership-and-credits.md` — consolidated semantic boundaries and proposed relational shape.
- `docs/architecture/domain-model.md` — added Person/Line-up/Role/credit relationships.
- `docs/architecture/domain-closure-proposal.md` — added recommended model and remaining decisions.
- `docs/architecture/product-workflows.md` — added Person, Line-up, credit and Discography workflows.
- `docs/architecture/reference-project-assessment.md` — recorded source-derived design consequences.
- This `PROJECT_MEMORY.md` — recorded status and next gates.

No application code, entities, EF mappings, migrations, endpoints, UI or ingestion infrastructure were created. Intelligent ingestion remains explicitly deferred until the domain/database/UI and conventional CRUD application are complete and operational.

## Product and responsibility

Rockpedia is an encyclopedia and catalog of rock music. Its baseline product scope includes artists, people, albums/titles, songs, releases, credits and memberships, plus public browsing, ratings, personal collections and administrator-managed catalog data.

- Auth-Gateway is the central authentication/identity authority.
- Rockpedia owns its local user profile, roles, permissions, catalog, ratings, collections and business authorization.
- Rockpedia must not create a parallel local password/login system.
- Stable external identity is mapped using the Auth-Gateway issuer/subject pair `(iss, sub)`, never email equality.
- Preserve the distinction between Artist and Person, and between Title, TitleSong, Release and Track.

## Accepted technical direction

The architecture branch documents the current target:

- .NET 11 / C# 15.
- ASP.NET Core Minimal API.
- PostgreSQL with Entity Framework Core.
- Blazor WebAssembly.
- MudBlazor, subject to the no-custom-JavaScript policy and component-level JS interop review.
- Clean Architecture dependency boundaries and Vertical Slices for use-case organization.
- Modular monolith; no project per feature.
- Lightweight CQRS with direct handler invocation by default; no mandatory MediatR, message bus or Event Sourcing.
- Docker for application/infrastructure workloads and .NET Aspire for local orchestration.
- Each application owns its database, schema and migrations. Integrated local development may share a PostgreSQL server/container with separate databases and least-privilege users.
- HML/PRD topology, hosting, domains and deployment remain deferred to a joint architecture across AI-Gateway, Auth-Gateway and Rockpedia.

## Cross-branch snapshot — 2026-12-06 (live recheck)

Live branch refs checked on GitHub before the current documentation updates:

| Branch | Head | Classification / status |
|---|---|---|
| `master` | `59385ba709e2c174f0254b5de54997b30b2c2c23` | Default branch; legacy baseline, not the active architecture target. |
| `main` | `59385ba709e2c174f0254b5de54997b30b2c2c23` | Same commit as `master`. |
| `foundation/architecture` | `95914f5c2dd3e5388037103bad02433b587fb3d9` before this documentation cleanup | Active architecture/scaffold branch. PR [#4](https://github.com/marcosbrandi/Rockpedia/pull/4) is Draft/open against `master`. |
| `copilot/complete-implementation-plan` | `59385ba709e2c174f0254b5de54997b30b2c2c23` | Same snapshot as default branch. |
| `copilot/featurescaffold-rockpedia` | `38203bfd6f77fe803346ac9aa83865c86eb85714` | Separate Copilot branch; not integrated. Inspect before reuse. |
| `copilot/featurescaffold-rockpedia-again` | `fa12253096028f8f8f5f7c22c842b9ec024158ef` | Separate Copilot branch; not integrated. Inspect before reuse. |

The current foundation branch has since advanced with documentation commits; live head immediately before this memory update is `bf89573a912e46c32b9f64bb43ede704b415bab1`. Re-fetch before the next task. Do not delete or consolidate Copilot branches based only on their names. Their code and history have not been reconciled.

## Current implementation and validation

The `foundation/architecture` branch contains an initial development scaffold:

- Aspire AppHost with PostgreSQL, API and Blazor WebAssembly/Nginx container resources.
- API liveness/readiness endpoints and same-origin `/api` reverse proxy direction.
- Development-only access policy for unauthenticated mutation/personal-data endpoints.
- Docker + Aspire development guide and updated .NET 11 SDK/project configuration.
- Build-only GitHub Actions validation.

Workflow [#25](https://github.com/marcosbrandi/Rockpedia/actions/runs/47653062694) passed on exact commit `95914f5c2dd3e5388037103bad02433b587fb3d9`. Documentation-only workflow [#31](https://github.com/marcosbrandi/Rockpedia/actions/runs/47653775961) subsequently passed both build jobs on exact commit `70ad2b227c037bc55d75e751c8850f41d4a5abaa`. Workflow [#32](https://github.com/marcosbrandi/Rockpedia/actions/runs/47654739018) subsequently completed successfully on exact commit `233d471a3d9ac75c280c7e13f234f318e4e4a265`. Workflows #33–#37, triggered by later documentation commits, were still in progress at the latest check; no pass is claimed for those commits or for the current head. These are build/image-build checks only; they do not validate runtime startup, browser/API routing, PostgreSQL persistence, authentication or production readiness. These are build/image-build checks only; they do not validate runtime startup, browser/API routing, PostgreSQL persistence, authentication or production readiness. Do not attribute a successful run to a later SHA unless that exact SHA is tested.

Still requiring final local validation:

- Aspire startup and container health/readiness.
- Browser access to Blazor WebAssembly and same-origin API routing.
- PostgreSQL runtime readiness, migrations and persistence across container restarts.
- Authentication integration with Auth-Gateway.
- Per-application PostgreSQL least-privilege user provisioning in the integrated AppHost.
- Real user workflows and end-to-end tests.

No production deployment, domain migration or production database migration has been performed by this scaffold.

### Legacy documentation cleanup

The root `STATUS.md`, `IMPLEMENTATION_SUMMARY.md`, `QUICKSTART.md` and `QUICK_START.md` were replaced with explicit superseded/historical notices because they described a former .NET 10/Supabase implementation and contained inaccurate completion/production-readiness claims. The former `Rockpedia — Complete Implementation.md` plan now has a prominent superseded notice. `README.md` identifies these files as historical and points to the current Docker + Aspire guide. Original content remains in Git history. This cleanup does not change application code or domain decisions.

## Product and domain decisions still open

The architecture branch and PR #4 review description identify these decisions as unresolved or proposed:

- Whether ratings target canonical `Title` or concrete `Release`.
- Personal collection membership: owner clarified canonical Title, including eligible Artist-associated Album, Single and EP (not Albums only); other TitleTypes require an explicit eligibility rule.
- Rating formula, tie-break, minimum-vote policy and rating history.
- Exact Person membership/credit roles and metadata; Recording is explicitly deferred from V1 under the approved studio-only scope.
- Dashboard metric definitions and drill-down dimensions.
- Complete lifecycle for the optional Person-to-individual-Artist relationship (associate existing, unlink, replace, rename and delete).
- Production Auth-Gateway client registration, authorization and browser/session integration.
- Shared Aspire AppHost ownership and the joint DEV/HML/PRD infrastructure decisions.

The collection target and minimum eligible types have been explicitly clarified by the owner: canonical Title, including Album, Single and EP. One membership per user per Title remains the proposed cardinality. The rating target/cardinality have now been owner-approved; ranking formula, minimum-vote threshold and other domain decisions remain unresolved.

## Repository architecture references

- [Target architecture](docs/architecture/target-architecture.md)
- [Domain model](docs/architecture/domain-model.md)
- [Artist membership and credits](docs/architecture/artist-membership-and-credits.md)
- [Solution boundaries](docs/architecture/solution-boundaries.md)
- [Vertical slice example](docs/architecture/vertical-slice-example.md)
- [Auth-Gateway integration contract](docs/architecture/auth-gateway-integration-contract.md)
- [Docker + Aspire development guide](docs/development/docker-aspire.md)
- [ADR-001 — Platform and hosting](docs/decisions/ADR-001-platform-and-hosting.md)
- [ADR-002 — Identity boundary](docs/decisions/ADR-002-identity-boundary.md)
- [ADR-003 — UI and JavaScript policy](docs/decisions/ADR-003-ui-and-javascript-policy.md)
- [ADR-004 — Application architecture](docs/decisions/ADR-004-application-architecture.md)
- [ADR-005 — Aspire + Docker development](docs/decisions/ADR-005-aspire-docker-development.md)

## Working protocol

### Start of every task or continuation

1. Identify the repository and task-owning branch from live GitHub refs; never assume `master`.
2. Read this file, root `AGENTS.md`, `README.md`, relevant architecture/ADR documents and any branch-specific plan/status.
3. Fetch the exact current branch head.
4. Inspect relevant open PRs, their base/head relationships and CI for the exact SHA.
5. If the task affects shared architecture or product state, inspect the other relevant branches before deciding.

### During work

- Make all GitHub writes explicitly target the intended branch and use current blob/head SHAs.
- Update this file on the branch where work happens. Keep the repository-wide branch map and cross-branch consequences accurate.
- Update README, ADRs and development docs when their claims become stale.
- Do not merge, rebase, cherry-pick, reset, force-push, retarget, close or delete branches/PRs without explicit authorization.
- Do not claim CI is green except for the exact SHA it tested.
- Defer local execution, external credentials and production validation to their designated final stage when they require the user's environment.

### Closeout

1. Re-fetch branch head and latest relevant CI.
2. Reconcile this memory with all affected branches and update it before handoff.
3. Report exact branch, SHA, changed files, CI evidence and unresolved items.
4. A task is not complete while required memory/status documentation is stale.


## Owner-supplied reference — RockCatalog (deep assessment added 2026-12-06)

RockCatalog is now a mandatory source repository alongside RockLib-V1, RockLibNew, RockLibV2, legacy Rockpedia and AI-Gateway. Its current inspected ref was master at d4fbf8b98e532498581caff42cda0a959439a5cd (latest commit shown by GitHub, 2026-09-17); GitHub returned only that branch. Recheck its live ref before relying on these findings later.

The deep source assessment is in docs/architecture/reference-project-assessment.md, section 6. It covers checked-in domain entities, EF mappings, SQL schema scripts, governance/criteria snapshots, research workflow, representative runtime agent snapshots, services, API, UI and tests. The live PostgreSQL database and its current rows were not queried; reported row counts and validation outcomes are source/commit claims, not a fresh DB audit.

Key findings:
- RockCatalog is a birthday-calendar and musician eligibility/research system, not a general discography catalog. It has Artist, Person, a timeless Person–Artist Membership, global PersonRole, CalendarItem, ResearchSubject/ResearchFinding JSONB, and DB-resident agent knowledge/run entities.
- Its eligibility criterion (official Artist member + at least one officially released studio recording) aligns with Rockpedia's approved studio-only boundary for band/project membership. It must not be applied to all contributor credits: producers, engineers, composers and other contributors may have TitleCredit/SongCredit without Artist membership.
- Preserve the canonical one-Person-across-many-Artists principle. Refine its timeless membership pair: Rockpedia's membership design must be able to represent periods/returns, relationship-specific roles and provenance as needed. Its global PersonRole is not a membership role or a work credit.
- Research/audit/evidence discipline and the Research → Audit → Review → explicit approval → Promotion gate are useful prior art. L2/L3 research is a candidate future capability, not an adopted Rockpedia feature.
- RockCatalog has no Title, Song, Release, Track, Recording, TitleCredit or SongCredit catalog implementation. Its JSON research findings are not substitutes for normalized catalog entities.
- Its .NET 10 / Blazor WASM / Minimal API / EF Core / PostgreSQL / Aspire implementation is historical reference only; Rockpedia remains on its accepted .NET 11 / C# 15 architecture. Do not copy the inefficient all-People in-memory search, N+1 artist counts, string-based date/calendar model, hard-coded local CORS or DB-resident agent/pgvector architecture by default.
- Its latest commit reports 83 passing tests and a clean build, but no GitHub Actions workflow files were present in the inspected tree; README's 64-test count is stale relative to the commit message. Tests use EF Core InMemory, not PostgreSQL-backed integration tests.

No RockCatalog source was modified. No Rockpedia domain decision, entity, migration, endpoint or UI was changed as a result of the assessment. The assessment is reference knowledge only; future design work must compare it with current owner-approved Rockpedia decisions and inspect the live RockCatalog source again.


## Owner decision — intelligent catalog ingestion is the default input paradigm (2026-12-06)

The owner clarified that RockCatalog's most important contribution is its criteria-driven, intelligent method of adding new Artists and People. Rockpedia must not use ordinary CRUD as the default onboarding path. The default input paradigm for canonical catalog data is intelligent ingestion: an administrator defines the target and criteria; the system researches candidate data, checks canonical records and duplicates, validates eligibility and evidence, prepares a reviewable proposal, and promotes approved changes through a controlled application workflow. CRUD remains available for targeted corrections and exceptional maintenance, not as the primary onboarding mechanism.

This is the principal product/architecture direction for the future catalog-ingestion capability and is recorded in:
- `docs/architecture/intelligent-catalog-ingestion.md` — owner-approved direction, lifecycle, safeguards, RockCatalog patterns to reuse/avoid and open design work.
- `docs/architecture/reference-project-assessment.md`, section 6.8 — owner clarification to the RockCatalog assessment.
- `AGENTS.md` — mandatory rule to use the intelligent-ingestion direction when designing catalog onboarding.

Key concepts to adapt from RockCatalog:
- criteria-first research, with criteria explicit and inspectable rather than hidden only in prompts;
- Artist-level orchestration coordinating Person-level research;
- independent identity/duplicate resolution, validation and audit;
- source-backed evidence, confidence and conflict reporting;
- schema-validated structured research results;
- reviewable proposal/diff and explicit approval before canonical promotion;
- controlled, idempotent promotion and post-promotion audit.

The pattern is intended to extend to future Title, Song, credit and membership ingestion with entity-specific criteria. RockCatalog's official-member + officially released studio-recording criterion applies to Artist membership eligibility under Rockpedia's approved studio-only V1 scope, not to all contributors: producers, engineers, composers and lyricists can have valid work credits without Artist membership.

This is an owner-approved default product direction, not implementation authorization or a finished technical design. Criteria schema/versioning, source integrations/provenance, orchestration runtime, proposal persistence, approval permissions, concurrency/idempotency, audit/rollback and the exact first milestone remain to be designed. No ingestion entities, migrations, endpoints, agents, queue infrastructure or UI were created. Reconsult the live RockCatalog implementation before detailed design; do not copy its full infrastructure or stale/archived agent definitions by default.


### Intelligent-ingestion documentation closeout — 2026-12-06

Documentation was added on `foundation/architecture`:
- `docs/architecture/intelligent-catalog-ingestion.md` — new owner-approved direction and design boundaries.
- `docs/architecture/reference-project-assessment.md` — RockCatalog section 6.8 records the owner clarification.
- `AGENTS.md` — mandatory use of the intelligent-ingestion direction for catalog onboarding.
- `README.md` — links the new architecture document.
- This `PROJECT_MEMORY.md` — records the owner decision and closeout.

The final branch head before this memory closeout was `f93f98a27e9f201c1c34b94bd8e7a84632cd8efd`; PR #4 remains Draft/open against master. No workflow run for that exact SHA was returned at the time of verification. CI must be checked again against the final post-memory commit before reporting a result. Changes are documentation only; no product code, entity, migration, endpoint, agent runtime or UI was implemented.


### Person/Line-up/Role/credit design closeout — 2026-12-06

The six documentation updates were verified on `foundation/architecture`. The final domain-documentation commit before this memory closeout was `2da94a4f6643a7fbee0858c1686a327c8d511191`; PR #4 is still Draft/open against `master`. No push workflow run was returned for that exact commit. The work is documentation-only and proposes, but does not approve, the relational implementation shape.

The principal new proposal is to represent official membership through `LineUp` → `LineUpMember` (with contextual `LineUpMemberRole`), avoiding a duplicate direct ArtistMembership table unless the product needs membership independent of a known Line-up. A controlled `Role` catalog is referenced from contextual associations; RockCatalog's global PersonRole pattern is not copied. TitleCredit and SongCredit remain separate Person/Role relationships.

Open owner decisions before schema design: direct ArtistMembership vs LineUpMember-only; Title–Line-up cardinality; membership/date precision; Role taxonomy and context applicability; Person biography fields; optional credit detail/credited-as; provenance; artist-level collaboration credits. No entities, EF mappings, migrations, endpoints or UI were created. Intelligent ingestion remains deferred until the complete CRUD application is operational.


## Domain and architecture continuation — format-specific Songs and Clean Architecture (2026-12-06)

The owner confirmed that the solution structure must use **Clean Architecture + Vertical Slices**. This is a mandatory, combined architectural constraint:
- Clean Architecture governs dependency direction and boundaries (Domain, Application, Infrastructure, API and Web responsibilities).
- Vertical Slices organize use cases by business capability inside the relevant projects.
- Keep the project count small; do not create one project per feature/entity.
- Use lightweight CQRS and direct handler invocation by default; avoid mandatory mediator/message bus and generic repository abstractions without a demonstrated need.
- Keep business invariants out of UI-only validation and enforce relational rules in the application and persistence layers.

This is already consistent with the accepted target in `docs/architecture/target-architecture.md`; the root `AGENTS.md` now makes it an explicit mandatory rule for future work.

### Owner clarification — format-specific Song membership

The owner clarified that a Song can belong to only one Format of a given Title, while the same canonical Song can appear in multiple Titles (for example, an Album and a Single). This supersedes the previous Title-wide `TitleSong` assumption.

Recommended conceptual model (relational shape remains proposed until domain closure):
- `Title` is the canonical catalog item and has one or more `TitleFormat` associations.
- `Format` is the reusable medium definition (LP, CD, K7, SP, etc.); it is distinct from TitleType (Album, Single, EP, etc.).
- `TitleFormatSong` declares that a canonical Song belongs to one specific TitleFormat, with a unique membership at `(Title, Song)` scope so the same Song cannot be assigned to both LP and CD formats of one Title.
- `Release` represents a concrete edition of one TitleFormat.
- `Track` records the actual occurrence and position of a valid TitleFormatSong on a concrete Release.
- The persistence model must ensure a Track's Release and TitleFormatSong resolve to the same TitleFormat. A simple independent ReleaseId/SongId pair is not sufficient to guarantee this invariant.
- Artist Discography lists canonical Titles; format and Release are detail/navigation levels, not duplicate Discography entries.
- Person Discography traverses Song → TitleFormatSong → Title and returns distinct Titles.

The legacy Rockpedia model was rechecked live: `TitleSong(TitleId, SongId, TrackNumber, Notes)` is Title-wide; `Release` combines TitleId, ReleaseType and Format; `Track(ReleaseId, SongId, TrackNumber, Notes)` is edition-specific. Preserve the distinction between catalog membership and edition track placement, but refine TitleSong to format-specific membership and keep TitleType, Format, TitleFormat and Release separate. RockCatalog has no discography entities; its relevance remains the future criteria-driven ingestion/research workflow.

Detailed proposal: `docs/architecture/title-format-song-model.md`. Updated domain references:
- `docs/architecture/domain-model.md`
- `docs/architecture/title-release-song-recording.md`
- `docs/architecture/domain-closure-proposal.md`
- `docs/architecture/product-workflows.md`
- `docs/architecture/reference-project-assessment.md` (section 6.9 clarifies the later ingestion sequencing decision)
- `README.md`
- `AGENTS.md`

Open before database/schema design:
1. Whether every Release must inherit its Format from TitleFormat (recommended).
2. Exact disc/side/track position and uniqueness rules for Track.
3. Whether Format should be a fixed enum or a controlled database catalog (a controlled catalog is recommended).
4. Whether repeated occurrences of the same Song on one Release need explicit metadata beyond Track position.

### Delivery sequencing clarification retained

The later owner clarification remains authoritative over the older wording in the RockCatalog assessment and older memory entries: intelligent catalog ingestion is a **future phase**, after domain closure, database/API architecture, UI, and conventional CRUD are implemented and operational. RockCatalog remains the principal conceptual reference for that future phase. No ingestion entities, migrations, endpoints, agents, queues, proposal stores or UI are to be introduced now. The section 6.9 addition to the reference assessment explicitly supersedes any contrary interpretation of section 6.8.

### Closeout and live cross-project state

Documentation-only work was performed on `foundation/architecture`; no application code, entities, EF mappings, migrations, endpoints, CRUD UI or ingestion infrastructure were created. No shared Auth-Gateway contract or identity behavior was changed.

Live branch refs checked during this task:
- Rockpedia `foundation/architecture` was at `bdf60353c3c9260d7310dd3c6a030c10da600ace` immediately before this memory update. PR #4 remains Draft/open; no merge or branch consolidation was performed.
- Rockpedia `master` and `main` remain at `59385ba709e2c174f0254b5de54997b30b2c2c23`; the three Copilot branches remain separate and unreconciled.
- Auth-Gateway live `foundation/identity-architecture` head was `ea3e6c80eeb9a011cbe852404667917de5b9d030`; live `poc/openiddict-dotnet11` head was `1d302509c5e69659e1092ddd7f514bb27d3dec29`; `poc/openiddict-dotnet10` remains historical at `fa1a2ddefe979c9453bdb2b7ee101b95bbb4647a`. Auth-Gateway was consulted; no shared contract changed, so no Auth-Gateway write was required.
- Rockpedia workflow #62 passed on exact SHA `567151af6677c7726a5a4c60805b2007544f4a93`. This is earlier scaffold/build validation only and does not validate the later documentation commits. Recheck CI for the final memory commit before claiming validation.


### Documentation verification addendum

After the initial documentation commits, formatting issues in the domain relationship table/diagram and workflow navigation diagram were corrected and re-fetched from GitHub. The final pre-memory domain-model commit is `ef507904092e80b20dcd5e9aeea2486ed719569c`. All changes remain documentation-only. The latest exact-head CI result must be rechecked after this memory update; the previously passing workflow #62 is tied only to `567151af6677c7726a5a4c60805b2007544f4a93`.


### Format-membership invariant refinement

Further domain analysis clarified the exact integrity boundary: uniqueness is `(Title, Song)`, not `(TitleFormat, Song)`. The same Song may be reused by different Titles, but may be assigned to only one Format within any one Title. This is an owner-defined rule and must be enforced by a database unique constraint or an equivalent relational key strategy.

`TitleFormatSong` is a format-level catalog membership, not a promise that every Release of that format contains the Song. The association exists if the Song appears in at least one known Release of that TitleFormat. An edition-exclusive bonus track is represented by a TitleFormatSong association and Track rows only on the concrete Releases that contain it. V1 should not store a default sequence on TitleFormatSong; concrete Release Track rows define order. A repeated occurrence of a Song on one Release is represented by multiple Track rows referencing the same TitleFormatSong, subject to Release track-position uniqueness.

The detailed document now reflects these refined semantics. The remaining open work is exact composite key/FK design and Track position constraints, not the owner-defined membership rule or bonus-track behavior.


## Discography and Songbook query design — 2026-12-06

The owner confirmed a product query named **Songbook** that lists Songs for each Artist, Person and Line-up. This is complementary to **Discography**, which lists Titles for Artist, Person and Line-up. Both are read-only query projections, not persisted entities.

New design document: `docs/architecture/discography-and-songbook.md`. Updated:
- `docs/architecture/domain-model.md` (section 15)
- `docs/architecture/product-workflows.md` (section 9 and corrected Person Discography traversal to TitleFormatSong)
- `README.md` (architecture document index)

### Songbook semantics

Owner-defined capability:
- Artist Songbook exists and lists the Artist's Songs.
- Person Songbook exists and lists the Person's Songs.
- The name **Songbook** is accepted as the product term.

Recommended V1 membership semantics (documented as proposed where not explicitly specified):
- **Artist Songbook:** distinct canonical Songs that appear in any TitleFormat of a Title owned by that Artist, traversing Artist → Title → TitleFormat → TitleFormatSong → Song. The same Song appears once in the result even if it occurs in an Album and Single, multiple Formats or multiple Releases. The associated Titles/Artist context should remain visible. This does not claim authorship or ownership.
- **Person Songbook:** recommended semantics remain distinct canonical Songs with at least one explicit SongCredit for that Person, exposing all credited Roles. A TitleCredit alone would not imply participation in every Song on the Title. This specific membership rule remains pending owner confirmation.
- **Line-up Songbook:** distinct canonical Songs appearing in any TitleFormat of Titles explicitly associated with the Line-up, traversing LineUp → TitleLineUp → Title → TitleFormatSong → Song. It is not the union of the Person Songbooks of LineUpMembers. Line-up membership does not automatically create TitleCredit or SongCredit.
- Person Discography remains broader: distinct Titles reached through either TitleCredit or SongCredit.
- Optional Person.ArtistId does not implicitly union the individual Artist Songbook into Person Songbook; Person and Artist remain distinct identities.
- Songbook deduplicates canonical Song identities, not Track occurrences. Track occurrences and edition contexts remain visible as related details.
- Artist, Person and Line-up Songbook are separate Application Vertical Slices because their membership rules differ. Infrastructure uses focused server-side EF projections; do not materialize the whole catalog, add a generic Songbook repository, persist a Songbook table, or create a project solely for this capability.
- An explicit Title–Line-up association is required for both Line-up Discography and Line-up Songbook. Its cardinality and lifecycle remain open for domain closure before schema design.
- Proposed endpoint shapes are `GET /api/artists/{artistId}/songbook`, `GET /api/people/{personId}/songbook` and `GET /api/line-ups/{lineUpId}/songbook`; routes/contracts, filters, sorting and paging are not approved and remain for API/UI design.

### Reference source check

Legacy Rockpedia source was rechecked live:
- `TitleSong(TitleId, SongId, TrackNumber, Notes)` joins a Title to a Song and is Title-wide.
- `Track(ReleaseId, SongId, TrackNumber, Notes)` records edition placement.
- Legacy `Song` navigates to TitleSongs and Tracks; legacy Artist navigates to Titles.
This confirms the source has the beginnings of an Artist Songbook query via TitleSong → Title → Artist, but no Person/SongCredit Songbook semantics. The current target refines the association to TitleFormatSong to honor format-specific membership.

RockCatalog was also rechecked: its Person/Artist membership and global PersonRole entities have no Song/Title catalog relationship and therefore do not provide a Songbook implementation. Its future intelligent-ingestion concepts remain deferred until after conventional CRUD is operational.

### Architecture and delivery boundary

The Songbook capability must follow the already owner-confirmed **Clean Architecture + Vertical Slices** rule. This task changed documentation only: no code, entity, EF mapping, migration, API endpoint, UI, CRUD or ingestion infrastructure was created.

No Auth-Gateway contract or identity behavior changed. Auth-Gateway memory was consulted at blob `91cc660bc0328778c2229fcf61ad5d3e6f2a616a`; live `foundation/identity-architecture` remained `ea3e6c80eeb9a011cbe852404667917de5b9d030` and live `poc/openiddict-dotnet11` remained `1d302509c5e69659e1092ddd7f514bb27d3dec29` at the preflight recheck.

### Exact branch/PR/CI closeout before this memory update

- Rockpedia `foundation/architecture` head before this memory update: `b1e5061a2acd7fbcee4db8b1034eed929cbf59a0`.
- PR #4 remains Draft/open against `master`; merged=false.
- Workflow #83 on earlier exact SHA `33f6630edd02b556f86f339af2c5a4269029b4bb` completed successfully. It does not validate the subsequent Songbook commits.
- Workflow on exact SHA `b1e5061a2acd7fbcee4db8b1034eed929cbf59a0` was queued/in progress at closeout (run #47663556084); no pass is claimed.
- Rockpedia `master`/`main` remain at `59385ba709e2c174f0254b5de54997b30b2c2c23`; Copilot branches remain separate and unreconciled.


### CI follow-up after Songbook memory sync

The exact branch head immediately before this final memory reconciliation was `001a11404195d42f31f1f7d657e1461660e7deee`; PR #4 remained Draft/open against `master`. Workflow run #47663604843 was running on that exact SHA, with both `dotnet-build` and `docker-build` in progress. No pass is claimed for the Songbook commits. The earlier successful #83 remains scoped to SHA `33f6630edd02b556f86f339af2c5a4269029b4bb` only. Recheck CI for the resulting memory commit before treating validation as complete.


### Line-up Songbook clarification — 2026-12-06

The owner confirmed that Line-up must also have a Songbook query. Its membership is derived from canonical Songs in TitleFormats belonging to Titles explicitly associated with the Line-up. It must not be inferred from the union of member Persons' Songbooks, because Line-up membership does not establish participation in every Song. The explicit Title–Line-up association is required for both Line-up Discography and Line-up Songbook; cardinality and lifecycle remain open. This documentation-only change updates `docs/architecture/discography-and-songbook.md`, `docs/architecture/domain-model.md` and `docs/architecture/product-workflows.md`. No entity, schema, migration, endpoint, UI or implementation was created. Person Songbook's TitleCredit-vs-SongCredit inclusion rule remains unresolved.


### Documentation update — Line-up Songbook — 2026-12-06

Owner-confirmed: Line-up Songbook is part of the product alongside Artist Songbook and Person Songbook. It lists distinct canonical Songs found through the TitleFormats of Titles explicitly associated with the Line-up. It is not computed by unioning members' Person Songbooks. The same explicit Title–Line-up relationship supports Line-up Discography and Line-up Songbook; the association is required, while its relational cardinality, dates and lifecycle remain open. Person Songbook's TitleCredit-versus-SongCredit inclusion rule remains proposed pending owner confirmation.

Updated on `foundation/architecture`:
- `docs/architecture/discography-and-songbook.md`
- `docs/architecture/domain-model.md`
- `docs/architecture/product-workflows.md`
- `PROJECT_MEMORY.md`

Documentation only. No schema, entity, migration, API endpoint, UI, CRUD or intelligent-ingestion implementation was created. No Auth-Gateway contract or behavior changed, so no Auth-Gateway document or memory update was required. Legacy Rockpedia's TitleSong/Track distinction, RockLib-V1 Person, RockLibV2 Vertical Slice handler structure and RockCatalog's lack of discography/Songbook relationships were rechecked as reference context; no reference repository was modified.

Final documentation correction: `docs/architecture/domain-model.md` was reflowed in commit `c351860ff3a6757157ab7835acbf5f95ff21f60d` to ensure the Line-up Songbook semantics are represented as normal Markdown list items. The immediately preceding exact-SHA PR workflow #95 for `b3e5e74f802f30564cd3c13eacf834f015f0cfc4` was queued; no successful CI result is claimed for this documentation update.


## Title–Line-up relationship design proposal — 2026-12-06

The owner asked to continue domain closure after confirming Line-up Songbook. The latest design recommendation refines the earlier broad Title–Line-up link so that multi-formation Titles do not incorrectly attribute every Song to every associated Line-up.

**Recommended relational shape (not yet owner-approved or schema-approved):**
- `TitleLineUp`: explicit many-to-many association between Title and LineUp. One Line-up can be associated with many Titles; one Title may span multiple Line-ups. This supports Line-up Discography even when a Title's tracklist is incomplete.
- `TitleLineUpSong`: scopes a TitleLineUp to the specific `TitleFormatSong` rows attributed to that formation. Line-up Songbook traverses `TitleLineUp → TitleLineUpSong → TitleFormatSong → Song`.
- A TitleLineUp row alone does not imply that every Song on the Title belongs to that formation. This avoids false attribution on Titles recorded across formation changes.
- A Song may be attributed to more than one Line-up within a Title if the underlying catalog facts support it; no exclusivity is assumed.
- The database must enforce that the TitleFormatSong referenced by TitleLineUpSong belongs to the same Title as its parent TitleLineUp, preferably through composite FK/key constraints. UI-only validation is insufficient.
- A normal CRUD workflow may provide a bulk operation to associate all current TitleFormatSongs with a selected Line-up, followed by individual adjustments. This is ordinary CRUD, not the deferred intelligent-ingestion capability.
- Neither relationship creates Person TitleCredits or SongCredits. LineUpMember remains distinct from work attribution.

This is a refinement of the previous proposal that Line-up Songbook included all Songs in every Title associated with a Line-up. The product capability itself remains owner-confirmed; the many-to-many and explicit per-Song attribution shape is recommended and awaits owner confirmation. Exact fields, provenance, temporal semantics and lifecycle remain open. No schema, EF entity, migration, API, UI or implementation was created.

### Reference-source recheck

- Legacy Rockpedia `Title` has one ArtistId; `TitleSong` joins Title and Song; `Release` belongs to Title and combines ReleaseType with Format; `Track` joins Release and Song with edition-specific track number. This legacy implementation has no Line-up or formation-to-Song attribution model. Rockpedia's current TitleFormatSong and proposed TitleLineUpSong are refinements, not direct copies.
- RockCatalog's `Membership` is only a PersonId/ArtistId pair with CreatedAt; it has no formation periods or Title/Song associations. It does not resolve Title–Line-up cardinality or Song scope.
- RockLib-V1's Person remains a basic biography model with no Line-up/work relationships. The prior RockLibNew/RockLibV2 review remains relevant to shared UI and Clean Architecture + Vertical Slices, but those projects do not provide a music-catalog formation attribution model.
- Auth-Gateway memory was consulted at blob `91cc660bc0328778c2229fcf61ad5d3e6f2a616a`; live `foundation/identity-architecture` is `ea3e6c80eeb9a011cbe852404667917de5b9d030`, with Draft/open PR #1 against master. No identity/OIDC/BFF/session/logout contract was changed, so Auth-Gateway docs/memory were not modified.

### Exact branch and validation state before this memory reconciliation

- Rockpedia `foundation/architecture` head before this memory update: `a1824e2ebc904f587e56f9a08ac148bec81d6699`.
- PR #4 remains Draft/open against `master`; merged=false.
- Workflow #47664773803 for exact SHA `a1824e2ebc904f587e56f9a08ac148bec81d6699` was in progress at recheck. Earlier exact-SHA runs for preceding commits were also in progress or completed; none validates a later memory commit. No CI pass is claimed for this update.
- Auth-Gateway `foundation/identity-architecture` remains `ea3e6c80eeb9a011cbe852404667917de5b9d030`; PR #1 remains Draft/open against `master`.
- No branches were merged, retargeted, rebased or deleted. No reference repository was modified.


## Release identity and Track positioning proposal — 2026-12-06

Continued domain closure after the Title–Line-up proposal. The current detailed model is docs/architecture/title-format-song-model.md; it refines earlier alternatives in docs/architecture/title-release-song-recording.md, which now carries a note identifying the newer format-specific model as the current V1 direction.

**Recommended Release semantics:**
- Release belongs to exactly one TitleFormat and inherits its Format; do not duplicate Format as an independent Release field.
- One TitleFormat may have zero or many Releases. Multiple concrete editions (original, reissue, remaster, regional/expanded edition) are expected.
- Release has stable internal identity. Do not impose uniqueness on TitleFormatId, TitleFormatId + Format or TitleId + Format.
- Label, CatalogNumber, Country/Market, ReleaseDate, EditionDesignation and barcode are optional evidence fields; historical metadata may be incomplete.
- There is no universal natural key. Use evidence-based duplicate detection and administrator review rather than an over-restrictive global unique constraint.
- Release is a cataloged publication/edition, not a user's physical copy.

**Recommended Track semantics:**
- Track is one occurrence of TitleFormatSong on one concrete Release.
- Required position: positive Sequence, unique within Release, to define deterministic total order.
- Recommended printed/local position fields: DiscNumber (positive, default 1), optional Side (e.g. A/B), and positive TrackNumber (may restart per disc/side).
- Enforce unique (ReleaseId, Sequence).
- Also enforce printed position uniqueness: (ReleaseId, DiscNumber, TrackNumber) when Side is absent; (ReleaseId, DiscNumber, Side, TrackNumber) when Side is present. PostgreSQL NULL uniqueness behavior must be handled explicitly with filtered/partial indexes or equivalent normalized position keys.
- The same TitleFormatSong may occur multiple times on a Release at different positions (e.g. reprise); uniqueness applies to position, not Song.
- A Release may omit any TitleFormatSong; its Track rows are authoritative for that edition.
- Persistence must enforce that Track.Release and Track.TitleFormatSong resolve to the same TitleFormat, using composite FK/key design or an equivalent database constraint.

These are design recommendations; exact key/index syntax and owner confirmation remain for schema design. No entity, EF mapping, migration, endpoint, UI or CRUD implementation was created.

### Reference lineage

Legacy Rockpedia was rechecked live: its Release belongs to Title and combines ReleaseType + Format; Track joins Release + Song and stores an optional TrackNumber; TitleSong has a separate Title + Song relationship and stores a canonical track number. The redesign preserves the distinction between catalog membership and edition placement, while refining it to TitleFormatSong and a concrete Release identity. RockCatalog has no relevant Release/Track discography model. The older title-release-song-recording.md alternatives are now explicitly marked as superseded for current V1 by title-format-song-model.md.

### Documentation and branch state

Updated on foundation/architecture:
- docs/architecture/title-format-song-model.md
- docs/architecture/domain-model.md
- docs/architecture/product-workflows.md
- docs/architecture/title-release-song-recording.md (supersession note)
- PROJECT_MEMORY.md

Rockpedia branch head before this memory update: d34915cc2b675b10a4657a212e55cdaa92f6444c. PR #4 remains Draft/open against master, merged=false. Workflow #47664947848 was in progress for exact SHA d34915cc2b675b10a4657a212e55cdaa92f6444c; no pass is claimed for this work or the following memory commit. Auth-Gateway identity architecture was rechecked and remains unchanged; no shared authentication contract was affected. No reference repository or other branch was modified.

## Owner clarification — UI component and home dashboard standard (2026-12-06)

The owner reinforced the Rockpedia UI direction:
- MudBlazor is the standard component library for the application UI.
- The home page is a statistics Dashboard, not a static landing page.
- The Dashboard must support expansion and filtering and be designed to accommodate additional indicators and supported filter dimensions over time.
- Indicators should provide drill-down to the underlying catalog records; relevant filters/dimensions should be preserved during navigation.
- Exact indicators, filter dimensions, expansion behavior, defaults and whether user preferences are persisted remain to be defined during UI/workflow design against the finalized domain and query capabilities.
- Aggregations belong in server-side query/read models and database queries, not browser-side loading of the entire catalog.
- Use Blazor/.NET and MudBlazor capabilities while respecting the existing no-custom-JavaScript-by-default/owner-approval policy.

This is a UI/product direction only. It does not authorize implementation of dashboard components, API endpoints, query models, persistence, or CRUD before the relevant domain and architecture design gates are complete. Auth-Gateway is unaffected; no shared identity or consumer contract changed.

At the time of recording, Rockpedia `foundation/architecture` head was `0d0e26f472c9f44e2560bf4d6aa30af9b906a348`; PR #4 remained Draft/open against `master`. This update is branch-local and must not be described as integrated into the default branch.

## Owner clarification — live Dashboard data (2026-12-06)

The owner requires the home Dashboard to reflect relevant database updates live/near-real-time: once a catalog update is committed, connected Dashboard clients should update without manual page refresh or reliance on periodic polling. This applies to affected statistical indicators and chart breakdowns and complements the accepted expandable/filterable Dashboard and drill-down behavior.

The owner cited SQL Server SqlTableDependency + SignalR as a conceptual example. Rockpedia's accepted persistence target is PostgreSQL, so SqlTableDependency itself is not applicable. Recommended design direction (not implementation-approved): durable transactional change/outbox capture, PostgreSQL LISTEN/NOTIFY as a low-latency wake-up signal, server-side dispatch through SignalR, and targeted API aggregate re-queries by Blazor clients. SignalR messages should invalidate/identify affected metrics rather than be treated as authoritative aggregate snapshots. Initial connection/reconnection must reload current aggregates; batching/debouncing and duplicate handling are needed for bulk changes.

Owner decision: updates made outside Rockpedia application write paths (including direct SQL, maintenance jobs and external database writers) should also trigger Dashboard refresh. PostgreSQL database triggers are the preferred future change-capture mechanism because they cover all database writers, not only application commands. Implementation is deliberately deferred to a later phase; do not create triggers, outbox tables, notification infrastructure, SignalR hubs, endpoints or UI during the current domain/CRUD foundation work. When that phase begins, define durable transactional capture, post-commit notification, batching/duplicate handling, retry/recovery, multi-instance coordination and authorization. This records a product/architecture direction only; no implementation or schema has been created. No Auth-Gateway contract or behavior is affected.


## Rating domain proposal refinement — 2026-12-06

Continued the domain-definition phase after the owner-confirmed studio-only V1 scope. Rechecked live GitHub branches and the cross-repository Auth-Gateway memory before proceeding. Auth-Gateway's current architecture remains a separate identity authority; this work does not alter OIDC, BFF, session, logout or consumer contracts, so no Auth-Gateway change is required.

Focused legacy Rockpedia source reinspection confirmed:
- `Rating` stores `ReleaseId`, `UserId`, integer `Score`, optional `Review`, and timestamps; its navigation targets concrete Release and User.
- `UserCollection` also targets Release and carries legacy Format/Condition/Notes fields.
- Legacy `Release` combines ReleaseType and Format and belongs to Title. These are source implementation facts, not binding decisions for the new model.

The target rating recommendation is now consistently documented as **canonical Title-level** (not Release-level), with one current rating per `(ApplicationUserId, TitleId)`. Updating replaces the current score; deleting withdraws it. The score remains integer 1–5; no written review/comment in V1; user identity is derived server-side from validated `(iss, sub)`. Public aggregate read models should expose at least vote count and arithmetic average, computed from PostgreSQL current-rating rows. Whether arithmetic average is the ranking score, minimum-vote threshold, tie-break and cooldown/rate-limit policy remain open. This is still a **proposal**, not an owner-approved decision; no schema, EF entity, endpoint, UI or migration was created.

Updated on `foundation/architecture`:
- `docs/architecture/domain-model.md` — Rating relationship and diagram now show the proposed Title target.
- `docs/architecture/product-workflows.md` — PD-01 is Proposed, with canonical Title recommendation and remaining ranking questions.
- `docs/architecture/ratings-and-collection-proposal.md` — explicit recommended V1 behavior and aggregate read-model guidance.

Commits: `5845f0d541962c6383f9949cacd80b7167f8b660`, `1ca59225f24b70be2465ae384f3674892459dd7c`, `49def0cdd0c3ce90e275f66bc358dbe56c82c7f1`. These commits are branch-only; PR #4 remains Draft/open and unmerged. No code or database changes were made.


## Owner decision — canonical Title rating identity (2026-12-06)

The owner explicitly approved the rating identity recommendation:

- A Rating belongs to the canonical `Title`, not to a concrete `Release` or `Format`.
- There is at most one current Rating for each `(ApplicationUserId, TitleId)`.
- Different Formats and Release editions of the same Album, Single or EP therefore contribute to the same Title-level rating/ranking identity.
- This approval resolves the target identity and cardinality only. It does **not** approve the remaining voting lifecycle, ranking formula, minimum-vote threshold, tie-break, cooldown/rate-limit policy or any optional edition context; those remain open/proposed as documented.
- The existing legacy Rockpedia model targets `ReleaseId`; this is a deliberate product/domain refinement, not a claim that the legacy schema already supports Title-level ratings.
- The existing product baseline still limits rating eligibility to Album, Single and EP unless deliberately expanded.

Updated documentation on `foundation/architecture`:
- `docs/architecture/domain-model.md`
- `docs/architecture/product-workflows.md`
- `docs/architecture/ratings-and-collection-proposal.md`

Source recheck for this decision:
- Legacy Rockpedia `master`: `Rating.cs` still has `ReleaseId`; `Release.cs` owns the Rating navigation. This confirms the source behavior being refined.
- RockCatalog `master` remains at `d4fbf8b98e532498581caff42cda0a959439a5cd`; it has no relevant rating model and does not determine this decision.
- Auth-Gateway `foundation/identity-architecture` live head was `79c64c89a89e6373f78a5bc1dbc21fbbfb667d2b`. This domain decision changes no shared identity/OIDC/BFF contract, so no Auth-Gateway documentation or memory update was required.

No application code, entities, EF mappings, migrations, API contracts/endpoints, UI or rating persistence were implemented. No database/schema decision beyond the approved domain identity/cardinality is implied.

At the start of this documentation update, Rockpedia `foundation/architecture` was at `4650b0d8e76710323c86ba98c63a122e36e21946`; the sequential documentation commits advanced it through `db416a8`, `384bf4c`, `90940db`, `e8cdb4b` and `b272fc9`. PR [#4](https://github.com/marcosbrandi/Rockpedia/pull/4) remains Draft/open against `master`. No push-triggered workflow run was reported for the pre-memory documentation head `4650b0d8e76710323c86ba98c63a122e36e21946`; no CI pass is claimed for these documentation commits.


## Owner decision — optional musical genre tags (2026-12-06)

The owner confirmed that each canonical `Title` may have optional musical-genre tags and may carry one or more tags simultaneously. Examples include Hard Rock, Classic Rock, Heavy Metal, Krautrock and Progressive Rock. The target recommendation is a controlled, administrator-maintained `Genre` catalog and explicit many-to-many `TitleGenre` association. Tags classify the canonical Title, not its individual Release or TitleFormat editions. The vocabulary may include genres, subgenres and common style labels; it should not be a compile-time enum, arbitrary free text, exclusive classification or mandatory field.

The owner subsequently approved `SongGenre` as an independent optional many-to-many association to the controlled Genre catalog. Song tags do not inherit from Title tags and Title tags are not aggregated from Songs. The owner also approved both OR and AND for multi-Genre filters, with OR as the default. Artist-level tagging, hierarchy, aliases, full taxonomy and automatic classification remain open.

Source lineage was rechecked against legacy Rockpedia `master` at `59385ba709e2c174f0254b5de54997b30b2c2c23`: `src/Rockpedia.Shared.Models/Enums/Genre.cs` (blob `96391dc70fce2d7dd1f233ab8c63ac2b6b8f86f6`) contains Rock, HeavyMetal, Punk, Alternative, Grunge, Progressive, Classic, Hard, Blues, Jazz and Other. The target design refines this coarse enum into a managed catalog. RockCatalog remains a people/calendar/research model without Title/Song genre relationships. The other owner-supplied reference branch heads were live-checked; no relevant genre implementation was identified in RockLib-V1, RockLibNew, RockLibV2 or AI-Gateway. Auth-Gateway memory and live branch were consulted; this does not change any shared identity/OIDC/BFF/session contract, so no Auth-Gateway update is required.

Updated on `foundation/architecture` (documentation only):
- `docs/architecture/genre-classification.md` — new detailed domain proposal.
- `docs/architecture/domain-model.md` — Genre concept and Title/Song applicability.
- `docs/architecture/domain-closure-proposal.md` — records Title as owner-confirmed and Song as open.
- `docs/architecture/reference-project-assessment.md` — records legacy enum source lineage.
- `README.md` — links the new domain document.

No application code, EF entity, mapping, migration, API contract, endpoint, UI or intelligent-ingestion component was created. PR #4 remains Draft/open against `master`; no merge or deployment occurred. At task start the branch head was `f94988a3b6586697833eb71df8600b67906c00e6`; workflow #137 (run `47678877616`) had completed successfully on that exact prior SHA. The final documentation SHA and its own CI status must be verified before handoff.


## Owner request — Genre-filtered queries and Dashboard Top 10 lists (2026-12-06)

The owner requested catalog queries that can filter by Genre and/or ranking, and three distinct Top 10 lists on the home Dashboard: Artists, Titles and Songs. These are required product/query capabilities. They are composable: a query may filter by Genre without ranking, rank an unfiltered set, or combine selected Genre filters with a ranking metric. Dashboard lists must link to detail and drill-down while preserving selected filters and ranking context.

Genre filter paths:
- Title: direct through the owner-approved TitleGenre association.
- Artist: contextual through matching Titles belonging to the Artist; return each Artist once.
- Song direct classification: through owner-approved SongGenre.
- Song contextual classification: through TitleFormatSong → Title → TitleGenre; this does not mean the Song itself has that Genre. Keep direct and contextual filter dimensions distinct.
- Multi-Genre selection supports OR and AND, with OR as the default. The selected mode is preserved through query state, pagination and drill-down; distinct active classification dimensions combine with AND.

Ranking boundaries:
- Title and Song rankings use the owner-approved canonical Title/Song rating identities and 1–5 scores. The owner has approved arithmetic average of current assigned ratings as the ranking criterion for all three Top 10 lists. Every result must display both AverageScore and the exact VoteCount contributing to that average.
- Title Top 10: arithmetic mean of current ratings for the canonical Title; VoteCount is its current Title-rating count.
- Song Top 10: arithmetic mean of current ratings for the canonical Song; VoteCount is its current Song-rating count.
- Artist Top 10: no direct Artist rating is approved or implied. Calculate a pooled arithmetic mean across all current Title-rating records on that Artist's eligible Titles (not an unweighted mean of per-Title averages). VoteCount is the total Title-rating records included. Unrated Titles contribute neither score nor count; Song ratings do not contribute. With a Genre filter, use only votes on matching Titles for both average and count; without one, use all eligible rated Titles for that Artist.
- Minimum-vote eligibility, tie-breaking and display precision remain open. Rank using the unrounded arithmetic average; deterministic secondary ordering must be defined later. Never present an Artist aggregate as a direct Artist vote.
- Server-side PostgreSQL aggregate/read-model queries are required; no full-catalog download to WebAssembly, persisted Top 10 table or ranking cache is recommended initially. Separate Artist/Title/Song Vertical Slices. Drill-down state should preserve Genre selections, OR/AND mode, ranking metric and sort context.
- Dashboard live refresh continues to follow the previously recorded deferred PostgreSQL trigger/change-capture/SignalR direction.

Rechecked reference repositories and source lineage:
- Legacy Rockpedia master remains tree 59385ba709e2c174f0254b5de54997b30b2c2c23; Rating.cs blob ac814e597ebab53870dce90ac148b1e6d9797c9c rates Release (not canonical Title/Artist), and Artist.cs blob 742d6192b244279969d3f46bb47c2a3217772c7c has Artist → Titles only. The new ranking semantics deliberately refine the legacy model.
- RockLib-V1 master tree dc92d1fd03206a682fc482a251f56b7a4822f2df has a legacy Dashboard page but no relevant Genre/rating domain implementation. RockLibNew master cccccbec3e6a325b3dd05259f8e934a5450e81a25, RockLibV2 main 8bb5cbe761bf97774e813548df4014ba49a3115b, AI-Gateway main b501f75a924e857982564e590e13c7a4aad9a9cb, and RockCatalog master d4fbf8b98e532498581caff42cda0a959439a5cd were live-checked; no applicable Genre/Artist ranking implementation was identified.
- Auth-Gateway foundation/identity-architecture live head 6f85306a3f45b41ae93451595e97f00bec1f1c17 and memory blob 426977ab4b36cfee4f8d40b7c194365bbfb2f9ed were consulted. This product/query work does not alter shared identity/OIDC/BFF/session contracts; no Auth-Gateway update is required.

Updated on foundation/architecture (documentation only):
- docs/architecture/catalog-search-and-rankings.md — new detailed query, Genre filtering and Top 10 model.
- docs/architecture/product-workflows.md — composable query/ranking capability and Dashboard Top 10 requirements.
- docs/architecture/domain-model.md — query/ranking domain boundaries.
- docs/architecture/genre-classification.md — Genre filter paths and contextual Song behavior.
- docs/architecture/ratings-and-collection-proposal.md — owner-approved arithmetic-average rankings, mandatory vote counts and derived Artist aggregate.
- README.md — link to the new document.

No application code, EF entity, migration, endpoint, API contract, ranking persistence/cache or UI was implemented. Intelligent ingestion remains deferred until the conventional CRUD application is operational. PR #4 remains Draft/open against master; no merge/deployment occurred. At task start Rockpedia foundation/architecture was db0fa684ea7b32c2c21980269f6acf689b8dc432, PR #4 head matched it, and workflow #139 was still in progress on that exact SHA. Final documentation SHA and CI must be checked before handoff.


## Owner clarification — Top 10 rating criterion and vote count (2026-12-06)

The owner confirmed that the Top 10 criterion for Artists, Titles and Songs is the arithmetic average of assigned ratings. Each result in all three Top 10 lists must display the number of votes contributing to the displayed average. The count must match the exact population used in the calculation and must respect active filters. Calculate ordering from the unrounded average; presentation precision is still open.

Artist has no direct rating target. Its Top 10 score is derived as the pooled arithmetic average of current Title-rating records across the Artist's eligible Titles; VoteCount is the total contributing Title votes. Do not average Title averages equally, count unrated Titles, include Song votes or introduce ArtistRating. For Genre-filtered Artist rankings, include only votes on matching Titles in both average and count. Title and Song rankings average their own canonical current ratings independently. Minimum-vote thresholds and tie-break rules remain open.

Updated documentation on `foundation/architecture` only: `docs/architecture/catalog-search-and-rankings.md`, `docs/architecture/ratings-and-collection-proposal.md`, and this memory. No code, schema, endpoint, UI, migration or ranking cache was implemented. Auth-Gateway identity contracts are unaffected.


## Source and Evidence domain proposal (2026-12-06)

Continued domain definition on `foundation/architecture`. Rechecked live Auth-Gateway memory/branch, Rockpedia branch/PR/CI and relevant source projects before work. Auth-Gateway `foundation/identity-architecture` was at `d64c3d0525a5d95e89d655f1d2da98c59784baee`; latest Auth-Gateway memory blob `32ce8c300967c0091cb583ce075ed181a0af91fe` was consulted. This work changes no shared identity/OIDC/BFF/session contract; no Auth-Gateway update is required.

### Reference findings rechecked

- RockCatalog `master` remains at `d4fbf8b98e532498581caff42cda0a959439a5cd`.
- `src/RockCatalog.Domain/Entities/Research.cs` blob `9c4cba25929d76f1577efdd08ebdf75cdc7e9afa` confirms ResearchSubject plus ResearchFinding(SubjectId, Kind, JSONB Payload, Status). It is a flexible research record, not a strongly typed FK to a canonical LineUpMember/TitleCredit/SongCredit.
- RockCatalog research-result snapshots demonstrate recording source references, access dates, claim summaries, contradictory claims and explicit Needs Review outcomes. This is useful governance/evidence prior art, not an adopted canonical schema.
- RockCatalog's PersonArtistMembership remains an atemporal PersonId/ArtistId pair without dates, role context or source FK; legacy Rockpedia has no structured provenance for historical memberships or musical credits. RockLib-V1 Person likewise has no provenance relationship.
- No reference repository supplies a complete typed evidence model for Rockpedia's formation/date/credit assertions. The proposal therefore preserves RockCatalog's traceability/conflict-handling principle while improving referential integrity.

### Proposed Source/Evidence semantics (not owner-approved schema)

- Separate reusable `Source` (bibliographic/publication/online reference identity) from `Evidence` (a specific claim/observation extracted from that Source).
- Source may be physical or digital; URL is optional. Record useful metadata such as source type, title, author/publisher, publication date, access date, external identifier, archive reference and precise locator.
- Evidence stores a concise claim/observation, optional short excerpt or faithful paraphrase, source locator, assessment (supports/contradicts/qualifies/cannot establish), editorial confidence/quality and review metadata. Do not default to retaining full copyrighted source text.
- Attach Evidence to typed domain assertions, avoiding generic `EntityType + EntityId` polymorphic references. Candidate targets: LineUp, LineUpMember, TitleCredit and SongCredit through FK-backed evidence associations.
- Evidence aspect must identify the exact fact it supports: formation existence/name/start/end; member participation/start/end/role; Title/Song credit participation/role/detail. A citation for membership does not prove exact joining/leaving dates; attach endpoint evidence separately.
- Preserve contradictory evidence rather than overwrite it or choose by source count. Canonical values remain distinct from their evidence; conflicts are surfaced for editorial review. Source authority is contextual, not a universal ranking.
- Recommended provenance minimum: evidence for LineUp existence, official membership and Title/Song credits; endpoint-specific evidence for each populated historical start/end date. Whether unverified facts may be published and the exact mandatory policy remain open.
- No research agent, queue, proposal store, JSONB canonical finding, crawling or ingestion-specific implementation is introduced. Intelligent ingestion remains deferred until the conventional CRUD application is operational.

### Documentation updated (documentation only)

- `docs/architecture/source-evidence-model.md` — detailed proposal.
- `docs/architecture/artist-membership-and-credits.md` — provenance attachment points and cross-reference.
- `docs/architecture/domain-model.md` — Source/Evidence conceptual boundary.
- `docs/architecture/domain-closure-proposal.md` — owner decisions still required.
- `docs/architecture/reference-project-assessment.md` — RockCatalog and legacy evidence-model findings.
- `README.md` — link to the proposal.
- `PROJECT_MEMORY.md` — this handoff.

No code, entity, EF mapping, migration, endpoint, CRUD screen or ingestion infrastructure was implemented. PR #4 remains Draft/open against `master`; no merge/deployment occurred. The exact final branch head and CI outcome must be verified before handoff.


### Verification after community-report design (2026-12-06)

- Branch `foundation/architecture` final verified HEAD at this handoff: `6ab14ca5af2ad45c534d195782878f964e886a83`; PR #4 remains Draft/open against `master`, head matches this SHA.
- Workflow run `47684796370` was found for this exact SHA and remained `in_progress` at the last check. The .NET build job was restoring the API; the Docker job was building the API image. No passing CI result is claimed.
- Added `docs/architecture/community-comments-and-catalog-reports.md` as a documentation-only relational design proposal and cross-linked it from product workflows, domain closure, ratings/collection, product concept and this memory.
- Recommendations only: typed FK targets with CHECK constraints (rather than unconstrained polymorphic IDs), partial unique indexes for one active comment per author/target, distinct comment-report and catalog-information-report records, and FK-backed review history. These are not owner-approved schema choices and do not authorize implementation.
- Auth-Gateway memory and live branch refs were rechecked; this work changes no identity/OIDC/BFF/session contract. No Auth-Gateway update is required.
- Reference repositories were rechecked at their live refs; no reference repo was modified.
- No code, entity, EF mapping, migration, endpoint, API contract, UI, notification or moderation infrastructure was created.

## Consolidated relational model proposal — 2026-12-06

A documentation-only PostgreSQL relational model recommendation was added at `docs/architecture/relational-model-proposal.md` and linked from `docs/architecture/domain-closure-proposal.md`.

The proposal integrates the current owner-approved product/domain decisions across catalog, identity, membership, credits, Title/Format/Release/Track, genres, ratings, collections, public comments, reports, and Source/Evidence. It distinguishes owner-approved behavior from recommended relational structures and unresolved owner decisions. It specifies typed foreign keys, CHECK constraints, partial unique indexes, composite foreign keys for TitleFormat/TitleFormatSong/Release/Track integrity, candidate delete behavior, and query/indexing principles.

Important refinements:
- TitleFormatSong carries format-level Song membership; Track references both Release and TitleFormatSong through composite foreign keys so a Track cannot point to a Song outside the Release's TitleFormat.
- TitleFormatSong is unique at Title + Song scope, preventing the same canonical Song from being assigned to two Formats of one Title.
- Track owns concrete edition order; repeated occurrences of the same TitleFormatSong remain possible.
- TitleRating and SongRating are separate typed tables; no ArtistRating.
- CommunityComment uses typed Artist/Title/Song target FKs and author-deletion uniqueness separate from administrator moderation state.
- CatalogInformationReport and CommentReport remain separate, with typed targets and append-only typed review histories recommended.
- External identity is keyed by Issuer + Subject, not email; Rockpedia owns local profile and authorization.
- Source/Evidence retains typed provenance links; no generic target IDs.
- Recording/live/alternate-performance, intelligent ingestion infrastructure, dashboard event/outbox/trigger/SignalR implementation and physical-copy inventory remain excluded from this schema phase.

The remaining owner decisions include whether Artist can receive work credits; exact CatalogInformationReport target coverage; CollectionEntry uniqueness; catalog retirement/merge semantics; and reusable partial-date scope. SongGenre and multi-Genre OR/AND semantics have since been explicitly approved. These remaining items are recommendations/open questions, not approved schema.

Live reference recheck for this continuation:
- Legacy Rockpedia: TitleSong SHA `5a71952f3ff5b9ac3fee9976bcbbfae989caa08f`; Release SHA `e208eac1a5ab4405e2f31db42671cbe337c3c4df`; Track SHA `3aab505b88734746bf7816f734832a41ef987ffa`; Rating SHA `ac814e597ebab53870dce90ac148b1e6d9797c9c`.
- RockCatalog: Person SHA `a6eec2f8292240442d2ac94b518bc58517fdbd0a`; PersonArtistMembership SHA `f0b64dc7fe8e0a8eadf95f805a0979cbf25a1094`.
- RockLib-V1 Person SHA `3d80ed55a02d3b6a1d93638d660bf6b7676cc49f`.
These confirm the assessment's distinction between prior implementation and the new target model.

Cross-repository impact: no Auth-Gateway identity/OIDC/BFF/session/token contract is changed. Auth-Gateway memory was consulted on `foundation/identity-architecture`; no Auth-Gateway write is required.

Branch/PR/CI closeout at the time of this update:
- Rockpedia branch: `foundation/architecture`.
- PR #4 remains Draft/open against `master`; no merge or deployment.
- Previous exact-SHA workflow passed for `f80c71753b4835921fe783c08947f839bc87afcb` (build and Docker image build only).
- The new relational proposal and subsequent documentation/memory commits have not yet been validated by CI. Recheck the exact final SHA before claiming validation.
- No schema, EF entity, mapping, migration, endpoint, API contract or UI was created.

## Relational model proposal — live GitHub closeout update

The relational model proposal is present on this branch. Current head immediately before this memory update: `b6d4f8268bc7cb594a8bc0c70f1979a416481713`. PR #4 is still Draft/open against `master`.

Workflow #47686197048 was observed for that exact SHA and was **in progress** at closeout; no pass is claimed. The preceding exact SHA `f80c71753b4835921fe783c08947f839bc87afcb` had a successful build + Docker image-build workflow. The relational document is documentation-only and does not change compiled code.

No shared Auth-Gateway contract changed. No Auth-Gateway write, merge, deployment, schema or migration was performed.

## Owner decision: one Artist per Title — 2026-12-06

The owner explicitly confirmed: **a Title belongs to only one Artist**.

This closes the multi-Artist Title ownership question. The relational model must use one required `Title.ArtistId` FK to Artist; do not create an ArtistTitle many-to-many association or multiple owning-Artist links in V1. A collaboration/compilation requiring a single catalog owner must be represented by one Artist identity for that Title under the current rule. This does not prevent People from receiving TitleCredit/SongCredit, nor does it alter Person/Artist identity or LineUp membership.

Updated on `foundation/architecture`:
- `docs/architecture/relational-model-proposal.md`: Artist/Person section and remaining owner decisions.
- `docs/architecture/domain-closure-proposal.md`: domain closure statement.
No Auth-Gateway identity/OIDC/BFF/session/token contract changes; no Auth-Gateway update required. No schema, entity, EF mapping or migration was created.


## Owner decision: independent Song genre tagging — 2026-12-06

The owner explicitly confirmed that canonical Songs may have optional Genre tags, independently of Title genre tags. Both `TitleGenre` and `SongGenre` are owner-approved V1 domain associations to the shared controlled `Genre` catalog. A Title or Song may have zero, one or multiple Genres.

Domain/query rules:
- TitleGenre and SongGenre are independent. Never copy Title tags to Songs or infer Title tags by aggregating Song tags.
- A canonical Song retains one SongGenre classification across all Title, TitleFormat and Release appearances.
- Song queries distinguish direct SongGenre filtering from contextual filtering through TitleFormatSong → Title → TitleGenre. The two meanings must not be merged into one ambiguous filter.
- Artist-level Genre tags and Genre hierarchy/aliases remain open. Multi-Genre query semantics are owner-confirmed: support OR and AND, with OR as the default.
- SongGenre classifies the canonical Song identity, not a distinct recording/performance. Revisit only if a future Recording/version model is approved.

Reference lineage was rechecked: legacy Rockpedia's Genre enum is prior art but too coarse for the controlled catalog; RockCatalog and the RockLib/AI-Gateway references do not supply an applicable Title/Song genre-association model. No reference repository was modified.

Documentation updated on `foundation/architecture`:
- `docs/architecture/genre-classification.md`
- `docs/architecture/catalog-search-and-rankings.md`
- `docs/architecture/relational-model-proposal.md`
- `docs/architecture/domain-model.md`
- `docs/architecture/domain-closure-proposal.md`
- This `PROJECT_MEMORY.md`

This is domain/product approval only. No physical schema, EF entity/mapping, migration, API contract/endpoint, UI, ranking implementation or intelligent-ingestion component was created. No Auth-Gateway identity/OIDC/BFF/session/token contract changes; Auth-Gateway `PROJECT_MEMORY.md` and `foundation/identity-architecture` were consulted, and no Auth-Gateway update is required.

Live closeout before this memory update:
- Rockpedia `foundation/architecture` head: `28b4d40f53b20a3d61d13b72f555159f4f4eec91`.
- PR #4 remains Draft/open against `master`, with its head matching the branch.
- No workflow run was returned for this exact SHA at the time of the check. Earlier workflow #173 (run `47687287711`) passed on the prior SHA `dd181a3a1642100cea4a55315160e20fbdd7b4a4`; that result does not validate the newer documentation commits.
- No merge, deployment, schema or migration occurred.


## Owner decision: Genre multi-select query semantics — 2026-12-06

The owner approved both OR and AND semantics for selecting multiple Genres, with OR as the default.

- OR matches a record with at least one selected Genre; AND requires every selected Genre.
- One selected Genre makes both modes equivalent; no selected Genre applies no Genre predicate.
- The selected mode is explicit query/navigation state and must survive pagination and drill-down.
- The mode applies within each classification dimension. Distinct active dimensions combine with AND (for example, direct SongGenre plus contextual TitleGenre), while each dimension has its own OR/AND selection mode.
- Direct SongGenre and contextual TitleGenre filters remain distinct and must not be merged into one ambiguous Genre filter.

The decision updates docs/architecture/catalog-search-and-rankings.md, docs/architecture/genre-classification.md, docs/architecture/relational-model-proposal.md, docs/architecture/domain-model.md and docs/architecture/domain-closure-proposal.md. This is product/query approval only; no schema, API, UI or implementation is authorized by it.

Reference projects were rechecked live: legacy Rockpedia tree 59385ba709e2c174f0254b5de54997b30b2c2c23 contains the old Genre enum; RockCatalog tree d4fbf8b98e532498581caff42cda0a959439a5cd has search services but no applicable Title/Song Genre classification or OR/AND semantics; RockLib-V1 dc92d1fd03206a682fc482a251f56b7a4822f2df, RockLibNew cccccbec3e6a325b3dd05259f8e934a5450e81a25, and RockLibV2 8bb5cbe761bf97774e813548df4014ba49a3115b contain no relevant Genre classification implementation. Reference repositories were not modified.

No Auth-Gateway contract change is involved. Auth-Gateway PROJECT_MEMORY.md and foundation/identity-architecture were rechecked; no Auth-Gateway update is required.

Branch-local closeout before this memory update:
- Rockpedia branch: foundation/architecture.
- Prior branch head before this work: bc71f3bf48cf53b9cb3fe5e1d1c60118363abc05.
- PR #4 remains Draft/open against master; no merge.
- No workflow run was returned for the prior exact head. The current documentation changes likewise require exact-SHA CI evidence; do not reuse earlier passing workflow results as validation.
- No schema, migration, API, UI, ranking implementation or ingestion component was created.


Final verification for Genre multi-select decision:
- Rockpedia `foundation/architecture` head immediately before this memory closeout: `48d47c64d8020cc851472469b27ebb2b41139f26`.
- PR #4 remains Draft/open against `master`, and its head matched that SHA.
- No GitHub workflow run was returned for that exact SHA. Documentation consistency was checked by re-fetching the changed files; CI remains unverified for this head.
- The domain-closure Genre section title was reconciled to show both Title and Song tagging as confirmed. `docs/architecture/catalog-search-and-rankings.md` status now records OR/AND as approved with OR default.


## Owner clarification — configurable ranking thresholds and Top 10 preview (2026-12-06)

The owner approved a configurable minimum-vote policy for all three Top 10 rankings, based on both:
- Number of registered Rockpedia users.
- Global number of current ratings across canonical Titles and Songs.

Administrators will manage ordered threshold tiers in **Administration → Settings → Rankings**. Each tier has minimum registered users, minimum global current votes and the resulting minimum VoteCount per item; both community thresholds must be met. Exact tier values/defaults remain open. Global votes count current Title and Song Rating records once each, not vote-history events, comments, reports or collection entries. The denominator is the Rockpedia-local registered-user population, not all Auth-Gateway identities.

The same Settings page must preview the Artist, Title and Song Top 10 results using unsaved edits. Preview must reuse the same server-side ranking query logic as public rankings, show AverageScore and exact VoteCount, explain effective thresholds and excluded-item counts, compare saved/current versus proposed results (entries, exits and position changes), and never persist until explicit Save Settings. If fewer than ten items qualify, do not relax the threshold to fill the list. Artist VoteCount remains pooled current Title votes after active filters; Song votes are excluded.

Exact tier values and tie-break policy remain open. Documentation-only update on `foundation/architecture`; no Settings entity, schema, migration, API, ranking implementation or UI created. Auth-Gateway identity/OIDC/BFF/session contracts are unchanged; no Auth-Gateway update is required.


## Documentation closeout — ranking thresholds and preview (2026-12-06)

Live closeout snapshot before this memory entry: Rockpedia `foundation/architecture` at `dd98798f84d138cad6753d9b927c2743b12a2348`; PR #4 remains Draft/open against `master`, with its head matching the branch. No pull-request workflow run was returned for that exact SHA, so CI is unverified. The five ranking/workflow/memory documents were re-fetched after updates and contain the new requirements. Reference repositories were rechecked as part of the task; none was modified. Auth-Gateway `foundation/identity-architecture` and its `PROJECT_MEMORY.md` were consulted; no shared identity/OIDC/BFF/session contract is affected, so no Auth-Gateway write is required.

This work is documentation/product definition only. No application code, Settings entity, database schema/migration, API, ranking query implementation, UI or deployment was created. PR #4 was not merged or retargeted.


## Owner clarification — deterministic Top 10 tie-break order (2026-12-06)

The owner approved a common deterministic tie-break sequence for Artist, Title and Song rankings:
1. Full unrounded arithmetic AverageScore descending.
2. VoteCount descending for exact average ties (evidence/confidence preference only; does not modify the average).
3. Canonical display name ascending, case-insensitive.
4. Stable unique identifier ascending as final deterministic tie-break.

Use exactly the same ordering for public rankings and the unsaved Rankings Settings preview, including comparisons and pagination. PostgreSQL collation/comparison mechanics remain to be selected and verified during query design. The configurable threshold policy and preview are already owner-approved; exact initial tier values remain open. Documentation-only change on `foundation/architecture`; no implementation/schema/API/UI created.


## Documentation closeout — approved ranking tie-break (2026-12-06)

Latest verified pre-closeout snapshot: Rockpedia `foundation/architecture` HEAD `694b21ca83dfa32cb74f25bb9696f0734db1d4f5`; PR #4 is open, Draft=true, base `master`, head `foundation/architecture` (matching the branch). Exact-SHA pull-request workflow runs returned: 1. CI therefore remains unverified for this SHA. The five ranking/workflow/memory documents were re-fetched after their updates and include the approved tie-break order. Auth-Gateway `foundation/identity-architecture` and its project memory were consulted; no shared identity/OIDC/BFF/session contract changes, so no Auth-Gateway update is required.

The owner-approved ranking order is unrounded AverageScore DESC, VoteCount DESC, case-insensitive canonical display name ASC, then stable unique ID ASC. The earlier owner-approved configurable threshold policy and unsaved Top 10 preview remain as recorded; initial threshold tier values have since been approved. Documentation only: no application code, schema, migration, endpoint, ranking implementation or UI was created. No merge, PR retargeting or deployment occurred.


## Owner approval — explanatory guidance for Rankings Settings (2026-12-06)

The owner approved permanent explanatory guidance on **Administration → Settings → Rankings**. The page must explain:
- The purpose of minimum participation thresholds and the two independent global indicators: Rockpedia-local registered users and global current ratings across canonical Titles and Songs.
- What counts as a current vote (one current Rating record; edits do not add votes) and what is excluded (rating-history events, comments, reports and collection entries).
- The three values in each ordered tier: minimum registered users, minimum global current votes, and minimum contributing VoteCount per item.
- Both community thresholds must be met; the highest qualifying tier applies. The page should guide Administrators to configure progressively increasing tiers.
- Item-specific VoteCount semantics: Title's own current ratings; Song's own current ratings; Artist's pooled current Title-rating records across eligible Titles, excluding Song votes and applying active filters before calculating both average and count.
- Arithmetic-average ranking, exclusion below the active per-item threshold, and the rule that fewer than ten results are shown rather than lowering the threshold.
- Preview semantics: same server-side ranking rules as public results; effective tier/threshold, AverageScore, VoteCount, insufficient-vote exclusions, saved-versus-proposed additions/removals/position changes; read-only until explicit Save Settings.

The approved explanatory copy and administrator workflow were added to:
- `docs/architecture/catalog-search-and-rankings.md`
- `docs/architecture/product-workflows.md`

This approval concerns the page guidance and workflow explanation only. The initial numerical tier values were subsequently approved by the owner; see the owner decision recorded below. The existing tie-break sequence remains owner-approved. Documentation only: no Settings entity, schema, migration, endpoint, ranking implementation, UI or deployment was created. Auth-Gateway identity/OIDC/BFF/session contracts are unaffected; no Auth-Gateway update is required.

Reference repositories were rechecked at live refs during this continuation (RockLib-V1 `dc92d1fd03206a682fc482a251f56b7a4822f2df`, RockLibNew `ccccbec3e6a325b3dd05259f8e934a5450e81a25`, RockLibV2 `8bb5cbe761bf97774e813548df4014ba49a3115b`, legacy Rockpedia `59385ba709e2c174f0254b5de54997b30b2c2c23`, RockCatalog `d4fbf8b98e532498581caff42cda0a959439a5cd`, AI-Gateway `b501f75a924e857982564e590e13c7a4aad9a9cb`). No reference repository was modified. Auth-Gateway `PROJECT_MEMORY.md` and `foundation/identity-architecture` were also consulted; no shared contract impact was found.



## Owner approval — initial ranking threshold tier values (2026-12-06)

The owner approved the previously proposed initial tier defaults for all three Top 10 rankings:

| Tier | Minimum registered Rockpedia users | Minimum global current Title + Song votes | Minimum contributing votes per ranked item |
|---|---:|---:|---:|
| 1 — Initial | 0 | 0 | 1 |
| 2 | 50 | 100 | 2 |
| 3 | 200 | 500 | 3 |
| 4 | 500 | 1,500 | 5 |
| 5 | 1,000 | 5,000 | 10 |

Both community thresholds must be met; the highest qualifying tier applies. The per-item minimum is evaluated against the exact votes contributing to each ranking average: own current Title votes for a Title, own current Song votes for a Song, and pooled current Title votes across eligible Titles for an Artist after active filters. Artist ranking excludes Song votes. If fewer than ten items qualify, show fewer than ten rather than relaxing the threshold.

These are initial configurable defaults, not fixed limits. Administrators may edit the tiers in **Administration → Settings → Rankings**. The explanatory page guidance and unsaved Top 10 preview were separately approved. The preview must use the same server-side logic as public rankings and remains read-only until explicit Save Settings.

Documentation updated on `foundation/architecture`:
- `docs/architecture/catalog-search-and-rankings.md` — approved values and worked tier-selection example.
- `docs/architecture/product-workflows.md` — approved defaults reflected in the Administrator workflow.
- `docs/architecture/domain-closure-proposal.md` — formal owner decision.
- This `PROJECT_MEMORY.md` — project handoff.

This closes the initial threshold-default decision, but does not authorize implementation. No Settings entity, schema, migration, endpoint, ranking implementation, UI or deployment was created. Auth-Gateway identity/OIDC/BFF/session contracts are unaffected; Auth-Gateway memory and architecture branch were consulted, and no Auth-Gateway update is required.

Reference repositories were rechecked live during this continuation: RockLib-V1 `dc92d1fd03206a682fc482a251f56b7a4822f2df`; RockLibNew `ccccbec3e6a325b3dd05259f8e934a5450e81a25`; RockLibV2 `8bb5cbe761bf97774e813548df4014ba49a3115b`; legacy Rockpedia `59385ba709e2c174f0254b5de54997b30b2c2c23`; RockCatalog `d4fbf8b98e532498581caff42cda0a959439a5cd`; AI-Gateway `b501f75a924e857982564e590e13c7a4aad9a9cb`. No reference repository was modified.



## Owner approval — Line-up and membership temporal semantics (2026-12-06)

The owner approved the temporal model documented in `docs/architecture/artist-membership-and-credits.md` and formalized in `docs/architecture/domain-closure-proposal.md` (PC-04):
- `LineUp.StartDate/EndDate` describe the known period of one historical formation occurrence.
- `LineUpMember.StartDate/EndDate` independently describe the known period of one Person's membership in that occurrence. A member may join after formation start or leave before formation end.
- Each endpoint is independently optional. Missing values mean unknown, not current/open-ended, and must not be inferred from LineUp dates.
- Official roster changes create a new LineUp occurrence. A later return, even with the same roster, is a new occurrence. A Person occurs at most once per LineUp occurrence.
- Preserve partial date precision (year, year/month, full date); never invent missing components. Ambiguous chronology is flagged for review.

This is a product/domain decision only. It does not authorize EF entities/mappings, schema, migrations, API or UI. Title–Line-up attribution, initial Role vocabulary/applicability, detailed Person biography and Source/Evidence policy remain open. No shared Auth-Gateway identity/OIDC/BFF/session contract is affected, so no Auth-Gateway change is required.


## Owner decision — optional single Line-up per Title and curated studio catalog (2026-12-06)

The owner rejected the proposed many-to-many `TitleLineUp` plus per-Song `TitleLineUpSong` model as unnecessary complexity. The approved domain rule is:
- A Title may belong to zero or one Line-up; a Line-up may have zero or many Titles.
- If a Title has a Line-up, it must be a Line-up of the Title's primary Artist.
- All canonical Songs belonging to that Title contribute to the Line-up Songbook; there is no per-Song Line-up attribution.
- A Title without a Line-up is valid and remains part of the Artist Songbook.
- Selecting a Line-up as a creation template is not itself a persisted historical association; an Administrator confirms the optional association.
- This relationship does not create Person TitleCredits or SongCredits.

The owner also clarified that the intended catalog is a curated studio-work catalog to complete an Artist's studio Songbook meaningfully, not an exhaustive inventory of every commercial title/edition. Album, Single, EP and supported studio TitleTypes remain in scope, but inclusion is selective. Exact compilation/Greatest Hits criteria remain open; do not add them solely for exhaustive release coverage, but consider them if they contribute relevant studio-song coverage otherwise missing.

This supersedes the earlier proposed many-to-many/per-Song Title–Line-up design. Domain semantics only: no persistence schema, EF mapping, migration, endpoint, API or UI was authorized. No shared Auth-Gateway identity/OIDC/BFF/session contract is affected; no Auth-Gateway update is required.

## Owner approval — contextual Role vocabulary (2026-12-06)

The owner approved one reusable Role definition catalog with explicit applicability by context. Initial values:

- LineUpMemberRole: Vocals, Guitar, Bass, Drums, Keyboards, Percussion.
- TitleCredit: Producer, Co-producer, Arranger, Recording Engineer, Mixing Engineer, Mastering Engineer, Vocals, Guitar, Bass, Drums, Keyboards.
- SongCredit: Vocals, Backing Vocals, Guitar, Bass, Drums, Keyboards, Percussion, Composer, Lyricist, Arranger.

This is a starter vocabulary, not an exhaustive/closed list. Roles may be reused across contexts only where explicitly allowed; invalid combinations must be rejected (e.g. Producer is not valid for LineUpMemberRole). Roles remain contextual to membership/credit, never permanent Person attributes. Do not create separate Role catalogs per context or a generic rules engine. The exact Role-to-context persistence representation remains a later schema/application design detail.

Reference comparison: RockCatalog PersonRole (master, blob 6c2effd023026aede4809b846fa11dd7076e7809) attaches RoleKey/DisplayName/Instrument/Notes globally to Person. Rockpedia deliberately does not copy that scope; its Roles are contextual. RockCatalog membership (master, blob f0b64dc7fe8e0a8eadf95f805a0979cbf25a1094) remains atemporal and does not change the already approved Rockpedia LineUp/LineUpMember temporal model.

This is a domain decision only. No EF entities/mappings, schema, seed data, migration, endpoint, API or UI was authorized. No shared Auth-Gateway identity/OIDC/BFF/session contract is affected; no Auth-Gateway update is required.

## Owner approval — Person Songbook eligibility (2026-12-06)

The owner confirmed the Person Songbook rule:
- Person Songbook includes a canonical Song only when that Person has an explicit `SongCredit` for the Song.
- `TitleCredit` alone does not imply participation in every Song on that Title.
- Person Discography remains broader: a Title appears when the Person has either a `TitleCredit` or at least one `SongCredit`.

This distinguishes general participation in a Title from documented song-specific participation. It closes the domain/query semantics only; no schema, EF mappings, migrations, endpoint, query implementation or UI was authorized. No shared Auth-Gateway identity/OIDC/BFF/session contract is affected; no Auth-Gateway update is required.

Reference comparison revalidated: RockCatalog's `PersonRole` (`master`, blob `6c2effd023026aede4809b846fa11dd7076e7809`) is a global Person attribute and does not implement Rockpedia's Title/Song credit semantics. Its membership entity (`master`, blob `f0b64dc7fe8e0a8eadf95f805a0979cbf25a1094`) is also simpler and atemporal. Legacy Rockpedia has no TitleCredit/SongCredit model at the inspected master ref; no implementation was copied from it.


## Owner decision — optional manual references and future Agent provenance (2026-12-06)

The owner clarified how bibliographic references and Evidence should be populated:
- Manual catalog CRUD must not require Sources or Evidence. Administrators may create or edit facts first and add references later.
- References remain optional on Artist, Person, Title and Song records; when present, they are displayed in a dedicated References tab/list.
- Future intelligent catalog ingestion should research and populate Source and claim-specific Evidence records alongside the proposed factual data.
- Agent-produced data and references remain a reviewable proposal. Explicit Administrator approval is required before canonical records or their references are promoted; the Agent must not write canonical records directly.
- The intelligent-ingestion phase remains deferred until the domain, database, UI and conventional CRUD application are complete and operational. This decision does not authorize Agent infrastructure or ingestion implementation now.
- Keep Source (reusable bibliographic resource) distinct from Evidence (specific claim/observation and its relation to a typed catalog assertion). Entity-level References lists do not replace assertion-specific Evidence.

## Owner decision — tabbed catalog detail pages and linked relationships (2026-12-06)

The owner defined the following detail-page information architecture:
- Artist: Info; Line-up; People / Roles; Titles (filter/sort); Songbook (filter/sort); References.
- Person: Info; Artists; Titles (Person Discography); Songbook; References.
- Title: Info; Songs; optional Line-up; Credits; Releases / Formats; References.
- Song: Info; Titles where it appears; Credits; References.
- Info is the primary CRUD form. Shared catalog CRUD remains Administrator-only; other users browse/read.
- Artist/Person/Title canonical names shown as foreign-key relationships or related records on other pages must link to their own detail pages. Apply consistently across lists, tables, credits, memberships, search results and drill-downs; canonical Song links should follow the same navigation principle.
- Titles and Songbooks on Artist/Person pages support filtering and sorting, with server-side pagination/querying rather than full-catalog browser loading.
- Optional relationship tabs may be hidden when inapplicable or shown with a consistent empty state; exact visual treatment remains a UI design detail.

Documentation-only decision recorded in:
- docs/architecture/source-evidence-model.md
- docs/architecture/product-workflows.md
- This PROJECT_MEMORY.md

No EF entities, mappings, schema, migrations, API contracts/endpoints, UI components or intelligent-ingestion infrastructure were created. This does not affect Auth-Gateway identity/OIDC/BFF/session contracts; Auth-Gateway memory was consulted and no update is required.

## Owner decision — role-based visibility of entity detail tabs (2026-12-06)

The owner clarified tab visibility for Artist, Person, Title and Song detail pages:
- Ordinary users see a relationship/content tab only when it contains information to browse. Empty tabs are hidden from ordinary users; the primary Info tab remains visible.
- Administrators always see every tab defined for the entity, including empty/optional relationships, because each tab is an entry point to permitted catalog CRUD. Empty administrative tabs provide the relevant create action or empty-state guidance.
- Applies consistently to Line-ups, People / Roles, Titles, Songbooks, Artists, Songs, Credits, Releases / Formats and References, as applicable to each entity.
- Hiding an empty tab for ordinary users is presentation-only and does not alter authorization or data semantics.

Documented in `docs/architecture/product-workflows.md` on `foundation/architecture`. This is a product/UI behavior decision only; no UI implementation, route, API contract, schema or persistence change was authorized. It does not affect Auth-Gateway identity/OIDC/BFF/session contracts; Auth-Gateway memory was consulted and no update is required.


## Owner decision — expandable entity list previews and full detail navigation (2026-12-06)

For the Artist, Person, Title and Song list views, the owner approved combining inline row expansion with dedicated entity detail pages:
- An explicit expand/details control reveals a compact, read-only preview of relevant primary Info fields without leaving the list.
- Selecting the row or canonical entity name opens the dedicated full detail page inside the shared application layout, with the entity's own tabs and role-appropriate actions.
- Expansion and row navigation must be distinct actions; the expand control must not trigger navigation.
- The expanded preview is not an editing surface and does not replace the complete Info tab. Administrator catalog CRUD remains on the full detail page; ordinary users see the same preview without admin actions.
- Search, filters, sorting and pagination remain in the list while a row is expanded. Expansion is presentation-only.
- Use a MudBlazor table/data-grid expansion pattern where suitable; confirm exact component API and responsive behavior during UI implementation. A modal is not the primary entity-detail surface.

Documented in `docs/architecture/product-workflows.md` on `foundation/architecture`. Product/UI behavior only: no component, route, API, schema, persistence or CRUD implementation was authorized. Auth-Gateway identity/OIDC/BFF/session contracts are unaffected; its memory was consulted and no update is required. Reference review: RockLibNew and RockLibV2 layouts/navigation are basic scaffolds rather than reusable patterns; RockCatalog has a separate list/detail example but does not establish this interaction. The owner-approved Rockpedia interaction takes precedence.


## Owner decision — global expandable-list interaction standard (2026-12-06)

The owner extended the previously approved Artist/Person/Title/Song list behavior into a default interaction standard for **all record lists throughout the Rockpedia application**, including top-level catalog lists, related-record lists inside detail tabs, administrative lists and other user-facing record-list views wherever row expansion is meaningful:
- At most one row may be expanded at a time within each list instance; expanding another collapses the prior row.
- An explicit expand/details control displays a compact, context-appropriate, read-only summary of the record's primary information. The fields vary by list/record type, while the interaction remains consistent.
- Selecting the record row or canonical name opens its dedicated detail page when one exists. Lists of records without a dedicated detail page follow their explicitly defined row action instead.
- Expansion is a separate action and must not trigger row navigation or other row actions.
- The preview is not an editing surface and does not grant extra permissions. Role-appropriate CRUD remains in the full page or authorized workflow.
- Expansion is presentation-only and preserves search, filters, sorting, pagination and other list state wherever supported.
- Expanded content stays compact, does not load the full related catalog, and must work on narrow screens.
- Use a suitable MudBlazor table/data-grid expansion pattern. Any technically or semantically inapplicable list requires a consistent, documented exception. A modal is not the primary detail surface.

The previous entity-specific section in `docs/architecture/product-workflows.md` has been generalized into `### Global list interaction standard`. This is a product/UI behavior decision only. No component, route, API, schema, persistence or CRUD implementation was authorized. Auth-Gateway identity/OIDC/BFF/session contracts are unaffected; both repository memories were consulted and no Auth-Gateway update is required. Reference-project review was refreshed: RockLibNew and RockLibV2 contain layout/navigation and list examples/scaffolds, RockCatalog contains list/detail patterns for its own domain, legacy Rockpedia contains older catalog lists, and AI-Gateway remains an infrastructure reference; none overrides the current owner-approved global interaction standard.


## Owner decision — optional Tag Box controls for multi-select filters (2026-12-06)

The owner approved using a Tag Box / multi-select control for selected filter fields where choosing multiple values is meaningful and supported by that field's domain/query semantics. This is an optional filter presentation pattern, not a requirement for every field and not a change to field cardinality or relationships.
- Selected values appear as removable tags/chips.
- The user can search available options, select multiple values without the popup closing after each selection, and clear all selections.
- The control's options and multiplicity must reflect the actual field/query contract; do not make a single-valued attribute appear multi-valued.
- Filtering remains server-side. Preserve selections, filter mode, sorting and pagination context through navigation and drill-down.
- Multiple-selection combination semantics are defined per field according to its meaning. Existing Genre semantics remain: OR default, AND as an explicit alternative. Do not generalize Genre's OR/AND behavior to every other field without a separate decision.
- Prefer a suitable MudBlazor multi-selection/tag presentation and verify exact component/responsive behavior during UI implementation; no custom JavaScript is implied.

Recorded in `docs/architecture/product-workflows.md` on `foundation/architecture`. The existing `docs/architecture/catalog-search-and-rankings.md` already defines Genre multi-select OR/AND semantics. This is a UI/filter behavior decision only: no implementation, API contract, schema, persistence or authorization change was authorized. Auth-Gateway identity/OIDC/BFF/session contracts are unaffected; no Auth-Gateway memory update is required. Reference review: RockLibV2 and RockCatalog list examples do not establish this specific multi-select interaction; the owner-approved Rockpedia standard takes precedence.

## Owner decision — global search experience (2026-12-06)

The owner approved the global search experience documented in `docs/architecture/product-workflows.md`:

- A compact global search field is available in the application top bar across application pages.
- Home has a top-level `Search` tab alongside `Home`, `Artist`, `Person`, `Title` and `Song`; these main tabs are above the tabs inside entity detail pages.
- Submitting a query from the top bar navigates to the Home-level Search tab and shows its results; this is not a modal or separate standalone page.
- Search covers canonical names for Artist, Person, Title and Song. Artist and Person searches also match their approved aliases and resolve to the existing canonical identity. Alias support is not implied for Title or Song.
- Results are grouped by Artist, Person, Title and Song, identify each entity type, show a count for each group, and support filtering by entity type.
- Results follow the global expandable-list standard: explicit compact read-only preview expansion is separate from selecting the canonical record/name to open its dedicated detail page.
- Use server-side search and pagination. Preserve the query while navigating between results and returning to Search.

This is a product/navigation decision only. It does not authorize a specific search algorithm, database/index design, alias persistence model, API contract, route/component implementation or UI implementation. Existing role-based authorization remains unchanged; search does not grant catalog-edit permissions to ordinary users.

The decision is documented on `foundation/architecture` in `docs/architecture/product-workflows.md`. Auth-Gateway identity/OIDC/BFF/session contracts are unaffected; its current `PROJECT_MEMORY.md` was consulted and no Auth-Gateway update is required. Reference-project context was checked against the existing assessment: RockLibNew/RockLibV2 navigation examples are scaffolds rather than a governing global-search pattern; the current owner-approved Rockpedia workflow takes precedence. No reference repository was modified.


## Owner decision — anonymous access and Auth-Gateway BFF from project start (2026-12-06)

- Visitor is anonymous: no local account/profile/role is created for public browsing. Visitor access is read-only.
- Authenticated ordinary users and Administrators use Auth-Gateway identity through a Rockpedia-owned confidential BFF selected as the initial browser integration; no temporary public Blazor WASM OIDC client or parallel local password system.
- Blazor WebAssembly receives no OAuth tokens. The BFF retains server-side token custody and establishes the Rockpedia browser session. Rockpedia maps validated `(iss, sub)` to its local ApplicationUser and owns local roles, permissions and user data.
- The common MudBlazor application shell is shared. Admin sees applicable catalog CRUD/admin actions; User sees only ordinary-user actions (ratings, comments, personal collection and catalog-information reports); anonymous Visitor sees no write actions.
- The MudBlazor template's upper-right user-administration icon is the admin-only entry point to user administration; it is distinct from Sign in/Register.
- Rockpedia provides Sign in and Register entry actions through the BFF/Auth-Gateway hosted flow. Public self-registration vs invitation/approval remains open and must be configured per Rockpedia OIDC client; a Register entry point does not itself approve public registration.
- Auth-Gateway's BFF public package/API and some protocol/session details remain Proposed. BFF architecture is selected for Rockpedia, but package/API integration, real-browser Blazor, cookies/CSRF, client registration and end-to-end validation remain implementation gates.

Documented on `foundation/architecture` in `docs/architecture/auth-gateway-integration-contract.md`, `docs/architecture/local-user-lifecycle.md` and `docs/architecture/product-workflows.md`. No code, schema, migration, package installation, OIDC client registration, endpoint or UI implementation was authorized. Auth-Gateway project memory was updated with the consumer-side selection; its package/API proposals remain unchanged.


## Owner-approved Auth-Gateway / BFF integration decision — 2026-12-06

The owner selected the Rockpedia-owned server-side BFF as the required browser authentication architecture from the beginning. This is an accepted Rockpedia integration-pattern decision, not merely a recommendation. Blazor WebAssembly must not hold access/refresh/ID tokens or act as a public OIDC client. The Rockpedia server/API host is the initial preferred BFF location; final topology and composition remain to be validated.

- Auth-Gateway remains central identity/authentication authority and OIDC issuer.
- Rockpedia owns its local user profile, roles, permissions, business authorization and consumer BFF session.
- Local identity resolution uses the validated exact `(iss, sub)` pair; email is not an identity key and does not trigger automatic linking.
- Auth-Gateway-hosted login is the intended credential/provider experience. Rockpedia may expose sign-in/registration entry points through its BFF, but does not implement local-password authentication.
- Anonymous Visitor is not a persisted local user or role. Anonymous browsing is allowed; ratings, comments, personal collections and catalog-correction reports require an authenticated registered user.
- The MudBlazor upper-right user-administration icon is the entry point for an Administrator-only Rockpedia local user-administration area. It does not administer Auth-Gateway accounts or credentials.
- Same shell for anonymous, registered and administrator users; available navigation/actions are permission-dependent. Catalog CRUD is Administrator-only; ordinary users receive only their permitted community/personal actions.

Recorded in:
- `docs/architecture/product-workflows.md`
- `docs/architecture/auth-gateway-integration-contract.md`

Documentation commits on `foundation/architecture`:
- Product workflows: `63c55847430d0873074bf488e9900367cb5eaa75`
- Auth-Gateway integration contract: `5748bdef3868fbd0eb730f57ac1e9479d326fb08`

The Rockpedia branch head after these documentation commits is `5748bdef3868fbd0eb730f57ac1e9479d326fb08`; PR #4 remains Draft/open against `master`. No workflow run was found for the pre-update head; check CI for the new head separately. No application code, schema, migrations, endpoints, package installation, Auth-Gateway client registration or production rollout was authorized.

Remaining integration gates: validate the proposed `AuthGateway.Bff` public API in a compiled consumer sample; real-browser Blazor and antiforgery/cookie tests; exact OIDC client configuration/scopes/audience; durable BFF session/ticket storage and Data Protection; cookie/CSRF/topology; logout/revocation alignment. Auth-Gateway's public-registration policy for Rockpedia remains open; BFF approval does not decide self-registration or local provisioning defaults.


## Owner decision — three Rockpedia access roles and first Administrator bootstrap (2026-12-06)

The owner confirmed three effective Rockpedia access roles:

- `Admin`: authenticated local profile with administrator permissions.
- `User`: authenticated local profile with ordinary-user permissions.
- `Visitor`: anonymous, read-only access. Visitors have no persisted local profile or role assignment.

The first Rockpedia Administrator is identified only by the configured `Bootstrap:AdminEmail` value in application configuration. During initial provisioning, if no local Administrator exists and the validated Auth-Gateway identity carries that configured email, Rockpedia assigns `Admin`; other newly provisioned authenticated profiles receive `User`. Authentication and identity mapping still use the validated exact `(iss, sub)` pair. The email is a bootstrap selector, not an identity key; it must not be used to link or merge existing local accounts. After the first Administrator is established, ordinary sign-ins do not promote users by email. Visitor is never provisioned.

This is a Rockpedia-local authorization/bootstrap rule. It does not change Auth-Gateway's generic identity, OIDC, client-access, registration or BFF contracts, so no Auth-Gateway documentation or memory update is required. No application code, schema, migration, endpoint, package installation, OIDC client registration or UI implementation was authorized.

Documented on `foundation/architecture`:
- `docs/architecture/local-user-lifecycle.md` — commit `dd0e7efa486e40c24e0923ff28b7db27f6af1978`
- `docs/architecture/product-workflows.md` — commit `cb75a42cdb66b17fe65c4edec6776ca56c737a72`

At the time of this decision, Rockpedia PR #4 remained Draft/open against `master`. The latest pre-change CI run checked was successful for commit `8a0ab5f374e88b80d7b6aed329e76fa3dfa8d600`; the new documentation commits require exact-head CI revalidation. No merge or deployment was performed.


## Owner decision register synchronization — 2026-12-08

Updated on `foundation/architecture` after consulting this repository's memory, current architecture documents, the open Draft PR #4 and the Auth-Gateway `PROJECT_MEMORY.md` on `foundation/identity-architecture`.

- The working Document of Truth is `docs/architecture/domain-closure-proposal.md`; its new **Owner decision register — consolidated decisions from 2026-12-08** records the approved decisions and explicitly prioritized pending items. `README.md` now points to it and clarifies Admin-only shared catalog CRUD.
- Recorded approved Person activity periods (multiple, independent of biographical dates), multiple Person DefaultRoles as non-factual templates, shared contextual Role catalog and aliases, Role deactivation/reactivation, Membership and MembershipRole temporal semantics, multiple Memberships, Line-up lifecycle and disambiguation, progressive/incomplete catalog relationships, Track/RecordingVersion interval rules, multi-Title Releases, independent Artist/Title/Recording/Track relationships, and Person/Artist membership-versus-contribution views.
- Recorded authorization: Visitor is anonymous/read-only; authenticated accounts default to User; Admin is explicitly assigned locally through the existing bootstrap integration. No custom roles. User has no shared-catalog CRUD; only previously approved community/personal capabilities remain writable.
- Preserved earlier community decisions: ratings, personal collections/private observations, public comments, CommentReports and CatalogInformationReports are separate. Comment moderation is not editorial approval; reports do not directly edit catalog data.
- Recorded universal change audit and separate access logging, including last-change display, actor identity for agents/processes, compound-operation correlation, rollback/failure distinctions, immutable application history, Admin query/export, IP/User-Agent/Referer/HTTP status and Auth-Gateway flow events, plus access statistics and configurable retention.
- **Important reconciliation blocker:** this discussion approves Recording/RecordingVersion and ReleaseMedium relationships that conflict with older V1 domain text which deferred Recording and used TitleFormat. The new register marks this as P0 and explicitly prohibits implementation based on the stale statements until all affected docs are reconciled. The Release/Title cardinality also conflicts with earlier one-Title-per-Release recommendations.
- No Auth-Gateway public identity/OIDC/BFF/session contract changed. The Auth-Gateway memory was consulted; Rockpedia's local authorization policy remains Rockpedia-owned. No update to Auth-Gateway is required by this domain-only change.
- Changes are documentation-only on `foundation/architecture`. PR #4 remains Draft/open against `master`; no merge or retarget was performed. No schema, migration, endpoint, contract, UI, agent runtime or production deployment was created.
- CI evidence has not been re-run for the resulting documentation commit; prior build-only evidence must not be attributed to this new SHA.

## Owner approval — recording-aware catalog semantics (2026-12-08)

The owner approved the semantic distinction:
- `Song` = canonical musical composition.
- `Recording` = one specific captured performance of a Song; materially different performances are separate Recordings.
- `RecordingVersion` = a variant of the same Recording (mix, edit, remaster, etc.), not a new performance.

This approval was consolidated with the previously approved Release/Track decisions:
- `TitleSong` links Title and Song and stores a required default/initial position, independently of Release.
- `Release` may contain multiple Titles, including Titles by different Artists, and has no required direct Artist.
- `ReleaseFormat` is the reusable format catalog; `ReleaseMedium` is a concrete ordered medium in a Release with an optional identifier.
- The only Release tracklist is `ReleaseMedium → Track`.
- Track references its ReleaseMedium, source Title and RecordingVersion; it also has explicit Artist association(s).
- Track.Title must also be associated with the Release containing the ReleaseMedium.
- Recording.Artist and Track.Artist are independent; neither is inferred from the other.
- Song composition credits remain on Song and are not copied to Recording or Track, including medleys.

Documentation-only reconciliation was applied to the domain decision register and affected design documents. Exact FK/unique/check constraints, default RecordingVersion persistence and required-versus-optional structural relationships remain P1. No schema, migration, API, UI, agent runtime or Auth-Gateway contract was changed. The old no-Recording V1 wording and TitleFormat/TitleFormatSong tracklist proposal are historical and superseded.

## Owner decision — Person DefaultRoles clarification (2026-12-08)

The P0 Role wording conflict is resolved. Factual Roles remain contextual to MembershipRole and work-credit associations; they are not permanent factual Person attributes. Separately, a Person may have multiple DefaultRoles used only as form templates/suggestions. They prefill candidate values and require user confirmation/change/removal; they are not evidence, do not create relationships automatically and do not dynamically inherit. Exact association/persistence shape remains P1. This preserves the shared Role catalog and its contextual applicability rules.

## Owner decision — catalog lifecycle and community separation (2026-12-08)

P0 conflict #5 is closed at domain-semantics level. Shared catalog records use Admin-managed Draft, Published and Archived states; shared catalog CRUD/publication is Admin-only. User CatalogInformationReports do not edit records or create editorial approval workflows. Comments, ratings, collections/observations and reports are not catalog records. Comment moderation (hide/remove/restore) is distinct from editorial publication and does not modify canonical catalog data. Report review is also separate. Exact catalog transitions, Draft/Archived visibility, Published edit/revision and restore behavior remain P2; exact moderation/report transition details remain open. No User catalog editing/approval workflow is authorized.


## Owner approval — exactly one default RecordingVersion (2026-12-08)

The owner approved the invariant that every `Recording` has exactly one `RecordingVersion` designated as its default. Additional non-default versions are allowed. Every `Track` references a specific RecordingVersion; when no distinct variant is identified, it references the default version belonging to that Recording. A Recording with zero or multiple defaults is invalid. The relational representation, uniqueness/FK enforcement and transactional behavior remain P1 design work. This semantic approval does not authorize schema, migrations, API, UI or runtime implementation.


## Owner approval — exactly one ReleaseFormat per ReleaseMedium (2026-12-08)

The owner approved that every `ReleaseMedium` references exactly one required `ReleaseFormat`. A Release may contain multiple ReleaseMedium records, including media with different formats. ReleaseFormat remains a reusable/administered catalog. Zero or multiple formats for a ReleaseMedium are invalid. Exact FK/constraint and persistence behavior remain P1 schema-design work; no schema, migration, API, UI or runtime implementation is authorized.


## Owner approval — Track position scoped to ReleaseMedium (2026-12-08)

The owner approved that every `Track` has a required position within its owning `ReleaseMedium`. The position is unique within that medium only; positions may repeat across different media, including media in the same Release. Each ReleaseMedium has its own ordered track sequence. This closes the semantic scope/uniqueness decision. The exact position type/representation and whether gaps are allowed remain P1 schema/design details. No schema, migration, API, UI or runtime implementation is authorized.

This documentation-only decision was recorded on `foundation/architecture`. The Auth-Gateway identity/BFF contract is unaffected; its latest `PROJECT_MEMORY.md` was consulted. PR #4 remains Draft/open against `master`; no merge, retarget or implementation was performed.


## P0 documentation reconciliation — recording-aware model (2026-12-11)

Documentation-only reconciliation on `foundation/architecture`, closing the P0 documentary contradiction recorded on 2026-12-08 between the approved Recording/RecordingVersion/ReleaseMedium model and the older V1 domain text (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). No schema, migration, endpoint, contract, UI, agent runtime or Auth-Gateway contract was changed. No merge was performed; PR #4 remains Draft/open against `master`.

Documents reconciled (old V1 passages marked historical/superseded, content retained, not deleted):

- `docs/architecture/domain-closure-proposal.md` — §§3, 4, 6 (DC-06), 12, 13 and 14 marked superseded; section C now records the destination of `TitleFormat`/`TitleFormatSong` (replaced by `ReleaseFormat`/`ReleaseMedium`/`TitleSong`; the two models must not coexist as duplicate abstractions); the register records four open scope questions (below) and confirms P0 items 1–5 remain closed at the semantic level with the implementation gate still conditioned on documentary reconciliation (gate **not** released).
- `docs/architecture/relational-model-proposal.md` — §1 principles 5 and 8, §2.1, §3.3, §3.5, §6.3, §8.2, §9, §10 item 3 and §11 lineage marked superseded, pointing to the new model; exact relational keys/FKs/constraints for the new model remain P1.
- `docs/architecture/domain-model.md` — §§2–3 rewritten to the current model (Song → Recording → RecordingVersion; Title → TitleSong → Song; Release → ReleaseMedium → Track, with the old diagram retained as labelled history); §§4, 9–11, 13, 15 and 16 annotated where they conflict with the current model.
- `docs/architecture/title-format-song-model.md` — marked superseded in full (header banner plus a note in each section), pointing to `ReleaseFormat`/`ReleaseMedium`/`TitleSong` and to the decision register.
- `docs/architecture/title-release-song-recording.md` — §11 and TR-02 (in §9 and in the §11 register) marked superseded; §12 likewise annotated.
- `docs/architecture/artist-membership-and-credits.md` — §4 ("studio-only V1") and §5 ("no independent Recording entity in V1") marked superseded; Person Discography path updated to TitleSong.
- `docs/architecture/genre-classification.md` — the "studio-only model has no Recording entity" statement marked superseded (Song and Recording are now separate identities; SongGenre still classifies the canonical Song); Song Title-context filter path updated to TitleSong → Title → TitleGenre.
- `docs/architecture/discography-and-songbook.md` — Person Discography, Artist Songbook and Line-up Songbook paths updated from TitleFormatSong to TitleSong; the `(Title, Song)` one-Format-per-Title rule is no longer asserted there (see open question (b)).

Four scope questions remain OPEN (recorded in the owner decision register in `docs/architecture/domain-closure-proposal.md`; no decision was invented for any of them):

(a) Does V1 remain studio-only, or do live recordings and alternate performances become catalogable?
(b) Does the `(Title, Song)` format-pertinence/uniqueness rule survive in the ReleaseMedium model, and how is it expressed?
(c) TitleSong default/initial position vs. the earlier "no default sequence" direction — which governs?
(d) Does a Title continue to have exactly one Artist?

The README needed no change: its "Current catalog domain authority" section already points to the domain decision register and states that older conflicting sections are historical proposals, not implementation instructions.

Reconciliation commits on `foundation/architecture` (documentation only):
- `f6379ef65f8855822f06a61f24ad1b748a9d0bfb` — domain-closure-proposal reconciliation.
- `4386517476bee8134eb01c87f167440c7c4a77e7` — relational-model-proposal superseded V1 passages.
- `1b9cbc1915527aef7aaaac09a96e4c3a5e259933` — domain-model update to the recording-aware model.
- `1a358270ffd9a8a1285de586109c969629fa6f60` — title-format-song-model superseded in full.
- `13b7a1f28e970f9196485ee6ccad817e2978b389` — title-release-song-recording §11/TR-02 superseded.
- `10ee5457a630457ec855bdffc44d602f98536a18` — artist-membership-and-credits no-Recording statements superseded.
- `719978b086306e03dfb74ae7ce0355a3f8926ed9` — genre-classification studio-only Recording statement superseded.
- `c49f04f3a401a5c3c5a7e442921df9fae049eb68` — discography-and-songbook query paths to TitleSong.

CI evidence has not been re-run for these documentation commits; prior build-only evidence must not be attributed to the new SHAs. The Auth-Gateway identity/BFF contract is unaffected; its latest `PROJECT_MEMORY.md` (last updated 2026-12-06, on `foundation/identity-architecture`) was consulted.

## Owner decisions on the four open scope questions — 2026-12-11

The owner decided the four scope questions left open by the 2026-12-11 P0 documentation reconciliation, and asked that prior discussion be searched for in other branches first. Recorded in `docs/architecture/domain-closure-proposal.md` ("Open scope questions carried from the 2026-12-06 V1 model", commit 9167725cd5b962955f553ccc73eddf2efa2c6d60). No schema, migration, endpoint, contract, UI, agent runtime or Auth-Gateway contract was changed. No merge was performed; PR #4 remains Draft/open against `master`.

### Branch search — what was found, per question

Searched branches `main`, `master`, `foundation/architecture`, `copilot/complete-implementation-plan`, `copilot/featurescaffold-rockpedia` and `copilot/featurescaffold-rockpedia-again` (READMEs, `docs/architecture/*.md`, `PROJECT_MEMORY.md`, `AGENTS.md`, code search). Code search only indexes the default branch (`master`), so the other branches were checked by direct file reads.

- (a) **Studio-only scope:** found only on `foundation/architecture` — `docs/architecture/domain-closure-proposal.md` §§3, 12 and DC-06 (2026-12-06 V1 boundary: studio-only, no Recording, alternate takes/live/remixes deferred) and this memory (e.g. the 2026-12-06 studio-only V1 entries). Not found on `main`/`master` (the only "studio" hits there are "Supabase Studio", unrelated) or on any `copilot/*` branch. No prior statement distinguished agent data-loading scope from application capability.
- (b) **Title–Song / ReleaseMedium as template:** no prior statement found anywhere addressing ReleaseMedium inheriting TitleSong data as a template. Closest existing material, on `foundation/architecture`: `docs/architecture/domain-closure-proposal.md` §E ("Catalog templates reuse existing records to prefill relevant forms... Templates never create links automatically, are not evidence, and do not provide dynamic inheritance.") and Line-up as a creation template (§12/§A). Legacy model on `main`/`master` keeps TitleSong Title-wide and Track edition-specific (`TitleSong.cs`: `TitleId`, `SongId`, `TrackNumber`; `Track.cs`: `ReleaseId`, `SongId`, `TrackNumber`).
- (c) **TitleSong default/initial position:** found. Legacy `main`/`master`: `TitleSong.cs` has a required `int TrackNumber`, and `.github/copilot-instructions.md` describes "Title: Album/EP/Single with default tracklist (TitleSongs)". On `foundation/architecture`, the 2026-12-08 register states TitleSong "stores the required default/initial position". Conflicting old direction: the 2026-12-06 "no default sequence" rule was stated for TitleFormatSong (`domain-closure-proposal.md` §14; this memory: "V1 should not store a default sequence on TitleFormatSong; concrete Release Track rows define order"), not for TitleSong.
- (d) **Title with exactly one Artist:** found — the definition already existed. `docs/architecture/domain-closure-proposal.md` §12 (2026-12-06 owner-confirmed boundary, `foundation/architecture`): "the owner has confirmed that each Title belongs to exactly one Artist; multi-Artist Title ownership is not supported in V1. A collaboration or compilation that needs a single catalog owner must be represented by one Artist identity for that Title." Also in the §4 table ("Keep one primary Artist per Title in the first release") and in the legacy implementation on `main`/`master` (`Title.cs`: non-nullable `Guid ArtistId` with a single `Artist` navigation). `copilot/complete-implementation-plan` has the same legacy content as `main`; the two `copilot/featurescaffold-*` branches contain only a stub README and no domain discussion.

### Owner decisions (2026-12-11)

- (a) Agent data loading is basically studio-only, but the application must be prepared to register any type of recording (live, alternate takes, remixes, re-recordings, etc.).
- (b) TitleSong is Title-level membership — Title and Song belong to the Title. A ReleaseMedium may inherit the Title's data as a template (prefill for confirmation; no automatic links, no dynamic inheritance, per the §E template principle). The exact persistence expression of any `(Title, Song)` uniqueness invariant in the ReleaseMedium model remains P1.
- (c) The default position lives on the Title (TitleSong stores the required default/initial position) and is inherited by the ReleaseMedium. This confirms the 2026-12-08 register statement and supersedes the "no default sequence" direction for TitleSong.
- (d) A Title has exactly one Artist, confirming the existing 2026-12-06 definition cited above. The 2026-12-08 approvals (multi-Title Releases, Titles by different Artists in one Release) do not change Title-level cardinality.

### Conflicts recorded

- (c): the owner decision resolves the conflict in favour of the 2026-12-08 register statement (default position on TitleSong) over the 2026-12-06 "no default sequence" direction (which concerned TitleFormatSong).
- (a): the owner decision introduces a new distinction (agent loading scope vs. application capability) that no prior text stated; the old studio-only V1 boundary is superseded as a catalog-scope rule but retained as the agent-loading baseline.
- No conflict for (d): all sources found agree that a Title has exactly one Artist.


## P1 persistence closure — step 2 (2026-12-11)

Documentation-only step 2 of the PR #4 work on `foundation/architecture`, closing the P1 persistence details as far as the existing record allows. No schema, migration, endpoint, contract, UI, agent runtime or Auth-Gateway contract was changed. No merge was performed; PR #4 remains Draft/open against `master`.

### Search scope — owner instruction applied

The owner noted the P1 items might already be decided somewhere, so the search was widened beyond `foundation/architecture` before anything was recorded as a pending proposal: all architecture documents on `foundation/architecture` (including `artist-membership-and-credits.md`, `domain-entity-catalog.md`, `domain-refinement-proposal.md`, `title-format-song-model.md`, `local-user-lifecycle.md`, `product-workflows.md`, `target-architecture.md`, `community-comments-and-catalog-reports.md`, `catalog-search-and-rankings.md`, `intelligent-catalog-ingestion.md`, `reference-project-assessment.md`, `source-evidence-model.md`, `ratings-and-collection-proposal.md`, `discography-and-songbook.md`, `solution-boundaries.md`, `auth-gateway-integration-contract.md`, `genre-classification.md`, `product-concept-assessment.md`, `source-capability-assessment.md`, `vertical-slice-example.md`), the five ADRs in `docs/decisions/`, this memory, `AGENTS.md`, `docs/development/docker-aspire.md`, the legacy code and `.github/copilot-instructions.md` on `master`/`main`, and the `copilot/complete-implementation-plan` branch (same legacy content as `main`; no `docs/` directory, no `PROJECT_MEMORY.md`, no `AGENTS.md`). `main` and `master` have no `docs/` directory. The ADRs contain no P1 persistence decisions (platform/identity/UI/architecture/Aspire only). The only P1-relevant material found outside `foundation/architecture` is the legacy conventions cited under Q2 below.

The owner's instruction for this step was also applied throughout: where sources doubt or contradict each other, the item was recorded as an open question with its conflicting sources instead of being decided. Nothing doubtful or contradictory is recorded as decided.

### What was found decided (with source)

- **Keys/FKs/constraints (item 1):** structural semantics only — plus, since 2026-12-11, the key strategy itself is owner-decided: UUIDv7 primary keys (see "Owner decision — Q2 key strategy UUIDv7" below); the exact constraint table remains a proposal pending approval — Song → Recording → RecordingVersion; Title → TitleSong → Song (required default/initial position); Title has exactly one Artist; Release multi-Title, no required Artist, may temporarily have no Title; ReleaseMedium exactly one required ReleaseFormat; Track → ReleaseMedium + source Title + RecordingVersion + explicit Artist association(s); Track.Title must be associated with the Release of its ReleaseMedium; Recording.Artist and Track.Artist independent; Song credits stay on Song; Track RecordingVersion ranges (Start/End optional, Start < End, fit within duration when known). Sources: owner decisions 2026-12-08 and 2026-12-11 in `docs/architecture/domain-closure-proposal.md` (register) and `docs/architecture/title-release-song-recording.md` §8. Recommended (not owner-approved): typed FKs, no polymorphic `EntityType + EntityId`, RESTRICT/NO ACTION, no cascade-delete of history (`docs/architecture/relational-model-proposal.md` §§2, 8.1).
- **Default RecordingVersion (item 2):** the invariant is owner-approved (exactly one default per Recording; zero/multiple invalid; Track uses the default when no variant is selected). No relational representation was decided anywhere; the representation is a proposal pending approval (partial unique index on `IsDefault`, no circular FK on Recording).
- **Track position (item 3):** required and unique within its ReleaseMedium only (owner 2026-12-08); TitleSong default/initial position required and inherited by the ReleaseMedium as a template prefill (owner 2026-12-11 (c)). Type, gaps, TitleSong-position uniqueness and DiscNumber/Side handling are **not** decided (Q3); the only detailed prior design is Release-scoped and conflicts with the 2026-12-08 approval.
- **(Title, Song) uniqueness (item 4):** the old unique-`(Title, Song)` rule belonged to the replaced `TitleFormatSong` model and does not transfer as-is. Owner decision 2026-12-11 (b): TitleSong is Title-level membership; ReleaseMedium inherits as a template; the exact persistence expression "remains P1". TitleSong-level uniqueness and the bonus-track question are open (Q4, Q5).
- **Dates, Role aliases, Line-up differentiator (item 5):** temporal semantics owner-approved (separate LineUp/Membership/MembershipRole periods; unknown endpoints mean unknown; incompatible known dates → admin warning, not block). Partial-date triplet representation is recommended in two documents, not owner-approved (Q6). Role-alias semantics owner-approved (aliases preserve alternate nomenclature without duplicating the canonical Role; shared catalog; deactivation/reactivation); semantic scope decided by the owner 2026-12-11 (Q7): translations of a Role name (e.g. "guitar"/"guitarra") are the same Role in different languages — not distinct Roles and not aliases; translations are a separate localization matter; representation for genuine aliases is owner-approved 2026-12-11 (separate `RoleAlias` table); normalization/collision/policy for genuine aliases remain open (Q7). Line-up differentiator behavior owner-approved (system-generated on save, e.g. `Mark II (a)`/`(b)`; Admin may adjust; identity unchanged); persistence/generation rules open (Q8).
- **Audit and access log (item 6):** decided semantics recorded in `docs/architecture/domain-closure-proposal.md` §G (change-audit coverage/fields/immutability/export; access-log fields/never-log rules/Admin-only/retention-configurable/unique-visitor approximation) plus audit event fields in `docs/architecture/local-user-lifecycle.md` §11 (immutable event ID, UTC timestamp, type/outcome, actor/target IDs, correlation ID, controlled reason; never store tokens/codes/full claims). Serialization, redaction list, retention and integrity are open (Q9); retention defaults, proxy IP resolution, anonymization and metric definitions are open (Q10); proxy resolution is blocked by the undecided HML/PRD topology/reverse proxy (ADR-001).

### What is recorded only as a proposal pending owner approval (not decided)

- Full constraint table for Song, Recording, RecordingVersion, Title, TitleSong, Release, ReleaseTitle (join), ReleaseFormat, ReleaseMedium, Track, TrackArtist and RecordingArtist (`docs/architecture/relational-model-proposal.md` §13.2).
- Default-version representation: `IsDefault` boolean + partial unique index; no circular FK; transactional creation/change/delete rules (§13.3).
- Positions: `int` positions, unique per parent, gaps permitted; printed DiscNumber/Side fields deferred (§13.4).
- `(Title, Song)`: unique `(TitleId, SongId)` on TitleSong; no `(Title, Song)` uniqueness at ReleaseMedium level; Track consistency = Title ∈ Release.Titles; bonus tracks allowed as Track-only rows (§13.5).
- Dates: partial-date triplets with CHECKs (§I, P1 status update). Line-up differentiator: stored nullable column + partial unique index (§I). (Role aliases: the separate `RoleAlias` table proposal is now owner-approved 2026-12-11 — Q7 representation decided; see below.)
- Audit: append-only `AuditEvent` table with JSONB before/after, correlation/transaction IDs, SHA-256 hash-chaining; access log: append-only `AccessLog` with decided fields plus raw `ForwardedFor` stored separately from resolved IP (register §G).

### Open questions for the owner (Q1–Q11) — Q2 and Q6 decided 2026-12-11, Q7 semantic scope and representation decided 2026-12-11 (Q2: UUIDv7; `IsDeleted` flag; snake_case, always in English. Q6: string `YYYY-MM-DD` dates with optional month/day plus string `precision` column. Q7 semantic scope: translations of a Role name are the same Role in different languages — not distinct Roles and not aliases; translations are localization. Q7 representation: genuine Role aliases are persisted in a separate `RoleAlias` table — normalization, collision and catalog-specific policy of Q7 remain open); the rest undecided

Full wording with conflicting sources is in `docs/architecture/domain-closure-proposal.md`, section I ("Consolidated open questions for the owner (P1 step 2) — Q1–Q11").

- **Q1:** stale "OPEN" labels for scope questions (a)–(d) in `domain-model.md` and `title-release-song-recording.md` vs the register (decided 2026-12-11) — confirm the register prevails and authorize label cleanup.
- **Q2 — FULLY DECIDED by the owner 2026-12-11:** primary keys are **UUIDv7**. This replaces the legacy `master` `.github/copilot-instructions.md` convention of Guid PKs with `gen_random_uuid()` (random UUIDv4), which is superseded for the new model. The "Surrogate `Id` (type per Q2)" entries in `docs/architecture/relational-model-proposal.md` §13.2 now resolve to UUIDv7. Soft-delete **applies** to the recording-aware model: the legacy `IsDeleted` flag carries over. Table, column and other database names use **snake_case** and are **always in English** — the legacy snake_case mapping carries over, extended to all database names. Q2 is now fully decided. Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q2).
- **Q3:** Track/TitleSong/ReleaseMedium position representation: type, gaps, TitleSong-position uniqueness, DiscNumber/Side/printed numbers?
- **Q4:** is `TitleSong` unique on `(TitleId, SongId)`? Any `(Title, Song)` invariant at ReleaseMedium/Track level?
- **Q5:** must a Track's `(Title, Recording → Song)` pair exist in `TitleSong`, or are bonus tracks allowed as Track-only rows?
- **Q6 — DECIDED by the owner 2026-12-11:** partial dates are stored as a string column in `YYYY-MM-DD` format, where month (`MM`) and day (`DD`) are optional, so a date formats according to the values available; plus an additional string column `precision` indicating `before`, `after`, `circa`, etc. This replaces the pending triplet proposal and the date-plus-precision alternative. Ranges are expressed as period start/end dates in the same format. Still open: the exact chronology warning rules beyond "warning, not block", and the full enumerated set of allowed `precision` values. Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q6). Display format (owner-approved 2026-12-11, Q6 refinement): dates are displayed textually, e.g. "April, 1969", "before May, 1970", "Circa 1980", "April 1st, 1978". The language varies according to the user's locale; date localization is future work, to be implemented.
- **Q7 — DECIDED by the owner 2026-12-11 (semantic scope and representation):** translations of a Role name (e.g. "guitar"/"guitarra") are the same Role in different languages — not distinct Roles and not aliases; translations are a separate matter (localization), not aliases. This corrects an earlier incorrect recording (commit `a1eac6e2`, reverted in `16bb5a0f`) that had treated the translated names as distinct Roles. **Owner-approved (2026-12-11, Q7 representation decided):** genuine Role aliases are persisted in a separate `RoleAlias` table (`RoleId` FK → Role, required; `Alias` text, required; optional `Note` for the alias's provenance/kind). Still open (persistence mechanics for genuine aliases): normalization, collision behavior, catalog-specific policy? Note: whether "vocal" vs "lead vocals" are distinct Roles was not addressed by the owner's correction and remains an open nuance.
- **Q8:** Line-up differentiator — stored column vs derived display? Deterministic generation/adjustment rules?
- **Q9:** audit — before/after serialization format, sensitive-field redaction list, retention period, integrity/anti-tamper mechanism, operational storage?
- **Q10:** access log — retention defaults, proxy/trusted-forwarder IP resolution (blocked by undecided HML/PRD topology), anonymization, metric definitions, privacy/legal review?
- **Q11:** must a Track have at least one Artist, and must a Recording have an Artist (single FK or join)?

### Owner decision — Q2 key strategy UUIDv7 (2026-12-11)

The owner answered the key-strategy part of Q2 on 2026-12-11: primary keys for the recording-aware model are **UUIDv7**. This supersedes the legacy `master` `.github/copilot-instructions.md` convention of Guid PKs generated with `gen_random_uuid()` (random UUIDv4) for the new model. Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q2), commit `0fd1b591495ede93236cb4f385468c8155e45449`. The implementation gate remains closed (see below).

### Owner decision — Q2 soft-delete `IsDeleted` (2026-12-11)

The owner answered the soft-delete part of Q2 on 2026-12-11: soft-delete **applies** to the recording-aware model, with the legacy `IsDeleted` flag carried over from `master` `.github/copilot-instructions.md` ("Database Identity"). The snake_case table-mapping part of Q2 was answered later the same day (see "Owner decision — Q2 snake_case naming" below); Q2 is now fully decided. Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q2). The implementation gate remains closed (see below).

### Owner decision — Q2 snake_case naming (2026-12-11)

The owner answered the table-naming part of Q2 on 2026-12-11: table, column and other database names use **snake_case** and are **always in English**. This confirms the legacy snake_case table/column mapping convention in `master` `.github/copilot-instructions.md` ("DbContext Configuration" / "Naming"), which carries over to the new model, extended to all database names. With this, Q2 is fully decided (UUIDv7 primary keys; soft-delete with the `IsDeleted` flag; snake_case names always in English). Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q2). The implementation gate remains closed (see below).

### Owner decision — Q6 dates as string YYYY-MM-DD plus precision (2026-12-11)

The owner answered Q6 on 2026-12-11: partial dates are stored as a string column in `YYYY-MM-DD` format, where month (`MM`) and day (`DD`) are optional, so a date formats according to the values available; plus an additional string column `precision` indicating `before`, `after`, `circa`, etc. This replaces the pending triplet proposal (`Year`/`Month`/`Day` integer components) and the date-plus-precision alternative. The conflicting triplet recommendations in `docs/architecture/relational-model-proposal.md` §3.2, `docs/architecture/domain-refinement-proposal.md` §5 and the triplet proposal in `docs/architecture/domain-model.md` §4 were annotated as superseded by this decision. Ranges are expressed as period start/end dates in the same format. Still open: the exact chronology warning rules beyond "warning, not block", and the full enumerated set of allowed `precision` values (beyond `before`/`after`/`circa`). Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q6), commit `b624df176164be954f980add1bce62a441826193`. The implementation gate remains closed (see below). Display format (owner-approved 2026-12-11, Q6 refinement): dates are displayed textually, e.g. "April, 1969", "before May, 1970", "Circa 1980", "April 1st, 1978". The language varies according to the user's locale; date localization is future work, to be implemented.

### Owner decision — Q7 Role aliases: translations are the same Role, localization (2026-12-11)

The owner answered the semantic-scope part of Q7 on 2026-12-11, correcting an earlier misreading: translations of a Role name — e.g. "guitar" (English) / "guitarra" (Portuguese) — are the **same Role in different languages**, not distinct Roles and not aliases; the word and the meaning are obviously the same, only the language differs. Translations are a separate matter — **localization** — to be handled as localization, not as Role aliases. An earlier incorrect recording of this decision (commit `a1eac6e2`, which had treated the translated names as distinct Roles) was reverted in commit `16bb5a0f` before this correct version was recorded. Still open at that point: the persistence mechanics of Q7 for genuine aliases (representation — separate `RoleAlias` table or another shape? — normalization, collision behavior, catalog-specific policy), and the unaddressed nuance of whether "vocal" vs "lead vocals" are distinct Roles. Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q7), commit `5a6c0024e713838a2b83e495eb73face7e869dea`. The implementation gate remains closed (see below).

### Owner decision — Q7 Role aliases: separate RoleAlias table (2026-12-11)

The owner answered the representation part of Q7 on 2026-12-11: genuine Role aliases are persisted in a **separate `RoleAlias` table** (`RoleId` FK → Role, required; `Alias` text, required; optional `Note` for the alias's provenance/kind) — for genuine aliases only; it does not cover translations, which are localization, not aliases. Still open: normalization rules, collision behavior and catalog-specific alias policy for genuine aliases, and the unaddressed nuance of whether "vocal" vs "lead vocals" are distinct Roles. Recorded in `docs/architecture/domain-closure-proposal.md`, section I (Q7). The implementation gate remains closed (see below).

### Documentation commits on `foundation/architecture` (documentation only)

- Relational model P1 closure, items 1–4 (`docs/architecture/relational-model-proposal.md` §13): `cfadd1e11e91b9da1fd45632dbfadabdf7f92e1a`.
- Domain-closure P1 status update, items 5–6 and Q1–Q11 register (`docs/architecture/domain-closure-proposal.md`, section I and §G): `1d956d46fa763d146d733956b00ddbab72ad9aca` (items 5 and 6 went in one commit because both are sections of the same register file).
- This memory update (`PROJECT_MEMORY.md`): `e7fa1fc91646fd95107ae9333ef03c6db1310040`.

CI evidence has not been re-run for these documentation commits; prior build-only evidence must not be attributed to the new SHAs. The Auth-Gateway identity/BFF contract is unaffected.

### Implementation gate — NOT released

The gate remains closed. Blockers: open questions **Q1, Q3–Q5, Q7 (normalization/collision/policy only — semantic scope and representation decided 2026-12-11), Q8–Q11** above (owner answers required; Q2 is fully decided — UUIDv7; `IsDeleted` flag; snake_case, always in English — Q6 is decided — string `YYYY-MM-DD` dates with optional month/day plus a string `precision` column — and the semantic scope and representation of Q7 are decided — translations of a Role name are the same Role in different languages, not distinct Roles and not aliases; translations are localization; genuine Role aliases are persisted in a separate `RoleAlias` table), in particular approval of the proposed constraint table, default-version representation, position representation and `(Title, Song)` treatment — or different owner decisions for Q3–Q5/Q11. P2 items (lifecycle transitions, visibility, revision behavior) also remain open per the register. Do not create or modify schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure on the basis of this step alone.


## Owner acceptance of Q1, Q3, Q4, Q5, Q8, Q9, Q10 proposals; proposals requested for Q6, Q7, Q11 (2026-12-12)

The owner accepted the pending proposals for Q1, Q3, Q4, Q5, Q8, Q9 and Q10 on 2026-12-12. These are owner decisions, recorded in `docs/architecture/domain-closure-proposal.md` (consolidated Q1–Q11 list):

- **Q1:** the owner decision register prevails over the stale "OPEN" labels for scope questions (a)–(d) in `domain-model.md` and `title-release-song-recording.md`; those labels were corrected to point at the register.
- **Q3:** positions are `int NOT NULL`, unique within their parent (`Track.Position` within `ReleaseMedium`, `TitleSong.DefaultPosition` within `Title`, `ReleaseMedium.Position` within `Release`); gaps permitted; `DiscNumber`/`Side` and printed track-number fields deferred.
- **Q4:** `TitleSong` unique on `(TitleId, SongId)`; no `(Title, Song)` uniqueness at `ReleaseMedium` level.
- **Q5:** bonus tracks permitted as Track-only rows, without requiring `TitleSong` membership.
- **Q8:** Line-up differentiator in a nullable text `Differentiator` column, display as name + differentiator, partial unique index `(ArtistId, Name, Differentiator) WHERE Differentiator IS NOT NULL`. Generation/adjustment rules remain open.
- **Q9:** append-only `AuditEvent` table, `BeforeJson`/`AfterJson` JSONB, SHA-256 hash-chaining between rows. Redaction list, retention and operational storage remain open.
- **Q10:** append-only `AccessLog` table, `ForwardedForRaw` stored separately from the resolved IP, no separate aggregate cache. Retention defaults, proxy IP resolution, anonymization, metric definitions and privacy/legal review remain open.

For **Q6, Q7 and Q11** the owner asked for proposals instead of deciding. The proposals below are **pending owner approval — not decisions** (full text in `docs/architecture/domain-closure-proposal.md`, consolidated Q1–Q11 list):

- **Q6 proposal:** closed `precision` set (`exact`/NULL, `circa`, `before`, `after`, `on_or_before`, `on_or_after`); chronology warnings compare partial dates as intervals and warn (never block) only on definite inconsistency, with at most a soft "possible inconsistency" note for ambiguous overlap or `circa` dates.
- **Q7 proposal:** alias normalization by trim/whitespace-collapse/case- and diacritic-insensitive matching with display text preserved; normalized alias unique per Role, cross-Role collisions allowed but flagged ambiguous, alias equal to another Role's canonical name blocked absent Admin override; aliases catalog-wide, inheriting Role contexts; "vocal" and "lead vocals" as distinct Roles.
- **Q11 proposal:** Track requires at least one Artist via `TrackArtist` join unique on `(TrackId, ArtistId)` (Draft-only exception before publication); Recording likewise via many-to-many `RecordingArtist` join unique on `(RecordingId, ArtistId)`; the two remain independent, with prefill-template offering only.

The P1 proposals without a Q code (complete constraints table, default RecordingVersion representation, delete/merge/redirect/retire semantics, activity-period/DefaultRoles shapes) were **not** pronounced on in this answer and remain pending. The implementation gate remains closed.

## Owner approval of Q6, Q7 and Q11 proposals (2026-12-12)

The owner approved the Q6, Q7 and Q11 proposals on 2026-12-12. They are now owner decisions, recorded in `docs/architecture/domain-closure-proposal.md` (consolidated Q1–Q11 list), superseding the "pending owner approval" status recorded in the preceding section:

- **Q6:** closed `precision` set (`exact`/NULL, `circa`, `before`, `after`, `on_or_before`, `on_or_after`); chronology warnings compare partial dates as the intervals they may denote and warn (never block) only on definite inconsistency, with at most a soft "possible inconsistency" note for ambiguous overlap or `circa` dates.
- **Q7:** alias normalization by trim/whitespace-collapse/case- and diacritic-insensitive matching with display text preserved and the normalized form stored for uniqueness/search; normalized alias unique per Role, cross-Role collisions allowed but flagged ambiguous (search returns all matching Roles for the admin to pick), alias equal to another Role's canonical name blocked absent explicit Admin override with a note; aliases catalog-wide and shared, inheriting Role contexts and never creating a new context; "vocal" and "lead vocals" are distinct Roles.
- **Q11:** Track requires at least one Artist via `TrackArtist` join unique on `(TrackId, ArtistId)`, with optional display ordering position and a Draft-only exception that blocks publication; Recording likewise requires at least one Artist via many-to-many `RecordingArtist` join unique on `(RecordingId, ArtistId)`, with the same Draft-only exception; `RecordingArtist` and `TrackArtist` remain independent, with no automatic inference/copying (prefill-template offering only).

With this approval, Q1–Q11 are decided as recorded in the register. The implementation gate nevertheless remains closed. Remaining blockers: the P1 proposals without a Q code (complete constraints table, default RecordingVersion representation, delete/merge/redirect/retire semantics and transaction boundaries, activity-period/DefaultRoles shapes); Q8 generation/adjustment rules; Q9 redaction/retention/storage; Q10 retention/proxy/anonymization/metrics/legal review; the P2 operational/UX items; and the step-3 domain decisions (Person/membership/credits scope, collection TitleType eligibility, Genre taxonomy and dashboard metrics).


## P1 proposals without a Q code — prepared for owner approval (2026-12-12); approved by the owner (2026-12-12)

At the owner's request to proceed with the P1 proposals without a Q code, the four proposals below were prepared and recorded as pending owner approval in `docs/architecture/domain-closure-proposal.md`, with the full constraints table in `docs/architecture/relational-model-proposal.md` §13.2 (revised the same day). **The owner approved all four proposals (P1-A to P1-D) on 2026-12-12**; they are owner decisions, recorded below with their approved content unchanged and marked as approved in the register and in §13.2. The implementation gate nevertheless remains closed until the remaining Q8/Q9/Q10 subpoints, P2 items and step-3 decisions are approved.

- **P1-A — Complete constraints table:** plural snake_case tables, UUIDv7 surrogate `id` on every entity and join, `is_deleted` soft-delete on catalog entities with partial unique indexes `WHERE NOT is_deleted`, pure association rows hard-deleted with audit preserving history, all FKs `RESTRICT`/`NO ACTION` with no cascade-delete; required FKs, uniques and checks per entity as tabulated in §13.2, including composite-FK enforcement that a Track's Title belongs to the Release owning its ReleaseMedium, at-least-one-Artist publication checks (Q11) and position CHECKs `> 0`. Corrections vs. the 2026-12-11 table: UUIDv7 instead of "type per Q2", soft-delete/snake_case incorporated (Q2), Q3/Q4/Q5 positions/uniqueness/bonus tracks as decided, `RecordingArtist` as the Q11 many-to-many join (nullable-single-FK alternative withdrawn), `TrackArtist` display position included.
- **P1-B — Default RecordingVersion representation:** no circular `DefaultRecordingVersionId` FK; `recording_versions.is_default` boolean with partial unique index `UNIQUE (recording_id) WHERE is_default AND NOT is_deleted` (at most one live default, database-enforced); at-least-one default enforced transactionally (create-with-first-version, atomic default swap, no deleting the default without a replacement in the same transaction).
- **P1-C — Delete/merge/redirect/retire and transaction boundaries:** no cascade-delete and no physical deletion of referenced catalog/provenance history; delete = soft-delete, physical deletion only for association rows and never-published unreferenced Draft mistakes; `Archived` retires a legitimate record, soft-delete marks erroneous/duplicate, in-use catalog items deactivate/reactivate; merge is an explicit Admin workflow with preview and collision resolution, executed in one transaction that repoints FKs, deduplicates joins, writes audit and soft-deletes merged records with `merged_into_id`/`merged_at`/`merged_by`/`merge_reason`; old IDs redirect to the survivor (chains flattened, cycles rejected); merge is not automatically reversible in V1, plain soft-delete restore is allowed; each Admin command is one transaction including its audit event, with multi-row invariants checked inside it.
- **P1-D — Person activity periods and DefaultRoles:** `person_activity_periods` with UUIDv7 `id`, required `person_id`, nullable `activity_type_id`, Q6-format partial `start_date`/`end_date` plus precision columns, explicit `is_ongoing` (CHECK: ongoing implies no end date) so "end unknown" stays distinct from "ongoing", optional `note`, overlaps allowed, Q6 chronology warnings; Admin-managed `person_activity_types` catalog seeded with `performing`, `songwriting`, `recording`, `production`, `other`; evidence optional via typed `person_activity_period_evidence` join with a soft no-evidence note (mandatory-evidence question left to step 3); `person_default_roles` association with required `person_id`/`role_id`, optional `display_order`, partial uniques, no context column, deactivated Roles stop being suggested while rows are preserved, and no factual assertion or automatic relationship creation.

## Owner approval of P1 proposals without a Q code (P1-A to P1-D) (2026-12-12)

The owner approved the four P1 proposals without a Q code on 2026-12-12. They are now owner decisions, recorded in `docs/architecture/domain-closure-proposal.md` ("P1 proposals without a Q code — approved by the owner (2026-12-12)") and, for the constraints table and default-version representation, in `docs/architecture/relational-model-proposal.md` §13.2/§13.3, superseding the "pending owner approval" status recorded in the preceding section:

- **P1-A:** complete constraints table for the recording-aware model (§13.2), as summarized above.
- **P1-B:** default RecordingVersion representation (`is_default` plus partial unique index, transactional at-least-one guarantee), as summarized above.
- **P1-C:** delete/merge/redirect/retire semantics and transaction boundaries, as summarized above.
- **P1-D:** Person activity periods and Person DefaultRoles shapes, as summarized above.

With this approval, Q1–Q11 and the P1 proposals without a Q code are decided as recorded in the register. The implementation gate nevertheless remains closed. Remaining blockers: Q8 generation/adjustment rules; Q9 redaction/retention/storage; Q10 retention/proxy/anonymization/metrics/legal review; the P2 operational/UX items; and the step-3 domain decisions (Person/membership/credits scope, collection TitleType eligibility, Genre taxonomy and dashboard metrics).

## Remaining Q8, Q9 and Q10 subpoints — proposals prepared for owner approval (2026-12-12)

At the owner's request, proposals for the remaining Q8, Q9 and Q10 subpoints were prepared and recorded as **pending owner approval — not owner decisions** in `docs/architecture/domain-closure-proposal.md` ("Remaining Q8, Q9 and Q10 subpoints — proposals prepared for owner approval (2026-12-12)"). The already-approved parts of Q8, Q9 and Q10 are not reopened. Summary:

- **Q8 proposal (differentiator generation/adjustment):** homonym group = non-soft-deleted Line-ups of the same Artist with names matching after trim/whitespace-collapse, case- and diacritic-insensitive (Draft/Published/Archived all count). When a second homonym appears, the pre-existing record gets `(a)` if it has no differentiator and the new one the lowest unused generated value (normally `(b)`); sequence `(a)`–`(z)`, then `(aa)`, `(ab)`, …; generated values are never reused, including values held by soft-deleted/merged records. No automatic renumbering or clearing on rename, soft-delete, archive, merge or restore; a record that becomes alone keeps its differentiator. Rename/Artist change keeps the differentiator, reassigning the lowest unused value only on collision or missing differentiator in a homonym group. Merge survivor keeps its own differentiator, merged record keeps its on the tombstone, collisions resolved in the merge/restore preview with Admin confirmation. Admin custom values: trimmed, max 32 characters, unique in group, generated-looking customs are skipped by the generator; clearing to NULL only when alone in the group, otherwise the lowest unused generated value is reassigned on save. Generation is serialized per homonym group with the partial unique index as final guard.
- **Q9 proposal (audit redaction/retention/integrity/storage):** field classification registry (catalog/internal stored; personal minimized to IDs and changed-field names; sensitive/secret never stored, not even hashed); never-persist list (passwords/hashes, tokens, cookies, session IDs, codes, MFA seeds, API/private keys, connection strings, full claims, security answers) recorded as field name + `changed: true`; private user content audited by metadata only; redaction marker `{"redacted": true, "reason": ...}` instead of NULL; recursive pattern-based scrubbing of nested JSON and URL parameters as defense in depth; unclassified new fields default to redacted; binary/large values by ID + SHA-256 hash + size/media type, long text capped with truncation marker; exports contain only the redacted stored form. Retention: successful catalog/Admin/account-lifecycle events for the life of the catalog, failed/rolled-back attempts 1 year, shortening requires an owner/legal decision. Integrity: monotonic sequence, versioned canonical-JSON payload, `row_hash = SHA-256(previous_hash || canonical_payload)` from a genesis constant, serialized appends, daily verification job, daily checkpoint (last sequence, count, head hash) exported outside the application database, INSERT/SELECT-only database privileges for the application role, purge only of whole expired monthly segments under a separate privileged job with a checkpoint manifest. Storage: same PostgreSQL database, dedicated `audit` schema, `audit_events` table, monthly range partitioning, partitions older than 24 months archivable to immutable object storage as compressed JSONL plus manifest, indexes for per-record history, actor, correlation ID and time scans.
- **Q10 proposal (access-log retention/proxy/anonymization/metrics/legal):** raw identifiable rows 90 days by default (Admin-configurable 30–180), authentication/security events 180 days, anonymized daily aggregates 5 years; daily retention job audit-logging aggregate removal counts; legal hold suspends deletion. Proxy rule is topology-independent: resolved IP is the TCP peer unless the peer is in the configured trusted-proxy CIDR list (empty by default, filled only from the decided HML/PRD topology — only the production values remain blocked by ADR-001); trusted `X-Forwarded-For` parsed right-to-left stripping trusted hops, first untrusted address wins, headers from untrusted peers stored raw but ignored, one forwarding mechanism at a time, malformed/overlong chains fall back to the peer and are flagged, resolution source and trusted-hop count stored. Anonymization: raw rows deleted at expiry; retained detail truncated (IPv4 /24, IPv6 /48), User-Agent reduced to browser family/major and device class, Referer to origin, resource to route template, timestamps to the day; anonymous visitor counting via daily-salted HMAC visitor key with the salt destroyed after the raw window. Metric definitions: total requests excluding health probes, page views as successful HTML GET/HEAD excluding API/assets/bots, unique visitors as distinct authenticated IDs plus distinct anonymous visitor keys (double-count limitation displayed, period uniques never summed from daily), authenticated users, approximate 30-minute-gap sessions, popular pages by normalized route with deterministic tie-break, daily/weekly trends with previous-period comparison in a configured site timezone (proposed `America/Sao_Paulo`, storage in UTC), bot flagging with Admin toggle, separate authentication metrics. Privacy/legal review required before production full-IP access logging: LGPD lawful basis and purposes, privacy notice and data-subject rights with DPO/contact, processing record and RIPD assessment, processor contracts/data locations once topology is decided, no analytics cookies from logging itself, incident-response/breach/legal-hold/data-subject-request procedures covering access and audit logs; until owner sign-off (with legal advice as needed), production access logging stays disabled or minimized. The proposal is not legal advice.

The implementation gate remains closed. Next decision for the owner: approve, change or reject the Q8, Q9 and Q10 proposals; after that, the P2 operational/UX items and the step-3 domain decisions (Person/membership/credits scope, collection TitleType eligibility, Genre taxonomy and dashboard metrics) still remain.

## Owner approval — remaining Q8, Q9 and Q10 subpoints (2026-12-12)

The owner approved the Q8, Q9 and Q10 remaining-subpoint proposals on 2026-12-12. They are now owner decisions, recorded in `docs/architecture/domain-closure-proposal.md` ("Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)"), superseding the "pending owner approval" status recorded in the preceding section:

- **Q8 (differentiator generation/adjustment):** homonym group, assignment timing, generated sequence `(a)`–`(z)` then `(aa)`, `(ab)`, …, never-reused generated values, no automatic renumbering/clearing, rename/Artist-change, delete/archive/merge/restore handling, Admin custom values and per-group serialized generation, as approved in the register.
- **Q9 (audit redaction/retention/integrity/storage):** field-classification registry and never-persist list, redaction markers and default-redacted unclassified fields, retention (successful catalog/Admin/account-lifecycle events for the life of the catalog; failed/rolled-back attempts 1 year), SHA-256 hash-chain integrity with monotonic sequence, daily verification and external checkpoints, INSERT/SELECT-only application privileges, and same-PostgreSQL `audit` schema storage with monthly partitioning, as approved in the register.
- **Q10 (access-log retention/proxy/anonymization/metrics/legal):** raw identifiable rows 90 days by default (Admin-configurable 30–180), authentication/security events 180 days, anonymized daily aggregates 5 years, legal hold; topology-independent trusted-proxy IP resolution rule; anonymization rules; aggregate metric definitions; and the privacy/legal review required before production full-IP access logging, as approved in the register. Only the production trusted-proxy CIDR values remain dependent on the HML/PRD topology being decided — a topology dependency, not a pending owner decision on the rule.

With this approval, Q1–Q11 (including all Q8, Q9 and Q10 subpoints) and the P1 proposals without a Q code are decided as recorded in the register. The implementation gate nevertheless remains closed. Remaining blockers: the P2 operational/UX items and the step-3 domain decisions (Person/membership/credits scope, collection TitleType eligibility, Genre taxonomy and dashboard metrics).

## P2 operational/UX proposals prepared for owner approval — 2026-12-12; approved by the owner (2026-12-12)

**Status: APPROVED BY THE OWNER on 2026-12-12 — owner decisions.** At the owner's request on 2026-12-12, proposals for the P2 operational/UX items were prepared and recorded in the register (`docs/architecture/domain-closure-proposal.md`, section I, “P2 operational and UX items — approved by the owner (2026-12-12)”), and the owner approved them the same day; they are summarized below with their approved content unchanged, and the approval is also recorded in the following section. Nothing here authorizes schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure by itself, and the implementation gate remains closed until the step-3 domain decisions are approved.

- **P2-13 (transitions):** create always as `Draft` (including agent-loaded records); `Draft` → `Published` with publication validation (structural invariants block, Q6 warnings and unpublished related records warn and need explicit Admin confirmation); `Published` → `Archived`; `Archived` → `Published` with revalidation; no unpublish, no `Draft` → `Archived`, no `Archived` → `Draft`; editing a Published record is an in-place, immediately public correction with optimistic concurrency and full audit, no draft revision copy in V1; state changes are per record and never cascade to related records; soft-delete/merge remain orthogonal (P1-C).
- **P2-14 (User write permissions):** full Visitor/User/Admin matrix in the register — User writes only own ratings, own collection/observations, own public comments and reports, reads own reports; Admin additionally owns catalog CRUD/lifecycle, moderation, report review, audit/access logs, settings and role assignment; Admin uses User capabilities only as itself, never edits another user's rating/private collection/comment text, no impersonation; ownership violations answer as not-found; suspended accounts keep Visitor-level read and lose writes.
- **P2-15 (audit/access-log screens):** audit explorer with period/actor/entity/operation/outcome/correlation filters, redacted before/after diff detail, per-record History tab, filter-bound CSV/JSON export (large exports as background jobs, every export audit-logged), integrity/checkpoint status panel; access statistics dashboard with the approved Q10 metrics and filters, raw-log explorer with masked IP/User-Agent revealed per row by audit-logged click, aggregate export allowed and raw export reason-bound and audit-logged; privacy/retention settings screen editable only within approved bounds, audit retention read-only, trusted-proxy CIDRs disabled until HML/PRD topology is decided.
- **P2-16 (last-modified display):** Admin header shows last-modified and created timestamp/actor with actor-type rendering (human/Admin display name, `Agent: {name}` with execution reference, `Integration: {name}`, `System job: {name}`, “Former user” after anonymization), sourced from the latest successful audit event, compound-operation label linking to History; public pages show only “Last updated {date}” without actor; seed/imported records show “Imported”.
- **P2-17 (comments/reports detail):** maintains explicitly the dedicated document's initial proposals (2,000/1,000/2,000 character limits, plain text in V1, §8 status models) and completes them: comment fields/formatting (trimmed plain text, line breaks, max 3 auto-linked URLs, edited marker), newest-first ordering with oldest option, page size 20 cursor pagination; author edit/delete with moderated comments keeping the author's slot until Admin restores/releases; moderation states `Visible`/`Hidden`/`Removed` with reason categories; comment-report and catalog-report states/transitions, reason categories, duplicate linking without public counts, target coverage updated to the recording-aware model (`TitleFormat` out; Release/ReleaseMedium/Track/Recording/RecordingVersion in); “My reports” feedback, in-app notifications only, no formal appeal in V1 (new evidence or one reconsideration request); Admin-configurable rate limits (comments 5/hour, 20/day; reports 3/hour, 10/day; new-account caps); retention/account-deletion/privacy rules preserving audit history with anonymization.
- **P2-18 (Draft/Archived visibility, coordinated with P2-13):** `Published` is the only public state for Visitor/User across pages, search, lists, dashboard, rankings, sitemaps and API, with public-only counts/aggregates; Draft/Archived are Admin-only and answer not-found publicly with no existence leak; unpublished related records are omitted from public pages (Track positions keep honest gaps); new ratings/comments/collection/reports only on Published targets, existing community data preserved but hidden/excluded from aggregates while the target is not Published and restored on republish; merged IDs redirect to the survivor and inherit its visibility.

The owner approved the P2-13 to P2-18 proposals on 2026-12-12 (see the following section). Remaining blockers: the step-3 domain decisions (Person/membership/credits scope, collection TitleType eligibility, Genre taxonomy and dashboard metrics).

## Owner approval — P2 operational/UX items (P2-13 to P2-18) (2026-12-12)

The owner approved the P2-13 to P2-18 proposals on 2026-12-12. They are now owner decisions, recorded in `docs/architecture/domain-closure-proposal.md` ("P2 operational and UX items — approved by the owner (2026-12-12)"), superseding the "pending owner approval" status recorded in the preceding section:

- **P2-13 (transitions):** Draft/Published/Archived transition graph, publication validation, in-place editing of Published records, per-record state changes with no cascading, and soft-delete/merge remaining orthogonal, as approved in the register.
- **P2-14 (User write permissions):** the full Visitor/User/Admin permission matrix and the additional rules (Admin uses User capabilities only as itself, no impersonation, ownership violations answer as not-found, suspended accounts keep Visitor-level read and lose writes), as approved in the register.
- **P2-15 (audit/access-log screens):** audit explorer, per-record History tab, filter-bound export, integrity/checkpoint panel, access statistics and raw-log explorer with masked reveal, and the privacy/retention settings screen within approved bounds, as approved in the register.
- **P2-16 (last-modified display):** Admin header actor-type rendering sourced from the latest successful audit event, public pages showing only "Last updated {date}", and seed/imported records showing "Imported", as approved in the register.
- **P2-17 (comments/reports detail):** the maintained text limits, plain text in V1 and status models, completed by the approved comment/report fields, ordering, pagination, moderation and report states/transitions, duplicate handling, reporter feedback, rate limits, retention, account-lifecycle and privacy rules, as approved in the register.
- **P2-18 (Draft/Archived visibility):** `Published` as the only public state, Draft/Archived Admin-only with not-found public responses, unpublished related records omitted publicly, community data following target visibility, and merged IDs redirecting to the survivor, as approved in the register.

With this approval, Q1–Q11 (including all Q8, Q9 and Q10 subpoints), the P1 proposals without a Q code and the P2 operational/UX items (P2-13 to P2-18) are decided as recorded in the register. The implementation gate nevertheless remains closed. Remaining blockers: the step-3 domain decisions (Person/membership/credits scope, collection TitleType eligibility, Genre taxonomy and dashboard metrics). Nothing in this approval authorizes schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure by itself.


## Step-3 domain proposals prepared for owner approval — 2026-12-12; approved by the owner (2026-12-12)

**Status: APPROVED BY THE OWNER on 2026-12-12 — owner decisions.** Prepared at the owner's request on 2026-12-12, approved by the owner the same day, and recorded in full in `docs/architecture/domain-closure-proposal.md` ("Step-3 domain decisions — approved by the owner (2026-12-12)"); summarized below with their approved content unchanged, and the approval is also recorded in the following section. The implementation gate remains not released; see the gate reassessment in the following section. Summary:

- **3.1 Person/membership/credits:** Person fields `birth_name` (required), Q6 partial `birth_date`/`death_date`, `birth_place_text`/`death_place_text` with normalized search key plus ISO country codes, optional `biography_summary` (5,000 chars); no Place entity, no stored `is_living`, no nationality/occupation in V1. `person.artist_id` nullable with partial unique index (one-to-one both ways; earlier proposal maintained), with explicit link/unlink/replace/rename/delete lifecycle and no identity merge by linking. `LineUpMember` remains the only official-membership fact in V1 (earlier proposal maintained); unknown formation uses an undesignated Line-up. `Role` gains canonical name/slug/category/description/display order/is_active plus a `role_contexts` applicability join (`line_up_member`, `title_credit`, `song_credit`, `recording_credit`) and an extended seed vocabulary. Credits carry optional `credited_as`/`credit_detail`/`display_order`, unique per target + Person + Role + normalized detail. No Artist-level Title/Song credit in V1 (collaboration Artist identity; featured performers via `TrackArtist`/`RecordingArtist`); new `RecordingCredit` approved for performance-specific credits, authoritative for that Recording when present, never auto-copied to/from `SongCredit`; `ReleaseCredit`/`TrackCredit` remain not approved/deferred. Provenance: typed `Source`/`Evidence` with aspect, stance, categorical confidence and review status; earlier at-least-one-evidence proposal maintained as a publish warning with internal unverified flag, not a manual-CRUD save blocker; agent-ingested facts require evidence before approval; disputed/rejected evidence retained; public References list, excerpts Admin-only. Person/Artist aliases in typed tables with alias types, optional Q6 validity dates, Q7-style normalization, unique per owner, cross-owner ambiguity flagged, canonical-name collision only with Admin override and note, search ranking canonical > alias > partial, no automatic merge.
- **3.2 Collection eligibility:** eligibility flags on the administered `TitleType` catalog (`is_collection_eligible`, separate `is_rating_eligible`, new types default ineligible). Seed types album, EP, single, compilation, live album, soundtrack, demo, box set, other; all except `other` collection-eligible at seed, compilation only for curated Titles meeting inclusion policy and the one-Artist rule. Only Published Titles can be added; existing entries preserved/labelled if a Title or type later becomes ineligible. Private `observations`: optional plain text, trimmed, maximum 2,000 characters, empty stored as NULL.
- **3.3 Genre taxonomy:** flat administered catalog with optional parent, maximum depth two, stable slug, deactivate instead of delete. Seed roots Classic Rock, Hard Rock, Heavy Metal, Progressive Rock, Blues Rock, Folk Rock, Psychedelic Rock, Southern Rock, Glam Rock, Punk Rock, Alternative Rock, Arena Rock, with metal/prog/alternative/punk subgenres (NWOBHM, Thrash, Death, Black, Doom, Power, Progressive Metal, Glam Metal, Grunge, etc.); Classic/Hard/Heavy are overlapping roots expressed by multi-tagging, not hierarchy. Typed `genre_aliases` with Q7-style normalization/collision rules. No direct `ArtistGenre` in V1 (derived from Published Titles); no `RecordingGenre` in V1. Filter control: searchable multi-select chips, OR/AND toggle with OR default, parent selection includes subgenres by default with an explicit toggle, distinct-record counts.
- **3.4 Dashboard metrics:** beyond the approved Top 10s, Published-only catalog totals (Artists, People, Titles by type, Songs, Releases, Recordings), community totals, rating distribution by score, most-collected Titles above a 5-collector privacy minimum, most-commented records, latest additions, Titles by decade, top Genres by distinct Published Title count; every indicator labelled with its population and drilling down to its filtered set. Filter dimensions Genre (direct and contextual kept distinct), TitleType, Artist, decade/year range, minimum VoteCount and text search, with explicit per-type applicability. Sections expand in place to 25 rows with full-page drill-down; state in the URL. Authenticated users may persist dashboard preferences (resettable); Visitors keep URL/session state only. Top 10 always ranks by the approved arithmetic average; full ranked pages additionally allow sorting by average, VoteCount, name or year. Live refresh never reorders a list mid-interaction.

The owner approved the step-3 proposals (3.1–3.4) on 2026-12-12 (see the following section). Nothing here authorizes schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure by itself.

## Owner approval — step-3 domain decisions (2026-12-12)

The owner approved the step-3 proposals on 2026-12-12: 3.1 Person/membership/credits scope, 3.2 collection TitleType eligibility, 3.3 Genre taxonomy and 3.4 dashboard metrics, as summarized in the preceding section and recorded in full in `docs/architecture/domain-closure-proposal.md`. With this approval, Q1–Q11 (including all Q8, Q9 and Q10 subpoints), the P1 proposals without a Q code (P1-A to P1-D), the P2 operational/UX items (P2-13 to P2-18) and the step-3 domain decisions are decided as recorded in the register; the domain-decision blockers are cleared.

> **Post-merge note (2026-12-12):** items (3) exact-SHA CI evidence and (4) PR #4 Draft/review/ready in the reassessment below were resolved later on 2026-12-12 and are superseded by the post-merge reassessment at the end of this file; the text below is retained as history.

**Implementation gate — NOT released (reassessed 2026-12-12):** the step-3 domain decisions (3.1 Person/membership/credits, 3.2 collection TitleType eligibility, 3.3 Genre taxonomy, 3.4 dashboard metrics) were **approved by the owner on 2026-12-12** (see above). With this approval, the domain-decision blockers recorded in the register are cleared: P0 contradictions reconciled, Q1–Q11 decided (including all Q8/Q9/Q10 subpoints), the P1 proposals without a Q code (P1-A to P1-D) approved, the P2 operational/UX items (P2-13 to P2-18) approved, and the step-3 decisions approved. This approval does not by itself release implementation: the owner has not explicitly authorized starting schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure, and separate recorded gates remain: (1) Auth-Gateway integration gates — validate the proposed `AuthGateway.Bff` public API in a compiled consumer sample; real-browser Blazor and antiforgery/cookie tests; exact OIDC client configuration/scopes/audience; durable BFF session/ticket storage and Data Protection; cookie/CSRF/topology; logout/revocation alignment; and the public-registration policy for Rockpedia, which remains open; (2) final local validation of the scaffold — Aspire startup and container health/readiness, browser access to Blazor WebAssembly and same-origin API routing, PostgreSQL runtime readiness/migrations/persistence across container restarts, authentication integration with Auth-Gateway, per-application PostgreSQL least-privilege provisioning in the integrated AppHost, and real user workflows/end-to-end tests; (3) exact-SHA CI evidence for the current head — prior build/image-build evidence must not be attributed to later SHAs, and check runs for the pre-approval head `2c13b5b6` could not be verified through the GitHub connector on 2026-12-12 (403, resource not accessible by integration), so no CI pass is claimed for it or for the commits recording this approval; (4) PR #4 remains Draft/open against `master`, its description and review focus were updated on 2026-12-12 to reflect the decisions now recorded, and no reviews or comments are recorded on it — obtain review and an explicit owner decision to mark it ready and/or merge. Production-only dependencies also remain: joint HML/PRD hosting/domains/reverse-proxy/TLS/registry/CI-CD/deployment decisions across AI-Gateway, Auth-Gateway and Rockpedia; production trusted-proxy CIDR values; and the Q10 privacy/legal review before enabling production access logging with full IP addresses. Do not create or modify schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure until the owner explicitly releases the implementation gate and the integration/validation gates relevant to the slice in question are satisfied.

## B1 documentary reconciliation pass — 2026-12-12

At the owner's approval, a label/header reconciliation pass was executed on `foundation/architecture` (documentation only; no decision reopened, no code/schema/migration/infra change, PR #4 neither marked ready nor merged). It corrected stale "pending/open/proposal" labels that contradicted the recorded decisions in `AGENTS.md`, `README.md`, `docs/architecture/domain-closure-proposal.md`, `docs/architecture/relational-model-proposal.md`, `docs/architecture/domain-model.md`, `docs/architecture/title-release-song-recording.md` and this file, including the Q1 "OPEN" labels in `domain-model.md` that the register had incorrectly recorded as already corrected. Historical sections were marked as history/superseded and retained, not deleted. The implementation gate remains not released for the reasons in the gate reassessment above.

## PR #4 review, CI evidence and merge — 2026-12-12

After the B1 reconciliation pass above, the remaining PR-level conditions were
closed on 2026-12-12 with the owner's explicit authorization at each step:

- Exact-head CI evidence: `validate-dev-scaffold.yml` already contained
  `workflow_dispatch`, but GitHub only offers manual dispatch once the workflow
  file exists on the default branch. Push validation was extended to `master`
  in commit `bcd7be01` ("ci: validate pushes to master", edited via the GitHub
  web interface because the GitHub App lacks the `workflows` permission), and
  run #323 of "Validate Rockpedia development scaffold" passed on that exact
  head (`dotnet-build` and `docker-build`; build/image evidence only, not
  runtime validation).
- Formal review: a comment review was posted on PR #4 recording the review
  findings, with B1 and exact-head CI marked resolved and the remaining
  findings/gates listed. No approval was recorded in the owner's name.
- Ready and merge: the owner explicitly authorized marking PR #4 ready and
  merging it, accepting that the implementation gate remains closed. PR #4,
  "Establish Rockpedia architecture foundation", was merged into `master` on
  2026-12-12 (merge commit `5f48cfb8`); the `foundation/architecture` branch
  was not deleted.

**Implementation gate — still NOT released (reassessed 2026-12-12, post-merge):**
the architecture foundation is now on `master`, and the domain-decision
blockers remain cleared (P0 reconciled; Q1–Q11 including Q8/Q9/Q10 subpoints;
P1-A to P1-D; P2-13 to P2-18; step 3). The merge does not authorize
implementation. Remaining gates: (1) Auth-Gateway integration gates — validate
the proposed `AuthGateway.Bff` public API in a compiled consumer sample;
real-browser Blazor and antiforgery/cookie tests; exact OIDC client
configuration/scopes/audience; durable BFF session/ticket storage and Data
Protection; cookie/CSRF/topology; logout/revocation alignment; public-
registration policy for Rockpedia still open; (2) final local validation of
the scaffold — Aspire startup and container health/readiness, browser access
to Blazor WebAssembly and same-origin API routing, PostgreSQL runtime
readiness/migrations/persistence across container restarts, authentication
integration with Auth-Gateway, per-application PostgreSQL least-privilege
provisioning in the integrated AppHost, real user workflows/end-to-end tests.
Per the owner's instruction on 2026-12-12, everything requiring the owner's
local machine is grouped into a final phase, after everything that can be
done remotely with the owner's approvals. Production-only dependencies also
remain: joint HML/PRD hosting/domains/reverse-proxy/TLS/registry/CI-CD/
deployment decisions across AI-Gateway, Auth-Gateway and Rockpedia;
production trusted-proxy CIDR values; and the Q10 privacy/legal review before
enabling production access logging with full IP addresses. Do not create or
modify schema, migrations, endpoints, contracts, UI, agent runtime or
production infrastructure until the owner explicitly releases the
implementation gate and the integration/validation gates relevant to the
slice in question are satisfied.

## Open registration, sequencing and scoped construction release — 2026-12-12

Owner decisions recorded on 2026-12-12, after the PR #4 merge and the A1/A2
post-merge items:

- **Open registration via Auth-Gateway.** Rockpedia registration is open and
  happens through Auth-Gateway, the central identity platform. Which upstream
  providers are enabled behind Auth-Gateway is a usage/configuration decision
  of Auth-Gateway, not a Rockpedia construction decision; it does not change
  the Rockpedia application. This closes the previously open
  public-registration policy item. The integration contract is unchanged:
  Rockpedia is an OIDC consumer with a Rockpedia-owned confidential BFF,
  local user keyed by validated `iss` + `sub`, Rockpedia-owned local
  profile/roles/permissions, no parallel local login and no auto-link by
  email (see `docs/architecture/auth-gateway-integration-contract.md`).
- **Sequencing.** HML/PRD and delivery decisions (hosting, domains, reverse
  proxy, TLS, registry, CI/CD, deployment, production trusted-proxy CIDRs)
  are deferred to a final phase, after app construction; they have no
  importance at this stage. Everything requiring the owner's local machine —
  final local scaffold validation, Auth-Gateway runtime validation
  (compiled `AuthGateway.Bff` consumer sample, real-browser
  Blazor/antiforgery/cookie tests, OIDC end to end, logout/revocation) and
  end-to-end tests — is likewise grouped into that final phase.
- **Scoped construction release.** Construction is authorized to start now,
  in vertical slices, each with the owner's approval and green CI before
  merge, without depending on the owner's local machine. This is a scoped
  release for construction only: the implementation gate is **not** fully
  released. Authentication and protected writes remain closed until the
  Auth-Gateway validation in the final phase; anonymous/public reading may
  be built first, and Admin catalog writes stay fail-closed outside
  Development until then. Production infrastructure, deployment and
  production access logging (Q10 privacy/legal sign-off) remain gated as
  recorded above. No recorded domain decision is reopened by this release.

## Slice-2 owner answers — 2026-12-12

Owner answers to the seven open questions of the slice-2 plan (catalog core:
Artist, Line-up, Title, Song, `TitleSong`, `TitleType`), recorded on
2026-12-12. No recorded decision is reopened by these answers.

1. **Structural fields only in slice 2.** Descriptive fields (for example
   Artist biography/description, Title notes/artwork, Song descriptive data)
   are explicitly deferred to a dedicated next step and must not be
   forgotten; they enter by their own approved step, not silently.
2. **Undesignated Line-up name.** When the official line-up is undesignated,
   the default name is formed from the line-up's start date and end date
   (start date – end date).
3. **Audit table in slice 2.** The Q9 append-only `AuditEvent` table enters
   already in slice 2, so lifecycle transitions are audit-logged from the
   start (P2-13), instead of being born without audit as recorded debt.
4. **Merge columns later.** The P1-C merge columns (`merged_into_id`,
   `merged_at`, `merged_by`, `merge_reason`) are created only when the merge
   function exists, in the merge/redirect slice — not in slice 2.
5. **No lifecycle for `TitleSong`/`TitleType`.** Proposal accepted:
   `TitleSong` is an association and `TitleType` is an administered catalog
   with `is_active`; neither has its own Draft/Published/Archived lifecycle.
6. **Rating eligibility seed.** `is_rating_eligible` follows the same seed
   list as `is_collection_eligible` (step 3.2): album, EP, single,
   compilation, live album, soundtrack, demo and box set are eligible;
   `other` is not.
7. **Physical status column.** The physical lifecycle-state column is named
   `status` everywhere (values `draft`/`published`/`archived`).

Construction proceeds under the scoped release recorded above: vertical
slices with the owner's approval and green CI before merge, without depending
on the owner's local machine; authentication/protected writes, final local
validation, Auth-Gateway runtime validation and HML/PRD/delivery remain in
the final phase.

### Slice-2 PR 2.1 — structure and test projects (branch-local, not integrated)

Branch `feat/slice2-structure-tests`, based on `master` after the slice-2
owner answers were recorded. PR 2.1 adds only the empty, compiling project
structure for slice 2 — `src/Rockpedia.Domain`, `src/Rockpedia.Application`
(references Domain) and `src/Rockpedia.Infrastructure` (references
Application and Domain), plus xUnit test projects
`tests/Rockpedia.Domain.Tests`, `tests/Rockpedia.Application.Tests` and
`tests/Rockpedia.Infrastructure.Tests`, each with one trivial smoke test —
registered in `Rockpedia.slnx`. No entities, no schema/migrations, no
endpoints, no UI and no behavior change to Api/Web/AppHost. The
`validate-dev-scaffold` workflow is still build-only; adding a test job
requires a separate GitHub web-interface edit (the GitHub App lacks the
`workflows` permission) and is pending. This work is branch-local until the
PR is reviewed, CI is green on the exact head and the owner approves merge;
do not describe it as integrated before then.

### Slice-2 PR 2.1 integrated; repository public; PR 2.2 domain (branch-local)

Recorded 2026-12-12. This section supersedes the branch-local status of
PR 2.1 above: PR #7 (slice-2 structure and test projects, including the
`dotnet-test` CI job) was merged into `master` (merge commit `a4a1f9a5`)
after CI run #329 passed `dotnet-build`, `docker-build` and `dotnet-test`.
The repository was then made public with protections, PR #9 removed the
`pull_request` paths filter so validation runs on every pull request to
`master` (merge commit `688cbf91`), and PR #8 added the MIT `LICENSE`
(merge commit `25b640ba`, the `master` head PR 2.2 is based on).

Branch `feat/slice2-domain` carries PR 2.2, the domain step of slice 2,
authorized by the owner on 2026-12-12. Scope is `Rockpedia.Domain` plus
`Rockpedia.Domain.Tests` only: structural entities `Artist`, `LineUp`,
`Title`, `Song`, `TitleSong` and `TitleType`, the Q9 `AuditEvent` model,
Q6 `PartialDate`, and the P2-13 Draft/Published/Archived lifecycle with
soft-delete orthogonal to it. Already-decided rules applied: UUIDv7 ids,
physical `status` values, Title with exactly one Artist, `TitleSong`
default position `int > 0` (uniqueness enforced in the persistence step),
no own lifecycle for `TitleSong`/`TitleType`, undesignated Line-up default
name from start/end dates, Q8 differentiator shape (group assignment in
the use-case/persistence steps), Q6 chronology warnings that never block,
and the TitleType seed list with rating eligibility following collection
eligibility. No EF Core mapping, schema, migration, endpoint, UI,
authentication, descriptive fields or merge columns are included; those
remain in their own later steps. This work is branch-local until the PR
is reviewed, CI is green on the exact head and the owner approves merge;
do not describe it as integrated before then. No identity/OIDC contract
is affected by this slice.

## Slice 2 PR 2.3 — catalog persistence (branch-local, 2026-12-12)

Owner decision recorded for this step: the new catalog model uses its own
database named `rockpedia-db` to avoid conflicting with the database the
owner already has; the legacy Api stays untouched on the existing
`rockpedia` database. A separate `catalog` schema and renaming the legacy
database were considered and superseded by this decision the same day.

Branch `feat/slice2-persistence` from `master` (`3adbfc9c`) adds, in
`Rockpedia.Infrastructure`: `CatalogDbContext` (EF Core + Npgsql 11.0.0)
with per-entity configurations using explicit snake_case names; tables
`artists`, `line_ups`, `titles`, `songs`, `title_songs` and `title_types`
in the default schema of `rockpedia-db`, plus `audit.audit_events` in the
Q9 `audit` schema; initial migration `20261212180000_InitialCatalogCore`
with the nine-row `title_types` seed (`other` ineligible for collection
and rating, the rest eligible for both); migrations history in
`rockpedia-db`; design-time factory and `AddCatalogPersistence`
registration; AppHost creates `rockpedia-db` alongside the legacy
`rockpedia` database and passes its connection string to the Api as
`rockpedia-db` (not consumed yet). Constraints applied: FKs
RESTRICT/no cascade, physical `status` check, partial unique indexes
`WHERE NOT is_deleted`, TitleSong (Title, Song) and (Title,
default_position) uniqueness with position > 0, Q8 differentiator length
and partial uniqueness, Q6 partial-date/precision checks, Q9 audit checks
and history indexes (entity, actor, correlation, BRIN time/sequence).
No global soft-delete query filter, so Admin restore/merge can see
soft-deleted records; use cases filter explicitly. `PartialDate` now
exposes its stored `Value` for owned-type mapping.

Deferred explicitly, not forgotten: optimistic-concurrency token
(PostgreSQL `xmin` mapping needs no schema change and enters with the
use-case step), audit writer enforcement (append-only, hash chaining,
redaction), audit partitioning/restricted privileges, descriptive
fields, merge columns/function, endpoints, UI and authentication.

This work is branch-local until the PR is reviewed, CI is green on the
exact head and the owner approves merge; do not describe it as integrated
before then. No identity/OIDC contract is affected by this slice.

## Slice 2 PR 2.4 — Artist use cases (branch-local, 2026-12-12)

PR 2.3 above was integrated the same day: PR #11 merged with owner
authorization, merge commit `3f0e9391` on `master`, CI run 49029661160
green on head `cf378d85`; branch `feat/slice2-persistence` was not
deleted.

Owner decisions for this step (2026-12-12): Artist first as the reference
vertical slice, replicated to Line-up, Title, Song, TitleSong and
TitleType in following PRs after the owner reviews the pattern; and all
code identifiers in English, always — command, class, variable, object,
method, file and database names.

Branch `feat/slice2-use-cases` from `master` (`3f0e9391`) adds: Artist
commands (create as Draft, rename, publish, archive, republish,
soft-delete, restore) and queries (get by id, search by name with
deterministic pagination) in `Rockpedia.Application`, following P2-13
lifecycle and P2-14 visibility (public sees only Published; Admin also
Draft/Archived; soft-deleted never returned by queries; unpublished
records are not probeable by id). Writes require an explicit
`ActorContext` with Admin; there is no hidden system actor, and the
Auth-Gateway BFF supplies the context in the final phase. Typed results
(succeeded/not found/validation/conflict/forbidden) replace exceptions
for expected failures. Reusable infrastructure the other entities
inherit: Application ports (`IArtistStore`, `ICatalogUnitOfWork`), EF
implementations in Infrastructure, Q9 audit writer committing in the
same transaction as each mutation (before/after snapshots, sequence and
SHA-256 hash chaining serialized by a PostgreSQL advisory transaction
lock; failed attempts against existing records are audit-logged as
failed), and optimistic concurrency via the PostgreSQL `xmin` shadow
mapping on all catalog tables (migration
`20261212210000_ArtistUseCasesConcurrencyToken`, no schema change).
Tests: handler tests with fake ports and EF integration tests (audit
chain order/hash, visibility, failed-attempt logging, xmin mapping).

Outside this PR: the other five entities, endpoints, UI,
authentication, descriptive fields and merge. This work is branch-local
until CI is green on the exact head and the owner approves merge. No
identity/OIDC contract is affected by this slice.

## Slice 2 use-case replication — LineUp, Title, Song, TitleSong, TitleType (branch-local, 2026-12-12)

PR 2.4 above was integrated the same day: PR #12 merged with owner
authorization, merge commit `bf5c1d91` on `master`, CI run 49031284343
green on head `c315b86f`; branch `feat/slice2-use-cases` was not deleted.

Branch `feat/slice2-use-cases-replication` from `master` (`bf5c1d91`)
replicates the Artist reference pattern to the remaining slice-2
entities, all identifiers in English: LineUp commands/queries
(designated or undesignated with the start–end default name, Q6 partial
dates with chronology warnings that never block, Q8 differentiator,
P2-13 lifecycle, listing by Artist); Title commands/queries (exactly
one Artist, active TitleType required, publishing with an unpublished
Artist requires explicit Admin confirmation per P2-13 and does not
block, search by name/Artist); Song commands/queries (composition, no
Artist of its own); TitleSong association commands and ordered Title
listing (no own lifecycle; uniqueness conflicts are typed); TitleType
administration (snake_case code, eligibility, activate/deactivate,
soft-delete/restore; public listing shows active types only, new types
default to not eligible). Shared plumbing lives in
`CatalogUseCaseSupport` (Admin enforcement, audited commit, typed
conflicts, failed-attempt auditing); EF stores are in Infrastructure
`CatalogStores`. Integration tests cover the full catalog flow,
visibility, the unpublished-Artist confirmation and Q6 warnings.

This closes the slice-2 use cases. Outside: endpoints, UI,
authentication, descriptive fields and merge. Branch-local until CI is
green on the exact head and the owner approves merge. No identity/OIDC
contract is affected.

## Catalog API endpoints (branch-local, 2026-12-12)

The replication above was integrated the same day: PR #13 merged with
owner authorization, merge commit `27e6800b` on `master`, CI run
49032391706 green on head `b799f0a9`; branch not deleted. Slice 2 is
closed.

Owner rules restated and recorded for all new work (2026-12-12): all
code is written in English without exception — commands, classes,
variables, objects, methods, files, database names, comments, XML
docs, error messages and test names; and legacy code must not be
carried into the new version — new code is written fresh against the
decided architecture, without reusing, copying or migrating legacy
Api endpoints, models or patterns. The legacy stays untouched until
its retirement.

Owner decision for this step (2026-12-12): public reading plus writes
only in Development. Branch `feat/catalog-api-endpoints` from `master`
(`27e6800b`) adds fresh Minimal API endpoints under `/api/catalog/...`
for Artist, LineUp, Title, Song, TitleSong and TitleType, calling the
slice-2 handlers. Public reads run as a visitor and only see Published
records (P2-14; active TitleTypes only). Write endpoints use a
development Admin actor and only work in the Development environment;
outside Development they fail closed with 404 (existing host trap plus
an endpoint guard) until Auth-Gateway authentication lands in the
final phase. Typed use-case results map to HTTP 200/201, 400, 403,
404 and 409 with ProblemDetails. The Api registers
`AddCatalogApplication` and `AddCatalogPersistence` only when the
`rockpedia-db` connection string is present. Endpoint tests
(`Rockpedia.Api.Tests`, WebApplicationFactory with in-memory catalog
database) cover Development writes, public visibility, production
fail-closed writes and the seeded TitleType list.

Outside: UI, real authentication, descriptive fields, legacy removal.
Branch-local until CI is green on the exact head and the owner
approves merge. No identity/OIDC contract is affected.

## Person/credits slice (branch-local, 2026-12-12)

The catalog API endpoints above were integrated the same day: PR #14
merged with owner authorization, merge commit `da77c6d7` on `master`,
CI run 49038281516 green on head `9d22a14b`; branch not deleted.

Owner answers for this slice (2026-12-12): Source/Evidence is out of
this slice (the approved rule already treats evidence as a publish
warning, not a save blocker, so credits and memberships enter without
registered sources for now); Person is structural only now — required
`birth_name`, optional one-to-one Artist link, lifecycle and
soft-delete — and the descriptive fields (birth/death dates and
places, biography summary) come in a future step together with the
other entities' descriptive fields, not forgotten. RecordingCredit,
Genre and UI remain out.

Branch `feat/person-credits` from `master` (`da77c6d7`) implements the
step-3.1/P1-D/Q7 scope end to end, following the slice-2 patterns:
Domain (`Person`, administered `Role` with `role_contexts`
applicability and `RoleAlias`, `LineUpMember` with own Q6 dates plus
`LineUpMemberRole`, `TitleCredit`/`SongCredit`,
`PersonActivityType`/`PersonActivityPeriod`, `PersonDefaultRole`,
typed `PersonAlias`/`ArtistAlias`, Q7 `NameNormalization`),
persistence (snake_case plural tables, UUIDv7, partial unique indexes
`WHERE NOT is_deleted`, RESTRICT foreign keys, xmin concurrency,
migration `20261212220000_PersonCredits` with fixed-UUIDv7 seeds: the
30-Role extended vocabulary with 95 context rows and the 5 activity
types), Application use cases (Admin-only writes, public queries
Published-only, typed results, Q9 audit in the same transaction, Q6
chronology warnings never blocking, Role/context applicability
validation, alias collision rules with Admin override plus note) and
Api endpoints under `/api/catalog/...` (public reads, Development-only
writes failing closed with 404 elsewhere). All code in English; no
legacy code carried over.

Implementation choices where the decided documents leave the shape
open (not owner decisions): association rows (`role_contexts`,
`line_up_member_roles`, `person_default_roles`) are soft-deleted like
`title_songs` rather than physically deleted, keeping history
auditable, with uniqueness among live rows; `LineUpMember` is an
entity with soft-delete because it carries its own dates and roles;
credit uniqueness stores `normalized_credit_detail` (empty string when
absent) so the partial unique index enforces target + Person + Role +
normalized detail; Role category/context and alias-type values are
stored as their physical strings with check constraints; seed context
applicability extends the approved starter vocabulary by the same
pattern (performance Roles in all four contexts except backing vocals
without `line_up_member`; composer/lyricist song-only; arranger and
orchestrator title+song; production and technical Roles
title+recording), including `recording_credit` rows seeded now so the
future Recording slice needs no re-seed; public membership/credit
lists additionally omit rows whose Person is not Published; alias
canonical-collision checks compare against live same-type canonical
names loaded through the store.

Outside: Source/Evidence, descriptive fields, RecordingCredit,
Genre, rating/collection, UI, real authentication, merge. Branch-
local until CI is green on the exact head and the owner approves
merge. No identity/OIDC contract is affected.

## Genre slice implemented on branch — 2026-12-12

At the owner's request on 2026-12-12 (choosing Genre as the next slice
after the Person/credits merge, PR #15, merge commit `7cd34f7a`), the
Genre slice (step 3.3) was implemented end to end on branch
`feat/genre`: Domain (`Genre` administered catalog with canonical name,
Q7-normalized name, stable slug, optional `parent_genre_id` with
maximum depth two, display order, `is_active` deactivate/reactivate,
soft-delete; typed `GenreAlias`; independent `TitleGenre`/`SongGenre`
associations — no `ArtistGenre`, no `RecordingGenre`), persistence
(tables `genres`, `genre_aliases`, `title_genres`, `song_genres`,
partial unique indexes `WHERE NOT is_deleted`, RESTRICT foreign keys,
xmin concurrency, migration `20261212230000_Genre` with fixed-UUIDv7
seeds: the 12 approved roots plus the 24 named metal/progressive/
alternative/punk subgenres, 36 rows), Application use cases
(Admin-only writes, public reads of active genres only, typed results,
Q9 audit, depth/cycle validation, alias collision rules with Admin
override plus note, inactive genres not assignable), genre filtering
on Title search (direct `TitleGenre`) and Song search (direct
`SongGenre` only, never Title-context): multiple genres OR by default,
AND on request, selected parent includes subgenres by default with a
toggle to exclude; and Api endpoints under `/api/catalog/genres`
(+ aliases), `/api/catalog/titles/{id}/genres`,
`/api/catalog/songs/{id}/genres`, `/api/catalog/title-genres`,
`/api/catalog/song-genres` and `/api/catalog/genre-aliases` (public
reads, Development-only writes failing closed with 404 elsewhere;
search endpoints accept `genreIds`, `matchAllGenres` and
`includeSubgenres`). All code in English; no legacy code carried over.

Implementation choices where the decided documents leave the shape
open (not owner decisions): genre alias types are `synonym`,
`abbreviation`, `expanded_form`, `former_name`, `other`; association
rows are soft-deleted like `title_songs` with uniqueness among live
rows, and re-adding a soft-deleted assignment restores it; a genre
with live subgenres cannot be soft-deleted or become a subgenre
itself (deactivate or reparent first); public Title/Song genre lists
omit inactive genres and require the target to be Published; explicit
genre-id filtering still matches inactive genres' existing assignments
(the filter is by identity, assignment is what inactivity blocks);
seed display order follows the step-3.3 listing order (roots first,
then subgenres grouped by parent).

Outside: the UI filter control (chips), dashboard metrics/counts,
Artist-level genre derivation endpoints, RecordingGenre, rating/
collection, real authentication, merge. Branch-local until CI is
green on the exact head and the owner approves merge. No
identity/OIDC contract is affected.

## Release/Recording slice implemented on branch — 2026-12-12

Owner answers for this slice (2026-12-12): `RecordingCredit` is
included now that Recording exists; Release carries only an optional
edition name, an optional Q6 partial release date and an optional ISO
country code, with label, catalog number and barcode deferred to the
descriptive-fields step. Implemented on `feat/release-recording`
(branch-local, not integrated): Recording (one Song, optional display
name, lifecycle), RecordingArtist and TrackArtist joins (Q11),
RecordingVersion with exactly one default (P1-B), RecordingCredit in
the `recording_credit` role context, Release (multi-Title, no required
Artist), ReleaseTitle, ReleaseFormat administered catalog seeded with
the formats named in the documents (LP, CD, cassette/K7, SP) plus
digital and other (6 rows, fixed UUIDv7 ids), ReleaseMedium (ordered,
exactly one format, optional identifier) and Track (position unique
within its medium, source Title plus specific RecordingVersion, bonus
tracks as Track-only rows per Q5). Persistence: tables `recordings`,
`recording_artists`, `recording_versions`, `recording_credits`,
`release_formats`, `releases`, `release_titles`, `release_media`,
`tracks`, `track_artists`; partial unique indexes, RESTRICT foreign
keys, composite foreign keys so a Track's Title belongs to the Release
owning its medium (P1-A, redundant `tracks.release_id`), xmin
concurrency, migration `20261213000000_ReleaseRecording`. Application
use cases (Admin-only writes, public reads Published-only with
unpublished related records omitted, typed results, Q9 audit) and Api
endpoints under `/api/catalog/recordings` (+ artists, versions,
credits), `/api/catalog/songs/{id}/recordings`,
`/api/catalog/recording-versions`, `/api/catalog/recording-credits`,
`/api/catalog/release-formats`, `/api/catalog/releases` (+ titles,
media), `/api/catalog/release-media` (+ tracks) and
`/api/catalog/tracks` (+ artists); writes Development-only, failing
closed with 404 elsewhere. All code in English; no legacy code
carried over.

Implementation choices where the decided documents leave the shape
open (not owner decisions): pure association rows
(`recording_artists`, `release_titles`, `track_artists`) follow P1-A
literally — no `is_deleted`, hard-deleted on removal, audit preserves
history — unlike the soft-deleted association rows of earlier slices;
creating a Recording creates its default `Original` version in the
same transaction; the default version cannot be soft-deleted (set
another default first, which swaps atomically); version kinds are
`original`, `mix`, `edit`, `remaster`, `other`; Recording publication
and republication require at least one Artist, and the last Artist of
a Published Recording cannot be removed; Release publication and
republication require at least one Title and at least one Artist on
every live Track, zero Titles/media remain allowed in Draft, and the
last Artist of a Track in a Published Release cannot be removed;
removing a ReleaseTitle is blocked while Tracks reference that Title;
public tracklists omit tracks whose Title or Recording is
unpublished; Release search matches the edition name only.

Outside: label/catalog number/barcode and other descriptive fields,
Source/Evidence, ReleaseCredit/TrackCredit (not approved), rating/
collection, UI, real authentication, merge. Branch-local until CI is
green on the exact head and the owner approves merge. No
identity/OIDC contract is affected.

## Catalog UI slice — branch `feat/catalog-ui` (2026-12-12, branch-local)

Owner answers (2026-12-12): everything in English, code and UI text;
localization to other languages is a future branch; administration is
complete CRUD for all catalog entities in this slice.

Implemented on `feat/catalog-ui` from master `e22c437e`: MudBlazor
9.15.0 (net11.0 target verified in the package), theme/providers,
drawer navigation, approved logo in the app bar; typed
`CatalogApiClient` over the same-origin `/api/catalog/...` endpoints
with ProblemDetails surfacing and a clear message when writes are
rejected with 404 outside Development. Public pages: dashboard home
(Published totals from server-side search counts with drill-down;
purpose-built dashboard aggregation remains future work per
AGENTS.md), Artists/Artist detail (line-ups, members, aliases,
titles), Titles with genre filter (OR/AND, include subgenres) and
detail (tracklist, credits, genres), Songs with genre filter and
detail (credits, genres, recordings), People/detail (activity,
default roles, aliases, linked artist), Genres tree, Releases/detail
(titles, media, tracks), Recording detail (artists, versions,
credits). Admin pages under `/admin` (labeled Development-only) with
full CRUD: artists (+aliases, line-ups, members, member roles),
titles (+tracklist positions, credits, genres, unpublished-artist
publish confirmation), songs (+credits, genres), people
(+link/replace/unlink artist, aliases, activity periods, default
roles), roles (+contexts, aliases), title types (+eligibility),
genres (+parent, aliases), release formats, activity types,
releases (+titles, media, tracks, track artists), recordings
(+artists, versions with set-default, credits). Lifecycle actions
publish/archive/republish/restore/delete with delete confirmation.

Implementation choices (not owner decisions): legacy Shared.UI pages
removed, not reused; new UI lives in Rockpedia.Web; admin lists show
published records because catalog reads are visitor-scoped, and a
newly created draft stays in the editor panel for publishing; no
bUnit test project (none existed for Web). Outside: authentication
UI (Auth-Gateway final phase), localization, dashboard aggregation
read models, rating/collection. Branch-local until CI is green on
the exact head and the owner approves merge. No identity/OIDC
contract is affected.

### Owner correction — one interface, edit visibility only (2026-12-12)

Before merge, the owner corrected the UI shape: Admin, regular user
and Visitor use the SAME pages, routes and endpoints; the only
difference is what is editable/shown — edit buttons and CRUD
visibility. There is no separate `/admin` area. The branch was
refactored accordingly before merge: the former admin pages became
editor components (`Components/Editors/*Editor.razor`) embedded in
the corresponding public list/detail pages inside an
`AdminModeSection`; administered catalogs gained regular read pages
(`/roles`, `/title-types`, `/release-formats`, `/activity-types`,
plus `/recordings`) shown in navigation for everyone, with CRUD only
in admin mode. Until Auth-Gateway authentication, admin mode is a
toggle in the app bar visible only in the Development environment,
backed by the single `CatalogPermissions` service
(`CanEditCatalog`); the future role check replaces the toggle there
without page changes. With admin mode off, no edit buttons render
anywhere. All functionality from the `/admin` version is preserved;
no API change.

## Rating/collection/comments slice — branch `feat/rating-collection-comments` (2026-12-12, branch-local)

Owner answers (2026-12-12): rating is 0 to 10 with half points,
canonical by Title, eligibility by TitleType
(`is_rating_eligible`/`is_collection_eligible`); comments on Title,
Artist and Song pages; private collection by Title with status
owned/wishlist plus an optional personal note. Regular users comment,
vote in the ranking and collect; Visitor is read-only; Admin moderates
comments. Same pages/routes for everyone — only action visibility
differs (owner correction from the UI slice).

Implemented on `feat/rating-collection-comments` from master `f566fd7`:
minimal local user (`users`: UUIDv7, nullable issuer + subject pair
unique among live rows, display name) anchoring user content until
Auth-Gateway login provides the real local user keyed by validated
iss + sub; `title_ratings` (user + Title unique among live rows, score
`numeric(3,1)` with a half-point check constraint in the domain and
the database), `collection_items` (owned/wishlist, personal note,
added-at) and `comments` (exactly one of title/artist/song foreign
keys enforced by domain and check constraint, body, visible/hidden
moderation state, edited-at). Migration
`20261213010000_RatingCollectionComments`. Application use cases with
`ActorContext.LocalUserId`; API under `/api/community/...` (public
rating summary, ranking with min-votes, visible comments; writes and
private collection reads Development-only with the development local
user, failing closed with 404 elsewhere; moderation as the development
Admin actor). UI on the same pages: Title detail rating panel
(average/count, rate/remove, collection status + private note),
shared comments section on Title/Artist/Song details (author
edit/delete, Admin hide/unhide/delete in admin mode), public
`/ranking` page and private `/collection` page;
`CatalogPermissions.CanInteract` gates regular-user actions
(Development until login), `CanEditCatalog` keeps gating catalog CRUD
and moderation. All code and UI text in English; no legacy code
carried over.

Implementation choices where the decided documents leave the shape
open (not owner decisions): rating/collection/comment removal is a
soft-delete (rating or collecting again restores the row, preserving
collection added-at); every community write is Q9-audited, moderation
included, but comment bodies and personal notes stay out of the audit
payload (presence/length only, per Q9 redaction); ratings and
collection require a Published Title of an eligible, active type;
comments require a Published target; the author still sees their own
hidden comments marked hidden, everyone else only visible ones, Admin
can list hidden ones for moderation; ranking covers Published,
rating-eligible Titles of Published Artists, ordered by average then
rating count; the development local user is provisioned on demand in
Development only with a fixed development issuer/subject.

Outside: real authentication and local-user provisioning from
Auth-Gateway (final phase), reports, comment replies/threads,
reactions, public collection sharing, descriptive fields,
Source/Evidence, merge. Branch-local until CI is green on the exact
head and the owner approves merge. No identity/OIDC contract is
affected; the local user is keyed by iss + sub as already contracted.

## Administrative reads slice — branch `feat/admin-reads` (2026-12-12, branch-local)

Owner choice (2026-12-12): fix the visitor-scoped-read limitation from
the UI slice — admin lists/editors could not see Draft/Archived
records, and a newly created Draft stayed only in the editor panel.

Implemented on `feat/admin-reads` from master `562b090`: every catalog
GET search/detail/related-list endpoint (39 routes: artists, line-ups,
titles, title songs, songs, persons, aliases, activity periods/default
roles, credits/members, genres and assignments, roles, title types,
person activity types, recordings/artists/versions/credits, release
formats, releases/titles/media/tracks) accepts
`includeUnpublished=true`. The parameter is honored only in
Development, where the read runs as the development Admin actor;
outside Development it is ignored and reads stay visitor-scoped
(Published only, P2-14), so unpublished records never leak and Draft
detail still 404s. The Application query handlers already took an
actor/visibility scope (Admin sees Draft/Published/Archived, never
soft-deleted; Visitor/User Published only, including unpublished
Persons in member/credit lists for Admin), so no handler change was
needed. Related-list DTOs gained the related record's status
(`personStatus` on members/credits, `artistStatus` on
recording/track artists, `titleStatus` on release titles,
`recordingStatus` on tracks) for status badges; main entity DTOs
already carried `status`.

UI: `CatalogApiClient` automatically appends `includeUnpublished=true`
to catalog GETs while admin mode is on, so editors, lists and detail
pages see Draft/Archived records on the same pages/routes; with admin
mode off reads are unchanged visitor reads. Toggling admin mode
reloads the page data (layout body keyed by admin mode). Dashboard
totals opt out and stay Published-only. Unpublished related records
(member/credit Person, recording Artist, release Title, track
Recording, artist Titles) show a status chip. Tests: application
visibility (archived hidden from User, visible to Admin; soft-deleted
hidden even from Admin) and API (Development sees Draft detail/search
with the parameter; Production ignores it and Draft stays hidden).

Outside: real Admin role from Auth-Gateway (final phase; the
Development gate is replaced by the role check then). Branch-local
until CI is green on the exact head and the owner approves merge. No
identity/OIDC contract is affected.

## Descriptive fields slice — branch `feat/descriptive-fields` (2026-12-12, branch-local)

Owner-approved set (2026-12-12), all optional; images/covers and
external links stay out. Artist: origin country code (ISO 3166-1
alpha-2, consistent with Release country code), origin city, formed
and ended Q6 partial dates, biography. Person: birth/death Q6 partial
dates and places, biography (no stored is-living flag). Title:
original release date (Q6, distinct from Release edition dates) and
description. Song: description. Release: record label, catalog
number, barcode (letters/digits/hyphens). Recording: recording date
(Q6) and recording location. Genre: description already existed
end-to-end; it is now capped at 5,000 characters like the other long
texts (biography/description maximum 5,000; short text 200; catalog
number 100; barcode 50).

Implemented on `feat/descriptive-fields` from master `7c43944`: domain
properties with shared `DescriptiveText` validation (blank becomes
null, short text whitespace-collapsed, long text trimmed keeping
paragraphs), definite-chronology warnings on Artist (ended before
formed) and Person (death before birth) that warn and never block
(Q6), EF configurations with partial-date check constraints and
migration `20261213020000_DescriptiveFields` (new nullable columns on
artists/persons/titles/songs/recordings/releases; genres.description
becomes varchar(5000)). Application results/commands carry the fields
(create commands accept them; new `Update*DetailsCommand` for Artist,
Person, Title, Song and Recording; Release create/update extended);
Q9 audit snapshots include the new fields with biography/description
audited by length only (Genre snapshot aligned). API: create requests
accept the fields and `PUT /api/catalog/{artists,persons,titles,songs,
recordings}/{id}/details` updates them (Development-only writes,
fail-closed 404 elsewhere, as before). UI on the same pages: editors
gain a descriptive-fields section in the edit panel (Release also in
the create form; other entities are created as drafts first, then
filled in), chronology warnings shown in the Artist/Person editors,
and detail pages display the fields only when present (Genre subgenre
descriptions now listed too). All code and UI text in English; no
legacy code carried over.

Outside: images/covers (storage decision pending), external links,
Source/Evidence, merge. Branch-local until CI is green on the exact
head and the owner approves merge. No identity/OIDC contract is
affected.

## Source/Evidence slice — branch `feat/source-evidence` (2026-12-13, branch-local)

Owner-approved design (2026-12-13): Source is an administered catalog
(title, type book/website/liner_notes/interview/other, optional
author/publisher, optional year, optional URL; active/deactivate like
the other administered catalogs, no lifecycle). Evidence links a Source
to one catalog fact — line-up membership, Title credit, Song credit,
Recording credit, or person activity period — with an optional note and
an optional locator inside the source (page/track/timestamp). Evidence
is optional everywhere; no fact is blocked for lack of a source. Same
pages/routes for everyone: evidence shows beside the fact on
Artist/Title/Song/Recording/Person details, Admin adds/removes it in
admin mode, and `/sources` is a public read page with CRUD in admin
mode.

Implemented on `feat/source-evidence` from master `05b07e2`: domain
`Source`/`Evidence` (exactly-one-target foreign keys enforced in the
domain and by the `ck_evidence_exactly_one_target` check constraint,
same shape as Comment; soft-delete/restore; URL must be absolute
http/https; year 1000–2100), EF configurations and migration
`20261213040358_SourceEvidence` (tables `sources` and `evidence`,
RESTRICT foreign keys to the five fact tables, xmin concurrency;
snapshot/designer kept in the existing hand-maintained style and
verified with `dotnet-ef migrations has-pending-model-changes`: no
pending changes). Application use cases in `Application/Sources`:
Admin-only writes with Q9 audit (evidence note audited by length only),
public reads of active sources, and evidence reads that require the
fact's parent record to be Published for non-Admin actors (P2-14), so
evidence never leaks Draft/Archived facts; deactivated sources hide
their evidence from public reads and reject new evidence until
reactivated. API under `/api/catalog/sources` (list/detail/evidence
reads public, `includeUnpublished=true` honored only in Development;
create/update/activate/deactivate/restore/delete Development-only,
fail-closed 404 elsewhere) and `/api/catalog/evidence` (list by
`targetType`+`targetId` public; add/update/restore/delete
Development-only). UI: public `/sources` page plus `SourcesEditor` in
admin mode (including the evidence citing the selected source), nav
entry, and a shared `EvidenceSection` component in a Sources column on
the Artist member, Title/Song/Recording credit and Person activity
period tables — citations render for everyone, add/delete controls only
in admin mode. All code and UI text in English; no legacy code carried
over.

Implementation choices where the design leaves the shape open (not
owner decisions): author/publisher is one optional field; evidence
removal is a soft-delete with restore; the same source may cite the
same fact more than once (different locators); evidence results carry
the source citation denormalized for rendering.

Outside: evidence for other fact kinds (aliases, genres, releases,
tracks), source merging/deduplication, obligation rules (evidence stays
optional), reports. Branch-local until CI is green on the exact head
and the owner approves merge. No identity/OIDC contract is affected.

## Dashboard aggregation implemented locally (2026-12-13, branch feat/dashboard)

Step 3.4 dashboard (owner-approved 2026-12-12; owner authorized
implementation 2026-12-13) built locally on `feat/dashboard` over
master `f42e2a4`; branch-local, not pushed, no PR/CI yet.

- Public `GET /api/catalog/dashboard` aggregates Published-only
  indicators server-side: catalog totals (Artists, People, Titles,
  Songs, Releases, Recordings), Titles by type, community totals
  (current ratings, visible comments, distinct collectors), rating
  distribution over the 0-10 half-point scale, Top Titles/Artists/
  Songs by arithmetic average with the approved tie-break (average,
  VoteCount, name, id), most-collected Titles above the 5-collector
  privacy minimum, most-commented records, latest published Titles,
  Titles by original-release decade (unknown years counted apart),
  and top Genres by distinct Published Title count with subgenres
  included in parents by default.
- Minimum votes: explicit `minVotes` wins; otherwise the approved
  2026-12-06 tier table applies from registered-user and global-vote
  counts. Settings UI/preview for tiers remains future work.
- Choices where the docs were silent or superseded: ratings are
  canonical by Title (2026-12-12), so the Song metric pools ratings
  of Published, rating-eligible Titles containing the Song via
  TitleSong (one vote per containing Title) and there is no separate
  Song rating distribution; the genre filter dimension applies to
  Title tags for Titles/Artists and to direct SongGenre for Songs;
  decade/year, TitleType and Artist dimensions apply through the
  pooled Titles for Artists/Songs; search matches the ranked record
  name. Exact registered-user counts stay out of the public payload.
- Home page is the dashboard: population-labelled cards/sections,
  ranked-list filters (search, genre, TitleType, decade, minimum
  votes) and expanded sections (10 to 25 rows) in the URL query
  string, drill-down links to lists/details. Aggregation runs in the
  Application handler over an untracked snapshot from Infrastructure;
  the snapshot boundary allows database-side GROUP BY later without
  changing the API. No custom JavaScript.
- Live refresh via PostgreSQL triggers/SignalR remains the deferred
  later phase: no triggers, outbox or hubs were created. Persisted
  dashboard preferences for authenticated users also remain future
  work (no login yet); Visitors keep URL state.
- Validation: full solution builds locally with the .NET 11 SDK
  (0 errors); a console harness exercised the aggregation (PASS).
  The vstest testhost still does not connect in this environment, so
  the new Application/API tests run in CI.

## Primary images implemented locally (2026-12-13, branch feat/images)

Owner decisions 2026-12-13: one primary image per Title (cover),
Artist (photo) and Person (photo); bytes on disk/volume behind an
abstraction so object storage can replace it in the final phase
without changing callers; upload Admin-only in Development, fail
closed elsewhere; display on the same pages. Gallery is future work.
Built locally on `feat/images` over master `6681289`; branch-local,
not pushed, no PR/CI yet. No identity/OIDC contract is affected.

- `catalog_images` metadata table: exactly-one owner FK
  (title/artist/person, RESTRICT, check constraint), one live primary
  per owner (partial unique indexes), storage key, content type, size,
  dimensions when the header carries them, optional credit/source
  note, uploaded by/at, soft-delete. Migration
  `20261213113634_CatalogImages` generated with dotnet-ef; snapshot
  kept in the existing manual style (+128 lines) and verified with
  `has-pending-model-changes`: no pending changes.
- `IImageStorage` port in Application; `LocalDiskImageStorage` in
  Infrastructure. Keys are content-addressed
  (`{sha256}.{jpg|png|webp}`) and strictly validated before touching
  the filesystem (no path traversal, no client-chosen names).
  Configured by `Images:StoragePath`, defaulting to
  `App_Data/images` under the Api content root (a Compose volume in
  the final phase). Identical uploads share one blob; replacing or
  deleting soft-deletes the metadata row and retains the bytes so
  restore stays possible — blob cleanup is future maintenance.
- Upload validation by magic bytes only: JPEG/PNG/WebP, declared
  content type must match the detected one, maximum 10 MB. Dimensions
  parsed from PNG IHDR, JPEG SOF and WebP VP8X/VP8L/VP8 headers.
- API `/api/catalog/images/{ownerType}/{ownerId}`: GET bytes public
  only while the owner is Published (P2-14),
  `includeUnpublished=true` reads as development Admin in Development
  and is ignored elsewhere; strong ETag from the content hash with
  `If-None-Match`/304 and revalidating cache headers (admin reads
  `private, no-store`); GET `.../metadata`; POST multipart
  upload/replace, PUT `.../credit`, DELETE — Development-only writes,
  404 elsewhere. Writes are Admin-only use cases with Q9 audit of
  metadata only, never the bytes.
- UI on the same pages: primary image with credit caption (or
  placeholder) on Title/Artist/Person details, thumbnails in the
  Title/Artist/Person lists, and a shared image editor
  (upload/replace/remove + credit field) inside the selected-record
  panel of the three editors in admin mode. All English; no legacy
  code carried over.
- Validation: full solution builds locally with the .NET 11 SDK
  (0 errors, including Web and the four test projects); a console
  harness over EF InMemory + real disk storage passed 11/11 (upload,
  draft hidden from visitor / visible to Admin, published read,
  byte round-trip, non-image rejection, replace keeping one live
  image, audit events, delete). New domain/application/storage/API
  tests run in CI (vstest testhost still does not connect here).

## Record merge implemented locally (2026-12-13, branch feat/record-merge)

Branch-local work on `feat/record-merge` over master `502dfca` (PR #24
merge); not pushed, no PR, not merged at the time of writing. P1-C
record merge, owner scope 2026-12-13: Artist, Person, Title and Song
only (Release, Recording and Line-up merges remain future work).

- `merged_into_id` nullable self-FK (RESTRICT, indexed, not-self check)
  on `artists`, `persons`, `titles` and `songs`; migration
  `20261213115314_RecordMerge` generated with dotnet-ef, snapshot kept
  in the existing manual style (+56 lines) and verified with
  `has-pending-model-changes`: no pending changes. The loser is
  soft-deleted with `merged_into_id` set; a merged record cannot be
  restored; earlier redirects follow when a survivor itself merges.
- One planner builds the plan shared by preview and execution, so the
  preview (per-relation repointed/deduplicated counts, conflicts,
  blockers) is exactly what executes, in one transaction with one Q9
  audit event carrying the full summary. Survivor fields never change
  (no field-level merge in V1); merging is not automatically
  reversible. The merge workspace loads every referencing table whole
  (rare Admin operation; filtered loading can replace it later without
  changing plan logic). FK inventory handled: Artist ← line-ups,
  titles, person link, artist aliases, recording/track artists,
  comments, images; Person ← line-up members, title/song/recording
  credits, activity periods, default roles, person aliases, images;
  Title ← title songs, title credits, title genres, release titles,
  tracks, ratings, collection items, comments, images; Song ← title
  songs, song credits, song genres, recordings, comments. Evidence
  follows deduplicated members, credits and activity periods.
- Deterministic conflict rules: duplicate joins keep the survivor-side
  row (loser-side soft-deleted, pure associations hard-removed);
  homonymous differentiated line-ups merge members/roles/evidence into
  the survivor line-up; title-song position collisions append after
  the survivor positions preserving loser order; the survivor primary
  image, rating and collection item win; duplicate aliases (including
  an alias equal to the survivor name) soft-delete; a person link held
  only by the loser person is removed with the loser (moving it in the
  same SaveChanges would race the one-to-one partial unique index) and
  the preview tells the Admin to relink the survivor afterwards. Blockers instead of
  guessing: both artists linked to live persons, both persons linked
  to different artists, titles with different owning artist or title
  type. Name differences and a Published loser merging into an
  unpublished survivor are preview warnings (redirect visibility
  inherits the survivor, P2-18).
- API: `POST /api/catalog/merge/preview` and `.../execute`,
  Development-only, 404 elsewhere (fail closed). Detail reads of a
  merged id return the payload with `mergedIntoId` naming the final
  survivor (chain-resolved), visible only when the survivor is visible
  to the caller; search already excludes the soft-deleted loser. UI:
  merge section in the selected-record panel of the four editors in
  admin mode (survivor is the selected record, duplicate picker,
  preview table with conflicts/blockers, confirm), and detail pages
  navigate to the survivor when `mergedIntoId` is present. Same pages
  for everyone; all English.
- Validation: full solution builds locally with the .NET 11 SDK
  (0 errors); a console harness over EF InMemory passed 14/14
  (title merge blocked by differing artist, artist/title/song/person
  merges executing through the real store and unit of work, rating /
  release-title / title-song / credit deduplication, position append,
  four merge audit events). New application tests (per-entity merge,
  conflicts, blockers, redirect visibility) and API tests
  (preview/execute/redirect/search/restore-refusal in Development,
  Production fail-closed) run in CI; the vstest testhost still does
  not connect in this environment.

## Audit explorer and access log implemented locally (2026-12-13, branch feat/audit-access-screens, not pushed)

Owner scope 2026-12-13: full audit explorer plus creating the Q10
AccessLog with its statistics screen; retention, anonymization and
trusted-proxy resolution stay in the final phase. Branch-local work on
`feat/audit-access-screens` over master `451d9a9`; not integrated, no
PR yet.

- Audit explorer (P2-15): Admin-only query use cases over the Q9
  `audit.audit_events` table with period/actor/actor-type/entity/
  entity-id/operation/outcome/correlation filters, paging, event
  detail with field-level redacted before/after diff (secret-looking
  keys masked again as defense in depth), per-record history, and
  hash-chain integrity verification (sequence contiguity, previous-hash
  linkage, row-hash recomputation, checkpoint = last sequence/hash).
  Filter-bound CSV/JSON export capped at 10,000 rows synchronously
  (background-job exports remain future work); every export is itself
  audit-logged as an `AuditExport` event carrying the filter summary.
- AccessLog created (Q10): append-only `audit.access_logs` (timestamp,
  method, route-template path, status, duration, nullable actor
  type/id, resolved IP, raw `X-Forwarded-For` stored separately,
  User-Agent, Referer, correlation id) with status/duration checks and
  time/path/status indexes; migration `20261213122900_AccessLog`
  generated with dotnet-ef, snapshot hand-kept in the existing manual
  style (+65 lines), `has-pending-model-changes`: no pending changes.
  Middleware records one row per `/api` request (health/non-API
  excluded), route template only (identifier segments normalized on
  unmatched routes), never bodies/credentials/query strings; resolved
  IP is the TCP peer and the forwarding header is stored uninterpreted
  until trusted proxies are configured in the final phase; a logging
  failure never breaks the request. Pre-auth actor is recorded only
  for Development mutations (development Admin), otherwise anonymous.
- Access screens data: statistics (totals, error/server-error counts
  and rate, average duration, by UTC day, top paths, by status;
  default last 30 days) and raw explorer with masked IP (IPv4 two
  octets, IPv6 two groups) and truncated User-Agent; per-row reveal
  returns full IP/forwarding header/User-Agent/Referer and is
  audit-logged as an `AccessLog` reveal event. Raw export with reason
  and the privacy/retention settings screen remain future/final-phase
  work, as do the retention job and anonymization.
- API: `/api/catalog/audit/*` (events, detail, history, integrity,
  export) and `/api/catalog/access/*` (statistics, logs, reveal),
  Development-only with the development Admin actor, 404 elsewhere
  (fail closed), handlers also enforce Admin. UI: `/audit` and
  `/access` in the navigation for everyone — visitors see an
  explanation and no data; content renders only in admin mode
  (Development), same pages/routes rule. History section added to
  Artist/Person/Title/Song/Release/Recording detail pages in admin
  mode, linking into the explorer pre-filtered. All English.
- Validation: full solution builds locally with the .NET 11 SDK
  (0 errors, including Web and the four test projects); a console
  harness over EF InMemory passed 10/10 (history, diff, chain
  verification, export + its audit event, masking, statistics, reveal
  + its audit event, visitor forbidden). New application tests (fake
  store: filters/history, diff masking, chain tamper detection,
  audit-logged export, masking/reveal, statistics), API tests
  (Development explorer/export/integrity flow, middleware-recorded
  access rows with statistics/masking/reveal, Production fail-closed)
  and the model table assertion run in CI; the vstest testhost still
  does not connect in this environment.

## Agents tab implemented locally (2026-12-13, branch feat/agents-tab, not pushed)

Owner design 2026-12-13: an Agents tab for administrators listing the
ingestion agents and opening each Markdown definition for editing, so
criteria/definitions can be refined before the robot-button execution
slice. Branch-local work on `feat/agents-tab` over master `3c579e9`;
not integrated, no PR yet. No agent execution in this slice.

- Seed definitions in `docs/ingestion/agents/*.md`, adapted from the
  RockCatalog POC criteria (official member + officially released
  studio recording, evidence with source/access date, conflicts
  reported, never invent, research is not approval):
  `artist-research`, `person-research`, `title-research`,
  `song-research`, each with explicit criteria and a structured-output
  contract. The files are embedded into the Application assembly as
  the version-1 origin.
- Persistence: `agent_definitions` (unique key slug, name, target
  artist/person/title/song, is_active, current_version) and immutable
  `agent_definition_versions` (version number unique per definition,
  Markdown content, SHA-256 content hash, created by/at, optional
  change note); migration `20261213130801_AgentDefinitions` generated
  with dotnet-ef, snapshot hand-kept in the existing manual style
  (+138 lines), `has-pending-model-changes`: no pending changes.
  Seeding is idempotent at first Admin access: missing definitions are
  created at version 1 from the embedded files; refined definitions
  are never overwritten. The database copy is the editable one;
  syncing refinements back to the repo is a final-phase decision.
- Use cases Admin-only: list, detail (current Markdown + history
  summaries), single-version read, save new version with optimistic
  concurrency on the expected version (stale editor conflicts,
  unchanged Markdown is rejected), activate/deactivate. Q9 audit on
  save/activate/deactivate with content length/hash only, never the
  Markdown body. Executions will record the definition version used.
- API: `/api/catalog/agents` (list, detail, version, PUT save,
  activate/deactivate), Development-only with the development Admin
  actor, 404 elsewhere (fail closed), handlers also enforce Admin.
- UI: `/agents` in the navigation for everyone — visitors see an
  explanation and no data; content renders only in admin mode
  (Development), same pages/routes rule. List shows name/key/target/
  version/status; opening an agent shows the Markdown editor with a
  safe rendered preview (HTML-encoded first, small construct set, no
  raw HTML injection), change note, save-as-next-version, discard,
  activate/deactivate, and version history with read-only view of old
  versions and load-into-editor restore. All English.
- Validation: full solution builds locally with the .NET 11 SDK
  (0 errors, including Web and the four test projects); a console
  harness over EF InMemory passed 10/10 (seed + idempotence, detail,
  visitor forbidden, save v2, stale conflict, unchanged rejected,
  v1 preserved, deactivate, audit hash-only). New application tests
  (fake store), API tests (Development list/open/save/conflict/
  history/deactivate, Production fail-closed) and the model table
  assertions run in CI; the vstest testhost still does not connect in
  this environment.

## Robot-button ingestion implemented locally (2026-12-13, branch feat/ingestion-robot)

Owner design 2026-12-13: robot-icon button beside the Name field, enabled
only in edit mode after the record exists; the popup shows the agent
research progress, every found item has a pre-checked checkbox, the
administrator unchecks unwanted items and clicks Save or Cancel; the
pattern repeats per screen/agent. LLM via the owner's AI-Gateway
(OpenAI-compatible), credential outside the repo, fail closed without
configuration. Branch-local work over master `ff7f567` (Agents tab
merged, PR #27); not pushed, no PR yet.

- Persistence: `ingestion_runs` (agent key + definition version used,
  target type/id/name, status pending/running/completed/failed/
  promoted/cancelled, actor, error, timestamps), `ingestion_run_events`
  (ordered progress log) and `ingestion_proposal_items` (kind
  artist_details/person/title/song/line_up/line_up_member/credit/
  evidence, summary, validated JSONB payload, source title/URL/accessed
  date, confidence, duplicate-of id, conflict, status
  pending/promoted/rejected, promoted entity id). Migration
  `20261213144100_IngestionRuns` via dotnet-ef; snapshot hand-kept in the
  existing manual style (+241 lines), `has-pending-model-changes`: no
  pending changes.
- Execution: background queue/worker in the Api host (one run at a time,
  like the RockCatalog POC); the recorded agent definition version
  Markdown is the system prompt plus a mandatory machine output
  contract. Read-only tools only — `catalog_search` (dedupe/link) and
  `fetch_url` (http/https only, DNS SSRF guard against
  private/loopback/link-local, redirects revalidated, 15s timeout,
  512 KB cap, HTML reduced to text); there is no write tool and the
  agent never writes the catalog. No external search provider is
  configured, so research reads sources the agent names via fetch_url.
  Structured output is validated server-side (known kinds, required
  payload fields, Q6 partial dates, every item needs a source with an
  http/https URL, max 200 items); invalid output fails the run with the
  reason. Exact normalized-name matches are marked duplicate-of.
  Progress events are persisted for popup polling. Cancel during
  research discards the proposal.
- API: `POST /api/catalog/ingestion/runs` (202, enqueues),
  `GET /api/catalog/ingestion/runs/{id}` (run + events + items),
  `POST .../promote` (selected item ids), `POST .../cancel`.
  Development-only Admin, 404 elsewhere; without
  `Ingestion:LlmBaseUrl`/`Ingestion:LlmApiKey`/`Ingestion:LlmModel`
  the start endpoint answers 503 naming the keys. Configuration comes
  from user secrets/environment (e.g. `Ingestion__LlmApiKey`); no
  credential in the repo.
- Promotion (Save): one transaction, one Q9 audit entry linking run,
  agent version, promoted items and source URLs. Dependency order
  details → person → line-up → title → song → member → credit →
  evidence; checked items only, unchecked become rejected. New records
  are Draft; descriptive-fields items update the existing target with
  non-null fields only (never blanking data) for artist/person/title/
  song targets. Duplicates are linked, never recreated; retrying Save
  with already-promoted items is idempotent. Member/credit promotion
  creates or reuses the Source by URL and writes Evidence for the fact;
  explicit evidence items must reference a selected member/credit item.
  Roles and title types must already exist (clear validation error
  otherwise). Promotion writes through the domain factories in the same
  unit of work rather than invoking each CRUD handler, so the whole
  Save stays atomic.
- UI: `IngestionDialog` component parameterized by agent/target, wired
  beside Name in the Artist, Person, Title and Song editors (all four
  agents run; promotion mapping covers the generic item kinds above).
  Robot button disabled with an explanatory tooltip unless admin mode
  is on and the record exists; popup polls progress every 1.5s, groups
  items by kind with pre-checked checkboxes, source links, confidence,
  duplicate/conflict warnings, Save/Cancel. All English.
- Validation: full solution builds locally with the .NET 11 SDK
  (0 errors); console harness over EF InMemory with a fake LLM passed
  13/13 (start, tool call, completion, items, no catalog write before
  Save, selective promotion, Draft person, line-up/member/role,
  Source/Evidence, rejected title not created, details updated, audit,
  idempotent retry). New application tests (validator, fail-closed
  config, tool-call execution + duplicate marking, invalid proposal,
  selective promotion/idempotency, cancel), API tests (503
  unconfigured in Development, 404 in Production) and model table
  assertions run in CI; the vstest testhost still does not connect in
  this environment. Real AI-Gateway execution and popup runtime are
  not yet exercised — they need the owner's gateway configuration.

## Live dashboard implemented locally (2026-12-13, branch feat/live-dashboard)

Branch-local work over master `58ad1bb` (ingestion robot merged,
PR #28); not pushed, no PR yet. The home dashboard now refreshes
itself when committed catalog data changes, with no polling and no
database migration.

- Hook/coverage: `CatalogUnitOfWork.CommitAsync` is the central write
  path for catalog, community and ingestion-promotion writes (all
  commit there with a Q9 `AuditEntry`), so after a successful commit
  whose audit outcome is `Succeeded` it signals the new Application
  abstraction `IDashboardChangeNotifier.NotifyDashboardChanged()`
  (fire-and-forget, no payload). `RecordFailedAttemptAsync` also
  commits through the same method with outcome `Failed` and never
  notifies; `RolledBack` never notifies; a throwing notifier never
  fails the write (try/catch). The notifier is an optional constructor
  parameter defaulting to `NullDashboardChangeNotifier`, and
  `AddCatalogApplication` registers that no-op via `TryAddSingleton`,
  so Application/tests/hosts without the Api are unchanged.
- Bypass (documented, unchanged): the legacy surface
  (`ApiEndpoints`, `DataSeeder`, legacy `rockpedia` database) does not
  go through the catalog unit of work and does not notify — legacy
  stays untouched per the owner rule, and the dashboard reads only the
  catalog database. Internal non-dashboard writes also bypass by
  design: access-log appends (`AuditAccessStore`), agent-definition
  seeding (`AgentDefinitionStore`) and ingestion run/event progress
  (`IngestionStore.SaveAsync`); ingestion *promotion* writes do notify
  because promotion commits through the unit of work.
- Api: anonymous, read-only SignalR hub `DashboardHub` at
  `/hubs/dashboard` (no client-callable methods, so nothing can be
  mutated through it), mapped only when the catalog is registered.
  `DashboardChangeBroadcaster` (singleton, registered after
  `AddCatalogApplication` so it wins over the no-op) debounces bursts
  into one `DashboardChanged` broadcast after ~2s of quiet; the
  payload is only a UTC timestamp, never catalog/community/audit data,
  and clients refetch the existing public Published-only dashboard
  aggregation. No CORS policy exists or was added: the Web client is
  same-origin and its nginx now reverse-proxies `/hubs/` (with
  WebSocket upgrade headers) to the Api exactly like `/api/`. The hub
  path sits outside `/api`, so the Q10 access log and the production
  fail-closed mutation guard do not apply to negotiate/transport.
- Web: `Microsoft.AspNetCore.SignalR.Client` 11.0.0; `Home.razor`
  connects to `hubs/dashboard` on the existing Api-client base address
  (same origin), `WithAutomaticReconnect`, disposes on navigation,
  and on `DashboardChanged` refetches after a ~1s client debounce
  using the applied URL-filter snapshot, so typed-but-unapplied filter
  edits and the URL state are preserved. Discreet green-dot "Live"
  indicator plus "Updated just now" after a live refresh; connection
  or refresh failure is silent (no error UI, previous aggregation
  stays on screen). All English.
- Tests: `CatalogUnitOfWorkNotifierTests` (Infrastructure.Tests:
  succeeded notifies once, failed attempt and rolled-back do not,
  throwing notifier never fails the write, no-notifier construction
  still commits) and `DashboardLiveTests` (Api.Tests: burst coalescing
  into one broadcast then a second broadcast for a later change,
  throwing broadcast swallowed, anonymous negotiate answers 200 with
  connection id and transports). They run in CI; the vstest testhost
  still does not connect in this environment.
- Validation: full solution builds locally with the .NET 11 SDK
  (0 errors; pre-existing ASP0022 route warnings only, none from this
  slice); console harness over EF InMemory passed 11/11 (debounce
  coalescing, throwing broadcast, succeeded/failed/rolled-back hook,
  throwing notifier, no-notifier, 5 commits coalescing into 1
  broadcast); the Api was run locally with dummy connection strings
  and anonymous `POST /hubs/dashboard/negotiate?negotiateVersion=1`
  answered 200 with WebSockets/SSE/LongPolling transports. Not yet
  exercised: a real browser session against the docker/nginx stack
  (WebSocket upgrade through the proxy) and multi-instance Api
  deployments (no SignalR backplane; single-instance assumption, same
  as the rest of the current hosting shape).

## Image gallery implemented locally (2026-12-13, branch feat/image-gallery)

Owner-accepted design (2026-12-13): gallery beyond the primary image
for Title/Artist/Person; multiple images per record with
Admin-defined order, optional caption and credit per image; the
primary remains the cover/photo; the others form a grid on the
detail page and click enlarges (lightbox); upload/reorder/remove in
admin mode only; visitors see the gallery only for Published
records; same disk storage and JPEG/PNG/WebP 10 MB magic-bytes
validation as the primary-image slice. Branch-local work on top of
master `34052f2` (PR #29 merged); not pushed, no PR yet at writing.

- Domain/persistence: `catalog_images` extended with `position`
  (int > 0, gaps allowed), `caption` (optional, max 500) and
  `is_primary`. Migration `20261213165812_ImageGallery` generated
  with dotnet-ef, defaults hand-set data-preserving (existing rows
  were the single primary, backfilled primary at position 1);
  snapshot hand-kept in the existing manual style;
  `has-pending-model-changes`: no pending changes. The partial
  unique indexes now keep one live *primary* per owner; non-unique
  `(owner, position)` partial indexes serve gallery order. Exactly
  one live primary whenever the gallery is non-empty: first upload
  becomes primary, removing the primary promotes the first remaining
  image by position, replacing the primary keeps its position/caption
  and leaves the rest of the gallery untouched.
- Use cases/API: add gallery image (appended at max position + 1),
  update caption/credit, reorder (must list every live image exactly
  once, positions reassigned 1..n), set primary, remove; public
  gallery list and per-image content only while the owner is
  Published for non-Admin readers (invisible owner answers an empty
  list / 404). Writes Development/Admin only, 404 elsewhere; Q9 audit
  metadata-only (`gallery_add`, `gallery_update`, `gallery_reorder`,
  `gallery_set_primary`, `gallery_remove`). Image result now carries
  position/caption/isPrimary and a per-image content URL
  (`/gallery/{imageId}/content`); the legacy primary endpoints keep
  working unchanged.
- Merge interplay (consistent with PR #25 survivor-wins): the
  survivor keeps its primary; live loser images are appended after
  the survivor gallery in their own order with the primary flag
  cleared, conflict note in the preview; when the survivor has no
  live image the loser gallery moves over unchanged, primary
  included; soft-deleted loser images repoint as history.
- UI: `ImageGallery` grid + lightbox (previous/next) on the
  Artist/Title/Person detail pages (shown when more than one image);
  the image editor in the three editors is now a gallery manager —
  multi-file upload in selection order, per-image caption/credit
  edit, move up/down, set primary, remove with confirmation, primary
  chip. All English.
- Tests: application gallery flow (add/reorder/set-primary/update/
  remove-promotes, visitor forbidden, unpublished hidden), API
  gallery flow in Development plus Production fail-closed, merge
  expectation updated to appended gallery. Full solution builds
  locally (0 errors); console harness over EF InMemory with the real
  store/unit-of-work passed 12/12. New tests run in CI; the vstest
  testhost still does not connect in this environment, and the
  gallery/lightbox runtime was not exercised in a browser.


## Future Sentinel feature — monitoring Titles and Releases (owner decision, 2026-12-14)

Sentinel is planned to become a future feature of Rockpedia. Sentinel is
currently developed in its own repository; this is the intended product
integration direction, not a decision to merge the repositories now.

The monitoring scope is exclusive and precise: Rockpedia may request
marketplace monitoring only for a catalog `Title` or a `Release`.
There must be no direct monitoring target for `Artist`, `Person` or
`Song`. Any relevance of those entities to a marketplace search is
indirect, through the selected Title or Release.

The future integration must let Rockpedia create/manage the corresponding
Sentinel monitoring request against a Title or Release identity and consume
the resulting Listings/alerts. Sentinel remains the owner of its monitoring
domain and marketplace data; Rockpedia remains the owner of its catalog and
catalog identifiers. The cross-system contract, identifier mapping,
lifecycle synchronization, UI placement, API scopes, rate limits and
webhooks remain to be designed. Do not assume these details are already
decided or implemented.


## Persistent memory maintenance policy (owner instruction, 2026-12-14)

Keep `PROJECT_MEMORY.md` current as the repository-wide source of truth.
For every project change handled in this repository workflow, update the
memory in the same change set/PR whenever the change affects decisions,
requirements, architecture, domain behavior, implementation status,
branches/PRs, validation evidence, or known blockers.

Maintenance rules:
- Record owner-approved decisions as authoritative; clearly label proposals,
  assumptions and unresolved questions as such.
- Distinguish planned, in-progress, implemented, validated and merged work.
- Record the relevant branch/PR and exact validation status when applicable;
  never imply that a change is merged or verified before evidence supports it.
- Preserve useful history, but make the latest state and superseding decisions
  easy to identify. Correct stale statements when they could mislead.
- Update the memory alongside the code/docs change, not as a later optional
  cleanup. For changes that do not alter project knowledge or status, no
  artificial memory entry is required.
- When work spans related repositories, update each repository's own memory
  with its side of the decision and the cross-repository contract.

This is an ongoing working rule for future project work. It does not create
an autonomous background watcher; updates are made as project changes are
performed through the available repository workflow.


## Repository-wide GitHub audit snapshot (2026-12-14)

This snapshot was verified against live GitHub refs on 2026-12-14.
It is a repository-wide inventory, not a claim that every branch is active
or that branch-only work is integrated.

### Default branch and current open work

- Default branch: protected `master`, head
  `fd62443eb2bd00e8207f50630a278b549f222f2a` (PR #31 squash-merged).
- Historical `main` still exists at
  `42315469b2ddc22ed5e4bd1da4bbad1bd81ebf9e`; it is not the default
  branch. PR #3 was merged against that historical branch.
- PR #31 (`Record future Sentinel monitoring feature`) was squash-merged
  into `master` on 2026-12-14 as commit
  `fd62443eb2bd00e8207f50630a278b549f222f2a`. It updated only
  `PROJECT_MEMORY.md` and `README.md`; no application code or domain
  implementation was included.
- PR #31 commit `ec375c66c05431d0143a367bd87ff89a8bcd6318` completed
  GitHub Actions run #431 (`Validate Rockpedia development scaffold`) with
  conclusion `success`. The subsequent README update is commit
  `52ca1c2adf8affdf9efe80bf5459df03a0ba9c42`; no workflow run was returned
  for that exact SHA at the time of this refresh. These CI observations are validation evidence only; PR #31's merge status is recorded separately above.
- PRs #1 and #2 are closed without merge. PR #3 is merged to historical
  `main`. PRs #4–#31 are merged to `master`.
- The PR search returned 31 PRs in total. The branch listing returned
  32 branches.

### Complete Rockpedia branch inventory

The following branch names and head SHAs were returned by GitHub:

| Branch | Head SHA |
|---|---|
| `chore/scaffold-cleanup` | `1cad7e94986ab8bd118c48b544f4ac9da2f5b8d6` |
| `ci/pr-checks-always` | `03d16c9fb7a5794c3ba3a508fdb217858ff654bc` |
| `copilot/complete-implementation-plan` | `59385ba709e2c174f0254b5de54997b30b2c2c23` |
| `copilot/featurescaffold-rockpedia` | `38203bfd6f77fe803346ac9aa83865c86eb85714` |
| `copilot/featurescaffold-rockpedia-again` | `fa12253096028f8f8f5f7c22c842b9ec024158ef` |
| `docs/add-mit-license` | `1f4369674f318b6c1c554ddbf56f4a3c7aa07e26` |
| `docs/sentinel-monitoring-integration` | live PR branch; see current ref |
| `feat/admin-reads` | `e170d6695e9e8fa44f108ea328d47e6c27b65761` |
| `feat/agents-tab` | `3631a412efee0b5e571958c285a7ae223ffe3234` |
| `feat/audit-access-screens` | `7141946975bacba6493732709530eb186d224948` |
| `feat/catalog-api-endpoints` | `9d22a14be3ac3c7acfdde341c4205b07c1cbe1d7` |
| `feat/catalog-ui` | `cf57873b3c709492f55fd9079426c6b6e5c7ef5b` |
| `feat/dashboard` | `deb6c0807bac7ad4df47c3ae4587911419a831af` |
| `feat/descriptive-fields` | `f68205f1260a5af54489ff653b8acbe41ffb51fb` |
| `feat/genre` | `ba786a8167fba64834ea515f9f2abe0db1394531` |
| `feat/image-gallery` | `54dd6b65b2a0b173c2d05e6bf91ec627d2646ae9` |
| `feat/images` | `5d8d7389c1b089a98f705463cc24bfc0223fd819` |
| `feat/ingestion-robot` | `a84f978ef1befbce84d1e104968213c9d81494a5` |
| `feat/live-dashboard` | `efe812ab0774f417b4e19d0a22d3aad877d79057` |
| `feat/person-credits` | `b5788e445cebfadaebccd322fbd9ca318bfa0aea` |
| `feat/rating-collection-comments` | `80559b28ed497d77827421a08613353b57070b2a` |
| `feat/record-merge` | `c50b33fa03e7827a68b61d2244961bb2b8832cb3` |
| `feat/release-recording` | `5fab8f25feac346672d8481f044d67112dc37bd7` |
| `feat/slice2-domain` | `dd99c37f744a807bfa0b26d502601b4205dbcaff` |
| `feat/slice2-persistence` | `cf378d855e5fc24db577ef6f7daeab5e1193837c` |
| `feat/slice2-structure-tests` | `e0e6724c2018ff4d2d36c4f1e6aa7570f251c1b8` |
| `feat/slice2-use-cases` | `c315b86f54936dfbd79a68c43bae75c97953bd5a` |
| `feat/slice2-use-cases-replication` | `b799f0a9205211ab884a5b307af721d9a4ab239d` |
| `feat/source-evidence` | `1544697d276ecdd0d6a5e5cd644771202a77f59b` |
| `foundation/architecture` | `bcd7be01c92e48b492f71853de2e147db17a9160` |
| `main` | `42315469b2ddc22ed5e4bd1da4bbad1bd81ebf9e` |
| `master` | `548585922d9a4c8eefeaa1561d5e7526da70d73a` |

Most feature branches above are historical implementation branches whose
corresponding PRs are already merged. Their continued existence does not
make them active development targets. Before using any one of them, inspect
its latest commits, PR relationship and exact-SHA checks.

### Auth-Gateway state verified during this audit

 (`marcosbrandi/Auth-Gateway`):
- Its `master` memory was consulted at blob
  `e96a70babed5c227987ed72cb9769a7866d461de`.
- Preserve the consumer boundary already recorded there: Rockpedia owns
  its confidential BFF, local profile, roles, permissions and browser
  session; Auth-Gateway owns central OIDC identity, issuer sessions,
  grants, refresh and central revocation. Rockpedia maps validated
  `(iss, sub)`, never email, to its local user.
- Auth-Gateway's BFF package/public API remains Proposed, not frozen or
  published. Existing POC evidence and closed Gate B do not authorize
  production readiness, package publication or production deployment.

### Rockpedia repository follow-up

1. PR #31 has been reviewed, authorized and merged; its documentation-only
   changes are now part of `master`.
2. Refresh the Rockpedia branch inventory, PR states, default-branch SHA and
   exact-SHA CI evidence after subsequent merges.
3. Continue the mandatory memory-maintenance policy above: update
   `PROJECT_MEMORY.md` with every material Rockpedia project change in the same
   branch/change set, preserving the distinction between planned,
   in-progress, implemented, validated and merged.


### Live-state refresh after documentation commits (2026-12-14)

- Rockpedia PR #31 was squash-merged on 2026-12-14 as
  `fd62443eb2bd00e8207f50630a278b549f222f2a`, after the exact PR head
  `7112d10ace51cc404e5f31ba345c9cc614047164` passed GitHub Actions run
  #435 (`Validate Rockpedia development scaffold`): docker-build,
  dotnet-build and dotnet-test all succeeded.
- PR #33 (`docs: record PR #31 merge status`) was squash-merged into
  `master` on 2026-12-14 as
  `9553aa991784a706c5d1030fb59e80b2248a8bd2`. Its final head
  `ad8c14536c3efdccc24eda5e229a5cc05959729a` passed workflow #439
  (`Validate Rockpedia development scaffold`): `docker-build`,
  `dotnet-build` and `dotnet-test` all succeeded. The PR changed only
  `PROJECT_MEMORY.md`; it records the earlier PR #31 merge.
- The Sentinel relationship recorded in this repository is a future product
  integration decision only. Sentinel implementation, branches, PRs, CI,
  internal domain rules and project status are documented and maintained in
  the Sentinel repository, not duplicated here.


### Documentation-memory reconciliation PR #34 — 2026-12-14

- PR #34 (`docs/reconcile-pr33-merge-status`) was squash-merged into master as `c52ee053c8d7566ce7a25ad7b7d2dd0d6157d541` after exact-head workflow #441 passed (`dotnet-build`, `dotnet-test`, `docker-build`). It changed only `PROJECT_MEMORY.md`.


### Auth-Gateway BFF contract reconciliation — 2026-12-14

- PR #34 was squash-merged after its exact head `6032c88d22dddcd744ba9363f9c889841d61ff88` passed workflow #441 (`dotnet-build`, `dotnet-test`, `docker-build`). Merge commit: `c52ee053c8d7566ce7a25ad7b7d2dd0d6157d541`.
- The BFF contract documentation is being carried forward from superseded PR #35 onto the new master snapshot in replacement PR #36. PR #35 was closed without merge after PR #36 was opened; its branch is retained for history.
- PR #36 remains documentation-only: `PROJECT_MEMORY.md` and `docs/architecture/auth-gateway-integration-contract.md`. It does not implement the BFF, install a package, register a client or change production behavior.

### Live repository reconciliation — 2026-12-15

Verified against GitHub on 2026-12-15; this section supersedes earlier
statements that PR #36 was still open and updates the live repository
snapshot without changing the historical audit entries above.

- Default branch remains protected `master`; current head is
  `250dd251f942bfd218989671e4ae1b585f561979`.
- PR #36 (`docs: sync Auth-Gateway BFF contract on latest master`) was
  merged on 2026-12-14 into `master` at that exact SHA. It is
  documentation-only: `PROJECT_MEMORY.md` and
  `docs/architecture/auth-gateway-integration-contract.md`; no BFF
  implementation, package installation, client registration or production
  behavior was introduced.
- Exact PR head `309816e9b1adc80db6c297a10ea8de27cddc378a` passed
  GitHub Actions workflow run #445 (`Validate Rockpedia development
  scaffold`) with conclusion `success`. The run was triggered by the
  pull-request event. No push-event workflow run was returned for the
  merge commit `250dd251f942bfd218989671e4ae1b585f561979` at this
  verification; do not describe that SHA as having a separate push run.
- Live PR inventory through #36: no open pull requests were returned by
  the repository's open-PR search. PR #36 is the latest PR returned by
  the recent-PR listing. PR #35 is closed without merge and superseded
  by #36; its branch remains historical.
- Live branch inventory: 36 branches. The 32 branches in the
  2026-12-14 inventory above remain, plus
  `docs/auth-gateway-bff-contract-sync-2026-12-14`,
  `docs/auth-gateway-bff-contract-sync-current-master-2026-12-14`,
  `docs/auth-gateway-bff-contract-sync-rebased-2026-12-14`, and
  `docs/reconcile-pr36-live-state-2026-12-14`. These are documentation
  history/reconciliation branches, not evidence of active feature work.
- PR #31's Sentinel entry remains only a future Rockpedia product
  integration decision: monitoring targets are exclusively `Title`
  and `Release`. Sentinel's own implementation, branches, PRs, CI and
  internal project status remain outside this repository's memory.
- The Auth-Gateway BFF contract recorded by PR #36 is a compatibility
  handoff only. Rockpedia BFF implementation/adoption, package
  installation, client registration and production behavior are not
  implied by this documentation update.

Next Rockpedia work should resume from the repository's approved
implementation plan and current construction gate, not from historical
feature branches merely because they still exist. Keep this memory
updated in the same change set for every material project change.

## Artist Discography and Songbook — first implementation slice (2026-12-15)

Owner authorized implementation after the focused read-only review. Work is isolated on branch `feature/artist-discography-songbook`, based on `master` at `b1e99dbafb5a68ea279417232a5b8503054f4010`.

Scope of this first slice:
- Artist Discography: distinct non-deleted Titles owned by the Artist, ordered deterministically by Name then ID, paged server-side.
- Artist Songbook: distinct canonical Songs connected through active `TitleSong` rows and Titles owned by the Artist. Each Song includes the visible Title appearances that establish membership. Songs are deduplicated even when they appear on several Titles.
- Public/Visitor/User reads expose only Published Artist, Title and Song records. Admin reads can include Draft and Archived records through the existing `includeUnpublished` development read convention. Deleted or merged Artists are not exposed by these views.
- API routes: `GET /api/catalog/artists/{artistId}/discography` and `GET /api/catalog/artists/{artistId}/songbook`, both paginated (default 20, maximum 100).
- Application handlers validate pagination and enforce Artist visibility; Infrastructure uses EF Core no-tracking, database-side filters, distinct song identity selection and a bounded second query for Title appearances.
- Artist detail page presents Discography and Songbook sections using the new read endpoints.
- Added infrastructure tests for public/admin visibility, canonical Song deduplication, and Artist visibility.
- No new persisted Discography/Songbook entities, database columns, migration, user writes, auth behavior or JavaScript were introduced.
- Person and Line-up Discography/Songbook remain out of scope for this first slice because their membership rules are distinct and Line-up attribution still has unresolved schema decisions.

Validation baseline:
- PR #38 (documentation reconciliation after PR #37) remains open and unmerged; workflow #447 completed successfully with `dotnet-build`, `dotnet-test` and `docker-build` all passing. Its changes are not part of this feature branch because the feature branch is independently based on the current `master`.
- Feature branch changes must be validated by exact-head CI after the implementation PR is opened. No merge is authorized by the implementation approval; wait for explicit merge approval after CI and review.

Next action: complete the Artist detail UI pagination follow-up, inspect the exact feature-branch diff and CI, and resolve any build/test failures before requesting merge approval.


## Artist Discography and Songbook — UI pagination follow-up (2026-12-15)

Owner authorized completing the Artist detail UI after review identified that
the first implementation loaded only the first 100 rows even though the API
was paginated. The UI now uses independent server-side pagination for
Discography and Songbook, with a page size of 20 and separate page state and
total counts. Empty states are shown when either view has no entries.
Navigation requests only the selected page; no client-side accumulation or
unbounded catalog load is used.

Implementation is on `feature/artist-discography-songbook`, continuing PR
#39. The Razor page update is commit
`97e9fd2c268af97f7e7eba275b3ac06b43cd7328`. Exact-head CI must be rerun
against the resulting PR head before requesting merge approval. No merge is
authorized by this follow-up approval.


## Artist Discography and Songbook — PR #39 merged (2026-12-16)

Owner explicitly authorized the squash merge after exact-head validation and
final review. PR #39 was squash-merged into `master` on 2026-12-16.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/39
- Merged head: `8cb611720d37ea73d5ef2add8245b34e6a38ef01`
- Squash merge commit: `b37d9e548a5e3d3f93d5fa7e9d8ead55f6870c41`
- Exact-head workflow #453 (run ID `49677381580`) completed successfully:
  `docker-build`, `dotnet-build` (API, Web and Aspire AppHost) and
  `dotnet-test` all passed.
- The merged slice includes the read-only Artist Discography and Songbook
  queries, paginated API endpoints, Artist detail UI with independent
  server-side pagination (20 items per view), canonical Song deduplication,
  Title appearance context and public/admin visibility filtering.
- No persisted view entities, schema migration, write endpoint, auth change
  or JavaScript was introduced.
- PR #39 is confirmed closed and merged by GitHub. Merge commit:
  `b37d9e548a5e3d3f93d5fa7e9d8ead55f6870c41`.

This entry is being recorded on a documentation-only branch based on the
merge commit; it does not alter application code. The stale documentation PR #38 was closed without merge during this reconciliation; its historical branch remains unchanged. PR #40 is the current documentation record for the PR #39 merge.


## Documentation reconciliation — PR #40 merged (2026-12-16)

Owner explicitly authorized the squash merge of the documentation-only PR #40.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/40
- PR head: `197f5ba238ae31459478cf4cf3d21e94192d40b7`
- Squash merge commit on `master`: `d6c731028251bb8f73dc48af96c9512ea995e1f7`
- Exact-head workflow #456 (run ID `49681748539`) completed successfully:
  `dotnet-build`, `dotnet-test` and `docker-build` all passed.
- The PR changed only this file, recording the PR #39 merge and the closure
  of stale PR #38 without merge; the historical #38 branch was retained.
- PR #40 is confirmed closed and merged by GitHub. Its squash merge commit is
  now the base for this follow-up repository-memory update.
- No application code, domain behavior, schema, or runtime configuration changed.

Repository state correction: the earlier historical validation note above
that described PR #38 as open and unmerged is superseded by the reconciliation
recorded with PR #39/#40: PR #38 was closed without merge on 2026-12-16 and
its branch was intentionally preserved. PR #40 is also now closed and merged.


## Documentation reconciliation — PR #41 merged (2026-12-16)

Owner explicitly authorized the squash merge of the documentation-only PR #41.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/41
- PR head: `b82e2fdbfccdfb4617f0ed8f22f5344f431ace5f`
- Squash merge commit on `master`: `3af5779f0acf5c770fdb3def6ed2ee47308afd60`
- Exact-head CI passed all three validation jobs: `dotnet-build` (API, Web and Aspire AppHost), `dotnet-test` and `docker-build`.
- The PR changed only `PROJECT_MEMORY.md`, recording PR #40's merge and reconciling the historical PR #38 status. No application code, domain behavior, schema or runtime configuration changed.
- PR #41 is confirmed closed and merged by GitHub. Its merge commit is the base for this follow-up memory update.

Continue preserving historical branches unless explicitly authorized otherwise. Keep this repository memory synchronized with every material project change.


## Documentation reconciliation — PR #42 merged (2026-12-16)

Owner explicitly authorized the squash merge of the documentation-only PR #42.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/42
- PR head: `84b4f88bc6c0a81b1241ccdd286b3392736366cd`
- Squash merge commit on `master`: `e57669973efd6a78585d4f9f50a7e07afd01389c`
- Exact-head workflow #459 (run ID `49688935258`) completed successfully:
  `dotnet-build` (API, Web and Aspire AppHost), `dotnet-test` and
  `docker-build` all passed.
- The PR changed only `PROJECT_MEMORY.md`, recording PR #41's merge and
  its exact-head CI evidence. No application code, domain behavior, schema
  or runtime configuration changed.
- PR #42 is confirmed closed and merged by GitHub. This merge commit is
  the base for the next repository-memory update.

Continue preserving historical branches unless explicitly authorized otherwise.
Keep this repository memory synchronized with every material project change.


## Person Discography and Songbook semantics reconciliation — 2026-12-16

The owner-approved Person catalog read-model rules are now explicit in docs/architecture/discography-and-songbook.md:

- Person Discography contains distinct Titles where the Person has a TitleCredit or at least one explicit SongCredit on a Song associated with that Title through TitleSong.
- Person Songbook contains only distinct Songs with an explicit SongCredit for that Person. All explicit Roles are retained in the result; a Song may show its associated Title/Artist appearances as context.
- A TitleCredit alone is sufficient for Person Discography but does not propagate to Songs and never qualifies a Song for Person Songbook.
- Person Default Roles are templates/suggestions, not actual credits, and do not establish Discography or Songbook membership.
- This is a documentation reconciliation only. The Person read views remain the next implementation slice; no Person endpoints, UI, persistence or schema changes are introduced by this documentation PR.

PR #43 (docs: record PR #42 merge in repository memory) was explicitly approved and squash-merged into master on 2026-12-16:
- PR: https://github.com/marcosbrandi/Rockpedia/pull/43
- Head: d6c79259b52b7227247507c88cb2d66877adec6f
- Merge commit: 3132301fde4f91c7e9ec9e05298029db41ece297
- Exact-head workflow #460 (run ID 49689475167) passed dotnet-build, dotnet-test and docker-build.
- PR #43 changed only PROJECT_MEMORY.md; no application code changed.

This documentation reconciliation is proposed in PR #44, based on the PR #43 merge commit. Implementation remains subject to a separate review and authorization process.


## Person Discography and Songbook implementation — 2026-12-16

Following the approved documentation reconciliation (PR #44, squash merge
`431b3fdb31c2869fb433ccbbbcf1e24f9e898d42`), the first implementation slice
is prepared on branch `feat/person-discography-songbook-2026-12-16`.

Scope implemented in this proposal:
- Read-only Application queries and persistence port for Person Discography
  and Person Songbook; no persisted view entities.
- Person Discography selects distinct Titles from the union of explicit
  `TitleCredit` and explicit `SongCredit → TitleSong → Title` relationships.
- Person Songbook selects distinct Songs only from explicit `SongCredit`
  rows, retains all explicit Roles, and includes associated Title/Artist
  appearances as context. TitleCredit is never propagated.
- Server-side pagination (default 20, maximum 100), deterministic ordering,
  and public/admin visibility consistent with Artist catalog views.
- API GET endpoints under `/api/catalog/persons/{personId}/discography`
  and `/songbook`.
- Person detail UI has independent Discography and Songbook tabs with
  independent pagination; the existing Info content remains available.
- Infrastructure tests cover union/deduplication, explicit SongCredit-only
  Songbook membership, multiple Roles/Title appearances, visibility and
  paging validation.

No migration, schema change, write endpoint, new persisted domain entity or
JavaScript is intended. PR review and CI are pending; no merge has been
authorized. The next repository-memory update must record the final PR,
validated head SHA, CI results and merge commit after explicit approval.

### Review refinement — 2026-12-16
- During PR #45 review, Person Discography's SongCredit path was tightened to join the canonical Song and exclude soft-deleted/merged Songs; public results also require the credited Song to be Published. This prevents historical credits on merged/deleted or unpublished Songs from incorrectly adding a Title to a public Person Discography.
- Added regression coverage for a merged Song association.
- Removed the unrelated CommentsSection addition from PersonDetail; the PR remains scoped to the approved Discography/Songbook read views.
- These refinements are committed on the PR branch; CI must be re-run against the latest head before requesting merge authorization.

### PR #45 CI correction — 2026-12-16
- Workflow #468 (run 49694709936) validated head 404411c7e191581ae48805f24e4c023b2e21bdaa: dotnet-build and docker-build passed, while dotnet-test failed to compile the new regression test because the merged Song fixture variables were referenced but not declared.
- Corrected the fixture by creating a merged Song, its published Title appearance, and adding both to the test context. Also replaced a filtered Assert.Single pattern with the predicate overload.
- New head after correction: 0ac85131520d553c5e405b37b118735b076c09bf. Await a fresh complete CI run before considering PR #45 ready for review/merge authorization.


## Person Discography and Songbook — PR #45 merged (2026-12-16)

Owner explicitly authorized the squash merge of the Person Discography and
Songbook implementation after final review and exact-head CI validation.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/45
- Validated PR head: `5e1c56898737cc0bb3622e4b72f30f26e3426cad`.
- Exact-head workflow #470 (run ID `49695259121`) completed successfully:
  `dotnet-build`, `dotnet-test` and `docker-build` all passed.
- Squash merge commit on `master`: `c6e47608daed9483e8439f6f351d9919abda62f0`.
- GitHub confirms PR #45 is closed and merged on 2026-12-16.
- The implementation adds read-only Person Discography and Songbook queries,
  paginated GET endpoints, independent Person detail tabs/pagination and
  Infrastructure regression tests. Discography uses the distinct union of
  explicit TitleCredit and SongCredit → TitleSong → Title membership;
  Songbook requires explicit SongCredit and preserves Roles and Title
  appearances. The review also excludes soft-deleted/merged Songs and
  requires Published credited Songs for public Discography results.
- No migration, persisted view entity, write endpoint or JavaScript was
  introduced. The implementation is now part of `master`.
- Historical implementation branch is retained; no branch cleanup was done.

The repository memory is updated on the merge commit so the canonical
project record reflects the merged implementation and exact CI evidence.


## Line-up Discography and Songbook semantics reconciliation — 2026-12-16

A consistency review after the Person Discography/Songbook merge found that
some architecture documents still described the superseded many-to-many
`TitleLineUp` plus per-Song `TitleLineUpSong` model. The owner-approved
decision in PC-05 (2026-12-06), already recorded in this memory and in
`docs/architecture/artist-membership-and-credits.md`, is authoritative:

- A Title may belong to zero or one Line-up; a Line-up may have zero or many
  Titles.
- The Line-up must belong to the same Artist as the Title.
- A Title with a Line-up contributes all canonical Songs linked through
  `TitleSong` to that Line-up's Songbook; there is no per-Song Line-up
  attribution.
- Selecting a Line-up as a creation template does not persist the Title
  association; an Administrator explicitly confirms it.
- This relationship does not create Person TitleCredits or SongCredits.

Updated `docs/architecture/discography-and-songbook.md` and
`docs/architecture/domain-model.md` to align the Line-up Discography and
Songbook paths with PC-05 and the owner-approved Q4 `TitleSong` uniqueness
rule. No schema, EF mapping, migration, endpoint, API contract, UI or
application code was changed. The existing
`docs/architecture/artist-membership-and-credits.md` already records the
authoritative PC-05 rule and was not changed.

This documentation-only reconciliation is proposed in PR #47. Line-up
Discography/Songbook implementation remains a subsequent, separately
reviewed vertical slice; no merge is authorized by this documentation work.

## Line-up Discography and Songbook implementation — 2026-12-16

PR #48 implements the owner-approved PC-05 Line-up catalog slice on branch
`feat/lineup-discography-songbook-2026-12-16` (PR remains open as draft; no
merge authorization has been given).

- Added nullable `Title.LineUpId`; Line-up and Title ownership by the same
  Artist is enforced in the command handler and by a composite EF/database
  foreign key `(LineUpId, ArtistId)` to Line-up `(Id, ArtistId)`, with
  migration `20261216090000_AddTitleLineUpAssociation`.
- Added Admin-only explicit set/clear command and PUT endpoint. Failed and
  successful assignment attempts are audited. No template auto-assignment.
- Added paginated read-only Line-up Discography and Songbook queries and GET
  endpoints. Discography lists Titles explicitly associated with the Line-up.
  Songbook traverses TitleSong, deduplicates canonical Songs and retains the
  associated Title appearances.
- Public reads require Published Line-up/Title/Song and exclude deleted or
  merged Titles/Songs; Admin read context can include unpublished catalog
  records.
- Added Line-up detail page with independent Discography/Songbook tabs and
  pagination, explicit association selector in the Admin Title editor,
  Line-up links from Artist and Title details, and matching Web DTOs.
- Regression tests cover same-Artist validation, assignment/clear, audit
  records, Discography pagination, Songbook deduplication and appearances.
- No JavaScript was introduced. No per-Song Line-up attribution, Person
  credits, automatic template association, or unrelated write endpoints were
  added.
- An earlier CI run for head `57099e52345ce6cba508099428de68ea9ac4ccfc`
  passed, but a later test run exposed a null-handling issue in an audit
  assertion (`AfterJson` may be null for failed operations). The test was
  corrected to treat a null audit payload as an empty string.
- Exact-head CI for final implementation/test correction
  `34f9faf6b3e280960762fa251bef8fa3c35de7d5` passed on workflow run
  `49813038679`: `dotnet-build`, `dotnet-test`, and `docker-build` all
  completed successfully (3/3 jobs).
- Final review confirmed the composite same-Artist foreign key and migration,
  explicit Admin association command, read-model membership/deduplication,
  visibility filters, independent pagination and UI wiring. No unrelated
  schema or write behavior was introduced.
- PR #48 was marked ready for review and squash-merged on 2026-12-16 after
  the owner explicitly authorized the merge. Merge commit:
  `382a82ba4e643da005a3c91ea90d7b5d1b3dbe25`.
- Exact implementation/test head `34f9faf6b3e280960762fa251bef8fa3c35de7d5`
  passed workflow `49813038679` (dotnet-build, dotnet-test, docker-build: 3/3).
  The final follow-up commit only updated `PROJECT_MEMORY.md` and did not alter
  application code. Post-merge master workflow `49814119751` subsequently
  completed successfully: `dotnet-build`, `dotnet-test` and `docker-build`
  all passed (3/3 jobs).
- PR #48 is closed/merged. Its historical feature branch is retained.


## Repository memory PR #49 merged — 2026-12-16

The owner-authorized documentation-only PR #49 was squash-merged into `master`.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/49
- Validated PR head: `c0a96fa5364bd417504567fae701a08db5b3e860`.
- Exact-head workflow run `49814632352` completed successfully: `dotnet-build`, `dotnet-test` and `docker-build` all passed (3/3 jobs).
- Squash merge commit: `a9d83f825c8272aedfdece75d15433ef990ca1a5`.
- GitHub confirms PR #49 is closed and merged on 2026-12-16.
- PR #49 changed only `PROJECT_MEMORY.md`, recording the authorized PR #48 merge and its post-merge CI evidence. No application code changed.
- No push-triggered workflow run or commit status was reported for the documentation-only merge commit at verification time; the exact-head PR CI above is green.
- Historical branches are retained.

This entry is being added through a follow-up documentation PR so the repository memory records the final merge outcome without bypassing the protected `master` branch.


## Repository memory PR #50 merged — 2026-12-16

The owner-authorized documentation-only PR #50 was squash-merged into
`master`.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/50
- Validated PR head: `cb66438109cd41929bb0f628cf8a32165ea8a8a0`.
- Exact-head workflow run `49815512472` completed successfully:
  `dotnet-build`, `dotnet-test` and `docker-build` all passed (3/3 jobs).
- Squash merge commit: `834fc5ab2855b6846331776521503bcf3c1548f4`.
- GitHub confirms PR #50 is closed and merged on 2026-12-16.
- PR #50 changed only `PROJECT_MEMORY.md`, recording the authorized PR #49
  merge and its exact-head CI evidence. No application code changed.
- No push-triggered workflow run or commit status was reported for the
  documentation-only merge commit at verification time; the exact-head PR CI
  above is green.
- Historical branches are retained.

This entry is proposed through a follow-up documentation PR; protected
`master` is not updated directly.


## Repository memory PR #51 merged — 2026-12-16

The owner-authorized documentation-only PR #51 was squash-merged into
`master`.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/51
- Validated PR head: `9e69b08ffce92827d0df316914db1b385f714089`.
- Exact-head workflow run `49816907657` completed successfully:
  `dotnet-build`, `dotnet-test` and `docker-build` all passed (3/3 jobs).
- Squash merge commit: `8eab75b778dd30cc38c3872dcd383bc509a435aa`.
- GitHub confirms PR #51 is closed and merged on 2026-12-16.
- PR #51 changed only `PROJECT_MEMORY.md`, recording the authorized PR #50
  merge and its exact-head CI evidence. No application code changed.
- No push-triggered workflow run or commit status was reported for the
  documentation-only merge commit at verification time; the exact-head PR CI
  above is green.
- Historical branches are retained.

This entry is proposed through a follow-up documentation PR; protected
`master` is not updated directly.

## Repository memory PR #52 merged — 2026-12-16

The owner-authorized documentation-only PR #52 was squash-merged into `master`.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/52
- Squash merge commit: `f27739d06a17d338743fa4c462c219ab84af1d32`.
- Exact-head workflow run `49820226940` passed all three jobs: `dotnet-build`, `dotnet-test` and `docker-build`.
- PR #52 changed only `PROJECT_MEMORY.md`, recording PR #51's merge. No application code changed.
- Historical branches are retained.

## Global Catalog Search — PR #53 merged — 2026-12-16

The owner explicitly authorized the squash merge of the Global Catalog Search implementation after exact-head CI passed.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/53
- Branch: `feat/global-search-2026-12-16`.
- Validated PR head: `c377b9c0c43379ecc02053969c6ff53511ede230`.
- Exact-head workflow run `49899444029` (workflow run #511) completed successfully: `dotnet-build`, `dotnet-test` and `docker-build` all passed (3/3 jobs). The Docker Web image build initially encountered Docker Hub HTTP 429 rate limiting on retries; the final rerun succeeded, including both API and Web image builds.
- Squash merge commit on `master`: `54da88f39874b432287fd8b6ef0a1bade56fef55`.
- GitHub confirms PR #53 is closed and merged on 2026-12-16.
- The slice adds server-side global search across Artist, Person, Title and Song; Artist/Person aliases resolve to canonical records; public/Admin visibility rules exclude deleted and merged identities; each category is independently paginated server-side; the AppBar search entry point supports button and Enter; and the grouped `/search` page provides independent pagination by category.
- Regression tests cover alias matching, visibility and paging.
- No schema changes, migrations, write endpoints, JavaScript or Auth-Gateway changes were introduced.
- The post-merge workflow lookup for merge commit `54da88f` returned no push-triggered workflow runs; the validated exact-head PR workflow above is the CI evidence. No separate post-merge CI pass is claimed.
- Historical feature branch is retained.

Continue preserving historical branches unless explicitly authorized otherwise. Keep this repository memory synchronized with every material project change.


## Dashboard multi-genre filters — PR #56 merged (2026-12-16)

The owner explicitly authorized the squash merge of the dashboard multi-genre filters after exact-final-head CI passed.

- PR: https://github.com/marcosbrandi/Rockpedia/pull/56
- Branch: `feature/dashboard-multi-genre-filters-2026-12-16`.
- Final validated PR head: `96aa8fd480acade54be1d207cd675b136fa479f2`.
- Exact-head workflow #518 (run ID `49919648178`) completed successfully: `dotnet-build`, `dotnet-test` and `docker-build` all passed (3/3).
- Squash merge commit on `master`: `3b041c75c4caad1aeb303157c4c30ce1ec241d8d`.
- GitHub confirms PR #56 is closed and merged on 2026-12-16.
- Replaces the single-genre dashboard filter with a MudBlazor multi-select; OR is the default matching mode, with explicit AND and include-subgenres options. Selected genre IDs and matching options persist in query parameters and dashboard refresh requests.
- Title and Artist ranking filters use TitleGenre; Song ranking filters use direct SongGenre tags.
- No schema changes, migrations, JavaScript or Auth-Gateway changes were introduced.
- A real runtime screenshot was not captured; CI success does not substitute for visual runtime validation.
- The post-merge workflow lookup for merge commit `3b041c7` returned no push-triggered workflow run. Exact-final-head PR CI above is the validation evidence; no separate post-merge CI pass is claimed.
- Historical feature branch is retained.

Continue preserving historical branches unless explicitly authorized otherwise. Keep this repository memory synchronized with every material project change.


## Independent Song Ratings and Configurable Ranking Settings — implementation in progress (2026-12-16)

Owner-authorized implementation is being developed on the preserved feature branch
`feature/admin-ranking-settings-2026-12-16`, based on `c0ed1c2cda67d9832f69aaa1295c2085e575d441`.

- Current implementation head at this memory update: `8e0471f4757a2b7a00199c607d0e246974428e1d`.
- Title ratings and Song ratings are separate resources and tables. Both use whole-number scores 1–5; TitleRating legacy values are normalized by dividing by two, rounding midpoint ties upward, then clamping to 1–5. Audit metadata is retained.
- SongRating now has its own domain entity, EF mapping, persistence, API write/read endpoints, application handlers, public rating summary, and a MudBlazor panel on Song detail. A user can have one active rating per Song; removing soft-deletes it and re-rating restores the row.
- Song merge planning now repoints SongRating rows and resolves a duplicate user rating by keeping the survivor's row and soft-deleting the loser's row.
- Dashboard Top Songs uses only direct SongRating values. Title ratings are not propagated to Songs. Existing TitleType/Artist/year filtering remains based on eligible containing Titles; SongGenre filtering remains direct. Dashboard community totals, rating distribution, and global vote thresholds include both rating types.
- The five persisted ranking tiers are seeded as (minimum registered users, minimum global votes, minimum votes per item): (0, 0, 1), (50, 100, 2), (200, 500, 3), (500, 1,500, 5), and (1,000, 5,000, 10).
- Administration → Settings → Rankings is implemented with validation, audited save, and an unsaved preview that reuses the Dashboard aggregation. The comparison shows current/proposed Top Titles, Artists and Songs, entries/exits/position changes, and the individual records excluded for insufficient votes.
- Tests were updated or added for the five-point scale, independent SongRating behavior, API endpoints, configurable Dashboard thresholds, and ranking-settings validation/preview.
- Schema migrations added: `20261216120000_SongRatingsAndFivePointScale` and `20261216150000_RankingThresholdTiers`.
- Draft PRs #58, #59, #60 and #61 were closed as superseded; none was merged. PR #62 is open and unmerged.
- Earlier CI iterations found and corrected: the old 21-point rating-distribution expectation, a missing Genres argument in the new settings test fixture, legacy 0–10 values in MergeHandlerTests, and a duplicated test-file header. These fixes are part of the final PR head.
- Exact-head workflow run `49933713278` for commit `8e0471f4757a2b7a00199c607d0e246974428e1d` passed all three jobs: `dotnet-build` (API, Web and Aspire AppHost), `dotnet-test` (all solution test projects), and `docker-build` (API and Web containers).
- No local `dotnet test` result is claimed; validation was performed by GitHub Actions. Code review remains required. Do not merge without explicit owner authorization.
- Historical branches are retained.



## GitHub Codespaces development environment — in progress (2026-12-17)

A cloud development-container configuration is proposed on branch
`chore/codespaces-devcontainer-2026-12-17`, based on master
`d0ca9a8c8db31e095589df6361fd8bc695c21b7d`.

- Added `.devcontainer/devcontainer.json` with .NET SDK 11, Docker
  outside-of-Docker (Buildx and Compose), Git, and recommended VS Code
  extensions for C#, Blazor and Docker.
- Configured private forwarded ports for the Aspire dashboard (18888) and
  Rockpedia Web (8080).
- Added `docs/development/github-codespaces.md` with creation, startup,
  stop/persistence, security and runtime-validation instructions.
- Updated README local-development entry point to link both Codespaces and
  the canonical Docker + Aspire guide.
- The container post-create command restores the repository-pinned Aspire CLI.
  It does not start the application automatically; the owner explicitly starts
  Aspire from the terminal after the Codespace is ready.
- No secrets, production configuration, database credentials, or application
  code were added. No HML/PRD hosting or deployment was introduced.
- This is configuration/documentation only. Codespace provisioning, Docker
  engine access, Aspire startup, browser access and PostgreSQL persistence have
  not yet been runtime-validated. Exact-head GitHub Actions run #543
  (`50044357699`) passed `dotnet-build`, `dotnet-test` and `docker-build`
  (3/3); this is CI evidence only, not Codespaces/runtime validation. Do not
  claim the app is executable or screenshot-ready until the owner creates and
  runs the Codespace and the runtime checks pass.
- No merge has been authorized. Preserve this branch until review and explicit
  merge approval.


## Codespaces PR #64 AI-Gateway scope and CI validation — 2026-12-17

- Owner clarified that AI-Gateway must be represented as an integral Rockpedia service dependency in the shared Codespaces workspace, while remaining independently developed, versioned and stored in its own repository.
- PR #64 now includes AI-Gateway alongside Auth-Gateway and MusicHub in the optional sibling workspace and requests only `contents: write` and `pull_requests: write` for that repository. This is workspace access only; it does not implement or validate Rockpedia ↔ AI-Gateway runtime integration, agent orchestration, deployment or authentication.
- Cross-project roles remain distinct: Auth-Gateway centralizes identity/OIDC; MusicHub provides deterministic direct music-provider discovery; AI-Gateway supplies AI capabilities to Rockpedia-specific catalog agents. AI agents are not a MusicHub capability.
- The PR head `05ba34e3b4bf1d9544c2549e4efc6cd37fbc72e6` passed workflow run `50043994014` (workflow #542): `dotnet-build`, `dotnet-test` and `docker-build` all succeeded (3/3). This is CI evidence for the exact head only; no Codespaces provisioning/runtime/browser/database validation has occurred.
- A documentation review corrected the guide's permission list, removed an unsupported claim that all sibling repositories pin the same .NET SDK, and clarified that the Rockpedia AppHost does not automatically start sibling services. The corrected documentation is on this branch; exact-head workflow run #543 (`50044357699`) for `db5f18cf1ac11c947373dfa32fc0936221718fe7` completed successfully with all three jobs passing.
- PR #64 remains Draft/open and unmerged. Codespaces use remains deferred under the owner's quota-conscious policy.

## Codespaces multi-repository scope and deferred-use policy — 2026-12-17

PR #64 remains Draft/open and unmerged. Its proposed Codespaces setup is intended as a **single on-demand multi-root workspace**, anchored to Rockpedia and able to clone the independent Auth-Gateway, MusicHub and AI-Gateway repositories as sibling folders.

- The workspace models the ecosystem boundaries: Auth-Gateway is the central identity/OIDC service; MusicHub is the independent provider discovery/integration service used by Rockpedia's direct discovery path; AI-Gateway is an independent AI capability service consumed by Rockpedia's specialized catalog agents. AI agents remain Rockpedia-specific and do not become a MusicHub capability.
- AI-Gateway is an integral Rockpedia service dependency, but its source repository, implementation lifecycle and versioning remain independent. This Codespaces change only provides workspace access; it does not implement, alter or validate the Rockpedia ↔ AI-Gateway runtime contract, orchestration, deployment or authentication.
- The devcontainer requests least-privilege additional Codespaces repository permissions for `marcosbrandi/Auth-Gateway`, `marcosbrandi/MusicHub` and `marcosbrandi/AI-Gateway`: `contents: write` and `pull_requests: write` only. GitHub requires the owner to review/authorize these permissions during creation of a new Codespace. No `write-all`, PAT or secret is introduced.
- GitHub does not apply changed repository permissions to an existing Codespace, even after rebuild. A future Codespace must be created from a branch containing the merged configuration.
- Documentation explains sibling clones, multi-root workspace use, separate Git histories/branches, per-repository SDK/tooling and independent Docker/Aspire/database lifecycles. Opening repositories together does not imply shared persistence or automatic service startup.
- The devcontainer no longer hardcodes `Rockpedia.slnx` as the globally selected solution, so the editor can work across separate repository roots.
- Owner policy: Codespaces are deferred and used only for important runtime/integration/visual validation; normal development remains GitHub branches/PRs and GitHub Actions. At most one active Codespace, smallest suitable machine, 15-minute idle timeout, no prebuilds, stop promptly and delete when no longer needed.
- No Codespace has been created or runtime-validated. No screenshots are available from this configuration. CI and runtime validation remain separate gates.
- This work is workspace configuration/documentation only. It does not merge PR #64 or authorize changes to the AI-Gateway repository, implementation of runtime integration, deployment or production use.


## Roadmap Mestre e atualização contínua (2026-12-19)

- Documento canônico de acompanhamento: `docs/project-roadmap.md`.
- Issue de acompanhamento: https://github.com/marcosbrandi/Rockpedia/issues/72.
- O roadmap contém fases, atividades concluídas/parciais/pendentes/adiadas, percentuais por atividade e fase, total geral ponderado e fila priorizada.
- **Regra permanente:** ao concluir cada atividade, atualizar `docs/project-roadmap.md` e Issue #72 antes de iniciar a próxima. Atualizar percentuais da atividade, fase e total geral; registrar evidência concreta (PR/commit merged, CI no SHA exato, testes e validação runtime quando aplicável), data, status e próxima atividade.
- Ao reordenar, dividir, adiar ou cancelar atividade por decisão do responsável, atualizar o roadmap e Issue #72 imediatamente, preservando histórico e justificativa.
- Não contar código em PR aberta/Draft como concluído no master. Distinguir implementação, validação local/runtime e prontidão para produção.
- Não retomar PR #65 / Issue #71 nem Issue #66 enquanto estacionadas/adiadas, salvo orientação explícita.
- Percentuais iniciais são estimativas de escopo, não métricas de código; recalibrar com critérios de aceite verificáveis conforme as auditorias avancem.

## RP-001.5 closeout (2026-12-21)

PR #92 (issue #78, Line-up and member period editing) squash-merged to master as `086bebfdd7d6bfdddeea452854f5b3df647528f`. Post-merge CI [50777471522](https://github.com/marcosbrandi/Rockpedia/actions/runs/50777471522) succeeded. Issue #72 updated; RP-001 remains open. No phase percentage change or runtime validation implied.


## RP-001.6 catalog pagination — 2026-12-21

- PR #94 merged to `master` by squash as `358350c5a825ac493a102fd290c1d80ff7ff6b11`; issue #79 closed.
- Added reusable `CatalogPagination` and enabled it on Artists, Persons, Titles, Songs and Releases. Search resets to page 1; applied search and genre criteria remain stable during page navigation; API `TotalCount` drives page count.
- Exact-head PR CI run `50792405312` passed. Post-merge master CI run `50793160964` was still in progress at the time of this update; do not claim post-merge validation until it succeeds.
- Browser/runtime validation remains pending. RP-001 remains open; no phase/global percentage recalibration was made.
- Documentation synchronization is in PR, not yet merged. Next RP-001 queue: #80 PostgreSQL integration tests, then #81 lifecycle/aliases; #82 requires query measurement; #83 remains a domain decision.


## Repository language policy (2026-12-21)

All repository artifacts must be written in English, including source code, comments, documentation, roadmaps, project memory, commit messages, issues and pull requests. This policy applies to all repositories in the project ecosystem (Rockpedia, Auth-Gateway, MusicHub and AI-Gateway). The owner may communicate in any language; the conversation language does not change the repository language. Preserve proper names and user-facing localized content where explicitly required. Correct non-English repository documentation without losing historical decisions or evidence.


## RP-001.7 PostgreSQL integration — 2026-12-22

- PR #96 merged as `eec883b47cc4eb239a1a6198cc38ae6d35d25a04`; PR #97 merged as `1d410a6926b38996848070a0d4a9a1ecaca4e082`.
- Real PostgreSQL tests cover Role/RoleAlias and Genre/GenreAlias restoration conflicts, partial-unique-index enforcement, and TitleSong uniqueness, soft-delete/reuse and restoration behavior.
- Exact-head PR CI for #97 passed in run [50879961871](https://github.com/marcosbrandi/Rockpedia/actions/runs/50879961871). Post-merge master CI passed in run [50939914198](https://github.com/marcosbrandi/Rockpedia/actions/runs/50939914198).
- Issue #80 is closed. No phase/global percentage recalibration is implied; browser/runtime validation remains pending.
- The push workflow path filter was corrected so test-only changes under `tests/**` and changes to `Rockpedia.slnx` trigger post-merge validation.
- RP-001 remains open. Next audit items are #81 lifecycle/aliases, #82 tracklist performance (measurement first), and #83 Artist Type domain decision.

## RP-001.6 post-merge validation correction — 2026-12-22

The post-merge master workflow for pagination, run [50793160964](https://github.com/marcosbrandi/Rockpedia/actions/runs/50793160964), completed successfully. This supersedes the earlier pending status recorded above. Browser/runtime validation remains pending.


## RP-001.10 — Artist Type owner decision (2026-12-22)

- Issue #83 is resolved at the domain-decision level: `Artist` has exactly one `Type`, represented by a code-defined enum, not an administrable catalog entity.
- Initial enum values: `Band`, `SoloArtist` and `Project`. `Duo` and `Trio` are excluded because member count is not an identity category; generic `Group` is omitted as redundant.
- The decision is recorded in `docs/architecture/domain-closure-proposal.md` and `docs/project-roadmap.md`.
- This is documentation-only. No `Artist.Type` property, EF mapping, database column, migration, API or UI was introduced. A future implementation requires an owner-reviewed backfill/default strategy for existing Artist records; do not infer types automatically.
- Issue #82 remains open and measurement-first. Its static N+1 evidence is not a runtime benchmark and does not authorize optimization.


## Historical repository reconciliation — audit of 2026-12-18

Preserved from draft PR #70 for historical traceability. The following statuses describe the audit date, not current project state. PR #63 was subsequently closed as superseded; PR #65 remains parked pending explicit authorization. No moderation implementation is incorporated by this documentation.

### PR #63 — ranking documentation synchronization

- PR: https://github.com/marcosbrandi/Rockpedia/pull/63
- Branch: `docs/record-ranking-settings-merge-2026-12-16`.
- Head at audit: `ce04346dd550a1bfd4c326d5c9dddc5888052d26`.
- The PR changes only `PROJECT_MEMORY.md` (17 additions, 1 deletion), recording the actual PR #62 merge and its validation evidence.
- Exact-head workflow run `49935019917` passed.
- At audit, the PR remained open and GitHub reported it as non-mergeable (`dirty`) because it was based on the pre-merge history and was 24 commits behind current `master`. Its useful documentation was incorporated into this memory update branch; do not merge the stale PR as-is.

### PR #65 — comment and catalog information reports

- PR: https://github.com/marcosbrandi/Rockpedia/pull/65
- Branch: `feature/comment-reports-2026-12-17`.
- Head at audit: `be3ffc38ac5a3f598d8903b852404ac463d7c3fd`.
- Draft PR; 119 commits on the branch, 30 changed files, 4,699 additions and 157 deletions. GitHub reported the PR as non-mergeable (`dirty`) and 24 commits behind current `master`.
- The feature includes comment reports, catalog-information reports, moderation/review history, reporter-scoped private reads, administrator review flows, reconsideration, cursor-based comment pagination, PostgreSQL constraints and indexes, and application/API tests.
- Exact-head CI evidence was not found for `be3ffc38ac5a3f598d8903b852404ac463d7c3fd`. Workflow run #619 failed on the older commit `7dad80652bf415d9e01f32688c52a0b4ee07f0d9`; that run is not evidence about the current PR head. Earlier workflow #613 passed on `5d22ae2b65978ee3feea6c8bbf21a908026e16b8`, also not the current head.
- The earlier #619 test compilation errors involved treating `CommentPageResult` as a collection rather than using `.Items`; the inspected current test source uses `.Items`, but this does not replace exact-head CI.
- No formal review submissions or inline review threads were present at audit time.
- PR #65 also changes `PROJECT_MEMORY.md` with 133 additions. That branch contains a chronological sequence of P2-17 progress snapshots; several earlier entries describe implementation stages that later commits supersede, and its header still says 2026-12-16. Preserve that chronology as historical evidence, but do not merge the branch's memory file wholesale without reconciling the stale header, the stale PR #62 status, and the final PR #65 state against this current repository memory.
- Remaining validation/review areas include rate limiting/abuse controls, notification expectations, MudBlazor user/admin workflows, end-to-end coverage, migration integrity, relational constraints, audit behavior, and privacy boundaries. Do not merge until the branch is reconciled with current `master`, exact-head CI passes, and code review is complete.

### 2026-12-18 repository reconciliation decisions

- Current canonical branch is `master`; the old `main` branch is historical and was 738 commits behind `master` with no unique commits at the audit. Do not delete it without a separate reference/dependency check and explicit approval.
- The repository README is current and reflects the .NET 11, Blazor WebAssembly, MudBlazor, PostgreSQL, Clean Architecture and Aspire direction. `STATUS.md` is intentionally historical; do not rewrite it merely because it is not the live status source.
- The repository memory itself had stale PR #62 status and a 2026-12-16 header; this update corrects those facts and records the PR #63/#65 state.
- The 24 commits on `master` since the shared base `d0ca9a8` include Codespaces/workspace documentation and configuration, shared MudBlazor styling, dashboard-template references, and related documentation. The initial file-level comparison did not show overlap between these commits and PR #65 implementation files; the shared `PROJECT_MEMORY.md` requires deliberate reconciliation.
- A dedicated branch `docs/project-memory-sync-2026-12-18` is used for this update. This is documentation-only; it does not rebase or rewrite PR #63 or PR #65, merge either PR, or modify `master`.
- The GitHub connector available during this audit supports repository/file operations but did not expose a direct branch-rebase operation. Do not simulate a rebase by force-moving refs or manually recreating commit history. Reconcile branches through a normal Git rebase/merge workflow with full diff and exact-head validation.
- No branches were deleted. No PR was merged. No changes were made to Auth-Gateway, AI-Gateway, Sentinel, or MusicHub.


## Mandatory query-efficiency standard — no N+1

This rule applies to every repository, branch, feature and service that contributes to RockPedia, including the consolidated repository and all source/reference repositories used during assimilation.

- Prefer collection-level/batch read contracts and set-based database queries (EF Core projections, joins, grouped aggregates, and bounded IN queries) whenever loading related collections.
- Review both HTTP/API request fan-out in UI/components and database-command fan-out in Application handlers, Infrastructure stores/repositories, and ORM queries. A single HTTP endpoint is not considered batched if its handler still performs one database read per child.
- Do not perform per-item network or database reads inside loops, LINQ projections, callbacks, or nested handlers when the same data can be loaded in a bounded number of batch queries.
- Never disguise N+1 by parallelizing per-item calls with Task.WhenAll; request/query count must remain bounded as collection size grows.
- Do not classify a legitimate single-entity lookup or processing of already-loaded in-memory data as N+1. Confirm that the repeated operation actually performs I/O.
- Preserve deterministic ordering, soft-delete/restore behavior, authorization, publication visibility, merge semantics, and all existing domain rules when introducing batch projections.
- Add tests/instrumentation showing HTTP request counts and SQL command counts remain bounded as related-row counts grow. Keep these two measures distinct; use relational/PostgreSQL-backed tests where translation or query behavior matters.
- Capture baseline and post-fix measurements for representative collection sizes when runtime measurement is feasible. Never claim runtime performance evidence from static inspection alone.
- Apply the same audit during source-repository assimilation: identify inherited N+1 patterns before copying code, fix them in maintained implementation branches, and record why reference-only code is intentionally left unchanged.
- Before closing a feature or consolidation task, perform a focused N+1 scan across its UI, API, Application, and Infrastructure paths and record confirmed cases and false positives.
## Rockpedia ecosystem membership — owner-confirmed (2026-12-22)

This repository is an active component of the **Rockpedia ecosystem**. The
complete active component set is:

- **Rockpedia** — central catalog/product.
- **Auth-Gateway** — shared authentication component.
- **MusicHub** — reusable music-provider integration and discovery component.
- **AI-Gateway** — AI gateway component.
- **Sentinel** — marketplace-monitoring component.

This is an ecosystem-membership statement, not a claim that every component
has a direct runtime dependency on every other component. Each repository
retains its own product scope and authoritative project decisions; cross-repo
dependencies and integration contracts must be explicit and verified.

**Out of scope:** Forge is not part of the Rockpedia ecosystem or this
ecosystem-governance scope. A possible future adaptation of Forge to shared
practices would require a separate decision and does not make it a current
member. Historical/reference repositories RockLibV2, RockLib-V1, RockLibNew
and RockCatalog are not active ecosystem components.

When consulting or updating cross-repository context, use this exact
five-repository membership list. Do not infer membership from architectural
similarity, shared tooling, or historical lineage.


## Exact merge-SHA branch cleanup correction — completed (2026-12-23)

- Applicable shared baseline: Repo-Governance v1.3.0, exact governance commit `6658389af2e8bab1068c8750d64e3de2bc73277e`; normative documents: `docs/governance/BRANCH-LIFECYCLE.md` and `docs/governance/PROCESS-VERIFICATION.md` at that pinned commit.
- PR #125: https://github.com/marcosbrandi/Rockpedia/pull/125; source branch: `fix/exact-merge-sha-branch-cleanup-2026-12-23`; squash merge commit: `1fa0af094d1501d4eee7fb09d80bac5190c88892`.
- The workflow now scopes automatic cleanup to the merged PR whose `merge_commit_sha` equals the successful validation run's `head_sha`. The manual retroactive sweep independently requires a successful `Validate Rockpedia development scaffold` push run for each candidate's exact merge SHA.
- Deletion also requires the PR to be merged into `master` from this repository, no open PR on the source branch, an unprotected source branch, and the current source ref to equal the PR's recorded `head.sha`. Missing metadata, failed/missing exact-SHA validation, open PRs and advanced branches are preserved. No generic latest-master-success fallback remains.
- Exact-SHA post-merge validation: workflow run #51444478909 succeeded on merge SHA `1fa0af094d1501d4eee7fb09d80bac5190c88892`.
- Automated cleanup: workflow run #51444917567 succeeded; job `Delete validated merged source branches` succeeded. A subsequent branch lookup confirmed the source branch is absent.
- No branch was manually deleted. This closes the workflow correction; it does not claim product functionality, browser/runtime validation, or production readiness.


## Dashboard SSE architecture prototype — 2026-12-25

- Owner prioritized a common live-UI architecture across Rockpedia, Auth-Gateway, AI-Gateway, MusicHub and Sentinel. The shared UI direction is MudBlazor dashboards with server-derived aggregates and automatic updates; each repository retains ownership of its technical adoption decision.
- Current branch: `feat/dashboard-sse-architecture-2026-12-25`, based on master `4ae2a3403ceac3bc20a8997f87971069914ebd0b`. Latest code/proxy-validation head: `2822aad0142fd8b3f7cb331b6c1a0c620e8f3106` (PR #134). The subsequent documentation-only sync is at `67599fec918205a75ce3e80262bf9e394011bff7`.
- Added proposed ADR-006, `docs/decisions/ADR-006-live-ui-updates-sse.md`, and updated the target architecture and architecture index. SSE is proposed as the default for one-way server-to-browser invalidation; HTTP remains the source for reads and commands. SignalR is retained only during prototype comparison.
- Implemented an initial API SSE endpoint, bounded per-subscriber channels (capacity 1 with coalescing), heartbeat events, a Blazor WebAssembly HttpClient/SseParser client with reconnect/backoff and snapshot refresh, and Nginx response-buffering disabled for `/api/events/`. Existing SignalR hub remains registered and receives the same notification during the prototype.
- Added API tests for multi-client fan-out, event payload and slow-subscriber coalescing. The first exact-head CI run #862 passed .NET build and Docker builds but exposed an SSE handshake test failure (HTTP 499 before the initial event). The prototype now emits an immediate `connected` event, the tests consume it, and redundant package references were removed. Runs #865 (code head `44c33a92911bc3a8e191ccd42b5bee9b53f2f4c6`) and #866 (documentation head `63ac1f8deee592db31eea2e2aa3fbf40b2061269`) passed .NET build, Docker builds and all 296 tests (119 Domain, 86 Application, 55 Infrastructure, 36 API). The CI workflow was then extended to start temporary PostgreSQL/API/Web containers and test the SSE handshake through Nginx. Run #868 passed builds/tests and started all containers, but the proxy assertion incorrectly expected Nginx to forward `X-Accel-Buffering`, which Nginx consumes as an internal control header. The check now validates that header directly from the API and separately verifies prompt `connected` event delivery through Nginx. Exact-head run #869 completed successfully on `2822aad0142fd8b3f7cb331b6c1a0c620e8f3106`: .NET build, both Docker images, all 296 tests, PostgreSQL/API/Web container startup, direct API SSE headers/handshake and the initial event through Nginx all passed. Documentation-only head `67599fec918205a75ce3e80262bf9e394011bff7` is being revalidated by run #870. Browser rendering, long-duration connections, real network interruption/reconnect and multi-instance delivery remain outstanding. The prototype is single API process only and is not production/scale-out ready. Durable outbox and cross-instance event fan-out remain explicit gates.
- Shared hosting topology proposal added to Repo-Governance PR #29 on branch `docs/shared-infrastructure-hosting-study`, exact head `c510da565234a8ef3e556dc908e3bd33e53200c2`: one shared Linux VPS, Docker Compose, Caddy, one PostgreSQL server with separate databases/roles, independent application containers, persistent volumes and off-host backups; added a detailed SmarterASP.NET shared and semi-dedicated hosting assessment alongside its Linux VPS. Documentation validation run #68 passed on that exact head. This is research/proposal only; no provider, purchase, account, DNS, server or deployment was approved or created.
- No changes were made to Auth-Gateway, AI-Gateway, MusicHub or Sentinel in this slice. Their current UI/hosting architectures must be individually reconciled before adoption. AI-Gateway's existing SSE token streaming is prior art, not proof that its dashboard invalidation transport is implemented.


## Dashboard SSE prototype — exact-head CI update (2026-12-25)

This entry supersedes the earlier pending CI references in the dashboard SSE section above.

- Repo-Governance baseline currently adopted by Rockpedia: v1.5.0, exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, adoption PR #131 (per the current Repo-Governance adoption registry). Older entries referring to v1.3.0 describe historical state only.
- Rockpedia PR #134 remains open and draft: https://github.com/marcosbrandi/Rockpedia/pull/134. Exact tested implementation head: `e2325b0cc3b15ddaee2cdcfd5f49cc13b8874473`.
- Exact-head CI run #51790990230 succeeded on that SHA: .NET build; 296 tests (119 Domain, 86 Application, 55 Infrastructure, 36 API); API and Web Docker image builds; temporary PostgreSQL/API/Web startup; direct API SSE headers and immediate handshake; Nginx-proxied SSE initial-event delivery; and container cleanup.
- This proves container-level handshake and reverse-proxy flush, not browser rendering, long-lived browser connections, real interruption/reconnect, or multi-instance delivery. The prototype remains single-process, not production-ready, and not merged. SignalR remains in place; no phase percentage change.
- Hosting research PR #29 in Repo-Governance remains open; exact head `c510da565234a8ef3e556dc908e3bd33e53200c2`; documentation validation run #51790482424 succeeded. This is a non-normative study only; no provider or deployment was selected or authorized.


## Dashboard SSE prototype — exact-head browser reconnection validated (2026-12-25)

This entry supersedes earlier pending browser-validation notes in this file.

- Rockpedia PR #134 remains open and Draft: https://github.com/marcosbrandi/Rockpedia/pull/134. Implementation head: `c6c6ba37deeb69deac3beb9026a106b3dff764ff`; subsequent documentation synchronization head: `14b60689f776af25fb9b7d52b26d504d0d69aace` on `feat/dashboard-sse-architecture-2026-12-25`. No merge or production deployment was performed.
- Exact-current-head CI run [#51792761003](https://github.com/marcosbrandi/Rockpedia/actions/runs/51792761003) (run #879) passed all three jobs: .NET build, full solution tests, and Docker/browser smoke tests. The Docker job built API and Web images, started PostgreSQL/API/Web, verified direct API SSE headers/handshake, verified prompt SSE flush through Nginx, installed Chromium, executed the dashboard reconnection test, and cleaned up the containers.
- Documentation synchronization was also validated on exact head `14b60689f776af25fb9b7d52b26d504d0d69aace` by [CI run #51793316171](https://github.com/marcosbrandi/Rockpedia/actions/runs/51793316171) (run #882); all three jobs passed, including the Chromium reconnection test. The ADR records the proposed PostgreSQL outbox/LISTEN-NOTIFY scale-out design; this is design documentation only, not implementation.
- Chromium test now pauses the API container while the browser and Web/Nginx container remain active. It verifies that missing heartbeats cause the dashboard to leave Live, then resumes the API and verifies that the dashboard reconnects and returns to Live. This passed on the exact current PR head. Intermediate run [#51792721203](https://github.com/marcosbrandi/Rockpedia/actions/runs/51792721203) (run #878, head `b55669a348f0681d5652baadaa1cfdab8acc5864`) also passed.
- Earlier browser test run #876 failed because Playwright browser offline emulation did not interrupt the already-established SSE stream; this was an invalid fault-injection method, not evidence of reconnect failure. Code review also found that `Task.WaitAsync` timed out the await without canceling the underlying pending `MoveNextAsync`. The client now uses a connection-scoped cancellation token with a 45-second inactivity deadline, which cancels the pending SSE read and response before retry. The test fault injection was changed to pause/resume the API container.
- Proven now: .NET build, solution tests, Docker image builds, PostgreSQL/API/Web integration startup, direct and Nginx-proxied SSE handshake/flush, browser rendering of Live status, stale-stream detection, and browser reconnect after API heartbeat interruption.
- Still not proven/implemented: long-duration soak and resource behavior, full lifecycle/navigation/disposal races, durable transactional change capture, recovery after listener/process restarts, multi-instance fan-out, production reverse-proxy/hosting behavior, and authorization for future user-specific event streams.
- Current broadcaster and subscriber registry remain in-process; the prototype is single API process only. SignalR remains registered for comparison/rollback. Do not scale out, remove SignalR, promote the ADR to Accepted, propagate implementation to other repositories, or claim production readiness until the remaining gates are addressed.
- No phase/global percentage change. The PR remains Draft and no merge is authorized by this validation result.

## Candidate PostgreSQL outbox and multi-instance design — investigation notes (2026-12-25)

- The current `CatalogUnitOfWork` calls `IDashboardChangeNotifier` only after commit; the API broadcaster and `DashboardEventStream` are singleton, process-local components. This cannot notify clients connected to another API replica and does not durably capture direct SQL writes.
- The Dashboard snapshot currently reads Artists, Persons, Titles, TitleTypes, Songs, Releases, Recordings, TitleRatings, SongRatings, CollectionItems, Comments, TitleSongs, TitleGenres, SongGenres, Genres, Users and RankingThresholdTiers. Trigger coverage must be derived from the final aggregate dependencies, not guessed from endpoint names.
- Candidate design for review (not implemented/approved): PostgreSQL statement-level AFTER triggers on dashboard-relevant tables insert compact records into a transactional outbox and issue `pg_notify` on a dedicated channel in the same transaction. Rollback therefore removes both the outbox row and notification. Statement-level triggers avoid per-row event amplification for bulk DML; application-level debounce/coalescing still applies.
- Every API replica maintains its own PostgreSQL LISTEN connection. PostgreSQL broadcasts each committed NOTIFY to every listener, and each replica fans an invalidation to its own local SSE subscribers. NOTIFY is only a wake-up hint; the durable outbox/watermark remains the recovery source. On listener reconnect, subscribe first and then read a durable monotonic watermark to close the LISTEN startup race and detect changes missed while disconnected. Browser reconnect continues to refetch the authoritative snapshot; the design does not require replaying every individual invalidation.
- Retention/cleanup must not erase the monotonic watermark needed to detect missed changes. No separate Redis/broker should be introduced unless measurements show PostgreSQL LISTEN/NOTIFY plus the outbox is insufficient.
- Before implementation: map the precise dashboard dependency tables, define outbox schema/index/retention and watermark semantics, decide whether triggers cover every required direct-SQL writer, test transaction rollback and bulk statements, validate multi-replica fan-out/recovery, and ensure listener connection lifecycle/health are observable. Keep this as a Rockpedia-owned ADR/implementation decision, not Repo-Governance policy.


## PostgreSQL SSE scale-out prototype — validation (2026-12-25)

- Draft PR #134 remains open; no merge or deployment authorized. Implementation head `25dcc9edf034b423831a8ca76ae8351e65427d9c` passed [CI #51797100958](https://github.com/marcosbrandi/Rockpedia/actions/runs/51797100958): .NET build, solution tests, Docker images and browser smoke tests all passed.
- Transactional PostgreSQL triggers capture dashboard-relevant writes in an outbox, coalesced per transaction. Each API replica listens on its own connection; after LISTEN is active, startup/reconnect unconditionally invalidates local snapshots. This avoids assuming sequence allocation order equals commit order. Browser clients refetch authoritative snapshots.
- PostgreSQL integration tests cover two independent listeners, rollback, transaction coalescing and a restarted listener after a missed change. This is not a full multi-host deployment test. Retention, monitoring, long-duration resource behavior, lifecycle races and production topology remain open.
- ADR-006 remains proposed; SignalR remains available. No ecosystem rollout, production deployment, merge or roadmap percentage change is implied. Documentation synchronization follows the implementation validation.


## Two-replica SSE smoke validation (2026-12-25)

Draft PR #134: exact head `816f0efd97d29a32af29b61e8998c273ce3c851c` passed [CI #51799113183](https://github.com/marcosbrandi/Rockpedia/actions/runs/51799113183). Two API containers received a new SSE invalidation after a direct PostgreSQL notification. Transactional outbox behavior is covered separately by integration tests. No production readiness, merge or deployment is implied. Long-duration resource behavior and lifecycle races remain open.


### Dashboard SSE concurrency regression — 2026-12-25

Added in-process regression tests for 128 concurrent subscriptions, fan-out and subscription cleanup, plus latest-value coalescing for a slow subscriber after 1,000 notifications. These are bounded functional tests, not a network load or memory benchmark. CI [run #51802240709](https://github.com/marcosbrandi/Rockpedia/actions/runs/51802240709) for head `987cbd280e88c67bbc0db596c2178947d5e45cde` was in progress at recording time. Long-duration resource measurements, HTTP connection load, lifecycle races and production topology remain open. PR #134 remains draft; no merge or deployment authorized. No progress percentage change.


## SSE 128-client resource validation — 2026-12-25

- Draft PR #134, exact head `09d997e11195cdd5cad332538a2d3372630b69ec`, passed [CI #51802840176](https://github.com/marcosbrandi/Rockpedia/actions/runs/51802840176), all three jobs. The solution test job passed 299 tests (119 Domain, 86 Application, 55 Infrastructure, 39 API); Docker/browser smoke also passed.
- The Docker job held 128 simultaneous HTTP SSE clients for 60 seconds, 64 per API replica. All 128 received the initial connection event and heartbeat. Twelve Docker stats samples: replica 1 memory 63.52–69.76 MiB, peak sampled CPU 1.89%; replica 2 memory 63.05–71.11 MiB, peak sampled CPU 0.50%. The GitHub runner reported 15.61 GiB available.
- This is a measured functional/resource baseline on GitHub-hosted CI, not a provider-host benchmark. It supports viability for a modest VPS topology but does not prove Contabo or SmarterASP behavior, long-duration soak, production resource ceilings, or hosting-provider request limits.
- PR #134 remains a prototype; ADR-006 remains Proposed. Outbox retention, operational monitoring, lifecycle races, provider-specific reverse-proxy/request lifetime and production topology remain open. SignalR remains registered for rollback. No production deployment, ecosystem rollout or roadmap percentage change is implied.


## Dashboard SSE prototype — merged and post-merge validated (2026-12-25)

- PR [#134](https://github.com/marcosbrandi/Rockpedia/pull/134) was merged by squash into `master` as exact commit `b89cc2a5ff048cd8147f91a303212bd1197f61c4`.
- Post-merge [CI run #51804812850](https://github.com/marcosbrandi/Rockpedia/actions/runs/51804812850) passed all three required jobs against that exact master commit. This includes .NET build, the complete solution test suite, Docker startup and Nginx SSE checks, two-replica PostgreSQL notification fan-out, 128 simultaneous SSE clients with heartbeat/resource sampling, and browser reconnection.
- Automated branch cleanup [run #51805401888](https://github.com/marcosbrandi/Rockpedia/actions/runs/51805401888) succeeded. It verified the exact post-merge validation SHA and the source branch head, then deleted `feat/dashboard-sse-architecture-2026-12-25`. A subsequent branch lookup confirmed the source branch is absent. No manual deletion was performed.
- Resource baseline remains the CI measurement: 128 clients for 60 seconds, 64 per API replica; replica 1 63.52–69.76 MiB and peak sampled CPU 1.89%; replica 2 63.05–71.11 MiB and peak sampled CPU 0.50%. This is not a Contabo/SmarterASP production-host benchmark.
- ADR-006 remains Proposed. SignalR remains available; no production deployment, migration execution, SignalR removal or ecosystem rollout is implied. Long-duration soak, provider-specific request lifetime, outbox retention/cleanup, monitoring, lifecycle races and production topology remain open. No roadmap percentage change.


## Dashboard SSE operational maintenance — branch implementation (2026-12-25)

- Branch: `feat/dashboard-outbox-operations`, based on `master` at `c13f44e085dfc669ab6fb1013821fa86e06f7d07`. Work is branch-local and unmerged.
- Added `DashboardOutboxMaintenanceService`: PostgreSQL cleanup retains 30 days by default, executes batches of 1,000 rows, caps each six-hour cycle at 10 batches, uses the existing `occurred_at_utc` index and `FOR UPDATE SKIP LOCKED`, and logs aggregate deletion counts. Settings are configurable and clamped to safe operational ranges; cleanup is independently disableable. Transient database failures retry after one minute, avoiding a full six-hour wait if PostgreSQL is still starting or recovering.
- Added `DashboardPostgresListenerHealth` and per-replica state transitions for successful LISTEN, notification receipt, disconnect and retry failure. `GET /health/dashboard-events` reports connected/disconnected/disabled without exposing exception messages or connection data. Existing `/health/live` and `/health/ready` semantics are unchanged.
- Added a PostgreSQL integration assertion that expired outbox rows are deleted while a recent row remains, and unit tests for listener-health state transitions and disabled state.
- Updated ADR-006, the detailed roadmap, README and Docker/Aspire operations guide to describe the implementation, configuration and outstanding gates. No functional progress percentage change.
- Exact-head validation passed on `5ce187a29d24813ac8636c7794aca682fc9ab884`: [CI run #51853347781](https://github.com/marcosbrandi/Rockpedia/actions/runs/51853347781) completed successfully across .NET tests, .NET build and Docker/browser smoke. The Docker job verified direct SSE headers/handshake, Nginx-proxied flush, invalidation across two API replicas, concurrent connections/resource sampling, browser SSE behavior and reconnection; all steps and cleanup succeeded.
- The owner explicitly decided that no Contabo VPS or SmarterASP validation will be performed in this phase. Do not treat provider-specific hosting/request-lifetime tests as a current blocker; defer them until a concrete deployment/provider is selected. The architecture decision for this phase will use repeatable GitHub-hosted CI evidence and documented provider capabilities/limits. PR #138 remains Draft, open and unmerged; CI does not authorize merging, production migration/deployment, SignalR removal or ecosystem rollout. PR #137 remains a separate Draft validation workflow. ADR-006 remains Proposed; external monitoring integration and broader lifecycle race coverage remain open for production-readiness assessment.


## Ecosystem-wide SSE-only architecture decision and SignalR retirement (2026-12-25)

- Owner decision: SSE is the exclusive approved transport for server-to-browser live updates across the active ecosystem (Rockpedia, Auth-Gateway, MusicHub, AI-Gateway, Sentinel and future active components). HTTP remains authoritative for commands and reads.
- SignalR is rejected for availability-of-infrastructure and cost reasons. It must not be used as a default, optional adapter, fallback or rollback path. Existing SignalR functionality must be migrated to SSE + HTTP and its dependencies removed after replacement validation.
- Repo-Governance v1.5.0 is process-only and explicitly leaves architecture/technology decisions to each project. The ecosystem decision is therefore recorded in Rockpedia ADR-006 and must be adopted through project-owned architecture records in the other repositories; this is not a new Repo-Governance technical rule.
- ADR-006 is Accepted as an architecture decision. This does not mean every repository has migrated or that production readiness is complete.
- On branch `feat/dashboard-outbox-operations` (Draft PR #138), removed `DashboardHub.cs`, SignalR registration and endpoint mapping, the Web SignalR client package, and the SignalR-specific negotiation test. Updated notifier/broadcaster comments and the target architecture to describe SSE as the only live-update transport.
- Branch remains unmerged. Exact head `bd9825836069637e3c3731c114f4bd79d3e84c00` passed [CI #51855509215](https://github.com/marcosbrandi/Rockpedia/actions/runs/51855509215) across .NET tests, .NET build and Docker/browser smoke, including direct/proxied SSE, two-replica fan-out, concurrent resource sampling and browser reconnection. This is branch validation, not merge or production approval.
- PR #137's 30-minute soak passed [run #51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772): 128 SSE clients across two API replicas, 30 notification rounds delivered to all clients, heartbeats delivered, no stream errors, and cleanup successful.
- No Contabo VPS or SmarterASP validation will be performed in this phase. Provider-specific request-lifetime/proxy checks are deferred until a concrete provider/deployment is selected.
- Remaining production-readiness follow-ups: external monitoring integration and broader lifecycle/navigation/disposal race coverage. No production deployment or merge is authorized by this decision.



## SSE-only ecosystem decision — integration and post-merge validation complete (2026-12-25)

- Owner decision remains: SSE is the exclusive approved transport for one-way server-to-browser live updates across active Rockpedia ecosystem repositories. HTTP remains authoritative for commands and reads. SignalR is rejected with no fallback, rollback or optional adapter.
- Rockpedia PR #138 merged to `master` as `1b6842dbc6c4f88f820c561649dc6277f981f7f6`. It integrates bounded outbox retention, per-replica listener health and removes `DashboardHub`, SignalR registration/mapping, the Web client package and the SignalR-specific negotiation test. Exact-SHA post-merge validation [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) passed all three jobs. Automated cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded; `feat/dashboard-outbox-operations` was confirmed absent.
- Rockpedia PR #137 merged to `master` as `588dbf382841e3e9fdaae6f9aaf1c3dd8daf8ddd`. It integrates the repeatable 30-minute SSE soak workflow. Exact-SHA post-merge validation [#51857809620](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857809620) passed all three jobs. Automated cleanup [#51858442486](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858442486) succeeded; `test/dashboard-sse-soak-2026-12-25` was confirmed absent.
- The 30-minute soak [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) passed with 128 streams across two API replicas, 30 PostgreSQL notification rounds delivered to every client, heartbeats delivered and no stream errors. Resource measurements are CI-runner observations, not production sizing guarantees.
- Companion-project master ADR adoption was merged and post-merge validated: Auth-Gateway PR #79 (merge `2bc0b74c43cd3fa06bad20a12422e8ff9fb219dc`, validation #51857705465, cleanup #51857930694); MusicHub PR #31 (merge `17bf064481fccb620e57f304842e4448eb5f344d`, validation #51857712419, cleanup #51857832068); Sentinel PR #23 (merge `c40a3e3b8cc65ff6e3bced8ab74b0688fda5e78f`, validation #51857719508, cleanup #51857836344); AI-Gateway PR #115 (merge `0404f632edd87c3ed426d761f22907a743732198`, validation #51857726909, cleanup #51857766690). All four source branches were confirmed absent after successful automated cleanup.
- AI-Gateway PR #116 reconciled README/ADR status after PR #115; it merged as `1a355084feae3a03f7442a7bedadb42c99c3caf3`, post-merge Global Governance [#51858239761](https://github.com/marcosbrandi/AI-Gateway/actions/runs/51858239761) passed and automated cleanup [#51858266587](https://github.com/marcosbrandi/AI-Gateway/actions/runs/51858266587) succeeded.
- AI-Gateway PR #114 remains open against `integration/consolidated`, exact head `06ec401a29d19dc03839425731e8169e6a04ef7f`. Documentation Governance [#51857330092](https://github.com/marcosbrandi/AI-Gateway/actions/runs/51857330092) passed; Build [#51857330084](https://github.com/marcosbrandi/AI-Gateway/actions/runs/51857330084) failed during restore because YamlDotNet 18.1.0 triggers NU1903 for high-severity advisory GHSA-r5w3-c3gf-w53h. Do not merge until the dependency audit blocker is resolved and exact-head Build passes. This is a separate implementation-branch documentation update; AI-Gateway's master ADR adoption is complete.
- No Contabo VPS or SmarterASP validation was performed. Provider-specific request-lifetime/proxy checks remain deferred until a concrete provider/deployment is selected.
- External monitoring integration and broader lifecycle/navigation/disposal race coverage remain production-readiness follow-ups. No functional roadmap percentage change, production deployment or production-readiness claim is implied.


## Dashboard SSE navigation lifecycle regression — PR #142 integrated and validated (2026-12-26)

- PR [#142](https://github.com/marcosbrandi/Rockpedia/pull/142) added a browser smoke regression for Dashboard → Artists → Dashboard navigation. It verifies that the first page-owned SSE stream is disposed and a fresh `/api/events/dashboard` request starts after returning to the Dashboard.
- The change is test-only; no production code or runtime behavior changed.
- Source branch: `test/dashboard-sse-navigation-lifecycle-2026-12-26`; final PR head: `7f1456f12987a38835189eb2ef45a32a4279d0ca`.
- PR-head CI [#51945003488](https://github.com/marcosbrandi/Rockpedia/actions/runs/51945003488) passed `dotnet-build`, `dotnet-test` and `docker-build`, including the browser navigation/SSE smoke step.
- PR #142 was squash-merged into `master` as `a8cf478378ca88bc58e966d7febb224dd03b96e4`.
- Exact-SHA post-merge validation [#51948262330](https://github.com/marcosbrandi/Rockpedia/actions/runs/51948262330) passed all three jobs on the merge commit.
- Governed automated cleanup [#51948829511](https://github.com/marcosbrandi/Rockpedia/actions/runs/51948829511) succeeded; the source branch was confirmed absent. No manual deletion was performed.
- This closes the navigation/disposal scenario added by PR #142, not every possible lifecycle race. Functional roadmap percentages remain unchanged.
- No Auth-Gateway contract or other ecosystem repository was changed.

## RP-001 / #110 — release tracklist database batching — 2026-12-24

- Opened Draft PR [#127](https://github.com/marcosbrandi/Rockpedia/pull/127) on branch `fix/release-tracklist-batch-read`, based on master `feb97fa30ef5ea46cb49dfdb6c0e5f4da7dd849c`.
- Implementation and PostgreSQL test-fixture code commit before this memory entry: `59a6fdf14eb8757b31096a8ced3897088835b486`.
- The `ListTracksQuery` handler now uses a joined set-based projection for Track + RecordingVersion + Recording + Title and a second joined batch projection for TrackArtist + Artist. The previous per-track and per-artist reads are removed from this handler.
- The query contract preserves track ordering, excludes soft-deleted Track/RecordingVersion/Recording/Title/Artist records, and applies public-vs-Admin publication visibility to Title, Recording and Artist.
- Added `ReleaseTracklistBatchPostgresTests`: compares a one-track medium with a 23-track medium (20 ordinary tracks plus Draft Recording, Draft Title and unpublished Artist cases). It asserts a fixed four reader-command count for both public and Admin reads and verifies the visibility differences. The test uses the existing seeded ReleaseFormat and `ROCKPEDIA_TEST_POSTGRES`.
- Exact-head CI run [#51471341999](https://github.com/marcosbrandi/Rockpedia/actions/runs/51471341999) passed on `a6ba75e057d8894a6d1b548b657e3f43b4a01cb4`: `dotnet-build`, `dotnet-test` and `docker-build` all succeeded. The test logs confirm `ROCKPEDIA_TEST_POSTGRES` was configured and `Rockpedia.Infrastructure.Tests` completed 56 passed, 0 failed, 0 skipped; the PostgreSQL-backed tracklist test executed rather than taking its no-environment early return.
- Technical review comment posted on PR #127 (review ID `6488913616`) against that exact head; no blocking issue was found in this scoped change. PR #127 remains Draft/open and unmerged. This is branch-only implementation, not integrated. No runtime benchmark beyond the explicit PostgreSQL query-count test is claimed.
- PRs #111 and #112 remain separate and open; no merge, rebase, branch deletion or status change was performed on them. Next work remains the other UI/API and Application/Infrastructure N+1 findings and baseline/post-fix measurements. Roadmap percentages remain unchanged.
## RP-001 N+1 audit — alias ambiguity batching (2026-12-23)

- PR #128: https://github.com/marcosbrandi/Rockpedia/pull/128
- Branch: `perf/batch-alias-ambiguity-counts`.
- Exact implementation head reviewed and validated: `ecbda7ff979d8bf11ca371325cda24112b981d44`.
- Person, Artist, Genre and Role alias-list handlers now resolve ambiguity with one set-based query per non-empty alias collection instead of one count query per alias. The query excludes the current owner and soft-deleted aliases; alias ordering and Admin `IncludeDeleted` listing behavior are preserved. Empty collections skip the ambiguity query.
- PostgreSQL-backed command-count coverage uses 12 aliases per owner type and asserts exactly 3 reader commands per list operation for Person, Artist, Genre and Role. Regression tests also verify ambiguity across distinct owners.
- Exact-head CI run [#51475420332](https://github.com/marcosbrandi/Rockpedia/actions/runs/51475420332) passed: `dotnet-build`, `dotnet-test`, and `docker-build`.
- Test logs confirm `ROCKPEDIA_TEST_POSTGRES` was configured. Test results: Infrastructure 58 passed / 0 failed / 0 skipped; Domain 119/119; Application 86/86; API 34/34.
- A technical review COMMENT was submitted on the exact head (review ID `6489159091`); no blocking issue was identified. Issue #110 records the validation evidence (comment ID `8015111953`).
- PR #128 remains Draft, open and unmerged. It does not close #110. Broader N+1 audit and runtime/baseline measurement remain outstanding. No roadmap percentage was changed; no branch was deleted.


## Evidence visibility batching — in review (2026-12-23)

- Issue #110: draft PR #129 batches public evidence visibility checks by target type in SourceStore. Single-target and batch paths share the same visibility predicates. Ordering and deletion/publication rules are retained.
- PostgreSQL test covers one versus fourteen evidence rows for TitleCredit, public/Admin visibility and empty results. The expanded test exercises all five target types: LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod. Exact-head CI must be verified after rebase; runtime baseline measurements remain outstanding.
- No merge or roadmap percentage change is implied by this draft.

## RP-001 — ingestion duplicate-detection batching (2026-12-23)

- The separate ingestion candidate recorded in Issue #110 is being handled as its own performance slice; it does not close the page-load N+1 audit or authorize any unrelated ingestion feature expansion.
- Working branch: `perf/batch-ingestion-duplicate-detection`, created from `master` at `feb97fa30ef5ea46cb49dfdb6c0e5f4da7dd849c`. The implementation changes are branch-local and are not integrated.
- The existing behavior was confirmed in `IngestionExecutionService.DetectDuplicateAsync` and `IngestionStore.SearchCatalogAsync`: one search per Person/Title/Song proposal; database `Contains` on the display name; ordering by display name; at most 20 candidates per term; then case/diacritic/whitespace-insensitive exact comparison in Application.
- The branch adds a batch-search port and resolves validated proposal items grouped by entity type. Each non-empty entity type is sent through one SQL reader command; per-term candidate subqueries retain the original `Contains`, ordering and `Take(20)` behavior. Explicit `duplicateOfId` values remain authoritative.
- Search terms are trimmed and identical raw terms are de-duplicated. Raw case variants remain separate database searches because the existing `Contains` query is case-sensitive; raw terms are retained through filtering and normalization is applied only for exact-match comparison. The existing Q7 normalized comparison remains in Application after candidate retrieval.
- Added an Application regression test for one batch call per entity type, repeated terms and case-sensitive candidate retrieval. Added a PostgreSQL integration test for fixed reader-command counts across Person, Title and Song searches, per-term 20-row limits and empty input.


## PR #130 — bounded test-job diagnostics (2026-12-27)

- On branch `perf/batch-ingestion-duplicate-detection`, commit `082d5b74414e503c5888e060c192cf1474c57111` updates `.github/workflows/validate-dev-scaffold.yml`.
- Replaces the single solution-wide `dotnet test Rockpedia.slnx` job with five independent matrix jobs: API, Application, Domain, Infrastructure and non-BrowserSmoke Browser tests. Each job receives its own PostgreSQL service so database-backed tests retain their configured execution path.
- Each matrix job has a 15-minute job timeout, emits normal console output and a TRX result, and enables the .NET test hang collector with a five-minute threshold and mini dump. TestResults artifacts are uploaded on success or failure for seven days. Matrix fail-fast is disabled so one project's failure does not hide the outcomes of the others.
- Prior exact-head workflow run #52135377725 was cancelled by the owner while the solution-wide test step was still running. Build and Docker jobs had succeeded; the test job had not produced a completed result. No test failure is inferred from the cancellation.
- The first matrix attempt #52138719819 started against intermediate workflow commit `3ae95b0da5532d023dd93fd378d60240005cf668`. A follow-up commit explicitly enabled `--blame-hang` and retained TRX/hang diagnostics as artifacts; therefore #52138719819 does not validate the final workflow revision.
- Exact-head CI run [#52138805059](https://github.com/marcosbrandi/Rockpedia/actions/runs/52138805059) completed successfully on `93aeca98e2501850c9d12e3041ee0c6c855592cd`. All seven jobs passed: `dotnet-build`; API, Application, Domain, Infrastructure and Browser unit test matrix jobs; and `docker-build`. Docker validation completed container startup, direct and Nginx-proxied SSE handshake/flush, two-replica dashboard invalidation, concurrent SSE connection/resource checks, and browser SSE/reconnection smoke. Five project test-diagnostics artifacts (TRX/hang diagnostics) were uploaded and remain available through 2027-01-03.
- The workflow change is branch-local and exact-head CI validated; PR #130 remains open and Draft. No merge, rebase or branch deletion was performed. No roadmap progress or runtime performance claim is changed.


## PR #130 — integration authorization and final head validation (2026-12-27)

- The owner explicitly authorized proceeding with PR #130 integration after the passing implementation/workflow validation on `93aeca98e2501850c9d12e3041ee0c6c855592cd`.
- The subsequent documentation-only synchronization commit `c15264abec7710c4b552ae6f500cd1f97106f7dd` was not covered by that CI run. A fresh exact-head CI run is required before merge; the earlier result is not attributed to this newer SHA.
- Integration method planned: squash merge, followed by the repository's required post-merge validation on the exact resulting `master` SHA. The source branch must remain until post-merge validation succeeds and the governed cleanup workflow confirms deletion eligibility.


## Query-efficiency standard — canonical reference

The mandatory no-N+1 and batch-by-default engineering standard is defined in [AGENTS.md](AGENTS.md#mandatory-query-efficiency-standard--no-n1), integrated through PR #111. Apply that canonical rule to all relevant UI, API, Application and Infrastructure work; this memory records status and does not duplicate the policy.


## CI validation tiers and SSE capacity separation — PR #146 (2026-12-28)

- Owner-authorized CI reorganization is proposed in Draft PR [#146](https://github.com/marcosbrandi/Rockpedia/pull/146), branch `ci/optimize-validation-workflows-2026-12-28`, based on `master` commit `47f8bd6280cf8bdc265e0f30fb7ab8abe89c08a4`.
- `.github/workflows/validate-dev-scaffold.yml` retains the workflow name `Validate Rockpedia development scaffold` and the existing required job identifiers `dotnet-build`, `dotnet-test` and `docker-build`.
- `dotnet-build` and the five-project `dotnet-test-project` matrix continue to run for every PR. A path-classification job determines whether Docker/container integration work is applicable. The required `docker-build` job is skipped for documentation-only/non-application changes and runs for application, browser-test, Docker or development-infrastructure changes. If path classification fails, `docker-build` runs and fails closed instead of silently skipping.
- Direct API SSE handshake/header checks and Nginx flush checks run only for dashboard/SSE-related changes. Two-replica notification fan-out runs only for listener, broadcaster, outbox or corresponding test changes. Browser SSE/reconnection smoke tests run only for Web, browser-test or SSE-related changes.
- Removed the 128-client concurrent connection/resource-sampling step from routine PR validation. The existing `.github/workflows/dashboard-sse-soak.yml` remains the dedicated capacity workflow: it now supports both manual dispatch and a weekly schedule (Sunday at 03:00 UTC), retains its 30-minute/128-client/two-replica exercise, and uses a concurrency group to avoid overlapping soak runs.
- The main validation workflow name and its exact-SHA master push completion event remain unchanged, so `cleanup-merged-branches.yml` continues to validate the exact post-merge SHA before automated branch cleanup. No branch-protection ruleset or cleanup workflow was changed.
- Workflow implementation commits: `5648959a64888c8402d1a5c15bf836e7d21cdf3b`, `4360c01e1e12dd7bf160466fa8b38325f307485b`, `a2d487268330c189d4232520c0e36de705edf71d`, `99a47b4072495b6d227641a577cfe3112e987150`, and `ed68ec8bdc13e261734d61a0bec5b3f49afd136f`. This memory synchronization is a subsequent commit on the same PR branch.
- Exact PR-head validation is pending. The PR's workflow-file change deliberately enables all integration tiers so the classifier, Docker smoke path, SSE checks, replica fan-out and browser checks are exercised together. No merge, deployment, application/runtime behavior change or functional roadmap percentage change is claimed.


## PR #146 — exact PR-head CI validation (2026-12-28)

- The workflow implementation and its first project-memory synchronization were validated successfully on exact PR head `f2f57cf17bfe436d60eb167bbfdc2010ad052108` by [Validate Rockpedia development scaffold run #987](https://github.com/marcosbrandi/Rockpedia/actions/runs/52291243308).
- All nine jobs passed: `changes`, `dotnet-build`, five test partitions (API, Application, Domain, Infrastructure and Browser unit), aggregate `dotnet-test`, and `docker-build`.
- Docker smoke passed API/Web image builds, PostgreSQL and API/Web startup, direct SSE handshake/headers, Nginx SSE flush, two-replica notification fan-out, browser SSE/reconnection, and container cleanup.
- The dedicated 128-client/30-minute capacity soak was not run in PR validation; it remains separate under manual dispatch and the new weekly schedule.
- This is PR-head validation only. PR #146 remains Draft/open/unmerged. Exact-SHA post-merge validation and governed source-branch cleanup remain pending integration authorization.
- This documentation-only validation record advances the PR branch after the tested SHA; the resulting new PR head requires its own exact-head CI run before any merge decision.

## Current integration and RP-001 reconciliation — 2026-12-28

This section supersedes earlier chronological snapshots below that describe PRs #112, #143, #145 or #146 as open, Draft, pending validation or awaiting cleanup. The current canonical branch is `master` at `db7ed044efba7d173350cd7e86a31d024d865345`.

### PR #145 — RP-001 current-state audit reconciliation

- PR: https://github.com/marcosbrandi/Rockpedia/pull/145
- Branch: `docs/rp001-audit-reconciliation-2026-12-27`.
- Final PR head: `50379778611e5825c2649685b5aaa6db99d23561`; exact-head CI [run #979](https://github.com/marcosbrandi/Rockpedia/actions/runs/52167211455) passed all eight jobs.
- Squash merge commit: `fae1d9324964ae61eaec9c09d0529f8ae2dc65ea); exact-SHA post-merge CI [run #980](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024) passed all eight jobs.
- Governed cleanup [run #37](https://github.com/marcosbrandi/Rockpedia/actions/runs/52169061480) succeeded; branch lookup confirmed the source branch is absent.
- Added `docs/architecture/catalog-closure-audit-reconciliation.md`, marked Passes 1–17 as historical observations, and reconciled `source-evidence-model.md` with the implemented Source/Evidence/CatalogReference behavior.
- This was a focused static audit and documentation change only. No application code, schema or migration changed; no browser/runtime validation was performed; functional progress percentages did not change.

### PR #143 — Dashboard SSE navigation lifecycle documentation closeout

- PR: https://github.com/marcosbrandi/Rockpedia/pull/143
- Final PR head: `48ab56552c72a6454bcadc6b35e255ec7f6beac0`; exact-head CI [run #981](https://github.com/marcosbrandi/Rockpedia/actions/runs/52169773098) passed all eight jobs.
- Merge commit: `78361733047b58e5f9145c6ec451f051e41f1cec); exact-SHA post-merge CI [run #982](https://github.com/marcosbrandi/Rockpedia/actions/runs/52171794601) passed all eight jobs.
- Governed cleanup [run #38](https://github.com/marcosbrandi/Rockpedia/actions/runs/52172486628) succeeded; source branch confirmed absent.
- Documentation-only synchronization of PR #142. No application code or functional percentage changed.

### PR #112 — mandatory batch-query / no-N+1 standard

- PR: https://github.com/marcosbrandi/Rockpedia/pull/112
- Final PR head: `28e76045c9510f49735d57d74ed4aa0285e0b4d0`; exact-head CI [run #984](https://github.com/marcosbrandi/Rockpedia/actions/runs/52287396386) passed all eight jobs.
- Merge commit: `47f8bd6280cf8bdc265e0f30fb7ab8abe89c08a4`; exact-SHA post-merge CI [run #985](https://github.com/marcosbrandi/Rockpedia/actions/runs/52288733012) passed all eight jobs.
- Governed cleanup [run #39](https://github.com/marcosbrandi/Rockpedia/actions/runs/52289607996) succeeded; source branch confirmed absent.
- The repository-wide batch-by-default/no-N+1 standard is integrated and referenced by this memory through `AGENTS.md`. This PR did not change application behavior or functional progress.

### PR #146 — routine CI and SSE capacity validation separation

- PR: https://github.com/marcosbrandi/Rockpedia/pull/146
- Branch: `ci/optimize-validation-workflows-2026-12-28`.
- Final PR head: `cf2bd48cfd87bdaeca25332540c79b1212c355f7`; exact-head CI [run #988](https://github.com/marcosbrandi/Rockpedia/actions/runs/52292282901) passed all nine jobs.
- Squash merge commit and current `master` HEAD: `db7ed044efba7d173350cd7e86a31d024d865345`; exact-SHA post-merge CI [run #989](https://github.com/marcosbrandi/Rockpedia/actions/runs/52293551010) passed all nine jobs.
- Governed cleanup [run #40](https://github.com/marcosbrandi/Rockpedia/actions/runs/52294337249) succeeded; source branch confirmed absent.
- Routine PR validation retains the required build/test/Docker status contexts and runs build plus the five test partitions. Docker integration checks are selected by changed paths while the required `docker-build` context remains present and fails closed if classification fails.
- The 128-client/30-minute SSE capacity soak is no longer repeated on every routine PR. It remains available by manual dispatch and runs weekly on Sunday at 03:00 UTC, with concurrency protection. This is a CI scheduling change, not product functionality or a functional progress increase.

### Current RP-001 status and next gate

- The current audit reconciliation is [`docs/architecture/catalog-closure-audit-reconciliation.md`](docs/architecture/catalog-closure-audit-reconciliation.md). It was reviewed against `master` at `256812754aebb7d72cd7351dd43ef6ee85a4172f`.
- A comparison from that audit baseline to current `master` `db7ed044efba7d173350cd7e86a31d024d865345` shows only documentation, project-memory and GitHub Actions workflow changes; no application-code changes occurred after the audit baseline. The remaining findings therefore remain applicable to the current application code.
- RP-001 remains **In progress**. The next action is to obtain explicit owner approval for implementing the already-decided `Artist.Type` enum (`Band`, `SoloArtist`, `Project`) together with a reviewed backfill/default policy for every existing Artist. Do not infer a type from Artist names or LineUps, and do not implement the schema/API/UI slice before that approval.
- Remaining RP-001 queue: (1) Admin recovery for soft-deleted Artist/Person aliases; (2) Person activity-period editing; (3) bounded batch/aggregate reads for LineUp members, ReleaseMedium tracks and RecordingVersions; (4) pagination or bounded search in the five admin editors; (5) focused PostgreSQL coverage for Person-credit and Release/Recording invariants; (6) explicit Evidence scope decision for LineUp existence/dates and identity/biographical assertions.
- RP-002 geographic normalization remains behind RP-001. PR #65 and Issue #71 remain parked; do not resume them without explicit reprioritization.
- The open PR list at this snapshot contains PR #122 (README ecosystem clarification; open and not mergeable against an old base) and PR #65 (parked Draft). No RP-001 implementation PR is open. Do not rebase or close PR #122 without authorization; its description still references the older v1.1.0 governance baseline while Rockpedia has adopted v1.5.0.
- The README retains its prior phase/global estimates. These are legacy scope estimates and have not yet been recalculated from atomic equal-weight acceptance criteria required by adopted Repo-Governance v1.5.0. Do not claim a new percentage or increase progress until the criteria, numerator and denominator are reconciled. The README remains unchanged in this synchronization because its summary values did not change and PR #122 is still open against that file.
- Tracking Issue #72 must be refreshed after this roadmap/memory synchronization PR is integrated; until then, its older body remains a stale summary and the latest RP-001 queue is defined by the roadmap and current-state reconciliation document.



## Validated merged-branch cleanup harmonization — 2026-12-29

- Proposed on branch `automation/validated-branch-cleanup-2026-12-29`; this work is not integrated until its pull request is merged.
- The cleanup workflow now supports immediate post-merge validation, scheduled backfill of successful exact-SHA push validations, and controlled manual verification by validation run ID (manual mode defaults to dry-run).
- Deletion is limited to one confirmed merged same-repository PR for the exact validated merge SHA. Open-PR heads, protected/retained branches, and source branches whose current head differs from the merged PR head are preserved.
- No branch was deleted by this change. The workflow change itself requires review and exact-SHA CI before merge.


## Branch cleanup PR validation — 2026-12-29

- PR #151 is open against `master`; current proposed head: `a6717298bc691ecdf6bc9b4234e8687cf1cb5a71`.
- Exact-head GitHub Actions validation run [52579248467](https://github.com/marcosbrandi/Rockpedia/actions/runs/52579248467) completed successfully.
- This confirms the repository's configured CI for the PR head only. The cleanup workflow has not yet been merged or executed; no branch deletion is claimed.


## Rockpedia-only current-state inventory — 2026-12-29

- Current `master` baseline for this audit: `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c` (includes PR #151 and PR #153 merged). PR #153 changed only `.github/workflows/cleanup-merged-branches.yml`; no product/code findings in the inventory were affected. PR #152 is based on `6d2e82f2db4450122dd73aa6a59373f5b682e504` and is one commit behind current master; it has not been rebased.
- Canonical consolidated audit register: [`docs/audit/current-state-inventory.md`](docs/audit/current-state-inventory.md), proposed in [PR #152](https://github.com/marcosbrandi/Rockpedia/pull/152), branch `docs/current-state-inventory-2026-12-29`. The live PR page is the source for its current head SHA; this section is a pointer, not a branch-head cache.
- PRs #148 and #150 remain open and are both based on ancestor `5f59b46974cbe1455c7ad44d8cb4298558aadf03`, six commits behind the audited master; their branches are diverged (125 and 67 commits ahead respectively) and overlap README/roadmap/memory/architecture docs being reconciled. Do not merge their documentation until reviewed against the canonical inventory.
- Tracking issue: [#149](https://github.com/marcosbrandi/Rockpedia/issues/149). Audit status: **In progress**. The register separates confirmed gaps, documentation mismatches, superseded historical findings and unresolved decisions. No new product implementation is authorized by the inventory.
- Current pass scope is Rockpedia only. Other repositories, cross-repository contract validation and branch inventory/cleanup are deferred. Branch cleanup remains outside the current audit.
- Confirmed implementation/documentation gaps include: Artist.Type remains absent from the current domain/persistence model despite the accepted values Band/SoloArtist/Project; Person activity-period editing is absent from the editor and has no focused update regression test identified; Person/Artist alias deleted rows cannot be rediscovered; soft-deleted primary and child catalog records are hidden from editor list queries even where Restore controls exist; administrative editors lack page navigation (server-side search remains a workaround). Image bytes are stored on local API disk by default, but the current AppHost has no persistent/shared API volume or Images:StoragePath override (IMG-001); soft-deleted image metadata has no restore command/API/UI path (IMG-002); MudBlazor v9.15 source confirms JS interop in the selected MudFileUpload, MudPopoverProvider, MudDatePicker and MudDialog components; explicit owner approval of narrow exceptions versus component replacement remains open (ARCH-002). The apparent Draft/Archived image metadata visibility defect was withdrawn because CatalogApiClient injects the Development Admin flag automatically; do not track UI-005 as an open issue.
- Image bytes are written by `LocalDiskImageStorage` under the API content-root `App_Data/images` path; AppHost provisions a PostgreSQL data volume but no persistent/shared API image volume or Images:StoragePath override was found in the repository (IMG-001). An external runtime mount remains unverified; container-recreation durability and multi-replica image visibility are not established. CatalogImage has a Domain Restore method, but no Application restore command, API route, deleted-image query or Admin recovery UI exists (IMG-002).
- Confirmed request/query fan-out includes per-LineUp member HTTP requests in ArtistDetail/ArtistsEditor; per-medium track requests in ReleaseDetail/ReleasesEditor; per-Recording version requests in ReleasesEditor; per-medium ReleaseFormat database lookups in ListReleaseMediaQuery; per-assignment Genre lookups in ListTitleGenresQuery/ListSongGenresQuery; per-association lookups in RecordingArtist, RecordingCredit, ReleaseTitle and TrackArtist result paths; and per-ID lookups when validating Recording, Release and Track creation payloads. These are code/query-count findings, not runtime latency benchmarks. Dashboard aggregation uses a fixed 17-query snapshot but materializes complete tables before in-memory filtering (PERF-005); this is a scale risk, not N+1, and has not been benchmarked. Community comment reads are also unbounded per target and currently materialize hidden rows before Application filtering (PERF-008); pagination and SQL-side visibility filtering are not implemented on master.
- Persistence enumeration for the current catalog baseline is complete: 50 `CatalogDbContext` DbSets, 21 configuration files with 50 `IEntityTypeConfiguration<T>` registrations, 19 migration classes and 67 model-snapshot `ToTable` calls mapping 50 unique physical table names. The full entity/configuration/migration/test matrix is still in progress; Artist.Type remains absent and its existing-row policy is unresolved.
- Authentication status: the owner-approved Rockpedia-owned BFF is selected architecturally but not implemented in the current runtime. Development uses a development Admin actor and the local AppHost explicitly warns that unauthenticated mutations are reachable only in Development; non-Development mutations and user-specific endpoints fail closed. Do not treat Development behavior as production security.
- Documentation reconciliation includes stale README/roadmap percentages, architecture/product workflow statements that predate current implementation, the stale target-architecture BFF-selection statement, legacy contributor/setup guidance, a legacy Postman collection that targets the separate legacy API rather than `/api/catalog/*`, and this memory's superseded 2026-12-27 baseline snapshot. A first-pass classification table now covers all 29 docs/architecture Markdown files; content-level reconciliation remains open. The historical docs/architecture/catalog-closure-audit.md remains in Portuguese despite the repository English-only policy (DOC-029), and the current three-workflow set has no Markdown lint/link validation step (DOC-030). The roadmap's historical RP-001 passes 11–16 still repeat withdrawn Source/Evidence visibility, edit/restore, general CatalogReference and auxiliary-catalog recovery claims; DOC-028 records the required dated supersession note.
- Verified corrections to old audit notes: CatalogApiClient injects `includeUnpublished` for authorized Development Admin reads; Source/Evidence and auxiliary catalog deleted-record toggles exist; LineUp/member period editing and Person + solo Artist creation exist; Evidence edit/restore and CatalogReference sections for Artist/Person/Title/Song exist; Release date/Track edit prefill and Title tracklist batching are present. Do not reintroduce these as open gaps. Person and Line-up Discography/Songbook read models, API and paginated detail UI are also implemented under the explicit `Title.LineUpId` model. CommunityComment domain, migration, Application/API/UI and Development moderation are implemented; CommentReport and CatalogInformationReport remain proposals. Do not reintroduce these as open gaps or mistake Development actors for production authentication.
- Other verified integrated slices: two-level Genre hierarchy/aliases; five-tier ranking thresholds with Admin save/preview; Draft/Published/Archived catalog lifecycle; initial Development-only intelligent-ingestion run/review/promotion flow; Person and Line-up Discography/Songbook; and CommunityComment. The broader ingestion program and CommentReport/CatalogInformationReport remain future work. Historical proposals for these capabilities must not be treated as current implementation gates.
- The no-JavaScript policy cross-check found no direct application `IJSRuntime`/`JSImport` usage. MudBlazor v9.15.0 source inspection confirmed that MudFileUpload calls JS for picker/reset/relative-path behavior, MudPopoverProvider uses JS-backed PopoverService, and MudDatePicker/MudDialog use the JS-backed key-interceptor service. Do not remove `MudBlazor.min.js` blindly; the owner decision is whether to approve these narrowly scoped third-party dependencies or replace the components.
- PostgreSQL test coverage is selective, not absent: ReleaseTracklistBatchPostgresTests verifies a fixed four-reader-command count per medium; separate Postgres suites cover selected CatalogReference, Evidence visibility, alias ambiguity, Person+solo Artist, TitleSong and Genre/Role restore constraints. PersonCreditIntegrationTests and ReleaseRecordingIntegrationTests still use EF Core InMemory and do not prove all relational invariants. The current inventory records missing PostgreSQL relational-constraint coverage for Release/Recording/Track (TEST-004), missing bounded-query regression tests for the identified N+1 paths (TEST-003), missing focused Person/Artist alias delete/restore Application/API/PostgreSQL regression coverage (TEST-005), and missing focused primary-entity restore tests for Person, Title, Song, Release and Recording (TEST-006; Artist restore has an Application test), plus missing focused child restore coverage for RecordingVersion, RecordingCredit, ReleaseMedium and Track (TEST-007; only RecordingVersion soft-delete is exercised). Person activity-period delete/restore handlers and API routes also lack focused lifecycle tests (TEST-008), separate from the update-command gap (TEST-001). Relationship restore commands for TitleGenre, SongGenre, LineUp, LineUpMember, TitleCredit and SongCredit lack focused tests (TEST-009), as do TitleType, PersonActivityType and ReleaseFormat restore commands (TEST-010). The Person/Artist alias restore commands and endpoints exist, but tests cover creation/ambiguity only; partial unique indexes make restore-collision behavior especially important to exercise. TEST-011 adds the missing PostgreSQL violation-test gap for Evidence's exactly-one-target CHECK and Source/target FKs; existing Domain tests and EvidenceVisibilityBatchPostgresTests cover the model invariant and valid query paths, not invalid relational writes.
- Open product decision (DEC-001): whether V1 Evidence should additionally target direct Artist/Person/Title/Song identity or biographical assertions. LineUp itself is already an owner-approved target and is missing from the current EvidenceTargetType implementation; this is a confirmed gap, not an open scope question. PROV-001 also records missing approved assertion-aspect, conflict/review, manual publish-warning/unverified-flag semantics and incomplete ingestion evidence enforcement. The owner-approved Person V1 decision separately requires birth/death country codes and normalized place search keys, absent in current Person Domain/configuration/API/UI (GEO-001). Do not create a Place entity in V1 by inference; DOC-031 records the conflict between this decision and Roadmap Phase 2's Country/Region/City catalog wording.
- Draft PR #65 is 235 commits ahead/118 behind current master, changes 58 files and overlaps Community API/runtime/migration code; it contains proposed reports and keyset pagination but is not integrated. Do not merge/rebase it during the inventory. The phase 0–9 roadmap evidence crosswalk is preliminary; no percentages are recalculated until atomic criteria, criterion statuses, exact evidence and the complete active denominator are reconciled. The adopted v1.5.0 equal-weight formula and Completed=1/Partial=0.5/Pending=0 status credits, with deferred/cancelled/exploratory exclusion, are normative and do not require further owner approval (DOC-033).
- The current register contains 85 unique finding/correction IDs, including 15 test-coverage findings. PR #152 adds Phase 0/1 foundation/catalog, Phase 2 provenance/geography, Phase 3 image, Phase 4 search/navigation, Phase 5 community, Phase 6 dashboard/SSE, Phase 7 ingestion/agent, Phase 8 Rockpedia-side external integration and Phase 9 security/runtime acceptance decomposition. ARCH-003 records that the standalone AppHost creates separate legacy/catalog databases and a PostgreSQL data volume but does not provision a dedicated Rockpedia database role/grants required by the shared architecture; the complete Aspire/browser/restart-persistence cycle is not evidenced. Findings include PROV-001, GEO-001, DOC-031, IMG-003, MIG-001, TEST-011 through TEST-015, SEC-002, SEC-003 and AUDIT-001. MIG-001 records that AddTitleLineUpAssociation lacks EF migration-discovery metadata and a Designer file even though the model snapshot/configuration include the Title.LineUp column and composite FK. GEO-001 records that Person's approved birth/death ISO country codes and normalized place search keys are missing; DOC-031 records that Roadmap Phase 2's Country/Region/City catalog requirement conflicts with the owner-approved no-Place-entity-in-V1 decision. IMG-003 records that the roadmap's agent-suggested image workflow has no Image proposal kind in current IngestionItemKind; manual image CRUD is separately implemented. TEST-013 records missing browser regression coverage for global search, public pagination and catalog detail navigation. TEST-014 records that listener retry/backoff is implemented but automatic recovery after an active PostgreSQL connection failure lacks fault-injection coverage. TEST-015 records that no inspected CI/test/runtime path applies the complete 19-migration CatalogDbContext chain; tests use EnsureCreated or isolated migration application, and the documented manual migration policy remains unchanged. Phase 5 confirms private PersonalNote and UserId-scoped queries in code, but real identity is not integrated and TEST-012 lacks PostgreSQL/multi-principal isolation proof; report and comment pagination gaps remain. Phase 6 has tested SSE reconnect and a historical two-replica soak pass, but no production-scale benchmark or active-connection fault-injection test. Phase 7 has an AI-Gateway adapter and transactional Draft promotion, but no live provider evidence, full per-kind provenance or durable queue/restart recovery (ING-001/PROV-001). DOC-032 records that the adopted documentation standard's canonical `docs/project-history.md` and `docs/decisions/README.md` are absent from master; open PRs #148 and #150 both propose the same history file but neither adds the decision index, so their duplicate history content must be reconciled rather than recreated. DOC-033 corrects the inventory's earlier mistaken treatment of the adopted v1.5.0 equal-weight progress formula as undecided. The adopted Repo-Governance v1.5.0 normative baseline was consulted; the local adoption record's full line-by-line conformance audit remains outside this pass.
- Exact-SHA PR validation for #152 is tracked on the PR. Do not merge #152 or any other PR without explicit owner authorization. No direct `master` changes were made by this audit.
- The 2026-12-29 persistence audit was extended in `docs/audit/current-state-inventory.md` §5.23 to cover LocalUser, ratings, collection, comments, image metadata, agent definitions/versions, ingestion runs/events/proposals, AuditEvent and AccessLogEntry. It distinguishes EF CHECK/FK/index declarations from negative PostgreSQL write evidence and operational guarantees. Existing gaps remain tracked by AUTH-001, TEST-004/011/012/015, ING-001, AUDIT-001 and SEC-002/003; no runtime or migration code changed.
- The persistence crosswalk's audit evidence was refined: Domain tests verify AuditEvent hash chaining; Application fake-store tests cover Admin-only integrity verification, tamper detection, masking and export logging; several PostgreSQL-backed catalog integration suites verify stored audit row hashes and sequences. CatalogUnitOfWork serializes PostgreSQL audit writers with a transaction advisory lock, but no dedicated concurrent-writer/fork regression test was found. The verifier is Admin-invoked and loads the full chain; no scheduled daily verifier/external checkpoint was found. Access-log tests use a fake store; no focused PostgreSQL append/query/retention test was found. See inventory §5.23 and AUDIT-001/SEC-003.

- The exact-head CI run [#52622585914](https://github.com/marcosbrandi/Rockpedia/actions/runs/52622585914) passed build and all five test partitions on `23e9344a29a6e94f03995f6b71755d2a0a1d56e2`; Docker was skipped for documentation-only changes. The subsequent DOC-032 inventory update and this memory synchronization create newer documentation commits, so this result does not validate the new head; wait for exact-head CI before describing the PR as fully validated.

- The 2026-12-29 persistence-test audit added TEST-016: Community comment exact-target/FK constraints and CatalogImage exact-owner/FK/one-live-primary constraints are declared in EF configuration, but no PostgreSQL violation-test suite was found; current Application/API tests use fake stores or EF InMemory. This is a test-evidence gap, not a confirmed schema defect. The consolidated inventory now contains 86 unique finding/correction IDs, including 16 TEST findings.
- Latest exact-head validation for PR #152: run [#52623778937](https://github.com/marcosbrandi/Rockpedia/actions/runs/52623778937) succeeded on head `de6fdf7ebdff1adc61c38c507b32b9ada7a313c1` (build and all five test partitions passed; Docker skipped for documentation-only changes). The PR branch remains one commit behind `master` at `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`; do not rebase without explicit authorization. Subsequent inventory/memory updates require a new exact-head run.

- TEST-016 is now cross-referenced in the Phase 3 image/media and Phase 5 community acceptance matrices as well as §5.23 and the finding register. It remains a PostgreSQL test-evidence gap only; no runtime/schema change or roadmap percentage change was made. The consolidated register remains at 86 unique IDs (16 TEST findings).

- The 2026-12-29 relational crosswalk added TEST-017 for PostgreSQL constraint-test gaps across LineUp membership/roles, Title/Song credits, Person activity/default roles and Genre hierarchy/assignments. The main integration tests use EF InMemory; existing PostgreSQL tests cover narrower Person/SoloArtist, Role/RoleAlias and Genre/GenreAlias cases. This is a test-evidence gap, not a confirmed schema defect. Inventory count is now 87 unique IDs, including 17 TEST findings.

- Finalized the current audit update set for this pass: 87 unique finding/correction IDs (17 TEST findings), including TEST-016 (Community comments/CatalogImage PostgreSQL constraint coverage) and TEST-017 (Person/membership/credit/activity/Genre relationship constraint coverage). The executive summary, Phase 1 relationship matrix, §5.22/§5.23 crosswalk, findings register and Issue #149 have been synchronized. PR #152 remains documentation-only (net diff: `docs/audit/current-state-inventory.md` and `PROJECT_MEMORY.md`), open/unmerged, with branch head `6553779d7dc189d49d0442be21b8fbb9b6e9e52e` and base `master` one commit ahead at `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`. Exact-head CI is pending; do not rebase or merge without explicit authorization.

- Refined DOC-030 against the adopted Repo-Governance v1.5.0 `DOCUMENTATION-VALIDATION.md` at exact SHA `40defd73fb4fbb11e5aa0f53969fd5989dab745b`: Rockpedia lacks both `.github/workflows/docs-validation.yml` and `scripts/validate_docs.py`. The normative scope is dependency-free repository-local Markdown file/directory link validation only, not external URL crawling, heading anchors or Markdown linting. Keep implementation deferred until the current inventory is complete.

- **Superseding audit handoff (2026-12-29):** The consolidated current-state inventory is at 87 unique finding/correction IDs, including 17 TEST findings. DOC-030 is now aligned with the adopted v1.5.0 local Markdown-link validator requirement; TEST-016 and TEST-017 are reflected in the executive summary, phase matrices and persistence crosswalk. Earlier notes in this file that report 84/86 IDs, 15/16 TEST findings, or a specific PR #152 head are historical and superseded by the current inventory/PR state. Always retrieve PR #152's live head SHA and exact-head workflow result before reporting validation. PR #152 remains open and documentation-only; its branch is one commit behind `master` and must not be rebased or merged without explicit authorization.


## Superseding audit handoff — 2026-12-29

This section supersedes earlier handoff snapshots in this file that report 85, 87, 90, 93, 94, 95, 96, 97 or 98 findings, 17–23 TEST findings, or an earlier PR #152 head. Always refresh the live PR head and exact-SHA CI before reporting current validation.

- **Implementation baseline:** Rockpedia `master` remains `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`. Shared governance remains Repo-Governance v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`.
- **Audit artifacts:** PR #152, branch `docs/current-state-inventory-2026-12-29`, contains `docs/audit/current-state-inventory.md`, `docs/audit/alignment-execution-plan.md` and this handoff. PR #152 remains open/unmerged and one commit behind `master`, with merge base `6d2e82f2db4450122dd73aa6a59373f5b682e504`. Do not rely on a static PR head or ahead count; retrieve the live PR head and compare before reporting. Do not rebase or merge without explicit authorization.
- **Inventory count:** 107 uniquely numbered findings/corrections, including 27 TEST findings, operations findings OPS-001/OPS-002, governance finding GOV-001, DOC-036, MIG-002 and performance findings PERF-010/PERF-011; the ID scan found no duplicates. DOM-001 now records that the missing Artist.Type also prevents enforcing the approved Person.ArtistId-to-SoloArtist invariant; the current handler checks existence and one-to-one cardinality only. Inventory §§5.34–5.43 now provide at least a partial property/configuration/migration/Application/API/test crosswalk for all 50 DbSet entity types; §5.44 maps all 50 exactly once. Full semantic reconciliation remains incomplete. The inventory remains incomplete. OPS-001 records that readiness omits CatalogDbContext; OPS-002 records that both CI smoke/soak workflows pass one shared database connection to the legacy and catalog contexts despite AppHost provisioning them separately. TEST-018 covers Artist/Person descriptive-field CHECK constraints; TEST-019 covers AgentDefinition/version and IngestionRun/event/proposal constraints; TEST-020 covers AuditEvent/AccessLog database constraints; TEST-021 covers missing HTTP-level tests for LineUp lifecycle/membership, Artist/Person/LineUp Discography/Songbook and Admin ranking-settings endpoints; TEST-022 covers missing HTTP-level tests for TitleSong, Genre assignment, SongCredit and Person activity/default-role routes; TEST-023 covers missing HTTP-level tests for GlobalSearch and successful ingestion start/poll/promote/cancel workflows. TEST-024 covers missing integration tests for the remaining LineUp, LineUpMember and TitleCredit/SongCredit lifecycle commands. PERF-009 records sequential per-file HTTP uploads in the multi-image UI; PERF-010 records per-proposal-item database query fan-out in IngestionPromoter, distinct from the already-batched initial duplicate-search stage; PERF-011 records MergeStore's full-table materialization of 28 tables, a scale risk rather than N+1.
- **Current-head validation:** Do not claim the current head is validated until its own exact-SHA workflow passes. Last confirmed exact-head success is `128b63b80314a050c1caadf22220bb17efd454f6`, workflow #52649767819 (change classification, build, all five test partitions and aggregate succeeded; Docker skipped for docs-only). Later audit heads supersede that snapshot; the latest branch tip must be checked against its own exact-SHA workflow before reporting validation. This memory update changes the branch head, so retrieve the live PR head and its exact-head workflow after the commit.
- **API/UI crosswalk progress:** 21 `MapCatalog...` modules plus four Community/Dashboard/Audit modules (25 total) are conditionally mapped when `rockpedia-db` is configured; Application has 48 scoped registrations (47 handlers plus IngestionExecutionService), and Infrastructure has 29 scoped registrations (28 store adapters plus ICatalogUnitOfWork); all 47 handlers are referenced by endpoint modules and the 29 store/UoW ports have exact registration parity. CatalogEndpointTests has 31 HTTP scenarios, but the API test factory uses EF InMemory. TEST-021 records missing HTTP-level coverage for LineUp lifecycle/membership, Artist/Person/LineUp Discography/Songbook and Admin ranking-settings routes. TEST-022 records missing HTTP-level coverage for TitleSong, Genre assignment, SongCredit and Person activity/default-role routes; TEST-023 records missing HTTP-level coverage for GlobalSearch and successful ingestion start/poll/promote/cancel workflows. Focused §5.26–§5.29 traces map LineUp, Discography/Songbook, ranking, relationship, GlobalSearch/ingestion, Source/Evidence, CatalogReference, image, Community, Dashboard, Merge, Audit/Access and AgentDefinition API → handler → store → UI → test boundaries. §5.31 confirms 50 CatalogDbContext DbSets, 50 snapshot entity types and 50 explicit IEntityTypeConfiguration<T> mappings with exact entity-set parity; CatalogEntity is the mapped base and PartialDate is an owned value object. CatalogDbContext uses the separate `rockpedia-db` database and `__ef_migrations_history`; the legacy API context remains distinct. The snapshot includes Title.LineUpId's composite index/FK while AddTitleLineUpAssociation lacks migration discovery attributes and a Designer file (MIG-001). §5.30 inventories all 19 Catalog migration classes: 18 have discoverable metadata, while AddTitleLineUpAssociation lacks both required attributes and a Designer file (MIG-001); every inspected class has Up/Down source methods, but the complete PostgreSQL chain remains untested (TEST-015): the two existing PostgreSQL migration-focused tests apply only CatalogReferences or DashboardChangeOutbox after EnsureCreated, not the ordered chain. MIG-002 records that SongRatingsAndFivePointScale Down intentionally cannot restore original half-point scores. The current snapshot contains 50 unique table names across 67 ToTable calls, matching the 50 DbSets; direct comparison confirms all 50 unique table names match the 50 DbSet properties after snake_case-to-PascalCase normalization. All 50 DbSet entity types also have exact parity with 50 `IEntityTypeConfiguration<T>` registrations. The 67 count is mapping occurrences, not distinct tables. These are feature-family maps; exact operation-level route/validator/SQL/test trace remains open. ArtistCatalogReadStoreTests and PersonCatalogReadStoreTests cover selected read behavior with EF InMemory; no LineUpCatalogReadStore test or API request-level coverage was found for these families. The read stores use paged/set-based operations without a per-result SQL loop. The UI scan also reviewed EvidenceSection, CatalogReferencesSection, CreditsEditor, CommentsSection, IngestionDialog, RecordingDetail and PrimaryImageEditor; the child-dependent data-loading UI fan-out remains Artist members per LineUp and Release tracks per medium/Recording versions per Recording (PERF-001/PERF-002). PERF-009 separately records sequential per-file image upload requests in the multi-select UI. GlobalSearch's four concurrent category calls are fixed fan-out, not item-dependent N+1. The broader route-by-route trace for remaining families, plus browser/end-to-end acceptance, remains open.
- **2026-12-30 cleanup recheck:** Scheduled workflow run [#52653812550](https://github.com/marcosbrandi/Rockpedia/actions/runs/52653812550) completed successfully on master. It inspected 83 successful push validations, logged 83 merged-PR source branches as already absent, and emitted no `Eligible`/`Deleted` entries. The live branch list remained 22 refs; no manual or automated branch deletion occurred in this run. Older notes in this file that state 36 branches or defer the branch inventory are historical and superseded by the 22-ref snapshot above.
- **Remote branches and protection:** 22 refs total (`master` plus 21 non-master); only `master` is protected. Active ruleset `29373490` applies only to `refs/heads/master`; all 21 non-master refs, including five open-PR heads, report unprotected. GOV-001 records the mismatch with the owner-specific requirement to protect unintegrated/unvalidated work branches and the need to design a protection transition compatible with the cleanup workflow's protected-branch exclusion. Two non-master tips are contained in master; 19 are not (five current open-PR heads and fourteen closed-unmerged PR heads). Zero branches meet demonstrated automated-cleanup eligibility. No branch was deleted; cleanup remains exclusively workflow-driven.
- **Proposal overlap:** PR #122/#148/#150 all touch README. PR #148's `docs/project-memory-audit.md` compares an older master memory SHA `17401b7...`; current master has 236 headings versus 223 in the proposal, with 20 current headings absent. Added DOC-036 because two 2026-12-29 branch-lifecycle headings postdate the proposal's delta audit; refresh its full heading/line and semantic decision mapping before any memory consolidation. PR #148/#150 have byte-identical README, roadmap and project-history files. PR #148's `PROJECT_MEMORY.md` overlaps this PR #152 handoff; line-level comparison against the current master snapshot shows #152 omits one exact master line occurrence and adds 42 new nonblank lines, while #148 omits 478 master line occurrences (403 distinct line values) and adds 37 new lines; these are structural counts only, not semantic approval. PR #148's `docs/project-memory-audit.md` maps 116 owner/decision/design headings and separately maps 18 removed/7 added headings; this is structural evidence, not approval of the 404-line reduction. PR #150 Phase 0's 12.5/14 = 89.3% arithmetic is correct, but P0-05 must be split before accepting the denominator; its Phase 2 correctly parks RP-002/no-Place V1 in the proposal. PR #150's Codespaces guide still uses `RockPedia` and `/workspaces/RockPedia` (DOC-034); the Auth-Gateway contract stale branch link remains DOC-035. PR #122's v1.1.0 README wording is stale. PR #122 remains open and untouched. PR #151 merged the validated cleanup-lifecycle workflow at `6d2e82f2db4450122dd73aa6a59373f5b682e504` (exact post-merge validation #52585842448 passed); PR #153 then fixed workflow lookup by filename at `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c` (exact post-merge validation #52593576981 passed). Neither PR deleted branches. The PR #148/#150 `project-history.md` proposal predates both and must be updated or explicitly classify them before acceptance.
- **Roadmap criterion review:** PR #150 P0-05 bundles provider/context configuration, migration discoverability and full-chain execution. Split these into atomic outcomes before accepting the proposed Phase 0 denominator; the narrow existing wording does not by itself prove that the completed mechanism-existence criterion is false.
- **Realtime/CI qualification:** Soak run [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) passed 128 SSE streams and 30 notification rounds over 30 minutes, but the run's workflow supplied one shared PostgreSQL connection to both `DefaultConnection` and `rockpedia-db`; OPS-002 records that this does not validate AppHost's separate-database topology. The weekly schedule was added on 2026-12-28 after that week's cron window; the first post-change schedule is expected 2027-01-03 03:00 UTC, so no scheduled run was expected as of 2026-12-30.
- **Scope and guardrails:** All changes in this audit branch are documentation/memory only. No application code, tests, schema, workflow or runtime configuration changed. Do not start feature/remediation work until the inventory and context-consistency gates are complete. No merge, rebase, force-push, PR closure or branch deletion without explicit authorization; never delete branches manually.


## 2026-12-30 audit handoff — Title/Song crosswalk

- Audit branch: `docs/current-state-inventory-2026-12-29`; the consolidated audit remains documentation-only and unmerged.
- The inventory and execution plan were extended with the Title/Song property, Application, HTTP and persistence-query review (§§5.35–5.37). The register now contains **107 uniquely numbered findings/corrections**, including **27 TEST findings**; no audit-completion claim is made.
- Added TEST-025 for missing focused Title/Song mutation and search/detail regression coverage. TEST-006 continues to own primary-entity restore coverage; TEST-022 continues to own TitleSong/association route coverage; TEST-015 and MIG-001 remain separate migration-chain/discovery gates.
- Verified `TitleSongPostgresTests.TrackUniquenessSoftDeleteAndRestoreUsePostgresConstraints`: isolated PostgreSQL database, `EnsureCreatedAsync`, duplicate pair/position, soft-delete reuse, restore conflict and direct unique-violation assertion. It does not exercise the ordered migration chain or Title/Song entity lifecycle.
- `CatalogReplicationIntegrationTests`, `ReleaseRecordingIntegrationTests` and `GenreIntegrationTests` use EF InMemory for the reviewed Title/Song workflows. API tests create/publish Title/Song records as setup in broader scenarios but do not directly test their search/detail, rename/details, TitleType/LineUp mutation, archive, republish or soft-delete routes.
- Reviewed `TitleStore.SearchAsync`, `SongStore.SearchAsync`, `GenreFilterExpansion` and `TitleSongStore.ListByTitleAsync`: count + paged query for Title/Song search; one taxonomy load for subgenre expansion; correlated set-based `Any` predicates; one joined/projected query for Title tracklists. No additional per-item I/O/N+1 was identified in these paths. Static review is not query-count/scale evidence.
- Inventory blob SHA: `f6478ad7b26cab4186d21d926647d4f882eb90c8`. Execution-plan blob SHA after count correction: `023b74b3dab13aeb3d788de3f4b82462cdf132d2`. The pre-memory-update branch head was `8f86c15c515261853a7b511e8df4b73b2917ce6f`.
- Workflow run `52766569772` was still in progress when inspected on earlier head `e0ec9ea23d432bbb1f543af2b26d31ba31ac7d8b`; it is not evidence for the later audit commits. Recheck exact-head PR CI after this handoff update.


## 2026-12-30 audit handoff — Release/Recording crosswalk

- Continued on audit branch `docs/current-state-inventory-2026-12-29`; PR #152 remains documentation-only and unmerged.
- Added §5.38 to the inventory: partial Domain → EF configuration → migration → Application → API → test crosswalk for Recording, RecordingArtist, RecordingVersion, RecordingCredit, ReleaseFormat, Release, ReleaseTitle, ReleaseMedium, Track and TrackArtist.
- Added TEST-026 for Release/Recording HTTP coverage. Existing API coverage consists of one integrated Development happy path and one Production fail-closed Release-create test; the remaining read/mutation route families are not directly exercised. This is a test-evidence gap, not proof of route defects.
- Verified the ten-entity configuration and the `20261213000000_ReleaseRecording.cs` migration declarations. Ordered migration-chain execution remains unproven (TEST-015); negative PostgreSQL relational enforcement remains TEST-004.
- Confirmed `ReleaseRecordingIntegrationTests` uses EF Core InMemory for workflow semantics. `ReleaseTracklistBatchPostgresTests` uses PostgreSQL with `EnsureCreatedAsync` and checks bounded read-command counts over a 20-track medium; it does not validate migration-chain execution or negative writes.
- No new performance finding was added: Recording/Release association read loops are already PERF-006; Release media format lookup is PERF-003; multi-ID Recording artist/Release title/Track artist validation loops are PERF-007. Tracklist reads use batched projections and have the existing bounded-query PostgreSQL test.
- Inventory register: **107 uniquely numbered findings/corrections**, including **27 TEST findings**. The execution plan and handoff were synchronized; inventory completion is still not claimed.
- No application code, tests, migrations, schema, workflows, runtime configuration, PR state, branch protection or branch deletion was changed.


## 2026-12-30 audit handoff — LineUp, membership, credits and Person activity

- Added §5.39 to the audit inventory, cross-checking LineUp, LineUpMember, LineUpMemberRole, TitleCredit, SongCredit, PersonActivityType, PersonActivityPeriod and PersonDefaultRole domain properties against EF configuration and migrations.
- Expanded TEST-017 to include LineUp differentiator/date checks, LineUpMember date/unique constraints, Role category and RoleContext checks, credit length/order/uniqueness, PersonActivityPeriod date/ongoing checks, PersonDefaultRole checks and existing Genre assignment constraints. No new finding ID was added; this remains the same PostgreSQL constraint-evidence family.
- Confirmed the current PersonCreditIntegrationTests activity scenario tests create and invalid ongoing/end-date behavior plus default-role create/list, but not the activity update command; TEST-001 and TEST-008 remain distinct. The broad integration suite uses EF Core InMemory.
- Confirmed CreditQueryHandlers batches Person reads by distinct IDs and Role reads in one collection operation for LineUp membership and Title/Song credits; no per-credit/per-member database lookup loop was identified in those paths.
- No runtime, test, schema, migration or workflow code changed. Overall inventory remains incomplete and PR #152 remains unmerged.


## 2026-12-30 audit handoff — Source, Evidence and CatalogReference

- Added §5.40 to the audit inventory, separating the Source/Evidence fact-provenance model (five relationship targets) from general CatalogReference bibliography (four top-level targets).
- Verified Source/Evidence and CatalogReference Domain/EF/migration/Application/API/UI paths. SourcesEditor exposes deleted records and restore; EvidenceSection exposes edit Note/Locator, soft-delete, show-deleted and restore; CatalogReferencesSection provides the analogous general-reference lifecycle. Artist, Person, Title and Song detail pages render CatalogReferencesSection; RecordingDetail renders EvidenceSection for RecordingCredit.
- Confirmed CatalogApiClient automatically injects `includeUnpublished=true` for authorized Development Admin catalog GETs; do not reintroduce the earlier Source/Evidence visibility false positive (VIS-001). The old catalog-closure-audit/roadmap statements about missing Evidence edit/restore and general references are historical and already tracked for supersession by DOC-011/DOC-013.
- Confirmed `EvidenceVisibilityBatchPostgresTests` exercises all five target types and bounded query counts (2 reads for 14 same-type evidence rows; 5 reads when all five target types are present) on an `EnsureCreatedAsync` schema. `CatalogReferencePostgresTests` applies the actual CatalogReferences migration operations and verifies four valid typed targets, active uniqueness/soft-delete reuse and zero-target rejection; it does not explicitly test invalid typed FKs.
- Expanded TEST-011 to cover Source title/type/year checks and invalid Source/Evidence/CatalogReference FK/cardinality writes. Existing positive/visibility/uniqueness coverage remains distinct; TEST-015 remains the full ordered migration-chain gate.
- PROV-001 remains open for LineUp Evidence target and assertion/review/publish semantics; DEC-001 remains narrowed to additional identity/biographical targets. No new feature, runtime or schema change was made.


## 2026-12-30 audit handoff — Community, images and ranking tiers

- Added §5.41 to the audit inventory for LocalUser, TitleRating, SongRating, CollectionItem, Comment, CatalogImage and RankingThresholdTier.
- Expanded TEST-016 to cover all configured Comment checks (exact target, moderation state, body length and FKs) and CatalogImage checks (owner, FKs, supported type, size, dimensions, credit/caption, position and one-live-primary uniqueness). Existing API/Domain tests use EF InMemory/fakes and do not prove PostgreSQL rejection.
- Added TEST-027 for missing PostgreSQL negative-write coverage of LocalUser issuer/subject pairing and uniqueness; Title/Song rating score/FK/live uniqueness; CollectionItem status/FK/live uniqueness; and RankingThresholdTier range/order/unique constraints. TEST-012 continues to own distinct-user isolation; AUTH-001 the non-Development authentication boundary; MIG-002 the title-rating rollback transformation.
- The Community/ratings migration initially creates TitleRating with the prior half-point 0–10 scale; `20261216120000_SongRatingsAndFivePointScale` transitions to the current whole-number 1–5 contract and adds SongRating. Ranking tiers are created and seeded by `20261216150000_RankingThresholdTiers`. Full ordered migration execution remains TEST-015.
- No runtime, test, schema or migration code changed. Inventory count now **107 unique findings/corrections**, including **27 TEST findings**; PR #152 remains unmerged.


## 2026-12-30 audit handoff — Genre, Role, aliases and TitleType

- Added §5.42 to the audit inventory for Genre, GenreAlias, TitleGenre, SongGenre, Role, RoleContext, RoleAlias, PersonAlias, ArtistAlias and TitleType.
- Confirmed EF configuration/migration declarations for Genre parent/normalized-name/slug/display-order, alias type and uniqueness, Title/Song assignment FKs/uniqueness, Role category/display order/contexts, and TitleType eligibility flags/unique code.
- Existing PostgreSQL suites `GenreRestorePostgresTests` and `RoleRestorePostgresTests` prove selected uniqueness/restore-collision paths on `EnsureCreatedAsync` schemas, not all relational constraints or full migration execution. Expanded TEST-017 with Genre parent/display-order/alias-type/assignment checks. TEST-005 and TEST-010 retain their distinct alias and auxiliary restore scopes.
- No new finding ID, performance finding, or runtime/test/schema/migration change.


## 2026-12-30 audit handoff — Agents, ingestion and audit/access logs

- Added §5.43 to the audit inventory, mapping AgentDefinition/AgentDefinitionVersion, IngestionRun/IngestionRunEvent/IngestionProposalItem, AuditEvent and AccessLogEntry properties to EF configuration, migration and test evidence.
- Confirmed PostgreSQL migrations `20261213130801_AgentDefinitions` and `20261213144100_IngestionRuns` declare the relevant checks/FKs/unique indexes; the current focused PostgreSQL ingestion suite tests duplicate-search batching, not all persistence constraints. TEST-019 remains open.
- Confirmed AuditEvent valid-path rows/hashes are asserted in PostgreSQL-backed integration flows and CatalogUnitOfWork uses a transaction-scoped advisory lock, but no focused negative-write or concurrent-writer/fork regression suite was identified. TEST-020 and AUDIT-001 remain open and distinct.
- Confirmed AccessLogEntry DB checks/indexes and middleware persistence; no PostgreSQL append/query/negative-CHECK suite was found. SEC-002/SEC-003 continue to cover forwarded-header trust and privacy/retention controls.
- No new finding ID or performance finding was added. No runtime, test, schema or migration code changed.


## 2026-12-30 audit handoff — 50-entity coverage map

- Added §5.44, mapping all 50 `CatalogDbContext` DbSet entity types exactly once to partial crosswalk sections §§5.34–5.43:
  - §5.34: 2; §§5.35–5.37: 3; §5.38: 10; §5.39: 8; §5.40: 3; §5.41: 7; §5.42: 10; §5.43: 7.
- Rechecked the complete `CatalogDbContext.cs` file: 50 DbSet declarations (the first quick regex that required single-line property initializers undercounted the three multiline declarations; the source itself is consistent with 50). Prior structural inventory remains 50 explicit configuration registrations, 50 unique physical table names and 19 migration source classes.
- This closes the family coverage map, not semantic audit completion. Every entity family has at least a partial property/configuration/migration/Application/API/test crosswalk, but exhaustive property/constraint/seed/migration/route/UI/PostgreSQL evidence reconciliation remains open. Workstream A remains in progress; no feature/remediation work is authorized.


## 2026-12-30 audit handoff — Performance finding source recheck

- Added §5.45 and rechecked all 11 PERF findings against current source.
- Confirmed current SQL N+1 paths: Release media format lookup (PERF-003); Title/Song Genre assignment listing (PERF-004); Recording/Release association reads (PERF-006); multi-ID Recording/Release/Track validation (PERF-007); and IngestionPromoter per-item catalog/relationship resolution (PERF-010).
- Confirmed non-N+1 categories: Artist/Release UI request fan-out (PERF-001/002); Dashboard 17 fixed full-snapshot reads (PERF-005); unbounded comment history/filtering (PERF-008); sequential per-image HTTP uploads (PERF-009); MergeStore's 28 full-table reads (PERF-011).
- Confirmed the earlier duplicate-search phase in ingestion uses SearchCatalogBatchAsync, and source URL resolution is cached within a promotion. Confirmed batched read paths for Title/Song search, TitleSong tracklist, CreditQueryHandlers, SourceStore evidence visibility (bounded by five target kinds) and CatalogReferenceStore; no additional item-dependent lookup loops were identified.
- No new performance finding or runtime change. These remain source/query-shape findings without latency benchmarks; query-count tests are still required as specified.


## 2026-12-30 audit handoff — PR freshness and exact-head validation

- Current Rockpedia master is `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c` (PR #153). PR #152 is open/non-draft, based on its parent `6d2e82f2db4450122dd73aa6a59373f5b682e504`, and one commit behind master. It changes only `PROJECT_MEMORY.md`, the consolidated inventory and the execution plan. No rebase, close or merge was performed.
- Exact-head workflow run `52770201697` for PR #152 head `fee725d390951b1216dd729936a7b8da46efc89c` completed successfully: build and Domain/Application/API/Infrastructure/Browser unit tests passed; Docker build was skipped by the docs-only path classifier.
- PR #122 remains open/non-draft and 38 commits behind current master. PR #148 remains open/non-draft and PR #150 open/draft; both are based on the 2026-12-28 master snapshot and are 6 commits behind current master.
- Refreshed exact-line PROJECT_MEMORY comparisons: #152 retains 4,025/4,026 current master lines (only the old Last updated header is replaced) and adds 103 nonblank audit handoff lines; #148 has 478 line occurrences absent (403 distinct values, 402 nonblank) plus 37 additions; #150 has 15 line occurrences absent (9 unique nonblank) and no additions, reflecting post-base master updates. No memory reduction or consolidation is accepted.


## 2026-12-30 audit handoff — live branch inventory

- Refreshed GitHub branches API: 22 refs total, 21 non-master, all 21 unprotected; only master is protected.
- Matched all 21 branch names to current PRs and compared exact tip commits against master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`. Five are open PR heads (#65/#122/#148/#150/#152); nine are closed-unmerged PR heads (#54/#58/#59/#60/#61/#63/#70/#98/#99); seven have no current PR.
- Of the 21 non-master branches, five are open PR heads, fourteen are closed-unmerged PR heads, PR #3's merged-to-`main` head is `copilot/complete-implementation-plan`, and PR #5's merged-to-`master` branch `main` is explicitly retained. `main` and the Copilot tip are exact commit ancestors of master; `main` is retained by the workflow, while PR #3 targeted `main` rather than `master`, so neither satisfies current automatic cleanup eligibility. The remaining 19 tips diverge from master, though content may have been cherry-picked elsewhere; no such content integration is inferred.
- **0/21** non-master refs currently meet the adopted automatic cleanup criteria. PR #151/#153 source branches are absent, consistent with prior automated cleanup. No branch was deleted, protected, unprotected, merged or closed. GOV-001 remains open.


## 2026-12-30 audit handoff — Tracking issue synchronization

- Updated issue #149's body with current master/governance baseline, PR #152 current head/CI state, 107 findings/27 TEST findings, 50-entity partial crosswalk, all 11 PERF findings, 22-branch classification and zero cleanup eligibility.
- The issue body links directly to the inventory and execution plan; prior comments were preserved. The inventory completion checklist now marks only the read-only branch inventory and issue synchronization criteria complete. All broader inventory/context/roadmap gates remain open.


## 2026-12-30 audit handoff — uncertainty register

- Added §9 to the inventory, consolidating remaining unverified claims across catalog data/backfill, deployed migration state, production authentication, branch protection/retirement, dual-database readiness/CI, SSE operations, forwarded-header trust, access-log privacy, Q9 audit controls, Evidence semantics, geographic data, PostgreSQL/test coverage, performance measurement, documentation validation/history, roadmap arithmetic, UI acceptance and current PR validation.
- Each item now names the evidence or owner decision required to close it. No uncertainty is hidden behind a percentage or inferred from a neighboring test.
- PR #152 current head at this checkpoint: `dd2b96f6632ae7f94a8abf51dc596fdf7e25ba07`; exact-head workflow #52771542371 was in progress. No review threads/reviews were present.


## 2026-12-30 audit handoff — uncertainty register expanded

- Expanded §9 to cover ARCH-001/002/003, UI-001–004, COMM-001/002, IMG-001–003, ING-001 and the remaining documentation classification findings in addition to the previously listed auth/security/operations/roadmap/migration uncertainties.
- The uncertainty table distinguishes confirmed implementation gaps from unverified deployment/data claims and identifies the finding IDs and closure evidence. The checklist remains open until the full semantic and route/UI/test crosswalk is complete.


## 2026-12-30 audit handoff — uncertainty listing criterion

- Cross-checked §9 against all finding families: DOM/UI/COMM/IMG/PERF/ARCH/GOV/OPS/AUTH/DEC/PROV/GEO/ING/SEC/AUDIT/TEST/MIG/DOC. Added explicit references for listener-reconnection tests (TEST-014) and the no-Place roadmap conflict (DOC-031).
- Marked the checklist criterion for explicitly listing all currently identified uncertainties as complete. This does not close the underlying findings or the overall inventory.


## 2026-12-30 audit handoff — branch ancestry correction

- Corrected §5.46 and GOV-001 after checking PR #3: `copilot/complete-implementation-plan` is the source of merged PR #3 targeting `main`. Its exact tip is now in master ancestry through the later `main` integration, but it does not satisfy the cleanup workflow's merged-PR-to-`master` exact-SHA validation requirement.
- `main` is explicitly listed in the cleanup workflow's retained branch patterns and must not be deleted by that workflow. The other branch classifications/counts are 5 open PR heads, 14 closed-unmerged PR heads, PR #3 merged to `main`, and PR #5 merged to `master` with `main` retained; 0/21 non-master refs eligible.


## 2026-12-30 audit handoff — PR #3 branch lifecycle and issue sync

- PR #3 is merged to `main`, not `master`; `copilot/complete-implementation-plan` is therefore an integrated exact-tip ancestor through `main`, but it is not eligible for the current merged-PR-to-default-branch cleanup. The `main` branch is explicitly retained by `cleanup-merged-branches.yml`.
- Corrected the live branch classification to 5 open PR heads, 14 closed-unmerged PR heads, PR #3 merged-to-main, and PR #5 merged-to-master with `main` retained; 0/21 non-master refs eligible.
- Issue #149 body refreshed with this corrected classification and current audit artifacts. No branch was deleted or protection changed.


## 2026-12-30 audit handoff — SignalR remnant verification

- Repository-wide search confirmed no SignalR runtime/hub/client package or negotiation endpoint remains. The only live-code matches are stale configuration/commentary: Nginx `/hubs/` WebSocket proxy block and a stale comment in Application DependencyInjection.cs saying the API registers a SignalR-backed notifier.
- Verified the actual API registers `DashboardChangeBroadcaster` and publishes via `DashboardEventStream` (SSE); the broadcaster XML summary explicitly states SSE-only transport. Updated ARCH-001 and §9 to include both remnants; older ADR-003/product-workflow/search docs remain tracked by DOC-004/005/016/024.
- No runtime code/configuration changed.


## 2026-12-30 audit handoff — SSE/SignalR cross-check completion

- Marked the SSE/SignalR inventory criterion complete after searching all current-master references and inspecting the actual API broadcaster registration. Runtime is SSE-only; stale Nginx `/hubs/` proxy and Application DI comment remain logged under ARCH-001; ADR-003/product-workflow/search references remain logged under DOC-004/005/016/024.
- Clarified TEST-014: current tests prove restart invalidation, not active PostgreSQL connection-loss fault injection through the hosted listener's automatic retry loop. External monitoring and that deterministic fault-injection test remain open.


## 2026-12-30 audit handoff — PR #152 commit-history and CI state

- PR #152 remains open/non-draft, mergeable clean, and changes exactly three files (`PROJECT_MEMORY.md`, inventory and execution plan). Its current base is `6d2e82f2db4450122dd73aa6a59373f5b682e504`; current master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c` is one commit beyond that base.
- GitHub compare against the PR base reports hundreds of commits ahead/0 behind, despite the three-file net diff; the exact count is snapshot-specific and is maintained in live PR/issue metadata. Treat this as an unusual long commit history requiring review; do not rebase or merge without explicit authorization.
- Exact-head runs #52770201697 (`fee725...`) and #52772956206 (`c9d5...`) passed build and all five test partitions; Docker was skipped for docs-only changes. Current head `aedf0430e6a4b006840a0bf46fb5cff297539620` is queued in run #52773299952.
- No review threads or submitted reviews were present at the last check.


## 2026-12-30 audit handoff — exact-head CI success

- Exact-head workflow run `52773751271` for PR #152 head `a11ddd34a125a3a074af6000ee5504941c7b3c22` completed successfully. Change detection, `dotnet-build`, Domain, Application, API, Infrastructure, Browser unit tests and aggregate `dotnet-test` all succeeded; Docker was skipped by the documentation-only path classifier.
- This validates head `a11ddd...` only. Any later branch commit needs its own exact-head run. PR #152 remains open/unmerged, mergeable clean, three documentation files only, hundreds of commits ahead of its merge-base, and has no submitted reviews/review threads.


## 2026-12-30 audit handoff — closed PR branch association correction

- Rechecked the five apparently “no-PR” divergent branches against their older PR numbers outside the most recent 100-PR API page: `copilot/featurescaffold-rockpedia` (#1), `copilot/featurescaffold-rockpedia-again` (#2), the two Auth-Gateway BFF contract branches (#32/#35), and `docs/record-pr37-merge-2026-12-15` (#38) are all closed/unmerged PR heads.
- Corrected the 21-ref classification: 5 open PR heads, 14 closed-unmerged PR heads, PR #3 merged to `main`, and PR #5 merged to `master` with source branch `main` explicitly retained by cleanup workflow. Only `main` and `copilot/complete-implementation-plan` are exact tip ancestors of master; 19 others diverge. **0/21** eligible for current automated cleanup.


## 2026-12-30 audit handoff — latest exact-head validation

- PR #152 current head `51793e84c0db8b353b6005ae34fe0ee5922cf8e2` passed exact-head workflow [#52775089067](https://github.com/marcosbrandi/Rockpedia/actions/runs/52775089067): change detection, build, Domain, Application, API, Infrastructure, Browser unit tests and aggregate `dotnet-test` all succeeded; Docker was skipped by the documentation-only classifier.
- PR #152 remains open/unmerged with exactly three documentation files and GitHub reports mergeable/clean. No review comments or submitted reviews were present at the last check. The branch has an unusually long commit history relative to its net diff; no rebase/merge is authorized.
- Corrected branch lifecycle classification is 5 open PR heads, 14 closed-unmerged PR heads, PR #3 merged to `main`, and PR #5 merged to `master` with `main` explicitly retained; 0/21 non-master refs meet the current automated cleanup criteria.


## 2026-12-30 audit handoff — contributor/setup/API documentation comparison

- Completed the §6 criterion-9 comparison against current master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`: `CONTRIBUTING.md`, `.github/copilot-instructions.md`, `dev/validate-setup.sh`, `dev/dev-start.sh`, `dev/dev-stop.sh`, `global.json`, `.config/dotnet-tools.json`, `docs/development/docker-aspire.md`, current API route mappings and `src/Rockpedia.Api/Rockpedia.Api.http`.
- Added DOC-037–039: active contributor/Copilot guidance still describes .NET 10, Supabase, `main`, GitHub Pages and legacy project/API layout; setup validation still requires .NET 10/Supabase/global dotnet-ef and prescribes old commands; the API HTTP sample calls `/weatherforecast/`, which is not mapped by current API endpoints.
- Marked criterion 9 complete because the relevant repository configuration, contributor instructions, setup guide and API sample were compared and each identified mismatch is tracked. This closes inventory coverage only; corrections are deferred to the consolidated documentation-alignment workstream. No code, setup scripts, legacy Supabase scripts, routes, CI workflows or repository settings were changed.
- The architecture/product classification criterion remains complete (§5.48: 29 architecture documents and six ADRs). Inventory count is now 110 unique findings/corrections, including 27 TEST findings; 11/16 §6 criteria are checked and five remain open.
- Current audit branch `docs/current-state-inventory-2026-12-29` head after inventory/plan updates: `4043ea50ab0be257c1ccff4745c2f1550f753f9e`. PR #152 remains open/unmerged and based on `6d2e82f2db4450122dd73aa6a59373f5b682e504`; exact-head CI for this newest commit has not yet been confirmed. The preceding inventory commit `0124ca80d5ef808ee332e80212b83b527bffc651` has workflow `52813555573` in progress at this checkpoint.
- Reconsulted Auth-Gateway `PROJECT_MEMORY.md` on `master`: it reports master `7f502ac030016a69d1bc0a2f6c3d2f60d4974fb1`, Repo-Governance v1.5.0 at `40defd73fb4fbb11e5aa0f53969fd5989dab745b`, and no production migration/deployment/package publication or consumer cutover implied by its recent cleanup PRs. No Auth-Gateway contract or file was changed.


## 2026-12-30 audit handoff — public/Admin UI route and state crosswalk

- Added §5.49 to the current-state inventory after reading the routed Razor pages, MainLayout, AdminModeSection, shared pagination/lifecycle components and primary Admin editors. The matrix covers public catalog list/detail routes, search/ranking/dashboard, community, reference administration, operational Admin pages and the intentional Song-to-Recording discovery route.
- Confirmed the UI's Admin boundary is a Development-only Admin-mode simulation: MainLayout only shows the toggle in Development, AdminModeSection renders editors only when CanEditCatalog, and toggling mode reloads the keyed page body. This is not production identity or role authorization; AUTH-001 remains open.
- Added UI-006 for missing explicit empty-state feedback on five public catalog list pages (Artists, Persons, Titles, Songs, Releases) and six reference list pages (Genres, Roles, TitleTypes, ReleaseFormats, ActivityTypes, Sources). Other surfaces already have some explicit empty handling (Artist/Person Discography/Songbook, Ranking, MyCollection, Dashboard and GlobalSearch); the finding is scoped, not a blanket UI claim.
- UI-001–004 remain distinct: Person activity-period UI edit path, Person/Artist alias deleted-row discovery, first-50 Admin editor pagination, and primary/child soft-delete recovery. TEST-013 remains open for browser journeys beyond dashboard SSE/lifecycle. Criterion 3 remains open; source inspection and API tests are not browser acceptance.
- Inventory now has 111 unique findings/corrections (27 TEST findings; UI-006 added) and 11/16 §6 criteria checked. No runtime/UI source, tests, routes or configuration were changed; only the audit register and execution plan were updated.
- Audit branch head after this pass: `46005b9954a9306ccb3ff9431e7dca6e3bd7b830`; PR #152 remains open/unmerged. Exact-head CI for this commit is not yet confirmed; previous commits are being validated separately. Current master baseline remains `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`.


## 2026-12-30 audit handoff — DbSet/snapshot/migration structural parity

- Added §5.50 after re-reading `CatalogDbContext.cs`, `CatalogDbContextModelSnapshot.cs` and all 19 catalog migration source classes on current master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`.
- Exact structural result: 50/50 DbSet entity types map to 50 unique snapshot table names; all 50 EF `CreateTable` names are present in the snapshot; no snapshot DbSet table is missing a creating migration source. Later additive migrations are mapped for DescriptiveFields, RecordMerge, ImageGallery and AddTitleLineUpAssociation. The raw-SQL Dashboard outbox table is outside the DbSet/snapshot set and remains cross-referenced in §5.6.
- Snapshot property counts are recorded per entity in §5.50. They include inherited lifecycle/concurrency fields and are not represented as a count of Domain-declared properties. The 50-entity property/configuration/constraint/test semantics remain partial in §§5.34–5.43.
- `AddTitleLineUpAssociation` remains the known migration-discovery exception (MIG-001); its column is in the snapshot and source but EF metadata/Designer are missing. Full migration-chain execution (TEST-015), lossy rollback (MIG-002) and PostgreSQL negative constraint tests remain independent gates. Criterion 1 remains open despite closing structural table parity.
- Inventory and plan are documentation-only. No schema, migration, runtime or test changes. Audit branch latest head at this checkpoint: `af52f480a6be2a88671268589069026b5b1e92d5`; PR #152 remains open/unmerged and exact-head CI is pending confirmation.


## 2026-12-30 audit handoff — validation and HTTP outcome architecture

- Added §5.51 after re-reading `CatalogEndpointSupport`, `DependencyInjection` in Application/Infrastructure, `UseCaseResult`, `CatalogUseCaseSupport`, `IngestionProposalValidator`, `ImageContentInspector` and `ImageUseCases` on current master `36dc85e5b9b75872d2d0c7acd96eb0e64d31632c`.
- Validation is distributed: Domain `Guard`/normalizers/`DomainException`; typed `UseCaseResult` outcomes and shared concurrency/unique-conflict mapping; one dedicated `IngestionProposalValidator` (200-item cap, unique client refs, item-kind payload checks, partial dates and required absolute HTTP(S) source); `ImageContentInspector` magic-byte checks for JPEG/PNG/WebP; API actor/write guard and HTTP status mapping. No generic `IValidator<T>`/FluentValidation pipeline was found.
- Composition parity remains 47 registered command/query handler classes referenced by endpoint modules and 29 Application store/unit-of-work ports matched to 29 Infrastructure adapters. This does not prove route-by-route behavior or test coverage.
- Criterion 2 remains open: §§5.25–5.29 and §5.51 do not yet map every route/verb/query parameter to exact DTO validation branch, handler, store method/SQL, actor/visibility, UI control and focused unit/API/PostgreSQL/browser test. No source or runtime code changed.
- Audit branch head after inventory/plan updates: `4345dc5b02616e3e1c4d4e9aa648688a249978ee`; PR #152 remains open/unmerged. Exact-head CI pending confirmation.


## 2026-12-30 audit handoff — UI/Admin flow inventory criterion closed

- Added §5.52 after reading the primary Admin editors, shared UI components and their endpoint groups. Together with §§5.25–5.29 and §5.49, it maps public lists/details, search/ranking/dashboard, community, all major Admin editors, Sources/Evidence/References, images, merge/ingestion and operational Admin tools to API/Application capability families.
- Explicitly records the Development-only AdminMode/CanEditCatalog simulation, `includeUnpublished` behavior, public pagination vs first-50 Admin lists, deleted-row recovery, child restore mismatches, empty/error/loading states and the related UI findings. UI-001–006 and linked AUTH/IMG/COMM/PERF/TEST findings retain every identified incomplete path.
- Marked §6 criterion 3 complete as a UI-flow inventory/crosswalk criterion. Browser acceptance remains separately open under TEST-013; this check does not claim browser journeys passed.
- Coverage is now 12/16 criteria checked, four remain open. Finding count remains 111 unique IDs; no new finding ID or source/UI/test code change was made.
- Audit branch head after inventory/plan updates: `0fe0882fd8ce4b89a48e1dfee5304b78d5c635bf`; PR #152 remains open/unmerged. Exact-head CI pending confirmation.


## 2026-12-30 audit handoff — core Artist/Person operation trace

- Added §5.53 for Artist and Person API operations. It maps route/request DTO → command/query handler → Domain validation/visibility → Application store port → EF implementation/query shape → audit/actor result → named unit/API/PostgreSQL test.
- Artist coverage includes paged search/detail/merge redirects, create/rename/details, publish/archive/republish/restore/soft-delete; Person adds existing/new Artist link rules, atomic Person+SoloArtist creation with two audit entries, aliases, activity periods/types and default roles.
- Confirmed Artist and Person search each use count+page queries; Person/credit relationship reads use batch store calls. Person+SoloArtist PostgreSQL test proves rollback when Person insert fails. Existing gaps remain explicit: UI-001/002, DOM-001/GEO-001, TEST-001/005/008/018/021/022 and related findings.
- This closes only Artist/Person operation slices; criterion 2 remains open for Title/Song, LineUp/credits, Genre/Role, Release/Recording/Track, Source/Evidence/Reference, Community, Images, Merge, Audit/Access, Agents/Ingestion, GlobalSearch and Dashboard. No code/tests were changed.
- Audit branch latest checkpoint after inventory/plan update: `e30afa5e13cda1c83371c635b45a37136f542396`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — Title/Song/TitleSong operation trace

- Added §5.54 mapping Title/Song/TitleSong routes, request DTOs, commands/queries, handlers, store ports, EF implementations/query shapes, Development actor/write guards, audit outcomes and named tests.
- Confirmed Title/Song search each uses count+page and set-based TitleGenre/SongGenre predicates; TitleSong tracklist is one projected query joining Song and merge survivor. Title creation validates live Artist/active TitleType; Title.LineUp requires same Artist; publishing with unpublished Artist requires explicit Admin confirmation; TitleSong add checks live parents and positive position.
- API test scenarios cover Title/Song as prerequisites in ReleaseRecording/Community/Source flows, not as dedicated operation suites. TEST-025 tracks Title/Song operation HTTP/lifecycle gaps; TEST-022 TitleSong routes; TEST-017 relational negative writes; MIG-001/TEST-015 migration discovery/full-chain. UI-004 remains recovery gap.
- Criterion 2 remains open for remaining feature families. No source, API, test, schema or migration code changed.
- Audit branch checkpoint after inventory/plan updates: `85e54ff9539406644647e8e7987a46d26d28c387`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — LineUp/member/credit/Role operation trace

- Added §5.55 mapping LineUp CRUD/lifecycle and Artist/LineUp discography/songbook routes, membership and member roles, Title/Song credits, Role and RoleAlias through request/route, handler, validation, store/EF query, visibility/audit and tests.
- `LineUpCatalogReadStore` Songbook performs distinct count, paged Song query and one batched title-appearance query for page Song IDs; no per-song N+1. Credit list paths batch Person IDs and member-role rows. Successful writes use unit-of-work audit; writes are Development Admin only.
- Existing tests include `LineUpChronologyWarning_DoesNotBlockSaving`, `LineUpDiscographyAndSongbook_UseExplicitAssociationAndDeduplicateSongs`, `FullPersonCreditFlow_PublishesAndListsWithVisibility`, alias ambiguity/collision and Domain credit normalization. Focused API routes and PostgreSQL negative FK/RESTRICT/RoleContext tests remain absent (TEST-017/021/022/026). UI-003/UI-004 remain first-50 and deleted-row recovery gaps.
- Criterion 2 remains open for Genre, Release/Recording/Track, Source/Evidence/Reference, Community, Images, Merge, Audit/Access, Agents/Ingestion, GlobalSearch and Dashboard. No source/test code changed.
- Audit branch checkpoint after inventory/plan updates: `9704a49d883d28f51b4635e23e6eac861fe8dc52`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — Genre taxonomy/tagging operation trace

- Added §5.56 mapping Genre CRUD/parent/activation/deactivation/soft-delete/restore, aliases, TitleGenre/SongGenre association lifecycle and Title/Song search filter expansion through routes, handlers, `IGenreStore`, EF query paths and test evidence.
- Confirmed the taxonomy is intentionally depth-two; selected parents expand direct live subgenres by default; OR/AND filtering uses set-based association predicates; alias ambiguity is batch queried. `IsActive=false` is distinct from soft delete; reference list is unpaged by design.
- Evidence includes Domain Genre tests, GenreIntegrationTests, PostgreSQL restore collision tests and API `GenreEndpoints_SeededListAndDevelopmentTagging`. Missing direct PostgreSQL association FK/unique checks and complete HTTP filter matrix remain TEST-017/025; Admin assignment restore mismatch remains UI-004.
- Criterion 2 remains open for Release/Recording/Track, Source/Evidence/Reference, Community, Images, Merge, Audit/Access, Agents/Ingestion, GlobalSearch and Dashboard. No source/test code changed.
- Audit branch checkpoint after inventory/plan updates: `1eec986b1bb5d6fdd6cbc4a220a0a8e5447c7e27`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — Release/Recording/Track operation trace

- Added §5.57 mapping Recording CRUD/lifecycle, RecordingArtist/Version/Credit, Release/Format/Title associations, ReleaseMedium/Track/TrackArtist through API route, DTO, handler, store, validation, actor/visibility/audit and test evidence.
- Confirmed Release search is Count+page; `ReleaseTracklistBatchPostgresTests.TracklistReadUsesFixedQueryCountAndPreservesPublicAndAdminVisibility` proves fixed query count and batched TrackArtist rows for page Track IDs. This is query-shape evidence, not a latency benchmark.
- Existing Integration/Domain/API tests cover the consolidated full flow and release-without-title publication rule; direct negative PostgreSQL FK/unique/RESTRICT and per-route HTTP coverage remain TEST-017/021/022; deleted-child recovery remains UI-004.
- Criterion 2 remains open for Source/Evidence/Reference, Community, Images, Merge, Audit/Access, Agents/Ingestion, GlobalSearch and Dashboard. No runtime or test code changed.
- Audit branch checkpoint after inventory/plan updates: `aa04e8ba21504af413c3e7622de775de3e348977`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — Source/Evidence/CatalogReference operation trace

- Added §5.58 mapping Source CRUD/activation, Evidence add/update/restore/delete and target/source list, and CatalogReference list/create/update/delete/restore through API, Application handlers, store implementations, target validation/visibility and test evidence.
- Evidence is restricted to five typed targets (LineUpMember, TitleCredit, SongCredit, RecordingCredit, PersonActivityPeriod); CatalogReference supports four primary targets (Artist, Person, Title, Song). They are separate domain capabilities, not interchangeable. Both read models join Source; Evidence source-side visibility groups IDs by target type and uses bounded queries.
- Evidence tests include bounded PostgreSQL query-count visibility, Source handler/Domain tests and consolidated API flow; CatalogReference tests include PostgreSQL typed-FK/active uniqueness and API lifecycle. Broader provenance semantics remain PROV-001/DEC-001; browser acceptance TEST-013/026 remains open.
- Criterion 2 remains open for Community, Images, Merge, Audit/Access, Agents/Ingestion, GlobalSearch and Dashboard. No source/test code changed.
- Audit branch checkpoint after inventory/plan updates: `fe5e0702a3eb8c0a03e789c856f3e7e8791613b6`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — Community and Catalog Images operation traces

- Added §5.59 mapping Title/Song ratings, rating summaries, ranking, private collections, comments/moderation and Development LocalUser provisioning through routes, Application handlers, `ICommunityStore`, EF configuration and Domain/Application/API tests. Collection listing is one joined projection. Comment listing remains unpaged and the handler fetches hidden rows before filtering (`COMM-001`/`PERF-008`).
- Added `PERF-012`: Title/Song rating summaries materialize all live ratings for the target and calculate aggregates in Application; ranking materializes all eligible rating rows, groups/sorts and applies `Take(limit)` in memory. This is unbounded result materialization, not N+1; PostgreSQL aggregate/query-volume tests are absent.
- Added §5.60 mapping primary image and gallery reads/writes, ETag/cache behavior, magic-byte/type/size validation, SHA-256 content-addressed storage, `IImageStore`/`IImageStorage`, and typed-owner/primary/position constraints. Manual image CRUD is covered by Application/Domain/API tests.
- Existing image gaps remain explicit: local disk default without AppHost persistent volume wiring (IMG-001); Domain restore exists but no Application/store/API/UI restore path (IMG-002); no image proposal kind or agent image review/promotion flow (IMG-003); sequential per-file uploads remain PERF-009. Browser acceptance TEST-013 and direct PostgreSQL constraint tests TEST-017 remain open.
- Criterion 2 remains open for Merge, Audit/Access, Agents/Ingestion, GlobalSearch and Dashboard. No source, test, migration, schema or runtime code changed.
- Audit branch checkpoint after inventory/plan updates: `e68d70d3bb4d942c6de3ca5d66f4664321a6367e`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — Merge and Audit/Access operation traces

- Added §5.61 mapping `/api/catalog/merge/preview` and `/execute`, Artist/Person/Title/Song planner paths, conflict/blocker handling, survivor-wins repoint/dedup rules, merged-record redirects and the single audited unit-of-work commit. Both operations load a 28-table tracked workspace; PERF-011 records this full-table materialization. Application tests use a fake store; API integration uses EF InMemory; PostgreSQL scale/transaction tests are absent.
- Added §5.62 mapping Q9 audit event search/detail/history/integrity/export and Q10 access capture/search/statistics/reveal. Search paths use SQL filters and bounded pages; export caps at 10,000 rows; reveal/export are audit-logged. Full-chain integrity and access statistics materialize all selected rows in memory.
- `AUDIT-001` remains open for partitioning, least-privilege DB roles, daily verification, external checkpoints, retention/archive and PostgreSQL chain/concurrency tests. `SEC-002` remains forwarded-header trust; `SEC-003` remains raw-data retention/anonymization/privacy/legal approval and incomplete Q10 metrics. All audit/access API operations remain Development-only until production authentication.
- Criterion 2 remains open for Agents/Ingestion, GlobalSearch and Dashboard. No runtime/source/test/schema/workflow code changed.
- Audit branch checkpoint after inventory/plan updates: `3d5aee680f950f7d9b07626f142e9af59b5d14b0`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — operation-family crosswalk completed

- Added §5.63 mapping four versioned Agent definitions and their Admin lifecycle, background AI-Gateway research, structured proposal validation, batch duplicate detection, selected-item promotion, Source/Evidence creation, cancellation and worker dispatch. `ING-001` (volatile in-process queue/no restart recovery) and `PERF-010` (per-item promotion lookups) remain open; Image is not an ingestion item kind (IMG-003).
- Added §5.64 mapping GlobalSearch, public dashboard aggregation, Admin ranking-threshold settings, and SSE invalidation. GlobalSearch uses per-type Count+page queries; Dashboard uses a 17-result fixed snapshot of complete tables (`PERF-005`). SSE is the exclusive approved transport; bounded/coalescing subscriber channels, heartbeat, 2-second debounce, PostgreSQL LISTEN/outbox, reconnect invalidation and bounded outbox cleanup are mapped with API/PostgreSQL/browser test evidence. TEST-014 and TEST-015 remain open for the explicitly recorded gaps.
- All currently identified Application commands/queries/handlers/validators/stores and API endpoint families are now mapped in §§5.25, 5.32–5.33 and 5.53–5.64. Criterion 2 is checked in §6 as inventory coverage, not as a claim that all capabilities are complete. The checklist now has 13/16 criteria checked; criteria 1 (full entity/config/migration semantics), 12 (roadmap criterion mapping) and 13 (reproducible progress formula) remain open.
- Other open findings include ING-001, PERF-005/010/011/012, AUDIT-001, SEC-002/003, IMG-001/002/003, COMM-001, TEST-013/014/015/017/021/022/025/026, plus roadmap/documentation alignment. No runtime, source, test, migration, schema or workflow code changed.
- Audit branch checkpoint after inventory/plan updates: `3b90bb6993c43dfd11b1c011fcc82ba92890285b`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — persistence/entity inventory completed at source level

- Added §5.65 mapping the two intentionally separate EF contexts and migration histories. Legacy `RockpediaDbContext` has 9 DbSets/9 tables in `rockpedia`, inline mapping, one discoverable `20250129000000_InitialCreate` migration, `RockpediaDbContextModelSnapshot` and default `__EFMigrationsHistory`. New `CatalogDbContext` has 50 DbSets/50 tables in `rockpedia-db`, 50 explicit configurations, 19 migration sources, `CatalogDbContextModelSnapshot`, custom `__ef_migrations_history` and the separate raw-SQL Dashboard outbox table.
- The 50 current catalog entity families, shared bases, owned `PartialDate` Value/Precision pairs, enum conversions, configurations, snapshot table/property counts, seeds and migration sources are cross-referenced in §§5.34–5.44/5.50. Legacy model fields and relationships are mapped in §5.65. Program startup does not run migrations for either context; there is no legacy-to-catalog data-transfer path; `DataSeeder` has no call site; legacy `ApiEndpoints.MapEndpoints` remains mapped and its security/deprecation status is tracked by AUTH-001/LEGACY-003/004.
- Added `MIG-003`: legacy snapshot ProductVersion is EF 10.0.2 while current API EF Design/Npgsql packages are 11.0.0. This is confirmed version drift, not a proven schema failure; review model diff before any future legacy migration.
- Criterion 1 is checked as source-level inventory coverage; known implementation/validation gaps remain MIG-001 (undiscoverable AddTitleLineUpAssociation), MIG-002 (lossy Song-rating Down), MIG-003 (legacy snapshot version drift), TEST-015 (no full ordered chain), direct PostgreSQL constraint tests and no legacy data bridge. Criterion 2 is also checked. Checklist now 14/16; only atomic roadmap criterion mapping and reproducible progress remain open.
- Finding register now contains 113 unique findings/corrections, including PERF-012 and MIG-003. No runtime, source, test, migration, schema or workflow code changed.
- Audit branch checkpoint after inventory/plan updates: `e7a99fed7f86678c23c1ab1143f7d44c57a9da95`; PR #152 remains open/unmerged; exact-head CI pending confirmation.


## 2026-12-30 audit handoff — legacy migration boundary and final persistence exception

- §5.65 cross-references legacy `RockpediaDbContext`'s nine DbSets/tables, inline mappings, single discoverable `20250129000000_InitialCreate` migration and `RockpediaDbContextModelSnapshot`, separately from the new 50-DbSet Catalog context. The two databases and migration history tables are intentionally distinct. Legacy routes remain mapped; production blocks legacy writes and user-data reads but leaves unfiltered public catalog GETs. Sync/upload endpoints are placeholders. `DataSeeder` has no call site; no legacy-to-catalog data bridge or startup migration execution was found.
- Added `MIG-003` for the legacy snapshot's EF `ProductVersion` 10.0.2 vs current API EF Design/Npgsql 11.0.0 packages. This is a verified version mismatch, not proof of runtime/schema failure; inspect EF 11 pending model changes before any future legacy migration.
- Updated §6 current status: criteria 1 and 2 checked; inventory is 14/16. Remaining open criteria are (12) every active roadmap criterion mapped to evidence/status with atomic scope, and (13) reproducible equal-weight progress with phase/global numerators/denominators. Existing 113 findings/corrections remain explicit; no implementation work is authorized.
- Audit branch checkpoint after inventory/plan updates: `b1e75615de7710f9d74a2befc28f52fa22957ec4`; PR #152 remains open/unmerged; exact-head CI pending confirmation.

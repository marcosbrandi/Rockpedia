# Community comments and catalog information reports

**Status:** Owner-approved user capabilities; persistence and workflow details below are architectural recommendations, not approved schema or implementation.  
**Date:** 2026-12-06  
**Target branch:** `foundation/architecture`

This document defines the boundary between public community comments, reports about comments, and reports that shared encyclopedia information may be incorrect. These are separate concepts even if the application later shares parts of their administration UI.

## 1. Three distinct concepts

| Concept | Submitted by | Target | Purpose | Can change canonical catalog data? |
|---|---|---|---|---|
| Community comment | Registered user | Artist, Title or Song | Public opinion/context about an item | No |
| Comment report | Registered user | A community comment | Alert Administrators to inappropriate/abusive comment content | No |
| Catalog information report | Registered user | A shared catalog record | Alert Administrators that a catalog fact may be incorrect | No |

Only Administrators may edit canonical catalog records. A catalog information report is a review request, not an edit command or an automatically applied patch. Administrators independently verify the claim and make any accepted correction through the normal catalog-maintenance use case.

The author/reporter identity is resolved server-side from the authenticated RockPedia local user associated with the validated Auth-Gateway `(iss, sub)`. Clients must not choose or override the user ID.

## 2. Owner-approved behavior

### Community comments
- Registered users may publish public comments on Artist, canonical Title and canonical Song.
- Each item has its own associated comments list.
- One current comment per user per target item; a user can comment on many different items.
- The author may edit or delete their own comment.
- Users may report comments; Administrators may review and hide/remove inappropriate comments.
- Comment text has a maximum length; lists are ordered and paginated.
- Comments do not change ratings, ranking aggregates or canonical catalog facts.
- Private CollectionEntry Observations/Comments remain owner-only and are unrelated.

### Catalog information reports
- Registered ordinary users can alert Administrators about potentially incorrect information in shared encyclopedia records.
- The report is associated with the relevant record and submitted for administrative review.
- Administrators decide whether the report is substantiated and make any canonical correction.
- Reporting never grants catalog write permissions and never directly mutates a catalog record.
- This report is distinct from a comment report.

## 3. Recommended relational shape

The target database is PostgreSQL. Avoid an unconstrained polymorphic `TargetType + TargetId` pair: the database cannot enforce that the ID exists in the selected target table.

### 3.1 CommunityComment

**Recommendation:** one `CommunityComment` table with typed nullable foreign keys to `Artist`, `Title` and `Song`, plus a database CHECK constraint requiring exactly one target FK to be non-null.

Suggested columns:
- `Id`
- `AuthorApplicationUserId` (FK to RockPedia's local user)
- `ArtistId`, `TitleId`, `SongId` (nullable typed FKs; exactly one set)
- `Body`
- `CreatedAt`, `UpdatedAt`
- `VisibilityStatus` or equivalent lifecycle field
- optional deletion/moderation timestamps and actor references, if the selected lifecycle needs them

Required database invariants:
- CHECK: exactly one of ArtistId, TitleId and SongId is populated.
- Three filtered/partial unique indexes enforcing one current comment per author and target:
  - (AuthorApplicationUserId, ArtistId) WHERE ArtistId IS NOT NULL AND DeletedAt IS NULL
  - (AuthorApplicationUserId, TitleId) WHERE TitleId IS NOT NULL AND DeletedAt IS NULL
  - (AuthorApplicationUserId, SongId) WHERE SongId IS NOT NULL AND DeletedAt IS NULL
- Real foreign keys to the three target tables and the local author table.
- Body maximum length enforced in both application validation and database column definition.

This is a typed relational association, not an unconstrained polymorphic reference. It keeps a single comment lifecycle and query shape while retaining database-enforced referential integrity. Separate comment tables per target type are also valid, but repeat lifecycle fields and moderation logic. The one-table approach is the current recommendation, not an owner-approved schema decision.

### 3.2 CommentReport

**Recommendation:** a separate `CommentReport` table with a mandatory FK to `CommunityComment`, a mandatory reporter FK, a reason/category, optional explanatory text, submission timestamp and a review status.

This is intentionally not the same table as catalog information reports: its target is always a comment, not an Artist/Title/Song catalog record.

Open design points:
- Report reason vocabulary and whether free-text details are optional.
- Whether a reporter may submit another report after a previous report was closed.
- Whether to enforce one active report per reporter/comment with a partial unique index.
- Report status visibility to the reporter.
- Whether comment hiding is immediate, threshold-based or only after administrator review.

### 3.3 CatalogInformationReport

**Recommendation:** a separate `CatalogInformationReport` table. It should have:
- `Id`
- `ReporterApplicationUserId` (FK to local user)
- Typed nullable target FKs for supported reportable catalog records (at minimum Artist, Person, Title and Song); exactly one target FK must be populated.
- Optional stable field/relationship key identifying the specific assertion under question.
- Required explanation of what appears incorrect.
- Optional suggested correction.
- Optional supporting URL initially; a structured Source FK can be added when the Source model is closed.
- Submission timestamp and report lifecycle status.
- Optional reviewer FK, review timestamps and resolution summary.

A CHECK constraint requiring exactly one target FK, plus real FKs for each supported target, preserves referential integrity. Add typed target columns as new reportable catalog record types become part of the product; do not replace them with an unconstrained entity-name/ID pair.

The report should point to the catalog record, not copy the whole record as a proposed replacement. A field key is a locator/context hint, not authority to update that field. The submitted explanation and suggested value are untrusted user input and require administrator verification.

### 3.4 Review history and audit

**Recommendation:** preserve report submission and administrative decisions. At minimum, retain who reviewed a report, when, the outcome and a concise resolution note. If multiple review transitions/actions must be audited, use separate typed review-history tables:
- `CommentReportReviewAction` → FK to CommentReport
- `CatalogInformationReportReviewAction` → FK to CatalogInformationReport

This avoids a generic review-history `TargetType + TargetId` reference. Do not silently overwrite prior review decisions. Exact retention and audit detail remain open.

For comment moderation, retain who hid/removed/restored a comment and when. Whether this is represented by status fields plus an action history or another dedicated moderation table remains open.

## 4. Suggested lifecycle (not yet owner-approved)

### Comment
- Visible
- Hidden by administrator
- Removed/deleted (author deletion and administrator removal should be distinguishable in audit/history)

The UI should show only comments eligible for public display. Soft deletion is recommended so reports and moderation history do not lose their target. If an author-deleted comment is soft-deleted, the active-comment unique indexes should exclude it (for example, with `DeletedAt IS NULL`) so the author can later publish a replacement; hidden-but-not-deleted comments should continue to occupy the one-current-comment slot. Retention, restoration and account-deletion behavior require a separate policy decision.

### Comment report
Possible states: Submitted, UnderReview, ActionTaken, NoAction, Duplicate, Closed.

### Catalog information report
Possible states: Submitted, UnderReview, CorrectionAccepted, NotSubstantiated, Duplicate, Closed.

These are candidate names only. Do not implement them as final enums until the owner approves the lifecycle and user-visible semantics.

## 5. Authorization and application boundaries

- Visitors may read public comments and catalog information, but cannot submit either type of report or publish comments.
- Registered users may create comments and reports, and may edit/delete only their own comments.
- Registered users may read their own report submissions if that tracking capability is later approved; access to other users' reports is not implied.
- Administrators may review reports and moderate comments.
- Only Administrators may edit shared catalog records.
- Every ownership and role check must be enforced in the API/application boundary, not only by hiding UI actions.
- Comment and report text is untrusted input. Apply output encoding, request validation and abuse/rate controls. Do not render submitted markup as trusted HTML.

No Auth-Gateway identity/OIDC/BFF/session contract change is needed. RockPedia uses its existing local-user mapping and local authorization policy.

## 6. Open decisions before implementation

1. Exact comment maximum length, formatting/markup policy, default ordering, page size and optional sort choices.
2. Comment deletion semantics, moderation states/actions, restoration and account disable/deletion behavior.
3. Comment report reason categories, duplicate policy, reporter feedback and rate limits.
4. Catalog information report target coverage (including LineUp, LineUpMember, credits, Source/Evidence), field/relationship locator format, required explanation and optional suggested value/source.
5. Report lifecycle/statuses, duplicate handling, user-visible tracking, notifications and appeals.
6. Audit/retention requirements and whether users may see report outcomes.
7. Exact EF Core mappings, PostgreSQL CHECK constraints, partial unique indexes, deletion behavior and concurrency strategy.

The owner-approved capabilities are established; the relational design and lifecycle suggestions in this document remain recommendations. No entity, migration, endpoint, API contract, UI, notification or moderation infrastructure is created by this proposal.

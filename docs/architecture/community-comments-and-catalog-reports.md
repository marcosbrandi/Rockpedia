# Community comments and catalog information reports

**Status:** Reconciled with owner-approved P2-17 decisions (2026-12-12). This document is a design reference; implementation is being delivered in vertical slices.  
**Date:** 2026-12-06  
**Target branch:** `foundation/architecture`

This document defines the boundary between public community comments, reports about comments, and reports that shared encyclopedia information may be incorrect. These are separate concepts even if the application later shares parts of their administration UI.

## Owner-approved P2-17 implementation baseline (2026-12-12)

The following supersedes conflicting earlier proposals in this document and in its sections 4, 6–10:

- Comment body: trimmed plain text, maximum 2,000 characters; preserve line breaks; auto-link at most three validated URLs. No user-supplied HTML/Markdown rendering.
- Catalog-report explanation: maximum 2,000 characters; optional suggested correction: 2,000; optional details: 1,000; administrator resolution summary: 2,000.
- Comments: newest-first by default, optional oldest-first, 20 per page using keyset/cursor pagination ordered by `(CreatedAt, Id)`. The public API returns `{ items, nextCursor, hasMore }`; cursors are opaque and bound to the selected ordering. Edited comments display an edited marker.
- A user has one current comment per target. Author edit/delete is supported, but a moderated comment retains the author's slot until an administrator restores or releases it. Author deletion and moderator removal are distinct lifecycle facts.
- Comment moderation states: `Visible`, `Hidden`, `Removed`; moderation actions retain reason categories, actor, timestamp and history.
- Comment-report states: `Submitted`, `UnderReview`, `ActionTaken`, `NoAction`, `Duplicate`, `Closed`. `ActionTaken` requires a linked explicit moderation action; submission alone never hides/removes a comment.
- Catalog-information-report states: `Submitted`, `UnderReview`, `AcceptedForCorrection`, `Corrected`, `NotSubstantiated`, `Duplicate`, `UnableToVerify`, `OutOfScope`, `Closed`. `Corrected` is allowed only after the separate catalog edit succeeds.
- Keep comment reports and catalog information reports as separate domain concepts and typed relational targets. Duplicate submissions are retained and linked; no public report counts or reporter identities.
- “My reports” is private to the reporter and shows status and resolution feedback. Internal notes and other reporters' data remain private. In-app notifications only; no email notifications or formal appeal in V1. One reconsideration request may be submitted with new evidence.
- Configurable rate limits: comments 5/hour and 20/day; reports 3/hour and 10/day, with additional new-account caps. Enforce server-side.
- Preserve report/moderation history and audit integrity through account lifecycle and retention handling; do not cascade-delete report history with targets.

Target coverage for catalog reports follows the recording-aware domain: Artist, Person, Title, Song, LineUp, LineUpMember, TitleCredit, SongCredit, Release, ReleaseMedium, Track, Recording and RecordingVersion. `TitleFormat` is not a report target. Use typed nullable foreign keys plus an exactly-one-target constraint (or separate typed report tables if justified); never use an unconstrained polymorphic ID.

These are owner decisions, not open proposals. Physical EF mapping, migration, application contracts, authorization, UI and tests still require implementation and verification. Where this baseline conflicts with older text below, this baseline wins.

### Current API pagination and field-locator behavior

- Comment pages contain 20 items. Their opaque cursors are bound to target type/ID, caller local-user ID, effective hidden-comment visibility and sort direction. A cursor reused in a different context is rejected.
- `GET /api/community/reports/mine` returns independent 20-item keyset pages for comment reports and catalog reports. Clients pass `commentCursor` and `catalogCursor` independently; each response includes its own next cursor and `hasMore` flag.
- Reporter cursors are bound to report kind and reporter local-user ID. They cannot be reused across users or between comment/catalog report lists.
- Catalog report `FieldKey`, when supplied, must match the allowlist for the selected target type. It remains a locator hint only; it never authorizes or performs a catalog edit. An Application regression test verifies every allowlisted key maps to a real public property on its corresponding one of 13 target domain types and excludes system/audit fields such as IDs, timestamps, deletion/status and merge metadata. Matching is case-insensitive so API camelCase keys remain accepted.
- Administrative report queues are bounded (maximum 100 per category). Both typed Admin review-history endpoints now use oldest-first keyset pagination (default 20, maximum 100) and return `{ items, nextCursor, hasMore }`. Cursors are opaque and bound to report kind, report ID and administrator actor ID; reuse across reports, report types or administrators is rejected.
- API integration coverage now exercises comment-report submission, administrator review, reconsideration reopening, and cursor-paged review history; it also exercises catalog-report submission, review acceptance and cursor-paged catalog history. Production-mode tests assert both typed history endpoints remain fail-closed.
- Community write/report/review endpoints remain disabled outside Development until authenticated local-user and administrator claims are integrated with Auth-Gateway. The Development actors are test scaffolding, not production authorization.



---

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
  - (AuthorApplicationUserId, ArtistId) WHERE ArtistId IS NOT NULL AND AuthorDeletedAt IS NULL
  - (AuthorApplicationUserId, TitleId) WHERE TitleId IS NOT NULL AND AuthorDeletedAt IS NULL
  - (AuthorApplicationUserId, SongId) WHERE SongId IS NOT NULL AND AuthorDeletedAt IS NULL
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

The UI should show only comments eligible for public display. Soft deletion is recommended so reports and moderation history do not lose their target. The unique indexes should exclude only comments explicitly deleted by their author (for example, `AuthorDeletedAt IS NULL`), not comments hidden or removed by an Administrator. This prevents an author from evading moderation by immediately publishing a replacement. Keep author deletion separate from moderation visibility/status; a moderator-hidden/removed comment continues to occupy the author's one-current-comment slot. Preserve the row for report and audit references. Retention, restoration and account-deletion behavior require a separate policy decision.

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


## 7. Recommended operational workflows for V1 (proposal, not owner-approved)

The following operational recommendations are retained as historical context only. The owner-approved P2-17 baseline above takes precedence wherever there is a conflict.

### 7.1 Catalog information report

**User submission**
1. The user starts the report from the catalog detail page or from the specific displayed field/relationship when the UI can identify it.
2. The target record is preselected by the server-side route/context; the client cannot submit an arbitrary owner or bypass target validation.
3. The user selects a reason:
   - Incorrect information
   - Missing information
   - Duplicate record
   - Incorrect relationship/credit/membership
   - Outdated information
   - Other
4. The user must provide a concise explanation. A suggested correction and one or more supporting URLs are optional.
5. The user reviews and submits. The server records the authenticated reporter and a snapshot of the relevant target identifier/field locator for audit context. The report does not snapshot or replace the full canonical record.

**Administrator queue**
- Default queue order: oldest unreviewed first, with filters for status, target type, reason and submission date.
- Administrator can open the target record and report together, inspect any supplied URLs, add internal review notes and decide the outcome.
- Candidate outcomes: Accepted for correction, Corrected, Not substantiated, Duplicate, Unable to verify, Rejected/Out of scope, Withdrawn/Closed.
- If accepted, the administrator performs a separate normal catalog edit. The report workflow must not execute catalog writes or silently promote the user's suggested value.
- If duplicate, the administrator may link it to the primary report; retain the duplicate report and its reporter attribution rather than deleting it.
- Resolution note is required for terminal outcomes other than a straightforward duplicate link. The exact requirement remains subject to policy approval.

**Reporter experience**
- Recommended V1 includes a private “My reports” list for the submitting user, showing target, submitted date, current status and final resolution summary.
- The user sees only their own reports. Other users' submissions and internal administrator notes remain private.
- Status changes should be visible on next page load; an in-app notification is a later enhancement, not a prerequisite. Email notifications are not assumed.
- No appeal/reopen mechanism is recommended for V1; the user may submit a new report with materially new evidence.

### 7.2 Comment report and moderation

**User submission**
- User reports a specific comment and chooses a reason:
  - Spam or advertising
  - Harassment or abusive language
  - Hate or discriminatory content
  - Personal or sensitive information
  - Off-topic or disruptive content
  - Copyright or attribution concern
  - Other
- Optional explanation provides context. Reporter identity is always authenticated and server-derived.

**Administrator review**
- Candidate outcomes: No action, Comment hidden, Comment removed, Duplicate report, Escalated.
- Hiding/removal is an explicit Administrator action; a report alone does not automatically hide content in V1.
- Preserve the report and moderation action history, including actor, timestamp, reason and optional internal note.
- The comment author may see that moderation occurred and a concise public-facing reason if policy later defines it; internal reporter identity and private review notes are not exposed.
- A report does not itself establish that a comment violates policy.

### 7.3 Duplicate handling and abuse controls

- Do not impose a hard uniqueness constraint on all reports per user/target: two reports may concern different fields or provide materially different evidence.
- Detect likely duplicates in the administrator queue using target + field/relationship locator + open/terminal state; allow the administrator to link them manually. Preserve each submission.
- Apply server-side rate limits per authenticated user and abuse monitoring. Exact thresholds should be configured and measured rather than hard-coded as domain rules.
- Do not expose report counts or reporter identities publicly; public counts can enable brigading and reveal reporting behavior.
- Require authentication for V1 report submission. Anonymous reports are not recommended because identity, abuse control and private status tracking depend on a registered user.

### 7.4 Proposed text limits and validation defaults

Suggested initial limits for review:
- Community comment body: 2,000 characters.
- Catalog report explanation: 2,000 characters.
- Suggested correction: 2,000 characters.
- Optional report details: 1,000 characters.
- Administrator resolution summary: 2,000 characters.

These are pragmatic starting values, not approved limits. Store plain text in V1; do not accept arbitrary HTML or Markdown rendering. URLs should be parsed and length-limited separately, validated as HTTP/HTTPS, and treated as untrusted external references. A user-provided URL is not automatically a trusted Source/Evidence record.

### 7.5 Retention, deletion and account lifecycle

- Preserve submitted reports and administrative decisions as audit records; do not cascade-delete reports when a comment is hidden or a catalog record is retired.
- Use restricted/soft deletion or a tombstone for report targets where necessary to preserve referential integrity. Exact catalog deletion behavior is governed by the catalog lifecycle.
- On account deletion/disablement, preserve audit integrity while applying the product's future privacy/retention policy. Whether reporter identity is anonymized, retained under legal basis or deleted remains an explicit policy decision; do not silently cascade-delete report history.
- No public appeal, email notification or automatic threshold-based moderation is recommended for V1.

## 8. Historical status proposal (superseded by the owner-approved P2-17 baseline above)

Keep report lifecycle states separate from reasons and from administrator actions.

**CatalogInformationReport**
- Submitted
- UnderReview
- AcceptedForCorrection
- Corrected
- NotSubstantiated
- Duplicate
- UnableToVerify
- OutOfScope
- Closed

**CommentReport**
- Submitted
- UnderReview
- ActionTaken
- NoAction
- Duplicate
- Closed

A report can be accepted for correction before the catalog edit is performed; `Corrected` should only be set after the separate catalog change has been saved. For comment reports, `ActionTaken` must be accompanied by an explicit moderation action record. Status transitions should be validated server-side and recorded in append-only review history. Exact transition graph and permissions remain to be approved.

## 9. Target coverage recommendation

The user-facing entry point should exist wherever a user can inspect a meaningful shared catalog fact. For V1, plan typed target support for:
- Artist
- Person
- Title
- Song
- LineUp and LineUpMember
- TitleCredit and SongCredit
- TitleFormat, Release and Track

Source/Evidence reporting may be added when those records and their public presentation are finalized. This list is target-coverage guidance, not a claim that all those entities or screens are already implemented. The persistence design should use explicit nullable FK columns and a CHECK constraint for exactly one target, or a set of separate report tables if the final schema shows the single-table form has become unwieldy. Never use an unconstrained polymorphic ID.

## 10. Historical design questions (reconcile against P2-17 before implementation)

The following must be settled before implementation:
1. Owner approval of reason lists, status vocabularies and transition rules.
2. Final text and URL length limits, URL count, accepted URL schemes and whether attachments are ever supported.
3. Whether “My reports” is part of V1 and exact information visible to the reporter.
4. Whether in-app notifications are V1; email remains out of scope unless explicitly approved.
5. Admin permissions for assignment, escalation, hiding/removing/restoring comments and report closure.
6. Account deletion/anonymization and retention policy.
7. Exact target table coverage once the complete catalog schema is closed.
8. Exact relational mapping, EF Core configuration, indexes, concurrency and audit implementation.

## Owner-approved separation from catalog publication (2026-12-08)

The shared catalog lifecycle is Admin-only and uses Draft, Published and Archived. It is not the lifecycle for CommunityComment, CommentReport or CatalogInformationReport.

- User comments and reports are community resources, not catalog records.
- Admin comment moderation (hide/remove/restore) is moderation, not editorial approval; it does not publish or edit the associated Artist, Title or Song.
- CatalogInformationReport is an alert to Admin. It does not modify the target catalog record or create a User editing/approval workflow.
- Ratings and personal collection entries/observations are also outside catalog publication states.

Exact catalog state transitions and visibility/revision/restore semantics remain open, as do detailed moderation/report transition rules. The separation above is approved and must be preserved regardless of the eventual UI or shared administrative queue design.

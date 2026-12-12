# Relational model proposal

**Status:** Owner-approved relational model (Q1–Q11 and P1-A/P1-B approved 2026-12-11/2026-12-12; see §13); not an implemented physical schema, and the implementation gate is not released  
**Date:** 2026-12-06  
**Target branch:** `foundation/architecture`

> **P0 reconciliation note (2026-12-11):** this document still describes the old V1 relational shape in §§1–3, 8–11 (studio-only, no Recording, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Those passages are **superseded** by the owner decision of 2026-12-08 and are marked as historical below; they are retained as design rationale only. The current approved model is Song → Recording → RecordingVersion (every Recording has exactly one default RecordingVersion), Title → TitleSong → Song, Release (multi-Title, no required Artist) → ReleaseMedium (exactly one required ReleaseFormat) → Track (references its source Title and a RecordingVersion; position unique within its ReleaseMedium). The exact relational keys, FKs and constraints for the new model are owner-approved in §13 (P1-A/P1-B, 2026-12-12). The four scope questions were decided by the owner on 2026-12-11 — see the owner decision register in [domain-closure-proposal.md](domain-closure-proposal.md): (a) agent data loading basically studio-only, app supports any recording type; (b) TitleSong is Title-level membership, ReleaseMedium inherits as template; (c) default position in Title/TitleSong, inherited by ReleaseMedium; (d) a Title has exactly one Artist. Do not implement from the superseded passages.

This document translates the current Rockpedia product/domain decisions into a PostgreSQL-oriented relational design. It is a design review artifact, not authorization to create EF Core entities, mappings, migrations, endpoints or UI.

The status labels below are deliberate:

- **Owner-approved:** behavior or domain identity explicitly confirmed by the product owner.
- **Recommended:** relational implementation proposed here; requires review before schema implementation.
- **Open:** a product or technical decision that must not be silently inferred.

## 1. Design principles

> **B1 reconciliation note (2026-12-12):** §§1–11 below are the 2026-12-06 relational recommendation, retained as design rationale/history. Where they conflict with the owner decisions recorded in §13 and in the register (Q1–Q11, P1-A to P1-D, P2-13 to P2-18, step 3), the later decisions prevail. Stale "Open" labels in §§3–9 were annotated in this pass; the current approved model is §13.

1. Preserve canonical identities: Artist, Person, Title and Song are not duplicated to represent editions, memberships, credits or user activity.
2. Use typed foreign keys for every relationship. Do not use unconstrained `EntityType + EntityId` references.
3. Separate shared catalog facts from user-generated content and private user data.
4. Enforce important cardinality and integrity rules in PostgreSQL as well as application validation.
5. Model TitleFormat membership separately from concrete Release tracklists. — **Superseded (owner decision 2026-12-08):** this describes the old V1 model (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Historical only; the current model is Song → Recording → RecordingVersion, Title → TitleSong → Song, Release → ReleaseMedium → Track, with multi-Title Releases. See [domain-closure-proposal.md](domain-closure-proposal.md).
6. Keep Ratings, comments, reports, collection entries and bibliographic provenance independent.
7. Use soft deletion or restricted deletion where historical references, reports, evidence or audit history must survive.
8. Keep the schema compatible with the studio-only V1 boundary. Do not introduce Recording or alternate-performance entities now. — **Superseded (2026-12-08):** Recording/RecordingVersion are now approved. Scope question (a) was decided 2026-12-11: agent loading basically studio-only, app supports any recording type.
9. Prefer focused read projections for dashboards, rankings and detail pages; do not make generic repositories or generic polymorphic tables part of the schema.
10. Treat all recommendations as subject to product-owner review before implementation.

## 2. Relational overview

### 2.1 Catalog and musical identity

> **Superseded (owner decision 2026-12-08):** this describes the old V1 model (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Historical only; the current model is Song → Recording → RecordingVersion, Title → TitleSong → Song, Release → ReleaseMedium → Track, with multi-Title Releases. See [domain-closure-proposal.md](domain-closure-proposal.md). The table below is the old V1 shape; the current shape is Title → TitleSong → Song; Song → Recording → RecordingVersion; Release → ReleaseMedium → Track.

| Table | Purpose | Principal relationships |
|---|---|---|
| `Artist` | Band, group, project, duo, trio or solo musical identity | 1:N Titles; 1:N LineUps |
| `Person` | Human identity and biography | optional 1:1 solo Artist link; 1:N LineUpMembers and credits |
| `TitleType` | Controlled nature/type of a catalog work (Album, Single, EP, etc.) | 1:N Titles |
| `Title` | Canonical studio work/catalog identity | N:1 Artist; 1:N TitleFormats; credits; genres | **Superseded (2026-12-08):** Title has exactly one Artist (scope question (d), decided 2026-12-11); TitleFormats are replaced by ReleaseMedium/TitleSong. |
| `Song` | Canonical song identity | N:N Titles through TitleFormatSong; credits; optional genres | **Superseded (2026-12-08):** now N:N Titles through TitleSong; Song → Recording → RecordingVersion. |
| `Format` | Controlled medium (LP, CD, K7, SP, etc.) | 1:N TitleFormats | **Superseded (2026-12-08):** replaced by `ReleaseFormat` (reusable catalog), referenced by `ReleaseMedium`. |
| `TitleFormat` | Availability/configuration of a Title in one Format | N:1 Title and Format; 1:N TitleFormatSongs and Releases | **Superseded (2026-12-08):** replaced by `ReleaseFormat` + `ReleaseMedium`. |
| `TitleFormatSong` | Song belongs to one TitleFormat | N:1 TitleFormat and Song; referenced by Tracks | **Superseded (2026-12-08):** replaced by `TitleSong`. |
| `Release` | Concrete edition/publication of one TitleFormat | N:1 TitleFormat; 1:N Tracks | **Superseded (2026-12-08):** a Release may contain multiple Titles (including by different Artists), has no required Artist, and owns its tracklist only via `ReleaseMedium → Track`. |
| `Track` | Occurrence/position of a TitleFormatSong on a concrete Release | N:1 Release and TitleFormatSong | **Superseded (2026-12-08):** Track belongs to a ReleaseMedium, references its source Title and a RecordingVersion; position unique within its ReleaseMedium. |
| `Genre` | Controlled musical genre vocabulary | N:N Titles through TitleGenre and Songs through SongGenre |
| `TitleGenre` | Title classification | N:1 Title and Genre |
| `SongGenre` | Canonical Song classification | N:1 Song and Genre; optional many-to-many assignment |

### 2.2 People, formations and credits

| Table | Purpose | Principal relationships |
|---|---|---|
| `LineUp` | A historical formation of an Artist | N:1 Artist; 1:N LineUpMembers |
| `LineUpMember` | A Person's membership in a specific LineUp over a period | N:1 LineUp and Person |
| `Role` | Controlled musical/production role vocabulary | referenced by membership-role and credit-role associations |
| `LineUpMemberRole` | One role performed by a member in that formation | N:1 LineUpMember and Role |
| `TitleCredit` | Person's general participation/credit on a Title | N:1 Title, Person and Role |
| `SongCredit` | Person's participation/credit on a canonical Song | N:1 Song, Person and Role |

Membership and credits are independent. Being a LineUpMember does not automatically create a TitleCredit or SongCredit. A LineUp may be used as an editable template when creating a Title or Song, but its suggested members/roles are not authoritative credits.

### 2.3 User activity and community

| Table | Purpose | Principal relationships |
|---|---|---|
| `ApplicationUser` | Rockpedia-local profile, status and authorization context | 1:N external identities, ratings, collections, comments and reports |
| `ExternalIdentity` | Stable identity issued by Auth-Gateway | N:1 ApplicationUser; unique Issuer + Subject |
| `ApplicationRole` | Rockpedia authorization role (e.g. Administrator) | N:N ApplicationUsers |
| `ApplicationUserRole` | Local role assignment | N:1 ApplicationUser and ApplicationRole |
| `TitleRating` | Current 1–5 vote for one canonical Title | N:1 ApplicationUser and Title |
| `SongRating` | Current 1–5 vote for one canonical Song | N:1 ApplicationUser and Song |
| `CollectionEntry` | Private membership of a canonical Title in a user's collection | N:1 ApplicationUser and Title |
| `CommunityComment` | Public user comment on Artist, Title or Song | N:1 author and exactly one catalog target |
| `CommentReport` | Report of a CommunityComment | N:1 reporter and comment |
| `CatalogInformationReport` | Report that a shared catalog assertion may be incorrect | N:1 reporter and exactly one catalog target |
| `CommentReportReviewAction` | Append-only review history for a comment report | N:1 CommentReport and reviewing admin |
| `CatalogInformationReportReviewAction` | Append-only review history for a catalog report | N:1 CatalogInformationReport and reviewing admin |
| `CommentModerationAction` | Append-only history of hide/remove/restore actions | N:1 CommunityComment and acting admin |

### 2.4 Provenance

| Table | Purpose | Principal relationships |
|---|---|---|
| `Source` | Reusable bibliographic reference, publication, archive, document or URL | 1:N Evidence; N:N Artist/Person bibliography |
| `ArtistSource` | General bibliography/reference associated with an Artist | N:1 Artist and Source |
| `PersonSource` | General bibliography/reference associated with a Person | N:1 Person and Source |
| `Evidence` | Specific claim/observation extracted from a Source | N:1 Source |
| `LineUpEvidence` | Evidence about a LineUp assertion | N:1 Evidence and LineUp |
| `LineUpMemberEvidence` | Evidence about membership, dates or role | N:1 Evidence and LineUpMember |
| `TitleCreditEvidence` | Evidence for a TitleCredit assertion | N:1 Evidence and TitleCredit |
| `SongCreditEvidence` | Evidence for a SongCredit assertion | N:1 Evidence and SongCredit |
| `ArtistEvidence` / `PersonEvidence` | Typed evidence for identity/biographical assertions | N:1 Evidence and respective entity; assertion aspects still to be defined |

The typed provenance associations are recommended. Mandatory-evidence policy, assertion vocabularies and review lifecycle are owner-approved (step 3, 3.1, 2026-12-12). Do not create a generic `EvidenceTargetType + EvidenceTargetId` relationship.

## 3. Catalog relational details

### 3.1 Artist and Person

**Owner-approved identity rules**
- Artist represents a musical identity: band/group/project/solo artist/duo/trio.
- Person represents a human.
- `Person.BirthName` belongs to Person.
- `Artist.Name` is the public/catalog-facing musical identity.
- `Person.ArtistId` is optional and identifies only that person's solo Artist identity. It does not mean band membership.
- A Person may have a solo Artist identity and also belong to one or more bands.

**Recommended columns**
- Artist: `Id`, `Name`, timestamps, optional catalog description/biographical fields as separately defined.
- Person: `Id`, `BirthName`, optional public/known name if required, partial birth/death dates, birth/death place and other approved biographical fields, timestamps.
- Person.ArtistId: nullable FK to Artist, with a unique filtered index if the intended relation is one Person per solo Artist.

**Owner-approved**
- Each Title belongs to exactly one Artist. A Title cannot have multiple owning Artists in V1. — **Decided (scope question (d), owner decision 2026-12-11):** a Title has exactly one Artist, confirming this rule.
- A collaboration must therefore be represented through one catalog Artist identity (for example, a collaboration/project Artist) rather than multiple Artist-to-Title ownership links.

**Decided since (step 3, 3.1, and P1-C, 2026-12-12)**
- Person display identity is the linked Artist's name; Person carries `birth_name` and the step-3 biographical fields, with no separate display-name field.
- Alias/stage-name model is owner-approved (typed `person_aliases`/`artist_aliases`, Q7-style normalization).
- Artist and Person deletion/merge/redirect lifecycle is owner-approved (P1-C): restricted deletion and explicit merge/redirect workflows, never cascading historical data away.

### 3.2 LineUp and membership

**Recommended structure**
- `LineUp`: `Id`, `ArtistId`, optional designation/name, partial `StartDate` and `EndDate`, notes, timestamps.
- `LineUpMember`: `Id`, `LineUpId`, `PersonId`, partial membership `StartDate` and `EndDate`, notes, timestamps.
- `Role`: controlled role identity/code/display name and active state.
- `LineUpMemberRole`: `LineUpMemberId`, `RoleId`, optional credited-as/notes.

A member may have more than one role in a formation. A LineUpMember is a historical membership instance, not a permanent Person-to-Artist association. The design should allow a Person to leave and later rejoin; if the same formation has distinct membership periods, separate LineUpMember rows can represent them.

**Constraints**
- FK LineUp.ArtistId → Artist.
- FK LineUpMember.LineUpId → LineUp and PersonId → Person.
- Unique `(LineUpMemberId, RoleId)`.
- Start/end dates must not be inverted when both endpoints are known.
- Do not infer exact dates from year-only evidence.

**Partial dates**
Use a reusable partial-date representation with nullable Year, Month and Day components rather than fabricated sentinel dates such as `??/??/????` or fake full dates. Recommended validation: Month requires Year; Day requires Month; month/day ranges and calendar validity are checked in the application; end must not precede start when both can be compared. A database CHECK should enforce component dependency and basic numeric ranges. The exact EF value-object mapping is deferred.

**Superseded by owner decision 2026-12-11 (Q6, recorded in the decision register):** partial dates are stored as a string column in `YYYY-MM-DD` format, where month (`MM`) and day (`DD`) are optional, plus an additional string column `precision` (`before`, `after`, `circa`, etc.). The Year/Month/Day triplet shape above no longer applies.

This refines RockCatalog's Person date strings and its atemporal Person/Artist Membership: the new model needs typed dates and explicit historical LineUp context.

### 3.3 Title, TitleFormat, Song and Release

> **Superseded (owner decision 2026-12-08):** this describes the old V1 model (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Historical only; the current model is Song → Recording → RecordingVersion, Title → TitleSong → Song, Release → ReleaseMedium → Track, with multi-Title Releases. See [domain-closure-proposal.md](domain-closure-proposal.md). This whole section describes the replaced model; the current model is Title → TitleSong → Song, Song → Recording → RecordingVersion, Release → ReleaseMedium → Track.

**Owner-approved semantics**
- Title is the canonical studio work/catalog item and belongs to an Artist in the current baseline.
- TitleType describes the nature of the item (Album, Single, EP, Compilation, etc.). EP is not a physical Format.
- Format describes the medium (LP, CD, K7, SP, etc.).
- TitleFormat associates a Title with one Format.
- Song is a canonical song identity.
- TitleFormatSong associates a Song with a TitleFormat. A Song can appear in different Titles, but only one Format of a given Title in V1.
- Release is a concrete edition/publication of exactly one TitleFormat and inherits its Format.
- Track is a concrete occurrence of a Song on a Release. Track order belongs to Release, not TitleFormatSong.
- A Song can occur more than once in one Release through multiple Track rows.
- A bonus song may belong to one TitleFormat but appear only on selected concrete Releases of that format.
- V1 covers studio catalog works; live releases, live recordings and alternate performances are deferred. No Recording entity in V1. — **Superseded (2026-12-08):** Recording/RecordingVersion are approved. Scope question (a) was decided 2026-12-11: agent loading basically studio-only, app supports any recording type.

**Recommended columns and constraints**
- Title: `Id`, `ArtistId`, `TitleTypeId`, `Name`, approved partial release/original date fields, timestamps.
- TitleFormat: `Id`, `TitleId`, `FormatId`; unique `(TitleId, FormatId)`; also expose unique `(Id, TitleId)` for composite integrity.
- Song: `Id`, canonical name/title and approved descriptive fields.
- TitleFormatSong: `Id`, `TitleId`, `TitleFormatId`, `SongId`; FK `(TitleFormatId, TitleId)` → TitleFormat `(Id, TitleId)`; unique `(TitleId, SongId)` to prevent the same Song being assigned to two Formats of one Title; unique `(Id, TitleFormatId)` for Track integrity.
- Release: `Id`, `TitleFormatId`, optional release date components, country, label, catalog number, edition/variant description, artwork references and notes as product fields are closed; FK to TitleFormat; unique composite `(Id, TitleFormatId)`.
- Track: `Id`, `ReleaseId`, `TitleFormatId`, `TitleFormatSongId`, `DiscNumber`, `TrackNumber`, optional track-specific notes/metadata. Composite FKs enforce that Release and TitleFormatSong belong to the same TitleFormat.

**Track constraints**
- Track FK `(ReleaseId, TitleFormatId)` → Release `(Id, TitleFormatId)`.
- Track FK `(TitleFormatSongId, TitleFormatId)` → TitleFormatSong `(Id, TitleFormatId)`.
- Unique `(ReleaseId, DiscNumber, TrackNumber)` for concrete position.
- Allow multiple Track rows referencing the same TitleFormatSong, because repeated occurrences are valid.
- DiscNumber defaulting to 1 is recommended to support multi-disc releases; DiscNumber/Side/printed numbers are deferred by the owner (Q3, 2026-12-12).
- Do not require every TitleFormatSong to appear in every Release of that format.
- Updating TitleFormatSong membership must not silently rewrite existing Release Track rows.

**Release identity**
There is no reliable universal natural key for a Release. Do not impose uniqueness on TitleFormatId alone, nor on TitleFormatId + Format (Format is already inherited). Multiple editions can share a Format. Duplicate detection should be an administrator review/use-case concern using available country, label, catalog number, date and variant evidence.

**Decided since (2026-12-11/2026-12-12)**
- Multi-Artist/collaboration ownership of Title: exactly one Artist per Title; collaboration is a collaboration Artist identity.
- TitleType and ReleaseFormat are administered catalogs (step 3, 3.2; P1-A).
- Partial dates follow Q6 (string `YYYY-MM-DD` plus `precision`).
- Track position is required `int`, unique within its ReleaseMedium, gaps permitted; DiscNumber/Side deferred (Q3).
- TitleSong carries the required default/initial position (scope question (c), decided 2026-12-11).

This explicitly preserves the useful legacy distinction between TitleSong membership and Release Track placement, while refining it so the format-specific song membership and concrete edition are both represented.

### 3.4 Genre classification

**Owner-approved**
- A Title and a canonical Song may each have zero, one or many Genre tags.
- Genre is a controlled catalog, not an enum or free-text field.
- TitleGenre and SongGenre are independent many-to-many associations.
- No mandatory hierarchy in V1; a genre can exist independently (for example, Classic Rock without a parent).

**Recommended relational shape**
- Genre: `Id`, stable unique `Code`, `Name`, optional description, active state.
- TitleGenre: composite primary/unique key `(TitleId, GenreId)`.
- SongGenre: composite primary/unique key `(SongId, GenreId)`.
- Do not assign genres automatically from Artist, Release, TitleFormat or another Title. — **Superseded in part (2026-12-08):** `TitleFormat` is replaced; do not assign genres automatically from Artist, Release, ReleaseMedium or another Title.
- Do not inherit Title genres onto Songs or aggregate Song genres back onto Titles.
- SongGenre classifies the canonical Song, not a specific recording/performance; revisit if a future Recording/version model requires per-performance genres. — **Superseded in part (2026-12-08):** the Recording/RecordingVersion model is now approved; there is no `RecordingGenre` in V1 (step 3, 3.3, 2026-12-12).

**Decided since (step 3, 3.3, 2026-12-12)**
- No direct Artist-level genre classification in V1; Artist genres are derived from Published Titles.
- Genre taxonomy, optional parent (maximum depth two), aliases and slug are owner-approved; translations are localization.
- Genre multi-select query semantics are owner-approved: support OR (any selected Genre) and AND (all selected Genres), with OR as the default. The selected mode is query state, not a persistence-schema concern.

### 3.5 Credits

**Owner-approved behavior**
- Title-level and Song-level credits are independent.
- TitleCredit captures general Person/Role participation in a Title.
- SongCredit captures Person/Role participation in a canonical Song.
- A Person may be credited on only some Songs of a Title.
- TitleCredit does not imply participation in every Song.
- SongCredit does not imply Artist membership.
- SongCredit attaches to canonical Song in studio-only V1; no Recording, ReleaseCredit or TrackCredit. — **Superseded (2026-12-08)** as to Recording: Recording/RecordingVersion now exist; Song composition credits remain on Song and are not copied to Recording or Track. (ReleaseCredit/TrackCredit remain not approved.)

**Recommended structure**
- TitleCredit: `Id`, `TitleId`, `PersonId`, `RoleId`, optional `CreditedAs`, `Notes`.
- SongCredit: `Id`, `SongId`, `PersonId`, `RoleId`, optional `CreditedAs`, `Notes`.
- Unique `(TitleId, PersonId, RoleId)` and `(SongId, PersonId, RoleId)` unless a concrete duplicate-credit use case requires more detail.
- Typed evidence links attach to the exact credit assertion.

**Decided since (step 3, 3.1, 2026-12-12)**
- No Artist-level Title/Song credit in V1; Person credits plus `RecordingCredit`.
- Role vocabulary, categories, applicability contexts and credited-as/detail conventions are owner-approved.
- The same Person/Role may hold multiple credit lines only with genuinely different normalized `credit_detail`.
- Credit provenance/conflict handling follows the approved typed Source/Evidence design.

## 4. User, identity and authorization

### 4.1 ApplicationUser and ExternalIdentity

Rockpedia owns its local user profile and application authorization. Auth-Gateway remains the external identity authority.

**Recommended structure**
- `ApplicationUser`: local immutable ID, display/profile fields, account status and timestamps.
- `ExternalIdentity`: `ApplicationUserId`, `Issuer`, `Subject`; unique `(Issuer, Subject)`.
- `ApplicationRole`: local application role definitions, including Administrator.
- `ApplicationUserRole`: user-to-role association.

Do not key users by email or accept a client-supplied ApplicationUserId for user-owned operations. Resolve the local user from the validated issuer/subject principal. Whether one local user may link multiple external identities is supported by the separate ExternalIdentity table; linking/unlinking policy remains open.

Auth-Gateway contract changes are not proposed by this relational design. Token claims, issuer, subject and client integration must follow the current Auth-Gateway consumer contract when implementation begins.

### 4.2 Authorization matrix

| Capability | Visitor | Registered user | Administrator |
|---|---:|---:|---:|
| Read published catalog | Yes | Yes | Yes |
| Create/edit/delete shared catalog | No | No | Yes |
| Maintain Source/Evidence | No | No | Yes |
| Create/update own Title/Song Rating | No | Yes | Yes, as a user action |
| Manage own CollectionEntry | No | Yes | Yes, as a user action |
| Publish/edit/delete own CommunityComment | No | Yes | Yes, as a user action |
| Report comment/catalog information | No | Yes | Yes, as a user action |
| Review reports/moderate comments | No | No | Yes |
| Read another user's private collection | No | No | Not implied |

Administrator permissions do not imply access to private collection contents or private user activity beyond what an explicitly authorized moderation/review workflow requires.

## 5. Ratings and personal collections

### 5.1 Ratings

Use separate `TitleRating` and `SongRating` tables rather than one polymorphic Rating table.

Common columns: `Id`, `ApplicationUserId`, target FK, `Score`, `CreatedAt`, `UpdatedAt`.

Constraints:
- Score CHECK between 1 and 5.
- Unique `(ApplicationUserId, TitleId)` in TitleRating.
- Unique `(ApplicationUserId, SongId)` in SongRating.
- User identity is derived server-side.
- Updating a vote changes the current score; one current row per user/target.

**Owner-approved ranking behavior**
- Title and Song ratings are independent.
- Title ranking uses arithmetic average of current TitleRating rows and exact VoteCount.
- Song ranking uses arithmetic average of current SongRating rows and exact VoteCount.
- Artist ranking is derived from the pooled TitleRating rows across eligible Titles owned by that Artist, not from ArtistRating and not from an average of Title averages. Song ratings are excluded.
- Genre-filtered Artist rankings use only votes on Titles matching the active genre filter, for both average and count.
- Ranking sorts by unrounded average; display rounding only.
- No ArtistRating table.

Minimum-vote tiers, tie-breaks and ranking display are owner-approved (2026-12-06; step 3, 3.4). Aggregate queries should be server/database-side; persisted ranking caches are not part of this model proposal.

### 5.2 CollectionEntry

Recommended columns: `Id`, `ApplicationUserId`, `TitleId`, optional `Observations`, `CreatedAt`, `UpdatedAt`.

Recommended unique `(ApplicationUserId, TitleId)` to prevent duplicate membership. This uniqueness is a recommendation, not an explicit owner decision.

Collection is a private personal list of canonical Titles (Album, Single, EP and other eligible Artist-associated TitleTypes), not a physical-copy inventory. Observations are optional user-authored private text. Do not infer Format, Condition, acquisition date, copy count or physical ownership fields.

## 6. Community comments and reports

The detailed capability boundaries and report workflows are documented in [community comments and catalog reports](community-comments-and-catalog-reports.md). This section records their place in the full relational model.

### 6.1 CommunityComment

Recommended one-table shape with nullable typed FKs `ArtistId`, `TitleId`, `SongId`; a CHECK requires exactly one target. Author is an ApplicationUser FK.

Recommended fields: `Id`, `AuthorApplicationUserId`, target FKs, `Body`, `CreatedAt`, `UpdatedAt`, `AuthorDeletedAt`, moderation status and timestamps.

Constraints:
- Three partial unique indexes, one each for author + target, filtered only by `AuthorDeletedAt IS NULL`.
- Author deletion frees the one-current-comment slot.
- Administrator hide/remove does not free the slot.
- Moderation state is independent from author deletion.
- A comment that has been reported/removed remains referentially available for report and audit history.
- Maximum length is validated by application and database.

The numeric maximum (2,000 characters) and status model are owner-approved (P2-17, 2026-12-12).

### 6.2 CommentReport and moderation

CommentReport always references CommunityComment through a real FK. It has reporter FK, reason, optional details, submitted time and current status.

Recommended append-only `CommentReportReviewAction` and `CommentModerationAction` records preserve reviewer, action, time and resolution note. Do not cascade-delete reports when a comment is hidden or author-deleted.

Report categories, duplicate policy, active-report uniqueness, lifecycle, reporter status visibility, rate limits and retention are owner-approved (P2-17, 2026-12-12). A report must not automatically hide a comment; only an Administrator moderation action changes visibility.

### 6.3 CatalogInformationReport

Use a separate report table from CommentReport. Recommended typed nullable target FKs with exactly one populated, reporter FK, explanation, optional suggested correction, optional supporting URL, optional field/relationship locator, current status and resolution summary.

The initial target set proposed for review is Artist, Person, Title, Song, LineUp, LineUpMember, TitleCredit, SongCredit, TitleFormat, Release and Track. — **Superseded in part (2026-12-08):** `TitleFormat` is replaced by `ReleaseFormat`/`ReleaseMedium`; the report target list must be re-checked against the new model at schema design (Recording/RecordingVersion/TitleSong/ReleaseMedium are not in this old list). This is a recommended coverage list, not an owner-approved exhaustive target set. Extend with additional typed FKs only when a new reportable record is accepted; do not use generic target IDs.

A structured Source FK may be added after Source is available to ordinary report submission/review; otherwise a URL is only untrusted submitted context and does not create a Source automatically.

Recommended append-only `CatalogInformationReportReviewAction` history. Report acceptance does not mutate the catalog. The administrator must separately execute and save a normal catalog update before marking the report Corrected.

Report categories, lifecycle, duplicate policy, reporter-visible tracking, notifications, rate limits, retention, and field/relationship locator representation are owner-approved (P2-17, 2026-12-12).

## 7. Bibliographic Source and Evidence

### 7.1 Source

Recommended fields:
- `Id`
- `SourceTypeId` or controlled category
- `Title`
- optional author/creator
- optional publisher/organization
- optional canonical URL or external identifier
- optional publication/issue date (partial precision)
- optional access date
- optional archive URL/reference
- optional locator metadata (page, chapter, issue, track, section)
- optional language and editorial notes
- timestamps and administrator audit fields

URL must be optional because physical books, magazines, booklets and archival material are valid Sources.

ArtistSource and PersonSource allow general bibliography relationships without claiming that a Source proves a specific assertion. Evidence is narrower and must attach to the exact typed assertion.

### 7.2 Evidence

Recommended fields: `Id`, `SourceId`, concise claim/observation, short quote only where legally appropriate or paraphrase, precise source locator, relation (Supports, Contradicts, Qualifies, CannotEstablish), editorial confidence/quality, review state, reviewer/date and notes.

Typed association tables attach Evidence to LineUp, LineUpMember, TitleCredit and SongCredit. Identity/biographical evidence for Artist and Person needs a controlled assertion-aspect vocabulary before implementation.

Preserve conflicting evidence. Do not overwrite a prior claim or assume one source is universally authoritative. Avoid storing full copyrighted content by default.

## 8. Relational integrity, deletion and indexing

### 8.1 Foreign keys and delete behavior

Recommended default:
- Use RESTRICT/NO ACTION for catalog records referenced by Titles, Songs, credits, memberships, ratings, comments, reports, Sources or Evidence.
- Do not cascade-delete historical catalog or provenance data.
- Use explicit administrator merge/redirect/retire workflows for duplicates and obsolete identities; exact model is owner-approved (P1-C, 2026-12-12).
- User deactivation should preserve historical authorship and audit references. Do not cascade-delete ratings/comments/reports by default.
- Author-requested comment deletion is a logical deletion with retained row for report/audit integrity.
- Report and review history should be append-only; corrections should add actions rather than overwrite history.

### 8.2 Candidate unique constraints and checks

| Area | Candidate invariant |
|---|---|
| External identity | Unique `(Issuer, Subject)` |
| Person solo identity | Unique filtered `Person.ArtistId` where non-null |
| TitleFormat | Unique `(TitleId, FormatId)` | **Superseded (2026-12-08):** TitleFormat is replaced by ReleaseFormat/ReleaseMedium. |
| TitleFormatSong | Unique `(TitleId, SongId)` | **Superseded (2026-12-08):** TitleFormatSong is replaced by TitleSong. The `(Title, Song)` uniqueness was decided as Q4 (2026-12-12): TitleSong unique on `(TitleId, SongId)`. |
| Track | Unique `(ReleaseId, DiscNumber, TrackNumber)` | **Superseded (2026-12-08):** Track position is required and unique within its owning ReleaseMedium only. |
| LineUpMemberRole | Unique `(LineUpMemberId, RoleId)` |
| TitleGenre | Unique/PK `(TitleId, GenreId)` |
| SongGenre | Unique/PK `(SongId, GenreId)` — owner-approved domain association |
| TitleRating | Unique `(ApplicationUserId, TitleId)`; Score 1–5 |
| SongRating | Unique `(ApplicationUserId, SongId)`; Score 1–5 |
| CollectionEntry | Unique `(ApplicationUserId, TitleId)` (recommended) |
| CommunityComment | Exactly one target; partial unique author/target where AuthorDeletedAt is null |
| CommentReport | Comment and reporter FKs; active uniqueness owner-approved (P2-17, 2026-12-12) |
| CatalogInformationReport | Exactly one typed target; reporter FK |
| Partial dates | String `YYYY-MM-DD` with optional month/day + string `precision` (owner decision 2026-12-11, Q6); dependency/ordering rules per the decision register |

Add indexes for frequent FK joins and server-side queries. Query-specific indexes should be derived from actual list/filter/sort/ranking use cases rather than added speculatively. Avoid storing aggregate rating counts/averages until a measured performance requirement justifies a cache and its consistency strategy.

### 8.3 Concurrency

Optimistic concurrency is recommended for administrator-edited catalog records and report review transitions, to avoid silently overwriting concurrent corrections or decisions. The exact token strategy (PostgreSQL xmin versus application-managed version) is an implementation decision. Unique constraints and checks remain the final authority for concurrent duplicate submissions.

## 9. Explicit exclusions from this schema phase

> **Superseded (2026-12-08):** the Recording/live exclusions below are historical. Recording/RecordingVersion are now part of the approved model. Scope question (a) was decided 2026-12-11: agent loading basically studio-only, app supports any recording type.

Do not add:
- Recording, alternate take, live performance or version tables. — **Superseded (2026-12-08).**
- Live TitleTypes or live release support to studio-only V1. — **Superseded (2026-12-08)** as to the exclusion; scope question (a) was decided 2026-12-11 (agent loading basically studio-only, app supports any recording type).
- Intelligent-ingestion agent runs, queues, proposals, JSONB research payloads or automatic promotion.
- Generic EntityType/EntityId relationships for credits, reports, evidence or comments.
- ArtistRating.
- Release-based Rating or CollectionEntry.
- Physical-copy inventory fields in CollectionEntry.
- Generic repository/UnitOfWork schema abstractions.
- Dashboard aggregate cache, outbox, database triggers, LISTEN/NOTIFY or SignalR event tables in this domain closure. Live Dashboard invalidation is a later infrastructure phase; PostgreSQL trigger-based capture remains the owner's preferred future direction.

## 10. Decisions formerly required before EF Core schema/migrations — all decided (historical list)

> **B1 reconciliation note (2026-12-12):** every item below was decided by the owner (2026-12-06 to 2026-12-12) as annotated per item. The list is retained as history; the implementation gate (§12) is nevertheless not released.

The following were the meaningful remaining owner/product decisions at the time.

1. **Genre multi-select semantics:** choose the default OR/AND behavior for multiple selected Genre filters. — **Decided (2026-12-06):** OR and AND both supported, OR is the default.
2. **Credit subjects:** can an Artist receive Title/Song credits, or are credits strictly Person-based in V1? — **Decided (step 3, 3.1, 2026-12-12):** no Artist-level Title/Song credit in V1; Person credits plus `RecordingCredit`; featured performers via TrackArtist/RecordingArtist.
3. **Report coverage:** approve the proposed CatalogInformationReport target list (including LineUp, membership, credits, TitleFormat, Release and Track), or narrow it. — **Superseded in part (2026-12-08):** `TitleFormat` is replaced; target coverage updated to the recording-aware model and owner-approved in P2-17 (2026-12-12).
4. **Collection uniqueness:** confirm one CollectionEntry per user/Title. — **Decided (step 3, 3.2, 2026-12-12):** one entry per user per eligible Title.
5. **Deletion/retirement:** confirm catalog records are retired/merged rather than physically deleted when referenced, and define merge/redirect semantics. — **Decided (P1-C, 2026-12-12).**
6. **Partial-date scope:** confirm reusable year/month/day partial dates for Person, LineUp, LineUpMember, Title and Release. — **Decided (2026-12-11, Q6):** string `YYYY-MM-DD` with optional month/day plus a string `precision` column (`before`, `after`, `circa`, etc.); the scope (Person, LineUp, LineUpMember, Title, Release) is unchanged.

The following are detailed design defaults that can remain recommendations until implementation review: numeric text limits, report categories/status names, pagination defaults, rate limits, evidence confidence scale, exact indexes beyond required uniqueness/FKs, concurrency token and physical Source field lengths.

## 11. Reference lineage and deliberate refinements

This proposal was checked against the live reference code and existing assessment:

- Legacy Rockpedia already has Artist, Title, Song, TitleSong, Release and Track. Its TitleSong has a Title-level TrackNumber while Track has Release-level TrackNumber; the target design preserves the distinction but makes TitleFormatSong unordered and Release Track authoritative for concrete order. — **Superseded (2026-12-08):** the target now keeps `TitleSong` (with default/initial position, independent of Release) and replaces `TitleFormatSong` with `ReleaseMedium → Track`.
- Legacy Release combines ReleaseType and Format, and Rating/Collection target Release. The target separates TitleType, Format, TitleFormat and Release; Ratings target canonical Title/Song and collection targets canonical Title. — **Superseded (2026-12-08):** the target now separates TitleType, `ReleaseFormat`, `ReleaseMedium` and Release; a Release may contain multiple Titles.
- RockLib-V1 Person provides a minimal biographical predecessor but lacks membership, credits and provenance.
- RockCatalog provides Artist/Person membership and research-governance prior art, but its current Membership is only PersonId/ArtistId/CreatedAt and its Person dates are strings with sentinel values. The target refines this to LineUp/LineUpMember and typed partial dates.
- RockLibV2 remains a source of reviewed handler/validation/Result patterns, not a reason to introduce generic persistence abstractions.
- AI-Gateway informs infrastructure only; Rockpedia retains its own application database and ownership boundary.

The exact source refs and implementation findings remain recorded in [reference project assessment](reference-project-assessment.md). Recheck live reference refs before implementation.

## 12. Implementation gate

This document is not implementation authorization. Status of the former preconditions (reconciled 2026-12-12):
1. ~~Resolve the owner decisions in section 10.~~ Done — all decided (see §10 annotations).
2. ~~Review the proposed relational constraints and composite-FK design.~~ Done — owner-approved as P1-A (§13.2).
3. Produce a physical schema/EF mapping plan, including naming, key strategy, delete behavior and PostgreSQL-specific indexes/checks. Naming (snake_case, always in English), key strategy (UUIDv7) and delete behavior (P1-C) are decided; the EF mapping plan itself remains implementation work behind the gate.
4. Confirm the schema against all current product workflows and query projections. (Implementation-phase work, behind the gate.)
5. Obtain explicit authorization to implement entities, mappings and migrations. **Still required** — together with the Auth-Gateway, local-validation, exact-SHA CI and PR #4 review/ready gates recorded in the register.

No schema, entity, mapping, migration, endpoint, API contract or UI is created by this proposal.

## 13. P1 persistence closure — recording-aware model (2026-12-11)

**Status:** This section closes the P1 persistence items for the recording-aware model as far as the existing record allows. It is documentation only: no schema, EF Core entity/mapping, migration, endpoint, contract, UI or runtime is created or authorized by it. The implementation gate (§12) is **not** released.

**Status labels used in this section:**

- **Owner-approved:** explicitly decided by the product owner; source cited.
- **Recommended:** proposed in an existing design document; not owner-approved.
- **Proposal — pending owner approval:** label used on 2026-12-11 for items with no prior decision. All such proposals in this section were subsequently approved by the owner on 2026-12-12 (Q3/Q4/Q5/Q11, P1-A, P1-B) and are marked as approved where they appear.
- **Open question (Qn):** label used on 2026-12-11 where no decision was found or sources conflicted. Q1–Q11 were all decided by 2026-12-12; full wording and outcomes are in the consolidated register in [domain-closure-proposal.md](domain-closure-proposal.md).

**Search scope for this closure (2026-12-11):** all architecture documents on `foundation/architecture`, the five ADRs in `docs/decisions/`, `PROJECT_MEMORY.md`, `AGENTS.md`, `docs/development/docker-aspire.md`, the legacy code and `.github/copilot-instructions.md` on `master`/`main`, and the `copilot/complete-implementation-plan` branch (which holds the same legacy content as `main`; it has no `docs/` directory, no `PROJECT_MEMORY.md` and no `AGENTS.md`). `main` and `master` have no `docs/` directory. No P1 persistence decision was found outside `foundation/architecture` except the legacy conventions cited under Q2. Where a prior statement conflicts with a newer owner decision, the newer decision prevails per the register's authority rule — the stale labels recorded as **Q1** were confirmed by the owner on 2026-12-12 (register prevails) and reconciled in the B1 pass.

### 13.1 Decided structural semantics (owner-approved)

Sources: owner decisions 2026-12-08 and 2026-12-11, recorded in the register in [domain-closure-proposal.md](domain-closure-proposal.md) and in [title-release-song-recording.md](title-release-song-recording.md) §8.

- `Song` is the canonical musical composition. `Recording` is one specific captured performance of a Song; a materially different performance is a separate Recording. `RecordingVersion` is a variant of the same Recording (mix, edit, remaster); it is not a new performance.
- A Recording belongs to one Song; a Song may have multiple Recordings; a Recording may have multiple RecordingVersions.
- `TitleSong` links a canonical Title to a Song, stores the required default/initial position of that Song in the Title, and exists independently of any Release. It is not a Release tracklist.
- A Title has exactly one Artist (owner decision 2026-12-11, question (d)).
- `Release` is a concrete publication/edition. It may contain multiple Titles, including Titles by different Artists; it has no required direct Artist; it may temporarily have no Title association while identification is pending.
- `ReleaseFormat` is the reusable, Admin-managed format catalog. `ReleaseMedium` is a concrete ordered medium within a Release, has an ordering position, may have an optional identifier, and references exactly one required `ReleaseFormat`.
- The only Release tracklist is `ReleaseMedium → Track`. A Track belongs to one ReleaseMedium, references its source Title and a specific RecordingVersion, and has explicit Artist association(s). When no distinct variant is identified, a Track references the default RecordingVersion of its Recording.
- A Track may be associated only with a Title that is also associated with the Release containing its ReleaseMedium. Enforce this across Track, Title and ReleaseMedium, including multi-medium/box-set cases.
- `Recording.Artist` and `Track.Artist` are independent associations; neither is inferred from the other.
- Song composition credits remain on Song and are not copied to Recording or Track, including for medleys.
- Track-to-RecordingVersion associations may describe a whole version or a selected time range. Start and End are optional; when both are present, Start must precede End. When the RecordingVersion duration is known, the range must fit within it; when duration is unknown, validate Start < End but do not invent a maximum bound. Ranges from different RecordingVersions may overlap. Track duration remains independent of summing source ranges.
- Progressive/incomplete catalog knowledge is permitted: Artist may have no Line-up or Title; Title may have no Song or Release; Song may have no Title or Recording; Recording may have no Release or Track; Release may temporarily have no Title; Line-up may have no Membership; Membership may have no Role. This does not remove required structural FKs that define an entity's identity.

**Owner-approved (P1-A/P1-C, 2026-12-12):** typed foreign keys for every relationship; no unconstrained `EntityType + EntityId` references; RESTRICT/NO ACTION for catalog records referenced by Titles, Songs, credits, memberships, ratings, comments, reports, Sources or Evidence; no cascade-delete of historical catalog or provenance data; explicit Admin merge/redirect/retire workflows instead of physical deletion (relational-model-proposal §§2, 8.1). Optimistic concurrency is recommended for Admin-edited catalog records; the exact token strategy (PostgreSQL `xmin` versus application-managed version) is an implementation decision, not an owner decision (§8.3).

### 13.2 Constraint table — owner-approved 2026-12-12 (P1-A; revised 2026-12-12)

The table below was proposed on 2026-12-11, revised on 2026-12-12 to incorporate the owner-approved Q decisions, and **approved by the owner on 2026-12-12 as proposal P1-A** (register in [domain-closure-proposal.md](domain-closure-proposal.md), "P1 proposals without a Q code — approved by the owner (2026-12-12)"). It is an owner decision, recorded here with its approved content unchanged; the decided semantics in §13.1 and the Q decisions cited per row remain binding. **Corrections made in the 2026-12-12 revision:** primary keys are UUIDv7 (Q2, owner-approved 2026-12-11 — no longer "type per Q2"); soft-delete with the `is_deleted` flag applies (Q2) and physical database names are snake_case, always in English (Q2); positions follow Q3 (owner-approved 2026-12-12); `TitleSong` uniqueness follows Q4 and bonus tracks follow Q5 (owner-approved 2026-12-12); `RecordingArtist` is a many-to-many join and both `TrackArtist` and `RecordingArtist` carry the at-least-one-Artist rule (Q11, owner-approved 2026-12-12) — the earlier "nullable `ArtistId` on Recording, or a join" alternative is withdrawn.

**Physical conventions (owner-approved 2026-12-12, P1-A):** plural snake_case table names; snake_case column names; every entity and join row has a surrogate UUIDv7 `id` primary key (joins included, so audit/merge references stay uniform); catalog entity tables carry `is_deleted boolean NOT NULL DEFAULT false`, `created_at`/`updated_at timestamptz NOT NULL`; unique indexes on catalog entities are partial, `WHERE NOT is_deleted`, so a soft-deleted row never blocks re-creating the same natural key; pure association rows (`release_titles`, `track_artists`, `recording_artists`) carry no `is_deleted` and are hard-deleted when the association is removed (history is preserved by the audit log, Q9); every foreign key is `RESTRICT`/`NO ACTION` — no cascade-delete anywhere in the catalog (see the owner-approved delete/merge/redirect/retire decision P1-C in the register).

| Table | PK | Required FKs | Unique / check constraints | Delete behavior |
|---|---|---|---|---|
| `songs` | `id` UUIDv7 | — | — | Soft-delete (`is_deleted`); RESTRICT when referenced |
| `recordings` | `id` UUIDv7 | `song_id` → `songs` (required) | At least one `recording_artists` row before publication (Q11; transactional/publication check, Draft-only exception) | Soft-delete; RESTRICT when referenced |
| `recording_versions` | `id` UUIDv7 | `recording_id` → `recordings` (required) | `is_default boolean NOT NULL DEFAULT false`; partial unique `(recording_id) WHERE is_default AND NOT is_deleted` — see §13.3 | Soft-delete; RESTRICT when referenced by `tracks`; deleting the default requires a replacement default in the same transaction (§13.3) |
| `titles` | `id` UUIDv7 | `artist_id` → `artists` (required, exactly one Artist); `title_type_id` → `title_types` (required) | — | Soft-delete; RESTRICT when referenced |
| `title_songs` | `id` UUIDv7 | `title_id` → `titles`, `song_id` → `songs` (both required) | Unique `(title_id, song_id)` and `default_position int NOT NULL`, unique `(title_id, default_position)`, both partial `WHERE NOT is_deleted` (Q3/Q4 decided); CHECK `default_position > 0` | Soft-delete; RESTRICT when referenced |
| `releases` | `id` UUIDv7 | — (Titles via `release_titles`) | No universal natural key; no uniqueness on Title/Format/country/label/catalog number; duplicate detection is Admin review using available evidence (§3.3, retained) | Soft-delete; RESTRICT when referenced |
| `release_titles` (join) | `id` UUIDv7 | `release_id` → `releases`, `title_id` → `titles` (both required) | Unique `(release_id, title_id)`; zero Titles allowed while identification is pending (no minimum at database level) | Hard-delete of the association row only |
| `release_formats` | `id` UUIDv7 | — | Unique `code` (stable catalog key) partial `WHERE NOT is_deleted`; `is_active boolean NOT NULL DEFAULT true` | In use: no physical delete; deactivate (`is_active = false`) instead (register §E) |
| `release_media` | `id` UUIDv7 | `release_id` → `releases`, `release_format_id` → `release_formats` (both required) | `position int NOT NULL`, unique `(release_id, position)` partial `WHERE NOT is_deleted` (Q3 decided); CHECK `position > 0`; optional `identifier` (nullable text); unique `(id, release_id)` to support the Track composite FK below | Soft-delete; RESTRICT when referenced by `tracks` |
| `tracks` | `id` UUIDv7 | `release_medium_id` → `release_media`, `title_id` → `titles`, `recording_version_id` → `recording_versions` (all required); redundant `release_id` for composite-FK enforcement | `position int NOT NULL`, unique `(release_medium_id, position)` partial `WHERE NOT is_deleted` (Q3 decided); CHECK `position > 0`; cross-consistency by composite FKs: `(release_medium_id, release_id)` → `release_media (id, release_id)` and `(release_id, title_id)` → `release_titles (release_id, title_id)`, so the Track's Title must belong to the Release owning its medium — database-enforced, not UI-only; no `title_songs` membership required (Q5 decided, bonus tracks); optional `start_offset_seconds`/`end_offset_seconds` (nullable decimal), CHECK each `>= 0` and `start < end` when both present (§13.1); at least one `track_artists` row before publication (Q11; transactional/publication check, Draft-only exception) | Soft-delete; RESTRICT when referenced |
| `track_artists` (join) | `id` UUIDv7 | `track_id` → `tracks`, `artist_id` → `artists` (both required) | Unique `(track_id, artist_id)`; optional `display_position int` (Q11 decided), unique `(track_id, display_position) WHERE display_position IS NOT NULL` | Hard-delete of the association row only |
| `recording_artists` (join) | `id` UUIDv7 | `recording_id` → `recordings`, `artist_id` → `artists` (both required) | Unique `(recording_id, artist_id)` (Q11 decided); optional `display_position int`, unique `(recording_id, display_position) WHERE display_position IS NOT NULL` (symmetric with `track_artists`) | Hard-delete of the association row only |

### 13.3 Exactly one default RecordingVersion per Recording

**Owner-approved invariant (2026-12-08):** every Recording has exactly one RecordingVersion designated as its default. Additional non-default versions are allowed. Every Track references a specific RecordingVersion and uses the default belonging to that Recording when no distinct variant is selected. A Recording with zero or multiple defaults is invalid. Sources: register in [domain-closure-proposal.md](domain-closure-proposal.md) ("Owner decision — mandatory default RecordingVersion (2026-12-08)"), [title-release-song-recording.md](title-release-song-recording.md) ("Owner-approved default RecordingVersion invariant (2026-12-08)"), `AGENTS.md` ("Default RecordingVersion invariant"). All three stated at the time that the relational representation remained P1; the representation was subsequently owner-approved as P1-B (2026-12-12), below.

**Owner-approved 2026-12-12 (P1-B):**

- Do **not** store a `DefaultRecordingVersionId` FK on Recording. That creates a circular FK (`Recording → RecordingVersion → Recording`), forces deferred constraints or multi-step creation ordering, and complicates the "exactly one" guarantee.
- Store `RecordingVersion.IsDefault boolean NOT NULL DEFAULT false` and enforce at most one default with a partial unique index: `UNIQUE (recording_id) WHERE is_default AND NOT is_deleted` (soft-delete interaction added 2026-12-12, following Q2).
- Enforce at least one default transactionally, not by a single-row constraint: creating a Recording and its first RecordingVersion is one transaction, and the first version is created as the default; changing the default clears the old flag and sets the new flag in one transaction; deleting the default version is rejected unless a replacement default is designated in the same transaction; a Recording must never be left with zero defaults by any committed transaction.
- Application validation mirrors the constraint, but the partial unique index is the final authority for concurrent writers.

### 13.4 Track position and TitleSong default position

**Owner-approved (2026-12-08 / 2026-12-11):**

- Every Track has a required position within its owning ReleaseMedium. The position is unique within that medium only; positions may repeat across different media, including media in the same Release. Each ReleaseMedium has its own ordered track sequence. Sources: register ("Owner approval — Track position is scoped to ReleaseMedium (2026-12-08)"), [title-release-song-recording.md](title-release-song-recording.md) §8, `AGENTS.md` ("Track position within ReleaseMedium").
- `TitleSong` stores the required default/initial position of its Song in the Title, and that position is inherited by the ReleaseMedium (owner decision 2026-12-11, question (c)). "Inherited" means template prefill for confirmation (register §E template principle; question (b)): it does not create links automatically and does not provide dynamic inheritance. Changing a TitleSong default position must not silently rewrite existing Release Track rows (retained from relational-model-proposal §3.3 and [title-release-song-recording.md](title-release-song-recording.md) §5).

**Q3 decided by the owner 2026-12-12** (positions `int NOT NULL`, unique within parent, gaps permitted, DiscNumber/Side deferred). Historical note: the exact position data type/representation, whether gaps are allowed, whether the TitleSong position is unique within its Title, and how DiscNumber/Side/printed track numbers are handled in the new model were **not decided anywhere at the time**. The only detailed prior design — [title-format-song-model.md](title-format-song-model.md) §5 (2026-12-06 recommendation, superseded model): `Sequence` positive int unique per Release, plus `DiscNumber` (positive, default 1), optional `Side` (A/B) and positive `TrackNumber`, with unique `(ReleaseId, Sequence)` and printed uniqueness `(ReleaseId, DiscNumber[, Side], TrackNumber)` — is **Release-scoped** and conflicts with the 2026-12-08 owner approval (unique within ReleaseMedium only, no Release-wide uniqueness). It must not be reused as decided. The same Release-scoped uniqueness appears in the superseded relational-model-proposal §3.3 (unique `(ReleaseId, DiscNumber, TrackNumber)`, DiscNumber defaulting to 1). Legacy prior art on `master`: `TitleSong.cs` (`TitleId`, `SongId`, required `int TrackNumber`) and `Track.cs` (`ReleaseId`, `SongId`, `TrackNumber`) — `int` position columns at Title and Release level.

**Proposal — accepted by the owner 2026-12-12 (Q3):**

- `Track.Position int NOT NULL`, unique `(ReleaseMediumId, Position)`. Gaps are permitted (insertion/reordering without renumbering the whole medium); ordering is by `Position` ascending.
- `TitleSong.DefaultPosition int NOT NULL`, unique `(TitleId, DefaultPosition)` (one default-list slot per Song per Title).
- `ReleaseMedium.Position int NOT NULL`, unique `(ReleaseId, Position)` (medium ordering within its Release).
- DiscNumber/Side/printed track numbers: deferred by the owner 2026-12-12 (Q3).

### 13.5 (Title, Song) uniqueness in the ReleaseMedium model

**Decided:** the old owner-defined rule (2026-12-06) was that a Song may belong to only one Format of a given Title, enforced as unique `(Title, Song)` on `TitleFormatSong` ([domain-closure-proposal.md](domain-closure-proposal.md) §14; [title-release-song-recording.md](title-release-song-recording.md) §12; [title-format-song-model.md](title-format-song-model.md) §6). That rule belonged to the replaced `TitleFormat`/`TitleFormatSong` model and does not transfer as-is: formats now live on `ReleaseMedium`, not on Title–Song membership. Owner decision 2026-12-11, question (b): TitleSong is Title-level membership — Title and Song belong to the Title; a ReleaseMedium may inherit the Title's data as a template (prefill for confirmation; no automatic links, no dynamic inheritance, per the §E template principle). The register states explicitly: "The exact persistence expression of any `(Title, Song)` uniqueness invariant in the ReleaseMedium model remains P1."

**Q4 decided by the owner 2026-12-12:** `TitleSong` is unique on `(TitleId, SongId)`. Historical question: is `TitleSong` unique on `(TitleId, SongId)` — i.e. can the same Song appear twice in one Title's default list (for example, a reprise)? Is there any `(Title, Song)` uniqueness invariant at ReleaseMedium or Track level? No source answered this for the new model at the time.

**Q5 decided by the owner 2026-12-12:** bonus tracks are permitted as Track-only rows. Historical question: must a Track's `(Title, Recording → Song)` pair exist as a `TitleSong` row, or may a Track introduce a Song that is not in the Title's default list (edition-exclusive bonus track)? The old model allowed edition-exclusive bonus tracks as Track-only rows while the Song still belonged to the TitleFormat; the new model states only that the Track's Title must be associated with the Release. No source decided the TitleSong-membership requirement for Tracks at the time.

**Proposal — accepted by the owner 2026-12-12 (Q4/Q5):**

- Unique `(TitleId, SongId)` on `TitleSong`: one default-list entry per Song per Title. This preserves the Title-level part of the old invariant. It does not limit Tracks: the same Song may still appear multiple times on one Release via multiple Track rows (different positions/Recordings), as the old model allowed for reprises.
- No `(Title, Song)` uniqueness at ReleaseMedium level: a Title's Song may appear on multiple media of the same Release.
- Track consistency enforced in persistence: `Track.TitleId` must be one of the Titles of the Release that owns the Track's ReleaseMedium (composite FK/key design or equivalent database constraint). Whether the Track's Song must additionally exist in `TitleSong` for that Title was Q5 — decided 2026-12-12: **not** required (bonus tracks allowed as Track-only rows).

### 13.6 Multi-Title Release and Artist associations

**Owner-approved:** a Release may contain multiple Titles, including Titles by different Artists, and has no required direct Artist; a Release may temporarily have no Title association while identification is pending (register §C). No prior document names the Release↔Title association or its keys.

**Owner-approved 2026-12-12 (P1-A):** a `ReleaseTitle` join (see §13.2) with unique `(ReleaseId, TitleId)`; zero Titles allowed (no minimum enforced at database level while identification is pending). Track Artist associations via a `TrackArtist` join with unique `(TrackId, ArtistId)` (see §13.2).

**Q11 decided by the owner 2026-12-12:** Track and Recording each require at least one Artist, via the `track_artists` and many-to-many `recording_artists` joins respectively (Draft-only exception before publication); the two remain independent. The earlier single-FK alternative for Recording.Artist is withdrawn.

### 13.7 What still blocks the gate

The implementation gate (§12) is **not** released. Q1–Q11 are decided and the P1 proposals without a Q code (P1-A revised constraint table §13.2, P1-B default-version representation §13.3, P1-C delete/merge/redirect/retire semantics and transaction boundaries, P1-D Person activity-period / DefaultRoles shapes) were **approved by the owner on 2026-12-12** (register in [domain-closure-proposal.md](domain-closure-proposal.md)). The Q8/Q9/Q10 subpoints, the P2 operational/UX items and the step-3 domain decisions were all approved by the owner on 2026-12-12, so no domain-decision blockers remain. The gate nevertheless stays closed: the owner has not explicitly authorized implementation, and the Auth-Gateway integration gates, final local scaffold validation, exact-SHA CI evidence and PR #4 review/ready decision remain (see the register's gate reassessment). No EF Core mapping or migration may be written until the owner releases the gate.

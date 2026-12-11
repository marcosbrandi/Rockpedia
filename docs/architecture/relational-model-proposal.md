# Relational model proposal

**Status:** Consolidated relational recommendation; not an approved physical schema  
**Date:** 2026-12-06  
**Target branch:** `foundation/architecture`

> **P0 reconciliation note (2026-12-11):** this document still describes the old V1 relational shape in §§1–3, 8–11 (studio-only, no Recording, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Those passages are **superseded** by the owner decision of 2026-12-08 and are marked as historical below; they are retained as design rationale only. The current approved model is Song → Recording → RecordingVersion (every Recording has exactly one default RecordingVersion), Title → TitleSong → Song, Release (multi-Title, no required Artist) → ReleaseMedium (exactly one required ReleaseFormat) → Track (references its source Title and a RecordingVersion; position unique within its ReleaseMedium). The exact relational keys, FKs and constraints for the new model remain P1 schema-design work. Four scope questions remain OPEN — see the owner decision register in [domain-closure-proposal.md](domain-closure-proposal.md): (a) studio-only vs. live/alternative cataloging; (b) whether the `(Title, Song)` format-pertinence/uniqueness rule survives and how it is expressed; (c) TitleSong default/initial position vs. the earlier "no default sequence" direction; (d) whether a Title continues to have exactly one Artist. Do not implement from the superseded passages.

This document translates the current Rockpedia product/domain decisions into a PostgreSQL-oriented relational design. It is a design review artifact, not authorization to create EF Core entities, mappings, migrations, endpoints or UI.

The status labels below are deliberate:

- **Owner-approved:** behavior or domain identity explicitly confirmed by the product owner.
- **Recommended:** relational implementation proposed here; requires review before schema implementation.
- **Open:** a product or technical decision that must not be silently inferred.

## 1. Design principles

1. Preserve canonical identities: Artist, Person, Title and Song are not duplicated to represent editions, memberships, credits or user activity.
2. Use typed foreign keys for every relationship. Do not use unconstrained `EntityType + EntityId` references.
3. Separate shared catalog facts from user-generated content and private user data.
4. Enforce important cardinality and integrity rules in PostgreSQL as well as application validation.
5. Model TitleFormat membership separately from concrete Release tracklists. — **Superseded (owner decision 2026-12-08):** this describes the old V1 model (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Historical only; the current model is Song → Recording → RecordingVersion, Title → TitleSong → Song, Release → ReleaseMedium → Track, with multi-Title Releases. See [domain-closure-proposal.md](domain-closure-proposal.md).
6. Keep Ratings, comments, reports, collection entries and bibliographic provenance independent.
7. Use soft deletion or restricted deletion where historical references, reports, evidence or audit history must survive.
8. Keep the schema compatible with the studio-only V1 boundary. Do not introduce Recording or alternate-performance entities now. — **Superseded (2026-12-08):** Recording/RecordingVersion are now approved. Whether V1 remains studio-only is OPEN question (a).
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
| `Title` | Canonical studio work/catalog identity | N:1 Artist; 1:N TitleFormats; credits; genres | **Superseded (2026-12-08):** Title Artist cardinality is OPEN question (d); TitleFormats are replaced by ReleaseMedium/TitleSong. |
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

The typed provenance associations are recommended. Exact mandatory-evidence policy, assertion vocabularies and review lifecycle remain open. Do not create a generic `EvidenceTargetType + EvidenceTargetId` relationship.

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
- Each Title belongs to exactly one Artist. A Title cannot have multiple owning Artists in V1. — **OPEN question (d), recorded 2026-12-11:** whether a Title continues to have exactly one Artist is not decided by the 2026-12-08 approvals; do not treat this as settled.
- A collaboration must therefore be represented through one catalog Artist identity (for example, a collaboration/project Artist) rather than multiple Artist-to-Title ownership links.

**Open**
- Whether Person needs a separate display/known-as name in addition to BirthName.
- Alias/stage-name model and multiple solo identities are deferred.
- Artist and Person deletion/merge/redirect lifecycle needs explicit rules. Prefer restricted deletion and explicit merge/redirect workflows over cascading historical data away.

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
- V1 covers studio catalog works; live releases, live recordings and alternate performances are deferred. No Recording entity in V1. — **Superseded (2026-12-08):** Recording/RecordingVersion are approved. Whether V1 remains studio-only is OPEN question (a).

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
- DiscNumber defaulting to 1 is recommended to support multi-disc releases; exact display/order conventions remain open.
- Do not require every TitleFormatSong to appear in every Release of that format.
- Updating TitleFormatSong membership must not silently rewrite existing Release Track rows.

**Release identity**
There is no reliable universal natural key for a Release. Do not impose uniqueness on TitleFormatId alone, nor on TitleFormatId + Format (Format is already inherited). Multiple editions can share a Format. Duplicate detection should be an administrator review/use-case concern using available country, label, catalog number, date and variant evidence.

**Open**
- Multi-Artist/collaboration ownership of Title.
- Exact TitleType and Format vocabularies and whether they are seeded lookup tables or admin-maintained lookup records.
- Full Release metadata, partial-date fields, artwork storage and edition/pressing granularity.
- Whether TrackNumber can be absent for unnumbered/hidden tracks and how to represent medleys/side labels.
- Whether TitleFormatSong needs a default sequence (current approved direction: no; concrete Release Track owns order). — **Superseded (2026-12-08)** as to TitleFormatSong (replaced by TitleSong). Whether TitleSong carries a default/initial position is OPEN question (c).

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
- SongGenre classifies the canonical Song, not a specific recording/performance; revisit if a future Recording/version model requires per-performance genres. — **Superseded in part (2026-12-08):** the Recording/RecordingVersion model is now approved; whether genre classification ever needs a per-Recording target is an open schema-design question, not decided here.

**Open**
- Artist-level genre classification is not defined.
- Genre synonyms, aliases, translations and future hierarchy are open; do not add parent/child taxonomy now without approval.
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

**Open**
- Whether Artist (as distinct from Person) can receive credits.
- Exact role vocabulary, role categories, instruments, production/technical roles and credited-as conventions.
- Whether the same Person/Role may have multiple distinct credit lines on one Title or Song.
- Whether a credit may have multiple sources and how conflicts are adjudicated.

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

Minimum vote threshold, tie-breaks and display precision remain open. Aggregate queries should be server/database-side; persisted ranking caches are not part of this model proposal.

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

The exact numeric maximum and status enum remain open. The 2,000-character limit previously suggested is only a candidate default, not approved.

### 6.2 CommentReport and moderation

CommentReport always references CommunityComment through a real FK. It has reporter FK, reason, optional details, submitted time and current status.

Recommended append-only `CommentReportReviewAction` and `CommentModerationAction` records preserve reviewer, action, time and resolution note. Do not cascade-delete reports when a comment is hidden or author-deleted.

Report categories, duplicate policy, active-report uniqueness, lifecycle, reporter status visibility, rate limits and retention remain open. A report must not automatically hide a comment; only an Administrator moderation action changes visibility.

### 6.3 CatalogInformationReport

Use a separate report table from CommentReport. Recommended typed nullable target FKs with exactly one populated, reporter FK, explanation, optional suggested correction, optional supporting URL, optional field/relationship locator, current status and resolution summary.

The initial target set proposed for review is Artist, Person, Title, Song, LineUp, LineUpMember, TitleCredit, SongCredit, TitleFormat, Release and Track. — **Superseded in part (2026-12-08):** `TitleFormat` is replaced by `ReleaseFormat`/`ReleaseMedium`; the report target list must be re-checked against the new model at schema design (Recording/RecordingVersion/TitleSong/ReleaseMedium are not in this old list). This is a recommended coverage list, not an owner-approved exhaustive target set. Extend with additional typed FKs only when a new reportable record is accepted; do not use generic target IDs.

A structured Source FK may be added after Source is available to ordinary report submission/review; otherwise a URL is only untrusted submitted context and does not create a Source automatically.

Recommended append-only `CatalogInformationReportReviewAction` history. Report acceptance does not mutate the catalog. The administrator must separately execute and save a normal catalog update before marking the report Corrected.

Report categories, lifecycle, duplicate policy, reporter-visible tracking, notifications, rate limits, retention, and exact field/relationship locator representation remain open.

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
- Use explicit administrator merge/redirect/retire workflows for duplicates and obsolete identities; exact model remains open.
- User deactivation should preserve historical authorship and audit references. Do not cascade-delete ratings/comments/reports by default.
- Author-requested comment deletion is a logical deletion with retained row for report/audit integrity.
- Report and review history should be append-only; corrections should add actions rather than overwrite history.

### 8.2 Candidate unique constraints and checks

| Area | Candidate invariant |
|---|---|
| External identity | Unique `(Issuer, Subject)` |
| Person solo identity | Unique filtered `Person.ArtistId` where non-null |
| TitleFormat | Unique `(TitleId, FormatId)` | **Superseded (2026-12-08):** TitleFormat is replaced by ReleaseFormat/ReleaseMedium. |
| TitleFormatSong | Unique `(TitleId, SongId)` | **Superseded (2026-12-08):** TitleFormatSong is replaced by TitleSong. Whether a `(Title, Song)` uniqueness rule survives in the new model is OPEN question (b). |
| Track | Unique `(ReleaseId, DiscNumber, TrackNumber)` | **Superseded (2026-12-08):** Track position is required and unique within its owning ReleaseMedium only. |
| LineUpMemberRole | Unique `(LineUpMemberId, RoleId)` |
| TitleGenre | Unique/PK `(TitleId, GenreId)` |
| SongGenre | Unique/PK `(SongId, GenreId)` — owner-approved domain association |
| TitleRating | Unique `(ApplicationUserId, TitleId)`; Score 1–5 |
| SongRating | Unique `(ApplicationUserId, SongId)`; Score 1–5 |
| CollectionEntry | Unique `(ApplicationUserId, TitleId)` (recommended) |
| CommunityComment | Exactly one target; partial unique author/target where AuthorDeletedAt is null |
| CommentReport | Comment and reporter FKs; active uniqueness still open |
| CatalogInformationReport | Exactly one typed target; reporter FK |
| Partial dates | Year/month/day dependency, range and start/end ordering |

Add indexes for frequent FK joins and server-side queries. Query-specific indexes should be derived from actual list/filter/sort/ranking use cases rather than added speculatively. Avoid storing aggregate rating counts/averages until a measured performance requirement justifies a cache and its consistency strategy.

### 8.3 Concurrency

Optimistic concurrency is recommended for administrator-edited catalog records and report review transitions, to avoid silently overwriting concurrent corrections or decisions. The exact token strategy (PostgreSQL xmin versus application-managed version) is an implementation decision. Unique constraints and checks remain the final authority for concurrent duplicate submissions.

## 9. Explicit exclusions from this schema phase

> **Superseded (2026-12-08):** the Recording/live exclusions below are historical. Recording/RecordingVersion are now part of the approved model. Whether live material becomes catalogable (studio-only scope) is OPEN question (a).

Do not add:
- Recording, alternate take, live performance or version tables. — **Superseded (2026-12-08).**
- Live TitleTypes or live release support to studio-only V1. — **Superseded (2026-12-08)** as to the exclusion; scope question (a) remains OPEN.
- Intelligent-ingestion agent runs, queues, proposals, JSONB research payloads or automatic promotion.
- Generic EntityType/EntityId relationships for credits, reports, evidence or comments.
- ArtistRating.
- Release-based Rating or CollectionEntry.
- Physical-copy inventory fields in CollectionEntry.
- Generic repository/UnitOfWork schema abstractions.
- Dashboard aggregate cache, outbox, database triggers, LISTEN/NOTIFY or SignalR event tables in this domain closure. Live Dashboard invalidation is a later infrastructure phase; PostgreSQL trigger-based capture remains the owner's preferred future direction.

## 10. Decisions still required before EF Core schema/migrations

The following are the meaningful remaining owner/product decisions. Other implementation details can be proposed in the detailed EF design once these are closed.

1. **Genre multi-select semantics:** choose the default OR/AND behavior for multiple selected Genre filters.
2. **Credit subjects:** can an Artist receive Title/Song credits, or are credits strictly Person-based in V1?
3. **Report coverage:** approve the proposed CatalogInformationReport target list (including LineUp, membership, credits, TitleFormat, Release and Track), or narrow it. — **Superseded in part (2026-12-08):** `TitleFormat` is replaced; re-check the list against Recording/RecordingVersion/TitleSong/ReleaseMedium/ReleaseFormat.
4. **Collection uniqueness:** confirm one CollectionEntry per user/Title.
5. **Deletion/retirement:** confirm catalog records are retired/merged rather than physically deleted when referenced, and define merge/redirect semantics.
6. **Partial-date scope:** confirm reusable year/month/day partial dates for Person, LineUp, LineUpMember, Title and Release.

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

This document is not implementation authorization. Before EF Core work:
1. Resolve the owner decisions in section 10.
2. Review the proposed relational constraints and composite-FK design.
3. Produce a physical schema/EF mapping plan, including naming, key strategy, delete behavior and PostgreSQL-specific indexes/checks.
4. Confirm the schema against all current product workflows and query projections.
5. Obtain explicit authorization to implement entities, mappings and migrations.

No schema, entity, mapping, migration, endpoint, API contract or UI is created by this proposal.

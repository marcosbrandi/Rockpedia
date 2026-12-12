# Proposed domain entity catalog

Status: **Conceptual proposal — not an approved persistence schema**
Date: 2026-12-04

This document translates the consolidated domain vocabulary into candidate attributes and invariants. It is intentionally independent of EF Core configuration, database column types and API DTOs. "Required" means required by the current product/domain direction; "candidate" means subject to review.

## 1. Artist

**Purpose:** a public/catalog musical identity: band, solo identity or musical project.

| Attribute | Requirement | Notes |
|---|---|---|
| Id | Required | Stable identity |
| Name | Required | Canonical catalog-facing name |
| ArtistKind | Candidate | Possible values: Band, Solo, Project, Other; do not add until it supports real rules/navigation |
| Description/Biography | Deferred | Not required for initial catalog |
| Origin/Country | Candidate | Source has Country; define whether this means origin, current base or country association |

Rules:
- Artist.Name is the canonical public name for an Artist identity.
- A rename changes the same identity; creating a different Artist and replacing a Person link is not a rename.
- Artist can be linked to Titles, memberships and credits.
- Artist deletion must be restricted when dependent references exist.

## 2. Person

**Purpose:** a human identity involved in creating or performing music.

| Attribute | Requirement | Notes |
|---|---|---|
| Id | Required | Stable identity |
| BirthName | Required | Name at birth |
| ArtistId | Optional | FK to this Person's individual/solo Artist identity only |
| BirthDate | Candidate | Use explicit date precision |
| BirthPlace | Candidate | Text or normalized place reference; decide later |
| DeathDate | Candidate | Nullable; explicit precision |
| DeathPlace | Candidate | Nullable |
| Biography | Deferred | Rich biography is not first-release requirement |

Rules:
- No ArtistName field on Person.
- If ArtistId is populated, public/stage name is read from Artist.Name.
- ArtistId does not represent a band, membership or work credit.
- A Person may be a member of multiple Artists while having zero or one directly linked solo Artist in the current baseline.
- Do not force Artist.Name to equal BirthName.

## 3. ArtistMembership

**Purpose:** an explicit relationship between a Person and an Artist, usually a band/project membership.

| Attribute | Requirement | Notes |
|---|---|---|
| ArtistId | Required | FK |
| PersonId | Required | FK |
| Membership role/instrument | Candidate | Guitar, vocals, drums, etc.; potentially multiple roles |
| StartDate / EndDate | Deferred or candidate | Add only with agreed date-precision semantics |
| Membership classification | Open | Official, founding, touring, temporary, etc. |

Rules:
- Membership is not a recording credit.
- Guest/session performer is not automatically a band member.
- If historical periods are stored, a return to the band should be a distinct period rather than overwriting the earlier period.
- Exact uniqueness must account for repeated membership periods if history is retained.

## 4. Title

**Purpose:** canonical catalog identity for an album, EP, single or another supported catalog work.

| Attribute | Requirement | Notes |
|---|---|---|
| Id | Required | Stable identity |
| Name | Required | Catalog title |
| TitleType | Required | Album, EP, Single, Compilation, Other; eligible rating types are Album, EP and Single |
| PrimaryArtistId | Current source baseline | One primary Artist for first release unless multi-artist rule is approved |
| OriginalReleaseDate | Candidate | Explicit precision; distinguish from edition publication date |
| Genre association | Open | Do not assume one genre per Title |

Rules:
- A Title is not a concrete edition.
- Rating eligibility is based on TitleType, not Release format.
- The collection baseline currently includes Albums only.
- Compilation and Various Artists semantics need a deliberate rule; do not fabricate a real Artist record for Various Artists.

## 5. Song and TitleSong

**Song purpose:** canonical named song identity. Composition-versus-recording semantics must be explicit before implementation.

Candidate Song attributes:
- Id
- Name
- Optional alternative/original title and language only if needed
- No invariant duration field: duration may vary by performance, version and edition.

TitleSong candidate attributes:
- TitleId
- SongId
- Sequence/order
- Optional notes

Rules:
- TitleSong defines the canonical/default song sequence for a Title.
- It is not an edition tracklist.
- If the first release must distinguish studio/live/remix/acoustic recordings as separate catalog objects, introduce Recording before storing such variants as if they were the same Song.

## 6. Release and Track

**Release purpose:** a concrete publication or edition of one Title.

Candidate Release attributes:
- Id, TitleId
- Release date with explicit precision
- Country/market
- Label reference or label text
- Catalog number
- Format (LP, CD, cassette, digital, etc.)
- Edition/version notes
- Artwork references (storage model deferred)

Track candidate attributes:
- ReleaseId, SongId
- Disc/medium number
- Track number/order
- LP side where applicable
- Duration as recorded on this edition
- Display-title override and edition-specific notes

Rules:
- Release belongs to exactly one Title.
- Format alone does not uniquely identify a Release.
- Track is a placement on a Release; the same Song can appear on multiple Releases.
- Editing TitleSong does not rewrite Track rows.
- If Recording is introduced later, Track should point to Recording, which in turn references Song.

## 7. Rating

Candidate attributes:
- ApplicationUserId
- TitleId (recommended; pending confirmation)
- Score (integer 1–5)
- CreatedAt and UpdatedAt

Rules:
- One current rating per user per eligible Title is recommended.
- Updating a rating replaces the current score; rating history is not required by the baseline.
- No written review field in the first release.
- Rating does not imply collection membership.
- The source's ReleaseId target should not be retained without confirming edition-specific voting.

## 8. UserCollection / CollectionEntry

Candidate attributes:
- ApplicationUserId
- TitleId (recommended; pending confirmation)
- AddedAt

Rules:
- One membership per user per Album Title is recommended.
- Add/remove means saved-list membership, not an owned physical copy.
- No condition, notes, multiple copies or physical format inventory in the first release.
- Collection membership does not imply a rating.
- Removing an entry must not delete the Title.

## 9. ApplicationUser

Candidate attributes:
- Id (local surrogate key)
- Issuer
- Subject
- DisplayName (optional)
- Email (optional profile/contact data, not identity key)
- Local role/permissions
- Active/status fields as needed

Rules:
- Unique identity mapping is based on validated issuer + subject, not email.
- Credentials authenticates; Rockpedia owns local roles and business authorization.
- Ratings and collection entries refer to the local ApplicationUser.
- Client-supplied user identifiers are never trusted for ownership.

## 10. Genre, credit and provenance

These concepts need decisions before a complete relational model can be finalized.

- **Genre:** use a controlled catalog rather than free-text-only labels. Determine whether a Title can have multiple Genres and whether hierarchy/aliases are needed. A many-to-many TitleGenre is a likely direction but remains proposed.
- **Credits:** define the first required roles and target objects. Person and Artist are both possible credited parties. Avoid a polymorphic target pair without referential integrity. Do not infer credits from ArtistMembership.
- **Source/Evidence:** preserve source URLs/references and access/verification metadata for researched biographical, membership and discographical facts. Decide whether evidence attaches to individual assertions or to whole records.

## 11. Persistence design is deliberately deferred

This catalog does not approve:
- exact SQL types, nullability beyond stated conceptual requirements, key strategy or index names;
- EF Core navigation properties or aggregate boundaries;
- cascade/restrict configuration;
- table-per-hierarchy or polymorphic persistence;
- migrations or seed data.

Those decisions follow owner confirmation of the open domain questions and a separate mapping review.

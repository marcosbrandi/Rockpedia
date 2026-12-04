# Canonical music catalog domain

## 1. Modeling principles

The catalog must distinguish a canonical musical work/release concept from the concrete editions that are published and collected.

The current Rockpedia model contains the right foundational distinction between `Title`, `TitleSong`, `Release` and `Track`. Preserve that distinction during redesign. Do not collapse the two track-list concepts into one table.

## 2. Core concepts

| Concept | Meaning | Key relationships |
|---|---|---|
| Artist | Public/credited musical identity: band, solo act, stage name or other musical project | Has many Titles; linked to zero or more People through explicit person–artist relationships and credits |
| Person | Individual human being involved in creating or performing music; records BirthName | Optional `ArtistId` points to that person's individual/solo Artist identity; its public name is stored in `Artist.Name`; band participation and specific credits are separate |
| Song | Canonical song/composition recording reference used by the catalog | Appears in TitleSong and Track |
| Title | Canonical named work associated with one primary Artist; e.g. an album, EP or single as a catalog title | Has a default TitleSong list and may have many Releases |
| TitleSong | A song's position in the canonical/default song list for a Title | Joins Title and Song; carries ordering and notes |
| Release | A concrete edition/publication of a Title; e.g. a particular CD, LP or digital edition | Belongs to one Title; has its own Tracks |
| Track | A song's appearance and position on a specific Release | Joins Release and Song; carries edition-specific ordering and notes |
| Rating | A user's 1–5 vote for an eligible encyclopedia item (album, single or EP) | Current source schema points to one Release; unique per (Release, User); final target (canonical Title vs concrete Release) is **Open** |
| UserCollection | A user's personal selection of an encyclopedia album | Current source schema points to one Release; no collection-entry uniqueness rule found; target (canonical Title vs concrete Release) is **Open** |

| ApplicationUser | Rockpedia-local profile and authorization identity | Maps to a stable subject issued by Credentials |

## 3. Why TitleSong and Track are different

`TitleSong` is the canonical/default sequence for a Title. It describes the expected song list independent of a specific physical or digital edition.

`Track` is the actual sequence for one Release. It allows a particular edition to have a different order, bonus tracks, omissions, regional variations or other edition-specific details.

A Release may be initialized from the Title's default list, but the resulting Track rows must be independent. Later edits to the canonical TitleSong list must not silently rewrite historical edition tracklists.

```mermaid
flowchart TB
    Artist --> Title
    Person -->|optional Person.ArtistId (individual/solo identity)| Artist
    Person -.->|band membership (separate association)| Artist
    Person -.-> Title
    Person -.-> Song
    Title --> TitleSong
    TitleSong --> Song
    Title --> Release
    Release --> Track
    Track --> Song
    Release --> Rating
    Release --> UserCollection
    ApplicationUser --> Rating
    ApplicationUser --> UserCollection
```

## 4. Domain rules to preserve or refine

### Accepted baseline

- Person stores **BirthName** (nome de nascimento).
- A person's individual/solo public or stage name is stored once, as `Artist.Name` on the Artist record referenced by optional `Person.ArtistId`; there is no duplicate `Person.ArtistName` field.
- A solo performer's Person record may point through optional `Person.ArtistId` to a separate Artist record representing that person's individual/solo identity. This is a direct foreign-key relationship, not a generic membership or credit relationship.
- In the Person create/edit UI, a **“Solo Artist?”** checkbox expresses whether the Person has that linked individual Artist identity. When checked for a Person without one, the form requires an artist/public name, creates the Artist automatically, and assigns its new Id to `Person.ArtistId` in the same transaction as the Person save. The artist name is stored only in `Artist.Name`.
- A Title has one primary credited Artist in the current model.
- Person is part of the product baseline and must be connected to documented involvement in music.
- A solo artist is still an Artist identity, linked to the Person who performs under that identity; Person and Artist are not mutually exclusive or interchangeable.
- A band is an Artist identity linked to participating People through a separate membership association (provisionally `ArtistMember`); `Person.ArtistId` does not represent band membership. A Person may have a solo Artist identity and separately participate in one or more bands.
- Keep person-to-artist associations distinct from specific recording/work credits.
- A Title can have multiple Releases.
- A Release belongs to exactly one Title.
- A Title has a canonical/default ordered song list through TitleSong.
- A Release has its own ordered tracklist through Track.
- A Title can have Releases in different formats and editions.
- Ratings and collection entries belong to the local application user, not to Credentials.
- Release-specific date fields may override/fill more precise publication data than the Title-level date.

### Person form behavior

**Baseline interaction:**

- The checkbox is checked when `Person.ArtistId` is populated and unchecked when it is null.
- When checked, show a required artist/public-name field. For a new link, use it to create the Artist.
- Creating the Person, creating the linked Artist and assigning `Person.ArtistId` must be one atomic transaction. A failure must not leave a partially created Person or Artist.
**Proposed edit safeguards:** when editing an existing linked Person, initialize the checkbox as checked and load the linked `Artist.Name`; saving a name change updates that Artist. If the checkbox is cleared, unlink the Person but do not automatically delete the Artist, because it may be referenced by titles, credits or other catalog records. Deletion should remain a separate, integrity-checked operation.
- The server-side use case must enforce these rules; the checkbox is a UI representation, not the integrity boundary.

### Product-alignment decisions (must be resolved before implementation)

- **Rating target:** the product baseline says users vote on albums, singles and EPs and those votes feed rankings. The current schema attaches each vote to a concrete `Release`. Decide whether a vote belongs to the canonical `Title` (one score shared across formats/editions) or to a concrete `Release` (edition-specific scores). The ranking must aggregate at the same identity level as the vote. Do not implement aggregate rankings until this is settled.
- **Personal catalog/collection target:** the baseline describes adding an album from the encyclopedia to a user's own catalog/collection. The current schema stores a `ReleaseId`. Decide whether the first version should select the canonical album `Title`, or a specific edition `Release`. Keep the initial behavior simple unless physical-copy inventory is explicitly approved.
- Numeric rating is 1–5. Written reviews are not part of the current product baseline, even though the legacy `Rating` entity has a `Review` field.

### Proposed refinements (require domain review before implementation)

- Replace the current year/month/day triplets with a carefully defined date/precision value or nullable date fields plus explicit precision, rather than allowing invalid combinations such as month 15.
- Define other Person metadata and the band-membership association. `BirthName` and optional `Person.ArtistId` are the baseline; the individual artist name comes from the linked `Artist.Name`. Keep this separate from band membership and work-specific credits. Detailed biographies and historical lineup timelines may be phased later.
- Model multi-artist credits explicitly if compilation, collaborations or split releases need them. Do not overload the single `ArtistId` field.
- Decide whether Song represents a composition, a recording, or a trackable song identity. If different recordings/versions matter, introduce a separate Recording concept rather than conflating them.
- Define release edition identity: format alone may not distinguish pressing, country, label, catalog number, remaster, reissue or version.
- Define uniqueness constraints based on real domain identity, not just display names.
- Define soft-delete and audit semantics consistently.

## 5. RockLib-V1 person concept

RockLib-V1 contains a small `Person` model with display name, real name, birth date/place and death place. Its display/real-name fields are useful prior art, but the target semantics are now explicitly BirthName plus an optional link to the person's individual Artist identity. This is a partial starting point for the Person concept required by the product baseline, but it lacks relationships/credits. Person must not be merged into Artist: a Person is a human being, while Artist is the public musical identity. A solo performer therefore has both a Person record and a linked solo Artist record; a band is an Artist linked to its participating People. One Person can participate in a band and also perform under a separate solo Artist identity.

## 6. Application identity and user data

The current Rockpedia `User` entity must be redesigned around the Credentials boundary.

Credentials owns authentication and the stable identity subject. Rockpedia owns its local application profile, roles/permissions, ratings and collections. Never link or merge identities solely because email strings match. The mapping should use the validated issuer and subject (or a stable subject scoped by the agreed Credentials issuer).

## 7. Existing schema is a baseline, not a final contract

The existing EF schema, migration and seed data are useful references. They are not automatically the final schema. Before generating new migrations, review:

- key and index strategy;
- required/optional values;
- cascade/restrict behavior;
- ordering uniqueness for TitleSong and Track;
- rating uniqueness at the intended product identity level (the source currently has a unique (ReleaseId, UserId) index) and score range;
- collection duplicate policy;
- audit fields and actor identity;
- concurrency behavior;
- soft-delete semantics;
- date precision;
- edition and credit modeling.

No production data migration or schema application is authorized by this document.

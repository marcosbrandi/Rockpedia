# Domain refinement proposal

Status legend: **Accepted** = explicitly agreed direction or invariant; **Proposed** = recommended model direction, pending confirmation through implementation design; **Open** = requires a deliberate product/domain decision.

This document refines the existing Rockpedia schema and the Person concept found in RockLib-V1. It is a design proposal, not a migration specification.

## 1. Parties: Artist and Person

### Accepted distinction

- **Artist** represents a credited musical act: a band, solo act, orchestra, project or other performing identity.
- **Person** represents an individual human being.
- An Artist is a public/credited musical identity: a band, solo act, stage name or other project.
- An Artist must not be collapsed into a Person. A band is not a person; a solo performer is represented by a Person linked to a distinct solo Artist identity.
- A Person may have an individual/solo Artist identity and also participate in one or more bands. The person and artist identities remain separately catalogable.
- The default code namespace for projects in this repository is `Rockpedia`.

### Baseline requirement

Every Person record has a **BirthName** — the person's name at birth.

A person's individual/solo public or stage name is stored as `Artist.Name` on the separate Artist record referenced by optional `Person.ArtistId`. There is no `Person.ArtistName` field: keeping the same name in both entities would create redundant data and possible inconsistencies. A Person without an individual/solo Artist identity leaves `ArtistId` null. A solo performer is therefore represented by a Person and a distinct linked Artist record; do not merge these concepts. Multiple individual projects or aliases are not assumed by this baseline and can be revisited if required.


Keep Artist as the catalog-facing act and include Person in the baseline domain: the product explicitly catalogs people involved in creating and performing music. At minimum, Person records need a reliable path to their individual Artist identity, band membership, or documented musical contribution. Rich biographies and complete historical lineups are not baseline requirements.

**Baseline Person form workflow:** the Person create/edit form exposes a checkbox labeled **“Solo Artist?”**. Its checked state represents whether `Person.ArtistId` is populated. When checked and no linked Artist exists yet, the form also requests the solo/public artist name. Saving creates the Artist, assigns its generated Id to `Person.ArtistId`, and persists the Person as one atomic operation. 

**Proposed edit safeguards:** when editing an existing linked Person, initialize the checkbox as checked and load the linked `Artist.Name`; a name change updates that Artist record. Clearing the checkbox should unlink the Person without automatically deleting the Artist, which may be referenced elsewhere. Artist deletion should remain a separate, integrity-checked operation.

**Accepted direct relationship:** `Person.ArtistId` is an optional foreign key to `Artist.Id`. When populated, it identifies the Artist record for that Person's individual/solo public identity. It does not identify a band membership and does not represent a credit on a specific work. A Person without an individual/solo Artist identity leaves it null. The current baseline supports at most one such directly linked identity per Person; multiple solo projects or aliases are not assumed.

**Proposed separate band-membership relationship:** use an explicit association (provisionally `ArtistMember`) with `ArtistId` and `PersonId`, rather than storing a current member list directly on Artist. It can later carry membership role/instrument/position, start/end dates with date precision, membership status (official, founder, touring, etc.), notes and source/evidence references. Do not assume every person associated with an Artist is an official member. If temporal history is adopted, a member leaving and later returning should be represented by separate membership periods.

**Open:** whether the direct optional FK should eventually support multiple individual projects or aliases; the final membership taxonomy and how much temporal history to retain; and whether touring members, session musicians and guest performers belong in membership or separate credit/participation records. Keep membership distinct from specific work/recording credits.

## 2. Credits and collaborations

The current Title.ArtistId is a useful primary-artist shortcut, but it cannot represent collaborations, split releases, compilations or guest appearances. The product baseline requires the encyclopedia to identify people involved in the music; the exact credit taxonomy and attachment points remain open.

**Proposed:** model specific work/release credits explicitly and make the credited party type clear. A credit should be able to refer to an Artist or a Person and carry a role (primary artist, featured artist, composer, lyricist, producer, performer, etc.) and an ordering/display position. Do not use a generic person–artist association as a substitute for credits on a specific work or release.

Avoid a loosely typed `EntityType + EntityId` association unless referential integrity is deliberately handled. Prefer explicit relational associations or a normalized credited-party abstraction that preserves foreign keys.

**Open decisions:**
- Does each Title have exactly one primary Artist, or can it have multiple co-primary Artists?
- Are composer/lyricist credits in the initial product scope, or only performing-artist credits?
- Should credits attach independently to Title, Release, Song and Recording? The answer may differ by credit role.
- How should compilation albums and “Various Artists” be represented? “Various Artists” should not be forced to behave like a real band/person.

## 3. Song, Recording and Track

The existing Song entity is currently a canonical name plus optional duration, referenced by both TitleSong and Track. That is insufficient if the catalog needs to distinguish compositions from specific recorded performances.

**Proposed semantic distinction:**

- **Song:** the underlying musical composition/work (the authored song), independent of a particular performance or recording.
- **Recording:** a particular recorded performance/version of a Song (studio take, live performance, acoustic version, remix, radio edit, remaster where the audio performance/master differs).
- **Track:** the placement of a Recording on a specific Release, with track number, disc/side, title override, duration override and edition-specific notes as needed.

A canonical Title tracklist should then point to Song or Recording according to the product's chosen semantics. Do not introduce Recording automatically until there is a real requirement to catalog multiple versions and distinguish them reliably.

**Open:** if the initial catalog only identifies the song by title and duration, it may be reasonable to retain Song as the playable catalog item for the first slice, while naming its semantics explicitly and leaving a migration path. Do not silently claim that current Song rows represent compositions if the source data actually describes recordings.

## 4. Title, Release and physical editions

Preserve the existing distinction:

- **Title:** the canonical catalog work, such as an album, EP or single concept.
- **Release:** a concrete publication/edition of that Title.
- **TitleSong:** the canonical/default sequence associated with Title.
- **Track:** the actual sequence on one Release.

A Release should be able to differ from the canonical sequence: bonus tracks, omissions, alternate order, regional variants, extra discs and format-specific details.

**Proposed future refinement:** if users need to identify individual pressings, split the concept further:
- Release: publication/edition identity (release date, country/market, label, catalog number, edition/version).
- ReleaseFormat or ReleaseMedium: physical/digital format and media structure (LP, CD, cassette, digital; discs/sides).
- Pressing/Manufacturing variant only if the catalog genuinely needs that granularity.

Do not make “Format” the sole unique identity of a Release. Two CDs can be different editions; a single edition can have multiple media/discs.

**Open:** how much Disc/Side/Medium structure is required in the first version. TrackNumber alone may not express LP sides or multi-disc sets.

## 5. Date precision

The existing Year/Month/Day integer triplets permit invalid combinations and do not clearly distinguish unknown dates from partially known dates.

**Proposed:** introduce a reusable date value with:
- a valid date when day precision is known;
- explicit precision (year, month, day);
- no fabricated month/day values when only the year is known.

For database storage, choose a representation that preserves precision and supports ordering/filtering without invalid states. Apply the same convention consistently to birth/death dates, membership intervals, Title dates and Release dates.

**Open:** whether approximate dates (circa, before, after, date range) are required. If so, model them explicitly rather than overloading precision.

## 6. Ratings and collections

Preserve the ownership boundary:
- Rating belongs to a local Rockpedia application user and a Release.
- Collection entries belong to a local Rockpedia application user and a Release.
- Credentials supplies the stable authenticated subject; it does not own ratings, collection entries or catalog roles.

**Proposed decisions to settle before schema design:**
- One rating per user per Release, or rating history/revisions?
- Can a user own multiple copies of the same Release?
- If multiple copies are allowed, collection entries represent individual copies, not merely a user/release join.
- Keep catalog Release format separate from the user's owned copy condition and notes.
- Define rating scale, visibility, review text and moderation rules.

## 7. Data integrity and lifecycle

Before migrations are designed, define:
- uniqueness rules for names and external identifiers without assuming names are globally unique;
- ordering uniqueness for TitleSong and Track, scoped to their parent and (if applicable) disc/side;
- delete behavior for catalog entities referenced by releases, ratings or collections;
- whether archival/inactive status is preferable to hard deletion;
- audit fields and the actor identity source;
- concurrency strategy for edits;
- provenance/source references for researched biographical and discographical facts.

Do not apply automatic cascading deletes to user-owned ratings or collection records without an explicit product rule.

## 8. Recommended implementation sequence

1. Keep current Artist/Song/Title/TitleSong/Release/Track vocabulary while documenting semantics.
2. Decide the initial catalog scope for people, lineups and detailed credits.
3. Decide whether Song/Recording distinction is needed in the first release.
4. Define Release edition identity and minimum medium/disc/side requirements.
5. Define date precision and rating/collection cardinality.
6. Only then produce the first domain entity design and EF mapping proposal.

No database schema, migration, seed data or production record is changed by this proposal.


## 9. Person–Artist lifecycle (newly recorded future requirement)

The accepted Solo Artist checkbox handles the initial create flow. The product owner explicitly identified that future UI and business-rule design must revisit the lifecycle of this relationship, particularly unlinking or replacing an Artist associated with a Person.

Keep these operations distinct:

- **Associate existing Artist:** link without creating a duplicate.
- **Unlink:** clear the Person FK; preserve the Artist and every other reference.
- **Replace:** change which Artist is directly associated with the Person; do not transfer the old Artist's Titles, memberships or credits automatically.
- **Rename:** update the name of the same Artist identity; this is not a replacement.
- **Delete:** remove an Artist only under a separately defined dependency, historical-reference and audit policy.

The unlink-without-delete behavior is a proposed safeguard. The full lifecycle and UI are future design work; no destructive behavior is approved by this note. The application layer must own these operations, not a checkbox-only client implementation.

## 10. Recommended minimum relationship model

The domain should preserve these independent relationship categories:

1. Person.ArtistId — optional direct link from a Person to their individual/solo Artist identity (current baseline supports at most one).
2. ArtistMembership (provisional name) — many-to-many Person–Artist association for band/project membership. It may later carry role/instrument, start/end dates, membership classification and evidence.
3. Credit (conceptual) — a specific contribution by a Person or Artist to a Title, Song, Recording or Release, depending on the role and chosen catalog granularity.

Do not infer membership from credits or credits from membership. A person may be a band member without a credit on every release; a guest performer may have a credit without being a member. Do not use Person.ArtistId to encode either case.

For credit persistence, favor explicit relational integrity. A loosely typed (EntityType, EntityId) pair is not an acceptable default because the database cannot enforce a normal FK to multiple unrelated tables. A shared credited-party abstraction is possible only if its identity and constraints are deliberately designed.

## 11. Provisional target model map

```text
Person
  ├── optional ArtistId ───────────────> Artist (individual/solo identity)
  ├── ArtistMembership ───────────────> Artist (band/project membership)
  └── Credit ──────────────────────────> musical catalog object

Artist
  ├── Title / credited artist relation
  ├── ArtistMembership <─────────────── Person
  └── Credit ──────────────────────────> musical catalog object

Title
  ├── TitleSong ──> Song
  └── Release
        └── Track ──> Song (or Recording if introduced)

ApplicationUser
  ├── Rating ──> eligible catalog item
  └── CollectionEntry ──> album catalog item
```

This is a conceptual map. It does not settle the credit attachment points, co-primary artists, Song/Recording semantics, or Rating/Collection target.

## 12. Additional open decisions

| ID | Decision | Current recommendation | Status |
|---|---|---|---|
| DM-01 | Solo Artist lifecycle | Keep create checkbox simple; design associate/unlink/replace/rename/delete as distinct use cases | Future design requirement |
| DM-02 | Band membership | Separate Person–Artist association; start with minimal membership data | Proposed |
| DM-03 | Specific credits | Separate contribution model with explicit FK integrity | Proposed |
| DM-04 | Multi-artist Titles | Support a path to multiple credited Artists; decide primary/co-primary semantics before schema | Open |
| DM-05 | Song versus Recording | Retain Song for first slice only if its meaning is documented; add Recording only when version identity is required | Open |
| DM-06 | Genre | Define taxonomy and cardinality after catalog scope; do not assume one genre per Title | Open |
| DM-07 | Provenance | Preserve source/evidence for researched facts, at least for Person and historical relationships | Proposed |
| DM-08 | Rating target | Prefer canonical Title for product-level ranking, pending owner decision | Open |
| DM-09 | Collection target | Prefer canonical album Title for a simple personal album list, pending owner decision | Open |

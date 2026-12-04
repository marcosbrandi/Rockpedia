# Domain refinement proposal

Status legend: **Accepted** = explicitly agreed direction or invariant; **Proposed** = recommended model direction, pending confirmation through implementation design; **Open** = requires a deliberate product/domain decision.

This document refines the existing Rockpedia schema and the Person concept found in RockLib-V1. It is a design proposal, not a migration specification.

## 1. Parties: Artist and Person

### Accepted distinction

- **Artist** represents a credited musical act: a band, solo act, orchestra, project or other performing identity.
- **Person** represents an individual human being.
- An Artist is a public/credited musical identity: a band, solo act, stage name or other project.
- An Artist must not be collapsed into a Person. A band is not a person; a solo performer is represented by a Person linked to a distinct solo Artist identity.
- A Person may be associated with a band and also have a solo Artist identity. The person and the artist identity must remain separately catalogable.
- The default code namespace for projects in this repository is `Rockpedia`.

### Baseline requirement

Every Person record has two distinct name fields:

- **BirthName** — the person's name at birth.
- **ArtistName** — the person's individual artist/stage name; optional when no distinct artist name applies.

These fields describe the person, not the musical act. `Artist.Name` remains the name of the catalog-facing act (band, solo project or other musical identity). A solo performer is represented by a Person linked to a distinct solo Artist record; do not merge or duplicate these concepts. The possibility of multiple historical/alternate artist names is not assumed by this baseline and can be revisited if required.


Keep Artist as the catalog-facing act and include Person in the baseline domain: the product explicitly catalogs people involved in creating and performing music. At minimum, Person records need a reliable association with an Artist or a documented musical contribution. The precise credit vocabulary and relationship structure remain open; rich biographies and complete historical lineups are not baseline requirements.

Use an explicit person–artist association rather than storing a current member list directly on Artist. The same association concept must be able to represent a solo artist identity linked to its principal Person and a band linked to its People. Temporal history and detailed membership subtypes are refinements:

- ArtistId
- PersonId
- Relationship kind (solo identity, member, founder, etc.) and/or role/instrument/position (potentially multiple over time)
- StartDate and EndDate with date precision
- Membership kind/status where meaningful (member, founder, touring member, etc.)
- Notes and source/evidence references if the catalog will support researched history

If temporal membership history is adopted, a member leaving and later returning should be representable as separate membership periods. Do not assume every person associated with an Artist is an official member.

**Open:** whether ArtistName should support multiple aliases/stage names over time, beyond the single baseline field; the final relationship taxonomy and whether it is modeled as one typed person–artist association or separate association tables; whether touring members, session musicians and guest performers belong in the same association or in separate credit/participation records; and how much temporal history to retain. Keep artist association/membership distinct from specific recording credits.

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

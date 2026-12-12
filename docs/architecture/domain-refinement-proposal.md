# Domain refinement proposal

Status legend: **Accepted** = explicitly agreed direction or invariant; **Proposed** = recommended model direction, pending owner approval; **Open** = requires a deliberate product/domain decision.

This document refines the existing Rockpedia schema and the Person concept found in RockLib-V1. It is a design proposal, not a migration specification.

## 1. Parties: Artist and Person

### Accepted distinction

- **Artist** represents a credited musical act: a band, solo act, orchestra, project or other performing identity.
- **Person** represents an individual human being.
- An Artist is a public/credited musical identity: a band, solo act, stage name or other project.
- An Artist must not be collapsed into a Person. A band is not a person; a solo performer is represented by a Person linked to a distinct solo Artist identity.
- A Person may have an individual/solo Artist identity and also participate in one or more bands. The person and artist identities remain separately catalogable.
- The default code namespace for projects in this repository is Rockpedia.

### Person naming and solo identity

Every Person has BirthName, the person's name at birth. The person's individual/solo public or stage name is stored as Artist.Name on the separate Artist record referenced by optional Person.ArtistId. There is no Person.ArtistName field. A Person without an individual/solo Artist identity leaves ArtistId null. The current baseline supports at most one directly linked individual identity per Person; multiple solo projects or aliases are not assumed.

The Person create/edit form exposes a checkbox labeled “Solo Artist?”. When checked and no linked Artist exists, the form requests the solo/public artist name. Saving creates the Artist, assigns its generated Id to Person.ArtistId, and persists the Person as one atomic operation.

Proposed edit safeguards: when editing a linked Person, load Artist.Name; a name change updates that Artist. Clearing the checkbox unlinks without automatically deleting the Artist. Artist deletion remains a separate, integrity-checked operation. The owner has explicitly identified that associate/unlink/replace/rename/delete lifecycle must be revisited in future UI design.

### Person–Artist relationships

Person.ArtistId is an optional FK for an individual/solo identity. It does not identify a band membership or a work-specific credit.

Proposed band membership: use an explicit association, provisionally ArtistMembership, with ArtistId and PersonId. It may later carry role/instrument, temporal periods, membership classification and source evidence. Do not infer membership from credits or credits from membership.

Open: final membership taxonomy, historical precision, touring/session/guest participation and support for multiple solo identities.

## 2. Credits and collaborations

The current Title.ArtistId shortcut cannot represent collaborations, split releases, compilations or guest appearances. The product baseline requires people involved in creating and performing music, but exact credit taxonomy and attachment points remain open.

Proposed: model specific work/release credits explicitly. A credit should identify a Person or Artist, a role (primary artist, featured artist, composer, lyricist, producer, performer, etc.) and display order. Prefer explicit relational integrity; do not default to a loosely typed EntityType + EntityId pair.

Open:
- One primary Artist per Title or multiple co-primary Artists?
- Are composer/lyricist credits in initial scope, or only performing credits?
- Do credits attach to Title, Release, Song and/or Recording?
- How should compilations and “Various Artists” be represented without pretending they are a real band/person?

## 3. Song, Recording and Track

Proposed semantic distinction:
- **Song:** underlying musical composition/work.
- **Recording:** a particular recorded performance/version of a Song.
- **Track:** placement of a Recording on a specific Release, including sequence and edition-specific metadata.

Do not introduce Recording automatically until the catalog needs to distinguish multiple versions. If the first catalog only identifies a song by title and duration, retain Song with explicit semantics and a migration path.

## 4. Title, Release and physical editions

Preserve:
- **Title:** canonical catalog work, such as an album, EP or single.
- **Release:** concrete publication/edition of that Title.
- **TitleSong:** canonical/default sequence associated with Title.
- **Track:** actual sequence on one Release.

A Release may differ from the canonical sequence through bonus tracks, omissions, alternate order, regional variants or extra discs.

Proposed future refinement: distinguish Release identity (date, country/market, label, catalog number, edition/version) from its media structure (LP, CD, cassette, digital, discs/sides). Do not make Format the sole unique identity of a Release.

Open: minimum Disc/Side/Medium structure for the first version.

## 5. Date precision

Proposed: represent date precision explicitly (year, month, day), without fabricated month/day values when only the year is known. Apply consistently to birth/death dates, membership intervals, Title dates and Release dates. **Superseded in part by owner decision 2026-12-11 (Q6, recorded in the decision register):** precision is now a string column (`before`, `after`, `circa`, etc.) alongside a string `YYYY-MM-DD` date with optional month/day; the year/month/day triplet shape no longer applies.

**Decided (2026-12-11, Q6):** approximate dates use the string `precision` column (`before`, `after`, `circa`, etc.); ranges are period start/end dates in the same format. The full enumerated set of allowed `precision` values remains open.

## 6. Ratings and collections

The product baseline establishes ratings for Albums, Singles and EPs and a personal collection of Albums. The existing source schema attaches Rating and UserCollection to Release, but this is not automatically the correct target model.

See [Ratings and Personal Collection — Domain Decision Proposal](ratings-and-collection-proposal.md) for the Title-versus-Release alternatives, proposed cardinalities, privacy and lifecycle rules. The current recommendation is canonical Title for both rating and collection membership, but this remains Proposed pending owner approval.

Credentials supplies the stable authenticated subject; it does not own ratings, collection entries or catalog roles.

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

1. Decide initial catalog scope for people, lineups and detailed credits.
2. Decide whether Song/Recording distinction is needed in the first release.
3. Define Release edition identity and minimum medium/disc/side requirements.
4. Define date precision.
5. Approve rating and collection identity/cardinality.
6. Only then produce the first domain entity design and EF mapping proposal.

No database schema, migration, seed data or production record is changed by this proposal.

## 9. Minimum relationship model (conceptual)

1. Person.ArtistId — optional direct link from a Person to their individual/solo Artist identity.
2. ArtistMembership — many-to-many Person–Artist association for band/project membership.
3. Credit — specific contribution by a Person or Artist to a Title, Song, Recording or Release, depending on role and chosen granularity.

A person may be a band member without a credit on every release; a guest performer may have a credit without being a member. Keep these relationships independent.

## 10. Additional open decisions

| ID | Decision | Current recommendation | Status |
|---|---|---|---|
| DM-01 | Solo Artist lifecycle | Keep create checkbox simple; design associate/unlink/replace/rename/delete as distinct use cases | Future design requirement |
| DM-02 | Band membership | Separate Person–Artist association; start with minimal membership data | Proposed |
| DM-03 | Specific credits | Separate contribution model with explicit FK integrity | Proposed |
| DM-04 | Multi-artist Titles | Support a path to multiple credited Artists; decide primary/co-primary semantics before schema | Open |
| DM-05 | Song versus Recording | Retain Song for first slice only if its meaning is documented; add Recording only when version identity is required | Open |
| DM-06 | Genre | Define taxonomy and cardinality after catalog scope; do not assume one genre per Title | Open |
| DM-07 | Provenance | Preserve source/evidence for researched facts, at least for Person and historical relationships | Proposed |
| DM-08 | Rating target | Prefer canonical Title for product-level ranking | Proposed |
| DM-09 | Collection target | Prefer canonical Album Title for a simple personal album list | Proposed |

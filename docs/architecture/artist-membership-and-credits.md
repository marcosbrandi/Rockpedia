# Artist Membership and Musical Credits — Domain Design

**Status:** proposed domain design; no persistence schema approved.  
**Date:** 2026-12-04

This document closes the conceptual boundary between a Person's solo identity, membership in a band/project, and a specific contribution to a musical work or release. It expands the existing [domain refinement proposal](domain-refinement-proposal.md) without approving EF Core entities or migrations.

## 1. Three different relationships

The model must not treat every Person–Artist association as the same thing.

| Relationship | Question answered | Example | Domain meaning |
|---|---|---|---|
| Person.ArtistId | Under which individual public/solo identity does this person perform? | A musician's solo stage identity | Direct optional identity link |
| ArtistMembership | Was this person a member of this band/project? | A guitarist is a member of a band | Membership/lineup relationship |
| Credit | What did this person or artist contribute to this particular work/release? | Guitar performed on a particular track; produced an album | Work-specific contribution |

These relationships are independent. A person can have a solo Artist identity, be a member of multiple bands and receive credits on works without being a member of the credited Artist. A guest/session performer can have a credit without being a member. A band member does not automatically receive a credit on every album or track.

## 2. ArtistMembership

### Purpose

ArtistMembership records a Person's membership in an Artist that represents a band or musical project. It is not a shortcut for the Person's solo identity and is not a work credit.

### Recommended first-release shape

Conceptually:

- ArtistId — required FK to Artist.
- PersonId — required FK to Person.
- Membership classification — initially limited to the agreed meaning of member; do not silently classify every guest/session/touring contribution as membership.
- Start and end date — optional, with explicit date precision if historical dates are captured.
- Source/evidence reference — recommended for researched historical claims.

Instrument/role information should be represented as one or more membership roles only if the catalog needs to distinguish roles across a membership period. Do not assume a single text field is enough for people who play multiple instruments or change roles.

### Historical periods

If the catalog records lineup history, a return to a band must be a new membership period. Do not overwrite an earlier end date or merge two separate periods into one continuous membership.

If the first release does not have reliable date evidence, unknown dates should remain unknown. Do not invent exact days from a year-only source.

### Classification boundary

The following should not automatically create ArtistMembership rows:

- guest appearance;
- session musician credit;
- touring-only participation;
- audition or rehearsal;
- producer, composer or lyricist contribution.

Those are credits or other participation facts. If Rockpedia later needs to document touring lineups, the product should define that as a distinct membership classification with clear meaning and sources.

### Constraints to consider

- Both FKs must reference existing records.
- Prevent duplicate overlapping membership periods for the same Person/Artist when period tracking is enabled.
- Permit multiple distinct periods for a Person/Artist pair when the person leaves and later returns.
- Do not cascade-delete historical memberships when a Person or Artist is removed; define archive/restrict behavior.
- Preserve source provenance for disputed or date-sensitive lineup assertions.

## 3. Musical credits

### Purpose

A Credit identifies a specific contribution by a Person or Artist to a defined catalog object. It must identify both the credited party and the target object, plus the role of the contribution.

Possible roles include:

- primary artist / performing artist;
- featured artist;
- performer or instrumental role;
- composer;
- lyricist;
- producer;
- arranger;
- conductor;
- engineer or other production role.

This list is illustrative, not an approved first-release taxonomy. Roles may differ by target level and should not be hard-coded as an exhaustive enum before source data and product scope are reviewed.

### Credited party

A credit may refer to either:

- a Person, for an individual contributor; or
- an Artist, for a band, solo act or other credited musical identity.

Exactly one credited party must be present. A credit must not require both PersonId and ArtistId, nor allow neither.

### Target level

A credit must attach to the catalog object at the level where the fact is true:

| Target | Suitable facts | Important limitation |
|---|---|---|
| Title | Main artist, featured artist, album-level producer or general album credit | Cannot describe differences between tracks |
| Release | Edition-specific producer, remixer, mastering or personnel credit | Different editions may have different credits |
| Song | Composition-level composer/lyricist | Does not identify who performed a particular recording |
| Track | Track-specific performer/guest credit for the specific edition | Track currently points to Song, not a distinct Recording |

Do not assign a performer credit to a canonical Song if the actual fact is about one particular performance or recording. This becomes especially important for live versions, alternate takes, remixes and re-recordings.

## 4. Persistence alternatives

### Alternative A — separate typed association entities

Examples:

- TitleArtistCredit / TitlePersonCredit
- ReleaseArtistCredit / ReleasePersonCredit
- SongPersonCredit
- TrackPersonCredit

Advantages:
- Every relationship has ordinary, enforceable foreign keys.
- The target type is explicit.
- Different target levels can carry only the attributes they need.

Disadvantages:
- More tables and repeated association structure.
- Requires deliberate shared conventions for role, order, notes and provenance.

### Alternative B — one Credit table with explicit nullable FKs

A single Credit record could contain nullable PersonId and ArtistId plus nullable TitleId, ReleaseId, SongId and TrackId.

Advantages:
- One conceptual credit vocabulary and one common role model.
- Easier to query all credits for a Person or Artist.

Disadvantages:
- Requires database CHECK constraints enforcing exactly one credited party and exactly one target.
- Role/target combinations need additional validation.
- Many nullable FKs and more complex EF Core mapping.
- A generic EntityType + EntityId pair would be worse: it would remove ordinary FK integrity and is not recommended.

### Recommendation

Prefer explicit typed association entities for the first schema unless the first-release query requirements demonstrate a compelling need for one shared Credit table with enforceable CHECK constraints. Do not use an untyped polymorphic (EntityType, EntityId) pair.

The domain can still expose a common conceptual Credit abstraction in application queries without forcing a single physical table.

## 5. Recommended first-release scope

The owner-defined product requires people involved in music to be cataloged, but it does not yet specify every credit role or target level.

Recommended minimum:

1. Include Person and Artist as separate identities.
2. Keep optional Person.ArtistId for one individual/solo identity.
3. Include a minimal ArtistMembership association for documented band membership.
4. Support the primary credited Artist for a Title, preserving the current simple one-primary-Artist rule unless collaborations are approved.
5. Include only a small, explicitly chosen set of Person credits required by the initial catalog data.
6. Defer comprehensive track-by-track performer credits until Song versus Recording semantics and target granularity are resolved.
7. Store source/evidence references for historical membership and biographical/credit claims where feasible.

This avoids pretending that a simple membership list is a complete personnel database while also avoiding a premature, universal credit engine.

## 6. Decisions still open

| ID | Decision | Recommended direction | Status |
|---|---|---|---|
| MC-01 | Is ArtistMembership initially limited to official band/project members? | Yes; do not infer guest/session/touring status | Proposed |
| MC-02 | Are membership dates needed in the first release? | Optional year/month/day precision; unknown remains null | Open |
| MC-03 | Are multiple instruments/roles per membership required? | Support multiple roles only if initial catalog data needs them | Open |
| MC-04 | Which Person credit roles are first-release requirements? | Start with only evidenced, high-value roles | Open |
| MC-05 | Which target levels need credits? | Title-level first; Release/Song/Track after semantics are confirmed | Open |
| MC-06 | Is a distinct Recording entity required for track-specific performer credits? | Defer unless first-release data requires version-specific credits | Open |
| MC-07 | Can a Title have multiple primary/co-primary Artists? | Keep one primary Artist in first release; explicit collaboration model later | Proposed |
| MC-08 | How is provenance attached? | Preserve evidence for historical membership and credits | Proposed |

## 7. Consequences for implementation planning

Before creating EF Core mappings:

- Confirm the first membership classification and whether date history is in scope.
- Confirm the minimum Person credit roles and target levels.
- Resolve whether a Track credit describes a Song composition or a particular Recording.
- Ensure that ArtistMembership and Credit cannot be substituted for one another.
- Define restrict/archive behavior for historical membership and credit references.
- Define source/evidence ownership and update/audit behavior.

No schema, migration, seed data or application code is changed by this proposal.

## 8. Owner-confirmed V1 credit and Line-up semantics (2026-12-06)

**Status: Accepted by the product owner for the first-version domain boundary.**

Two independent credit levels are required:

1. **TitleCredit** — general participation by a Person/Role across a Title (for example, production or other album-level contribution).
2. **SongCredit** — specific participation by a Person/Role on a canonical Song in the studio catalog (for example, vocals, guitar, bass, drums or keyboards for that song).

A Person may have a TitleCredit, SongCredits, both or neither. TitleCredit is not automatically copied to every Song, and SongCredit does not automatically create a TitleCredit. A Person may have different Roles on different Songs. The complete Role vocabulary and required metadata remain to be defined.

For V1, SongCredit attaches directly to Song; no Recording entity is introduced. It records the person's contribution to the studio-catalog song and does not attempt to distinguish multiple recorded performances of the same Song. Live recordings and other alternate-performance distinctions are deferred.

A **Line-up** is an Artist formation with two purposes: historical lookup of the Artist's formations, and an initial template when creating a Title and its Songs. The template may suggest People and Roles. These suggestions are editable: remove people who did not participate, change Roles, or add guests/session contributors as appropriate. Line-up membership is not proof of participation in a Title or Song and never creates credits automatically.

The relational implementation may use distinct TitleCredit and SongCredit associations even if both reuse a shared Role catalog. This section settles the conceptual boundaries, not final table names, Role taxonomy or EF mappings.

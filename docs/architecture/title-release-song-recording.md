# Title, Release, Song and Recording — Domain Semantics

**Status:** historical exploration; the current owner-approved model is recorded in the closing sections and in the owner decision register. Schema/design details were decided as Q1–Q11, P1-A to P1-D, P2-13 to P2-18 and step 3 (2026-12-11/2026-12-12); the implementation gate is not released.  
**Date:** 2026-12-04

> **Historical-model warning:** Earlier sections preserve superseded alternatives. The current owner-approved recording-aware model is documented in the closing sections of this document and in [domain-model.md](domain-model.md) and [domain-closure-proposal.md](domain-closure-proposal.md). Do not treat the old TitleFormat-owned Release/Tracklist model as current.

This document clarifies the catalog identity boundaries among a catalog title, its published editions, a musical composition and a particular recorded performance. It is a historical conceptual document, not an EF Core schema or migration specification; current decisions live in the owner decision register.

## 1. Four concepts, four questions

| Concept | Answers | Example |
|---|---|---|
| Title | What catalog work/product is being cataloged? | A studio album, EP or single as a named catalog item |
| Release | Which publication or edition of that Title is this? | Original LP, CD reissue, remastered digital edition, regional edition |
| Song | Which underlying musical composition is this? | A song written by its composers, regardless of performance |
| Recording | Which particular recorded performance/version of that Song is this? | Studio master, live performance, acoustic take, radio edit, remix |

A Song is not the same thing as every recording of that Song.

## 2. Title and Release

### Title — canonical catalog identity

Title represents the canonical catalog item that Rockpedia users browse, rate and (for albums) add to their personal saved collection.

Candidate attributes:
- Name and catalog type: Album, EP, Single, Compilation or another explicitly supported type.
- Primary Artist reference, subject to the collaboration policy.
- Original publication date or date/precision value.
- Catalog metadata and provenance.

Rules:
- A Title is not a physical copy or a specific format.
- Title type determines eligibility for rating; the owner baseline includes albums, singles and EPs.
- A Title can have multiple Releases.
- Different formats or reissues do not automatically create different Titles.
- A compilation may have a distinct catalog identity even when it contains previously released Songs; compilation artist/credit rules need explicit handling.
- Title is the recommended identity for public ranking and personal saved collection because the product baseline describes rating/collecting the catalog item, not a specific pressing. This is owner-approved: rating and collection target the canonical Title.

### Release — concrete publication/edition

Release represents a particular published manifestation of one Title.

Candidate attributes:
- TitleId.
- Format/media.
- Edition/subtitle or edition designation.
- Label/catalog number.
- Country/market where relevant.
- Release date with precision.
- Edition-specific artwork and notes.
- Track sequence through Track.

Rules:
- Every Release belongs to exactly one Title.
- A Title can have zero or more Releases while research is incomplete; do not invent an edition to satisfy a required relationship.
- Format alone does not uniquely identify a Release. Two CDs can be distinct editions; a reissue can have the same format as the original.
- A Release is not necessarily a physical copy owned by a user.
- A Release's Track sequence is independent from the Title's canonical/default song list.
- A Release can have credits where personnel or production facts are edition-specific.

### Release identity and duplicate control

Do not assume TitleId + Format is unique. Candidate duplicate-detection attributes include label, catalog number, country, release date, edition designation and tracklist, but none is universally present or individually reliable.

For the first release:
- Keep a stable internal Release identity.
- Permit incomplete metadata for historical editions.
- Use candidate fields and administrator review for duplicate detection rather than an over-restrictive unique key.
- Treat catalog number as a scoped identifier (typically label + catalog number, potentially market-specific), not a global key.

## 3. Song — composition identity

Song represents the canonical musical composition, independent of who performed a particular recording.

Candidate attributes:
- Canonical title/name.
- Alternate titles/aliases as a later refinement.
- Composition metadata only where supported by reliable sources.
- Optional duration should not be treated as an invariant of the composition.

Rules:
- The same Song may have multiple Recordings.
- Song may appear in multiple Titles and Releases.
- Composer and lyricist credits are naturally associated with Song.
- A Song may have multiple versions, arrangements, translations or performances without becoming a different Song, unless a meaningful derivative-work rule is later defined.
- Do not attach edition-specific performance personnel to the canonical Song.

This interpretation is more precise than treating Song as a recording. It also aligns with the current data model's ability to reuse a Song across multiple tracklists.

## 4. Recording — a specific recorded performance/version

Recording represents a particular captured performance or audio version of a Song.

Examples:
- Original studio master.
- Live performance from a particular concert.
- Acoustic re-recording.
- Radio edit.
- Alternate take.
- Remix (with exact remix/version semantics to be refined).

Candidate attributes:
- SongId.
- Recording title/display label when different from Song.Name.
- Recording/version classification.
- Recorded date or date precision, if known.
- Location/session/source details, if known.
- Recording-specific provenance.

Rules:
- A Recording belongs to one canonical Song in the initial model.
- A Song can have many Recordings.
- A Track should point to a Recording when the catalog must distinguish which performance/version appears on a particular Release.
- Performer, engineer and recording-producer credits can be associated with the Recording; mastering/edition-specific production may belong to Release.
- A Recording may appear on multiple Releases (e.g. the same master on a CD and a digital edition).
- Different mixes or materially distinct performances should not be collapsed merely because the Song is the same.

### Do we need Recording in the first release?

**Recommendation: include Recording if the initial catalog intends to document version-specific tracklists or track-level performer credits. Otherwise defer it deliberately.**

If Recording is deferred:
- Track continues to reference Song, as in the current source model.
- Track-level credits must be limited or carefully qualified because the system cannot reliably distinguish different performances of the same Song.
- The domain must not claim to distinguish live/studio/remix versions as separate recorded objects.
- Introducing Recording later will require a data migration/backfill strategy and may be difficult if old Track rows have already mixed multiple versions.

Given the encyclopedia's people-and-credits requirement, adding Recording before detailed track-level performer credits is likely the cleaner long-term design. It is not automatically mandatory for a first release limited to Title-level credits and canonical tracklists.

## 5. Canonical and edition-specific tracklists

The existing distinction should be preserved:
- TitleSong: canonical/default ordered Song list for a Title.
- Track: actual ordered placement on a particular Release.

If Recording is included:
- TitleSong may reference Song for the canonical list, or Recording if the Title's canonical sequence is intentionally version-specific.
- Track references Recording, which references Song.
- This allows two editions of the same Title to contain different versions of one Song.

If Recording is deferred:
- TitleSong and Track both reference Song, with Track carrying edition-specific order, disc/side, duration and display overrides.
- This is simpler, but cannot precisely distinguish multiple recordings of the same Song.

Changing TitleSong must never silently rewrite existing Release Track rows.

## 6. Credits and target granularity

| Fact | Recommended target |
|---|---|
| Main credited band/solo act for a Title | Title-level Artist credit |
| Featured artist on one Title | Title-level Artist credit |
| Composer / lyricist | Song |
| Performer on a specific recorded performance | Recording |
| Recording producer / engineer | Recording |
| Mastering engineer for a particular edition | Release |
| Album-level producer | Title, unless the fact differs by edition |
| Track placement/order | Track (not a credit) |

The role list and exact association tables remain a separate first-release scope decision. ArtistMembership must not be used as a substitute for a credit.

## 7. Implications for ratings and personal collection

### Ratings

The product baseline says registered users rate albums, singles and EPs from 1 to 5, contributing to a public ranking.

Recommendation:
- Rating targets canonical Title.
- One current rating per user per eligible Title.
- A user changing their vote updates that current rating.
- Public ranking groups by Title, not Release.
- Release editions do not split votes or multiply an album's ranking.

This is a product recommendation, not yet owner-approved.

### Personal collection

The product baseline says users can select an album for their personal catalog/collection.

Recommendation:
- CollectionEntry targets canonical Album Title.
- One membership per user per Title.
- Add/remove is saved-list membership, not physical-copy inventory.
- Release/format/condition/multiple-copy tracking is deferred.

This is a product recommendation, not yet owner-approved.

## 8. First-release alternatives

| Alternative | Model | Benefits | Trade-off |
|---|---|---|---|
| A — minimal | Title, Release, Song, TitleSong, Track→Song | Smallest schema; preserves current source model | Cannot identify specific performances/versions on tracks |
| B — recording-aware | Title, Release, Song, Recording, TitleSong, Track→Recording | Precise version identity; supports track-level personnel and reissues with alternate versions | More cataloging work and data-entry complexity |
| C — defer Track-level precision | Keep A, support Title/Release/Song credits only | Useful first slice without premature Recording | Track performer credits and version-specific tracklists deferred |

**Recommendation:** Alternative C as a safe first vertical slice if initial catalog scope is small and Title/Release/Song credits suffice. Choose B before loading substantial track-level personnel or alternate-version data. Avoid implementing A and then entering detailed version-specific data that cannot be migrated reliably.

## 9. Decisions formerly requiring owner confirmation — all decided (historical table; statuses updated 2026-12-12)

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| TR-01 | Song means composition or recording? | Composition | **Decided:** Song is the canonical composition; Recording is a specific performance (2026-12-08) |
| TR-02 | Is Recording needed in first release? | Defer only if no version-specific tracklists or track-level personnel are in initial scope | **Superseded (2026-12-08):** Recording/RecordingVersion are approved; every Recording has exactly one default RecordingVersion. Whether V1 remains studio-only was decided by the owner 2026-12-11 (agent data loading basically studio-only; the app must support any recording type) — see decided scope question (a) in the [domain-closure-proposal.md](domain-closure-proposal.md) register. |
| TR-03 | Should Track reference Song or Recording? | Recording if entity exists; otherwise Song | **Decided:** Track references a RecordingVersion (2026-12-08) |
| TR-04 | Rating target Title or Release? | Title | **Decided:** canonical Title |
| TR-05 | Collection target Title or Release? | Album Title | **Decided:** canonical Title; eligibility per step 3 (3.2) |
| TR-06 | One or multiple primary Artists per Title? | One primary initially; additional credited artists through explicit credits | **Decided:** exactly one Artist per Title (2026-12-11); collaboration Artist identity, featured via TrackArtist/RecordingArtist |
| TR-07 | Are compilation and multi-artist Titles first-release requirements? | Defer or explicitly define before seed data | **Decided (step 3, 3.2):** compilation is a seeded TitleType, collection-eligible only for curated Titles meeting inclusion policy and the one-Artist rule; multi-artist work uses a collaboration Artist identity |
| TR-08 | Release duplicate identity | No unique Title+Format constraint; use scoped evidence/review | **Decided (P1-A):** no universal natural key; duplicate detection is Admin review using available evidence |

## 10. Implementation gates (historical list — items decided; gate not released)

The domain items below were decided as Q1–Q11, P1-A to P1-D, P2-13 to P2-18 and step 3 (2026-12-11/2026-12-12). The implementation gate nevertheless remains not released (Auth-Gateway, local scaffold validation, exact-SHA CI and PR #4 review/ready decision remain; see the register). Historical list, before EF Core mappings or migrations:
1. Confirm Title and Release meaning and whether incomplete release metadata is permitted.
2. Confirm Song as composition and decide whether Recording enters first-release scope.
3. Decide Track FK target accordingly.
4. Confirm rating and collection target identity.
5. Define first-release collaboration and compilation handling.
6. Align credit target levels with the selected Song/Recording model.
7. Define date precision and duplicate-detection policy for Release.
8. Define deletion/archive behavior for Titles, Releases, Songs, Recordings, Tracks and historical credits.

No schema, migration, seed data, application code or production data is changed by this document.

## 11. Owner-confirmed first-version scope — studio catalog (2026-12-06)

**Superseded (owner decision 2026-12-08).** The studio-only V1 scope, the "no independent Recording entity" rule, the `TitleFormat`/`TitleFormatSong` model and the Release-of-one-TitleFormat rule in this section are historical only. The current approved model is Song → Recording → RecordingVersion, Title → TitleSong → Song, Release (multi-Title) → ReleaseMedium → Track. Retained as history; do not use as the current target. Whether V1 remains studio-only was decided by the owner 2026-12-11 (agent data loading basically studio-only; the app must support any recording type) — see decided scope question (a) in the [domain-closure-proposal.md](domain-closure-proposal.md) register.

**Status: Accepted by the product owner (2026-12-06; superseded 2026-12-08 as noted above).** This decision superseded the alternative recommendations above for the first version at the time.

Rockpedia V1 is limited to an encyclopedia of Artists and their works recorded in studio. Studio Albums, Singles, EPs and other supported studio TitleTypes are included. Live recordings/releases are deferred to a possible future version.

The V1 model is the minimal Song-based alternative:
- No independent `Recording` entity.
- `Song` is the canonical song identity.
- `TitleFormat` associates a Title with an available Format. 
- `TitleFormatSong` declares which canonical Songs belong to that TitleFormat; a Song need not belong to every Format of the same Title.
- `Release` is a concrete edition of one TitleFormat. 
- `Track` records the actual occurrence of a TitleFormatSong on a specific Release and stores that edition's position and track-specific metadata.
- `TitleCredit` captures general Person/Role participation in a Title.
- `SongCredit` captures Person/Role participation specific to a Song. In V1 this is directly attached to Song and represents the studio-catalog contribution; it does not distinguish multiple recordings of the same Song.

Do not model live versions, alternate takes, remixes or materially distinct re-recordings as separate recorded objects in V1. If such catalog scope is approved later, revisit Recording and the migration/backfill implications before entering version-specific data.

### Updated decision register

| ID | Decision | Owner-confirmed V1 outcome | Status |
|---|---|---|---|
| TR-01 | Song semantics | Canonical Song identity for the studio catalog | Accepted |
| TR-02 | Recording in V1 | No independent Recording entity; defer to future extension | **Superseded (2026-12-08):** Recording/RecordingVersion are approved. |
| TR-03 | Track relationship | Track references Song through the Release | **Superseded (2026-12-08):** Track references a RecordingVersion via ReleaseMedium |
| TR-04 | Rating target | Title vs Release remains unresolved | **Decided:** canonical Title |
| TR-05 | Collection target | Canonical Title; Album, Single and EP minimum | Accepted |
| TR-06 | Primary Artist cardinality | One primary Artist initially; collaboration policy remains to be finalized | **Decided:** exactly one Artist per Title (2026-12-11); collaboration Artist identity (step 3, 3.1) |
| TR-07 | Compilation/multi-Artist Title support | Requires explicit policy | **Decided (step 3, 3.2):** compilation seeded and curated-only; multi-artist via collaboration Artist identity |
| TR-08 | Release duplicate identity | No unique Title+Format assumption; use scoped evidence/review | **Decided (P1-A):** no universal natural key; Admin-review duplicate detection |


## 12. Format-specific Song membership — owner clarification (2026-12-06)

> **Superseded (owner decision 2026-12-08).** The `TitleFormat`/`TitleFormatSong` model and the "no default sequence" direction in this section are historical only; they are replaced by `TitleSong` + `ReleaseFormat`/`ReleaseMedium` + `ReleaseMedium → Track`. The `(Title, Song)` question was decided by the owner 2026-12-11/2026-12-12 (TitleSong unique on `(TitleId, SongId)`; no `(Title, Song)` uniqueness at ReleaseMedium level — Q4) — see decided scope question (b) in the [domain-closure-proposal.md](domain-closure-proposal.md) register; TitleSong carries the required default/initial position (owner decision 2026-12-11) — see decided scope question (c).

The owner clarified an additional V1 catalog rule: **a Song may belong to only one Format of a given Title**. A canonical Song can still appear in multiple Titles (for example, both an Album and a Single), but within one Title its membership is format-specific.

The previous Title-wide `TitleSong` association is therefore insufficient. The recommended replacement is:

- `TitleFormat`: associates Title and Format.
- `TitleFormatSong`: associates Song with one specific TitleFormat.
- `Release`: belongs to one TitleFormat and represents a concrete edition/publication.
- `Track`: records the actual occurrence and position of a TitleFormatSong on a concrete Release.

This retains the accepted studio-only V1 boundary and does not reintroduce Recording. The relational model must enforce both that a Song belongs to only one Format per Title (unique Title + Song) and that a Track's Release and TitleFormatSong belong to the same TitleFormat.

The detailed conceptual model, including default ordering and edition-exclusive bonus-track questions, is in [Title, Format, Song and Release tracklist model](title-format-song-model.md).

The format-specific membership rule and its Title + Song uniqueness are owner-defined. The recommended V1 shape has no default sequence on TitleFormatSong; ordering belongs to concrete Release Tracks. A TitleFormatSong association means the Song occurs in at least one Release of that format, not necessarily every edition, so edition-exclusive bonus tracks are represented only by Track rows on the Releases that contain them. Exact composite keys and track-position constraints remain to be finalized before schema design. No entities, mappings, migrations or application behavior are implemented by this documentation update.

## Owner-approved model correction — Recording and Release structure (2026-12-08)

This section supersedes the older alternatives and the 2026-12-06 studio-only V1 exclusion of Recording recorded earlier in this document.

- `Song` means the canonical musical composition.
- `Recording` means one specific captured performance of that Song. A materially different performance is a distinct Recording.
- `RecordingVersion` means a variant of the same Recording, such as a mix, edit or remaster. It is not a separate performance.
- A Recording belongs to one Song; a Song can have multiple Recordings; a Recording can have multiple RecordingVersions.
- `TitleSong` is the independent Title–Song association and carries the required default/initial position in the Title. It is not a Release tracklist.
- `Release` may contain multiple Titles, including Titles by different Artists, and has no required direct Artist.
- `ReleaseFormat` is the reusable format catalog. `ReleaseMedium` is a concrete ordered medium within a Release and may have an optional identifier.
- The only Release tracklist is `ReleaseMedium → Track`. Track references its ReleaseMedium, source Title and RecordingVersion, and has explicit Artist association(s).
- Track.Title must also be associated with the Release that owns its ReleaseMedium. Recording.Artist and Track.Artist are independent and are not inferred from each other.
- Song composition credits remain on Song; they are not copied to Recording or Track, including medleys.

Every Recording must have exactly one default RecordingVersion. A Track always references a specific RecordingVersion and uses that Recording's default when no distinct variant is identified. Exact FK strategy, structural ownership, persistence/constraint enforcement of the mandatory default version, position constraints and optional relationships are owner-approved (Q3/Q11, P1-A/P1-B, 2026-12-12). This domain approval does not authorize implementation.


## Owner-approved default RecordingVersion invariant (2026-12-08)

Every `Recording` has exactly one default `RecordingVersion`; additional non-default versions are allowed. A `Track` always references one specific version, using the default belonging to its Recording whenever no distinct variant is selected. A Recording with no default or more than one default is invalid. How the relational model enforces this rule is owner-approved (P1-B, 2026-12-12: `is_default` flag, partial unique index, transactional at-least-one-default guarantee). No schema, mapping or migration is authorized by this decision.


## Owner-approved ReleaseMedium format rule (2026-12-08)

Every `ReleaseMedium` has exactly one required `ReleaseFormat`. One `Release` may contain multiple `ReleaseMedium` records with different formats. The reusable `ReleaseFormat` catalog is not replaced by per-medium free text. Exact FK/unique constraints and persistence details are owner-approved (P1-A, 2026-12-12); this decision does not authorize implementation.


## 13. Current owner-approved ReleaseMedium and Track semantics (2026-12-08)

The earlier alternatives in this document are historical where they conflict with the current owner-approved recording-aware model. The current semantic rules are:

- A `Release` may contain multiple `Title` records, including Titles by different Artists; Release has no required direct Artist.
- `ReleaseMedium` is a concrete ordered medium belonging to one Release and references exactly one required reusable `ReleaseFormat`.
- The only Release tracklist is `ReleaseMedium → Track`.
- Each `Track` belongs to one ReleaseMedium, references its source Title and a specific RecordingVersion, and has explicit Artist association(s).
- A Track's Title must also be associated with the Release containing its ReleaseMedium.
- Every Track has a required position within its ReleaseMedium. Position is unique within that medium, not across the Release; separate media may each have a Track at position 1.
- Every Recording has exactly one default RecordingVersion; when no distinct version is selected, Track references that default.
- Recording.Artist and Track.Artist are independent. Song composition credits remain on Song and are not copied to Recording or Track, including medleys.

The position's storage type/representation and gaps are decided (Q3, 2026-12-12: `int`, unique within parent, gaps permitted). Exact FK, unique/check constraints and persistence strategy are owner-approved (P1-A, 2026-12-12). No schema, migration, API, UI or runtime implementation is authorized by these semantic approvals.

# Title, Format, Song and Release tracklist model

> **SUPERSEDED IN FULL — owner decision 2026-12-08 (reconciliation 2026-12-11).** This entire document describes the replaced V1 model (`TitleFormat` / `TitleFormatSong` / Release of a single TitleFormat, no Recording, studio-only). It is retained as historical design rationale only and must not be used as the current target. The approved replacement is: `TitleSong` (Title–Song association, independent of Release); `ReleaseFormat` (reusable format catalog); `ReleaseMedium` (concrete ordered medium within a Release, with a required `ReleaseFormat`); `Recording` (one captured performance of a Song) and `RecordingVersion` (variant of the same performance, with exactly one default per Recording); the only Release tracklist is `ReleaseMedium → Track`, where Track references its source Title and a RecordingVersion. A Release may contain multiple Titles, including by different Artists, and has no required Artist. See the owner decision register in [domain-closure-proposal.md](domain-closure-proposal.md). `TitleFormat`/`TitleFormatSong` must not coexist with the new model as duplicate abstractions.

**Status:** ~~domain design proposal~~ **SUPERSEDED in full (2026-12-08)**; the format-specific Song membership below is a historical owner-defined requirement, replaced by the model above.  
**Date:** 2026-12-06

## 1. Owner-defined behavior

> **Superseded (2026-12-08):** the `(Title, Song)` one-Format-per-Title rule below belonged to the replaced TitleFormat model. Whether it survives in the ReleaseMedium model is OPEN — see open question (b) in the [domain-closure-proposal.md](domain-closure-proposal.md) register.

A canonical `Song` can appear in more than one `Title`. Within a particular `Title`, however, that Song may belong to **only one** of that Title's available `Format` variants. The invariant is unique at the `(Title, Song)` level, not merely at `(TitleFormat, Song)`.

Examples:

- A studio album may be available as LP and CD.
- The CD may contain a bonus Song that is not present on the LP.
- A Song can also appear as a Single Title in its own right.
- Two concrete CD editions of the same Title may have different track orders or edition-specific bonus tracks.

This means a single Title-wide Song list is insufficient: it would incorrectly imply that every Song belongs to every format of that Title.

## 2. Recommended conceptual relationships

> **Superseded (2026-12-08):** the `Title → TitleFormat → TitleFormatSong → Song` / `TitleFormat → Release → Track` chain below is replaced by `Title → TitleSong → Song` and `Release → ReleaseMedium → Track` (Track → Title + RecordingVersion).

```mermaid
flowchart TB
    Artist --> Title
    Title --> TitleFormat
    Format --> TitleFormat
    TitleFormat --> TitleFormatSong
    Song --> TitleFormatSong
    TitleFormat --> Release
    Release --> Track
    TitleFormatSong --> Track
    Track --> Song
```

| Concept | Responsibility |
|---|---|
| `Title` | Canonical catalog item and its TitleType (Album, Single, EP, etc.) |
| `Format` | Reusable medium definition (LP, CD, K7, SP, etc.); not a TitleType |
| `TitleFormat` | Associates one Title with one available Format |
| `Song` | Canonical Song identity, reusable across Titles |
| `TitleFormatSong` | Declares that a Song belongs to a particular TitleFormat |
| `Release` | Concrete publication/edition of one TitleFormat |
| `Track` | Actual occurrence of a TitleFormatSong on a concrete Release, including edition-specific placement |

Recommended cardinalities:

- A Title has zero or more TitleFormats.
- A Format can be associated with many Titles through TitleFormat.
- A TitleFormat has zero or more TitleFormatSong associations.
- A Song can participate in many TitleFormatSong associations across different Titles and formats.
- A TitleFormat can have zero or more Releases.
- A Release belongs to exactly one TitleFormat.
- A Release has zero or more Tracks.
- A Track references one Song membership allowed by the Release's TitleFormat.

The same Song may therefore be in an Album Title's CD TitleFormat and also in a separate Single Title's LP or SP TitleFormat. These are distinct catalog associations to the same canonical Song.

## 3. TitleFormatSong is membership, not an edition track

> **Superseded (2026-12-08):** TitleFormatSong is replaced by TitleSong. Whether TitleSong carries a default/initial position is OPEN — see open question (c) in the register.

`TitleFormatSong` answers: **is this canonical Song part of this Title in this Format?**

The owner-defined invariant is unique at the `(Title, Song)` level: one canonical Song may be associated with only one Format of a given Title. The same Song can still be reused by other Titles.

**Recommendation: do not store a default sequence on TitleFormatSong in V1.** Track order belongs to a concrete Release. When multiple Releases of the same TitleFormat have different tracklists, each Release is authoritative for its own order. A TitleFormatSong row exists once per `(Title, Song)` and identifies the one Format in which that Song belongs to the Title. The relational schema must enforce this uniqueness even though the row is associated with TitleFormat.

A TitleFormatSong association can exist because the Song appears in at least one known Release of that format; it does not imply that every Release of the format contains the Song.


## 4. Release and Track remain edition-specific

> **Superseded (2026-12-08):** a Release is no longer an edition of one TitleFormat; it may contain multiple Titles and owns its tracklist only via ReleaseMedium → Track.

A Release is a concrete edition of a TitleFormat, not merely a Title with a Format column. Format alone does not identify an edition: label, catalog number, country, publication date, edition designation and other attributes may distinguish releases.

The Release's Track list is authoritative for that edition:

- Track stores the actual disc/side/track position and edition-specific metadata.
- A Release may omit a Song associated with its TitleFormat.
- An edition-exclusive bonus Song is associated with that TitleFormat at the catalog level, but has Track rows only on the concrete Release editions that contain it. Thus TitleFormatSong represents membership in the format's cataloged Song set, not guaranteed presence in every edition.
- Changing TitleFormatSong must not silently rewrite existing Release Tracks.
- Multiple Releases of the same TitleFormat may have different track orders, omissions or other edition-specific tracklist differences.

An edition-exclusive bonus track is valid in the TitleFormat's cataloged Song set, but it is not assumed to appear on every Release. Its presence is expressed only by Track rows on the concrete editions that contain it.

## 5. Recommended Release identity and Track position rules

> **Superseded (2026-12-08):** Release identity/Track position below assume one TitleFormat per Release. Current rule: every Track has a required position unique within its owning ReleaseMedium only.

The following closes the conceptual direction for Release and Track while leaving exact EF Core keys/index syntax for schema design.

### Release identity

- A `Release` belongs to exactly one `TitleFormat`; its Format is inherited through that relationship and is not stored as a second independent Format value.
- A `TitleFormat` may have zero or more Releases. Multiple Releases of the same TitleFormat are expected: original publication, reissue, remaster, regional edition, expanded edition and other concrete editions.
- Each Release has a stable internal identity. Do not define uniqueness as `TitleFormatId + Format`, `TitleId + Format` or `TitleFormatId` alone.
- Edition-identifying attributes such as Label, CatalogNumber, Country/Market, ReleaseDate, EditionDesignation and barcode may be optional because historical sources are incomplete and identifiers are not universal.
- No single natural key is reliable across all Releases. Duplicate detection should use available evidence (for example, label + catalog number + market, date, artwork and tracklist) and administrator review, not a universal hard unique constraint.
- Release describes a published edition in the catalog. It is not a user's physical copy or ownership record.

### Track occurrence and position

A `Track` is one occurrence of a `TitleFormatSong` on a concrete Release.

Recommended fields/semantics:
- `ReleaseId`: required FK to one Release.
- `TitleFormatSongId`: required FK to the canonical Song membership.
- `Sequence`: required positive integer defining deterministic total order within the Release; unique per Release.
- `DiscNumber`: positive integer, default 1, to distinguish multi-disc editions.
- `Side`: optional short side label (for example A/B) for LP/K7-style layouts.
- `TrackNumber`: positive integer representing the printed/local track number within the disc/side; may restart on another disc or side.
- Track-specific display/notes/duration fields remain optional and should not redefine canonical Song identity.

Position rules:
- Unique `(ReleaseId, Sequence)` is the invariant for deterministic ordering and must always be enforced.
- When Side is absent, the printed/local position is unique by `(ReleaseId, DiscNumber, TrackNumber)`.
- When Side is present, it is unique by `(ReleaseId, DiscNumber, Side, TrackNumber)`.
- The exact database implementation may use filtered/partial unique indexes or an equivalent normalized position key; PostgreSQL NULL semantics must be considered explicitly. Do not assume a nullable Side column inside one ordinary unique constraint prevents duplicates.
- A repeated occurrence of the same TitleFormatSong on one Release is valid when it has a different Sequence/position (for example, a reprise or repeated track). Uniqueness is about position, not Song.
- A Release need not contain every TitleFormatSong. Track rows are authoritative for the edition; bonus tracks and omissions are edition-specific.

The database must also enforce that the Track's Release and TitleFormatSong belong to the same TitleFormat. A pair of unrelated ReleaseId and TitleFormatSongId foreign keys is insufficient by itself; use a composite FK/key strategy or equivalent relational constraint.

This model preserves the legacy distinction between canonical Title-level Song membership and edition-specific Track placement, while refining membership to TitleFormatSong and making Release identity edition-aware.

## 6. Referential integrity

> **Superseded (2026-12-08):** the TitleFormat composite-FK design below is replaced. Current consistency rule: a Track's Title must also be associated with the Release that owns its ReleaseMedium.

The model must prevent a Track from referencing a Song that is not part of the Release's TitleFormat.

A simple pair of unrelated foreign keys (`Track.ReleaseId` and `Track.SongId`) does not express that invariant by itself. The persistence design should preserve the association between Release → TitleFormat and Track → TitleFormatSong, and enforce that both references resolve to the same TitleFormat. A composite key/foreign-key design or an equivalent relational constraint should be evaluated during EF Core schema design; do not leave this solely to Blazor validation.

The TitleFormatSong uniqueness must be enforced across the parent Title, not just within a TitleFormat. This prevents the same Song from being assigned to both the LP and CD formats of one Title. A future relational design can use a composite key/unique constraint involving TitleId and SongId while retaining a foreign key to the selected TitleFormat.

A Track is an occurrence, not the canonical Song membership. Multiple Track rows may reference the same TitleFormatSong when a concrete edition intentionally repeats a Song. The `(Title, Song)` uniqueness applies to TitleFormatSong membership; it does not prevent a Song from appearing more than once in a Release tracklist. Track ordering uniqueness should be scoped to the concrete Release and its disc/side layout, not globally to Song.

## 7. Discography and navigation

> **Superseded (2026-12-08):** Discography/Songbook paths below traverse TitleFormatSong; the current paths traverse TitleSong (see [discography-and-songbook.md](discography-and-songbook.md)).

Artist Discography remains a query over Artist → Title and lists canonical Titles, not one row per format or Release.

Title detail can expose its available formats. Selecting a format shows its TitleFormatSong list and available Releases. Selecting a Release shows that edition's Track list.

Person Discography remains derived from TitleCredit and SongCredit → Song → TitleFormatSong → Title, returning distinct Titles. A Song reused across Album and Single Titles can therefore lead to both Titles appearing in a Person's Discography without duplicating the Song identity.

## 8. Legacy model comparison

> **Superseded (2026-12-08):** the refinement described here (Title-wide list → TitleFormatSong) is itself superseded by the return to TitleSong plus ReleaseMedium → Track.

The legacy Rockpedia source has:

- `TitleSong(TitleId, SongId, TrackNumber, Notes)`, representing a Title-wide ordered list;
- `Release(TitleId, ReleaseType, Format, ...)`, combining Title type and medium on the Release;
- `Track(ReleaseId, SongId, TrackNumber, Notes)`, representing edition-specific placement.

The distinction between Title-level membership/order and Release-level Track placement is useful and should be preserved. The redesign refines it by moving Song membership under TitleFormat, because a Title-wide list cannot represent a Song that exists only in one Format. It also separates TitleType, Format, TitleFormat and Release.

RockCatalog does not implement this discography model; its value remains in Artist/Person research, evidence and controlled catalog governance. No RockCatalog-specific schema is imported here.

## 9. Clean Architecture and Vertical Slices

> **Superseded (2026-12-08):** the concept list below (Title, Format, TitleFormat, Song, TitleFormatSong, Release, Track) is replaced by Title, TitleSong, Song, Recording, RecordingVersion, Release, ReleaseFormat, ReleaseMedium, Track.

This domain model is implemented later within the accepted Clean Architecture + Vertical Slices solution:

- Domain owns the catalog concepts and invariants: Title, Format, TitleFormat, Song, TitleFormatSong, Release and Track.
- Application organizes use cases by vertical slice (for example, Titles, TitleFormats, Songs and Releases), with handlers/use cases and application ports where needed.
- Infrastructure implements persistence and external adapters; EF Core mappings and database constraints must enforce relational invariants.
- API exposes feature-grouped Minimal API endpoints and maps explicit HTTP contracts to Application inputs/outputs.
- Web composes UI and calls the API; it does not own catalog invariants or persistence rules.

Do not create a project per entity or feature. Keep a small number of projects aligned to Clean Architecture dependency boundaries, and organize feature-specific code inside those projects by vertical slice. Use lightweight CQRS and direct handler invocation by default; do not add mandatory mediator, generic repository or message-bus infrastructure.

## 10. Decisions still open before schema design

> **Superseded (2026-12-08):** these open points assumed the TitleFormat model; they are closed by replacement except where they map to the open questions (a)–(d) in the [domain-closure-proposal.md](domain-closure-proposal.md) register.

1. Whether every Release must inherit its Format from TitleFormat (recommended).
2. Exact disc/side/track position and uniqueness rules for Track.
3. Whether the Format catalog is a fixed enum, a database-backed controlled list, or another extensible definition. A controlled database catalog is recommended to avoid code changes for new supported media.
4. Whether duplicate Song occurrences within one Release need explicit occurrence metadata beyond Track position.

No EF entities, mappings, migrations, endpoints, CRUD UI or ingestion features are created or authorized by this proposal. The design must be closed before persistence implementation.

## Superseded model notice — owner-approved replacement (2026-12-08)

The `TitleFormat` / `TitleFormatSong` / Release-owned Tracklist model in this document is **not the current RockPedia target model**. It is retained as historical design rationale only.

The approved replacement is:
- `TitleSong`: Title–Song association with a required default/initial position, independent of Release.
- `ReleaseFormat`: reusable format catalog.
- `ReleaseMedium`: concrete ordered medium within a Release, with optional identifier.
- `Track`: exists only within ReleaseMedium; references source Title and RecordingVersion and has explicit Artist association(s).
- `Recording`: one captured performance of a Song.
- `RecordingVersion`: variant of the same performance (mix/edit/remaster); a materially different performance is another Recording.
- Release may contain multiple Titles, including different Artists, and has no required direct Artist.

Track's Title must also be associated with the Release containing its ReleaseMedium. Recording.Artist and Track.Artist remain independent. See the authoritative owner decision register in [domain-closure-proposal.md](domain-closure-proposal.md).

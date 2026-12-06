# Title, Format, Song and Release tracklist model

**Status:** domain design proposal; the format-specific Song membership is an owner-defined requirement, while the relational shape below remains proposed pending domain closure.  
**Date:** 2026-12-06

## 1. Owner-defined behavior

A canonical `Song` can appear in more than one `Title`. Within a particular `Title`, however, that Song may belong to only one of its available `Format` variants.

Examples:

- A studio album may be available as LP and CD.
- The CD may contain a bonus Song that is not present on the LP.
- A Song can also appear as a Single Title in its own right.
- Two concrete CD editions of the same Title may have different track orders or edition-specific bonus tracks.

This means a single Title-wide Song list is insufficient: it would incorrectly imply that every Song belongs to every format of that Title.

## 2. Recommended conceptual relationships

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

`TitleFormatSong` answers: **is this canonical Song part of this Title in this Format?**

It does not describe the exact track position on every edition.

A recommended optional `DefaultSequence` may preserve a reference/default order for the Song list of a TitleFormat. It is not the authoritative track number for a concrete Release and must never overwrite Release Tracks. Whether this default order is needed, and whether a Song may occur more than once in the same TitleFormat, remain details to confirm before schema design.

## 4. Release and Track remain edition-specific

A Release is a concrete edition of a TitleFormat, not merely a Title with a Format column. Format alone does not identify an edition: label, catalog number, country, publication date, edition designation and other attributes may distinguish releases.

The Release's Track list is authoritative for that edition:

- Track stores the actual disc/side/track position and edition-specific metadata.
- A Release may omit a Song present in the TitleFormat's reference list.
- A Release may include edition-specific variations only when those Songs are valid members of that TitleFormat; adding format-exclusive bonus material may require refining the TitleFormatSong membership or modeling the relevant edition policy.
- Changing TitleFormatSong must not silently rewrite existing Release Tracks.
- Multiple Releases of the same TitleFormat may have different track orders, omissions or other edition-specific tracklist differences.

The precise policy for bonus tracks that exist only on one particular edition, rather than on the format generally, remains open. Do not force such a track into every Release of that TitleFormat.

## 5. Referential integrity

The model must prevent a Track from referencing a Song that is not part of the Release's TitleFormat.

A simple pair of unrelated foreign keys (`Track.ReleaseId` and `Track.SongId`) does not express that invariant by itself. The persistence design should preserve the association between Release → TitleFormat and Track → TitleFormatSong, and enforce that both references resolve to the same TitleFormat. A composite key/foreign-key design or an equivalent relational constraint should be evaluated during EF Core schema design; do not leave this solely to Blazor validation.

A Track is an occurrence, not the canonical Song membership. Multiple Track rows may reference the same TitleFormatSong when a concrete edition intentionally repeats a Song. Track ordering uniqueness should be scoped to the concrete Release and its disc/side layout, not globally to Song.

## 6. Discography and navigation

Artist Discography remains a query over Artist → Title and lists canonical Titles, not one row per format or Release.

Title detail can expose its available formats. Selecting a format shows its TitleFormatSong list and available Releases. Selecting a Release shows that edition's Track list.

Person Discography remains derived from TitleCredit and SongCredit → Song → TitleFormatSong → Title, returning distinct Titles. A Song reused across Album and Single Titles can therefore lead to both Titles appearing in a Person's Discography without duplicating the Song identity.

## 7. Legacy model comparison

The legacy Rockpedia source has:

- `TitleSong(TitleId, SongId, TrackNumber, Notes)`, representing a Title-wide ordered list;
- `Release(TitleId, ReleaseType, Format, ...)`, combining Title type and medium on the Release;
- `Track(ReleaseId, SongId, TrackNumber, Notes)`, representing edition-specific placement.

The distinction between Title-level membership/order and Release-level Track placement is useful and should be preserved. The redesign refines it by moving Song membership under TitleFormat, because a Title-wide list cannot represent a Song that exists only in one Format. It also separates TitleType, Format, TitleFormat and Release.

RockCatalog does not implement this discography model; its value remains in Artist/Person research, evidence and controlled catalog governance. No RockCatalog-specific schema is imported here.

## 8. Clean Architecture and Vertical Slices

This domain model is implemented later within the accepted Clean Architecture + Vertical Slices solution:

- Domain owns the catalog concepts and invariants: Title, Format, TitleFormat, Song, TitleFormatSong, Release and Track.
- Application organizes use cases by vertical slice (for example, Titles, TitleFormats, Songs and Releases), with handlers/use cases and application ports where needed.
- Infrastructure implements persistence and external adapters; EF Core mappings and database constraints must enforce relational invariants.
- API exposes feature-grouped Minimal API endpoints and maps explicit HTTP contracts to Application inputs/outputs.
- Web composes UI and calls the API; it does not own catalog invariants or persistence rules.

Do not create a project per entity or feature. Keep a small number of projects aligned to Clean Architecture dependency boundaries, and organize feature-specific code inside those projects by vertical slice. Use lightweight CQRS and direct handler invocation by default; do not add mandatory mediator, generic repository or message-bus infrastructure.

## 9. Decisions still open before schema design

1. Whether `TitleFormatSong.DefaultSequence` is required or if default ordering should be derived from a selected Release.
2. Whether a Song can occur more than once in one TitleFormat and how repeated occurrences are represented.
3. How edition-exclusive bonus tracks are represented when they do not belong to every Release of a TitleFormat.
4. Whether a Release's format is always inherited from TitleFormat (recommended) and whether any legitimate format-less Release exists.
5. Exact disc/side/track position fields and uniqueness rules for Track.
6. Whether a format catalog is a fixed enum, a database-backed controlled list, or another extensible definition.

No EF entities, mappings, migrations, endpoints, CRUD UI or ingestion features are created or authorized by this proposal. The design must be closed before persistence implementation.

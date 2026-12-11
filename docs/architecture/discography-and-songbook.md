# Discography and Songbook

> **P0 reconciliation note (2026-12-11):** query paths in this document that traversed `TitleFormatSong` are **superseded** by the owner decision of 2026-12-08 and are updated below to traverse `TitleSong` (Title–Song association, independent of Release). The only Release tracklist is now `ReleaseMedium → Track`. The `(Title, Song)` one-Format-per-Title rule in §5 is not re-asserted here — whether it survives in the new model is OPEN (question (b) in the [domain-closure-proposal.md](domain-closure-proposal.md) register).

**Status:** Songbook is an owner-defined product query for Artists, People and Line-ups. Artist and Line-up membership semantics are defined below; Person Songbook membership remains a recommended interpretation pending owner confirmation.  
**Scope:** Domain query semantics and user-facing behavior only. This is not an API contract, EF schema or implementation specification.

## 1. Two complementary catalog views

Rockpedia provides two distinct read models:

- **Discography** lists canonical `Title` items associated with an `Artist`, `Person` or `Line-up`.
- **Songbook** lists canonical `Song` items associated with an `Artist`, `Person` or `Line-up`.

Both are queries/projections over catalog relationships. Neither requires a persisted Discography or Songbook entity.

| View | Subject | Result | Relationship basis |
|---|---|---|---|
| Artist Discography | Artist | Distinct Titles owned by the Artist | Artist → Title |
| Person Discography | Person | Distinct Titles with a TitleCredit or at least one SongCredit by the Person | TitleCredit; SongCredit → Song → TitleSong → Title (was TitleFormatSong — superseded 2026-12-08) |
| Line-up Discography | Line-up | Distinct Titles associated with the Line-up | TitleLineUp (recommended many-to-many) |
| Artist Songbook | Artist | Distinct Songs appearing in the Artist's Titles | Artist → Title → TitleSong → Song (was TitleFormatSong — superseded 2026-12-08) |
| Person Songbook | Person | Distinct Songs credited to the Person | Person → SongCredit → Song (recommended; pending confirmation) |
| Line-up Songbook | Line-up | Distinct Songs explicitly attributed to the Line-up within associated Titles | Line-up → TitleLineUp → TitleLineUpSong → TitleSong → Song (proposed; was TitleFormatSong — superseded 2026-12-08) |

## 2. Artist Songbook

**Recommended V1 definition:** list every distinct canonical Song that belongs to at least one TitleFormat of a Title whose primary Artist is the requested Artist. — **Superseded in part (2026-12-08):** list every distinct canonical Song linked by TitleSong to a Title of the requested Artist. (Title Artist cardinality is OPEN question (d) in the register; "primary Artist" is not re-asserted here.)

Consequences:
- The same Song is listed once even if it appears in an Album and a Single by that Artist, or across several formats and Releases.
- A Song may appear in Songbooks for multiple Artists if it is included in Titles owned by each Artist. This is catalog association, not a claim of authorship or ownership.
- The Artist Songbook includes the catalog's Songs regardless of which People wrote, performed or produced them.
- Format and Release are contextual details, not additional Song rows.
- The query is limited to the studio catalog in V1. Live material remains deferred.

## 3. Person Songbook

**Recommended V1 definition:** list every distinct canonical Song for which the Person has at least one explicit `SongCredit`.

Consequences:
- Any credited Role may qualify: performance, composition, lyrics, production/arrangement or another approved Role. The query should expose the Person's Roles for each Song and may offer Role filtering.
- Multiple SongCredit rows for different Roles do not duplicate the Song; show all relevant Roles.
- If the Person has a `TitleCredit` but no `SongCredit` for a Song, that Song is **not** automatically added to the Person Songbook.
- A TitleCredit is still sufficient to include the Title in Person Discography, but it does not identify which Songs the Person contributed to.
- The Person Songbook does not automatically union the Songbook of the Person's optional individual/solo Artist. Person and Artist are separate identities; only explicit SongCredits establish Person Songbook membership.

This strict boundary avoids falsely attributing every track on an album to a producer, engineer, photographer or other person credited only at Title level. If the product later needs album-wide musician credits to imply every Song, that must be an explicit credit-scope feature rather than implicit propagation.

## 4. Line-up Songbook

**Owner-approved product capability; membership implementation proposed:** list every distinct canonical Song explicitly attributed to the requested Line-up within a Title. The proposed attribution path is TitleLineUp → TitleLineUpSong → TitleSong → Song. (Was TitleFormatSong — superseded 2026-12-08.)

Consequences:
- The Line-up Songbook is based on explicit TitleLineUpSong attribution, not on the union of its members' Person Songbooks.
- A Person's participation in a Line-up does not automatically create SongCredits or imply that the Person performed every Song in the Line-up Songbook.
- A TitleLineUp association alone is sufficient for Line-up Discography but does not imply that every Song on the Title belongs to that Line-up. TitleLineUpSong explicitly scopes the Songs attributed to each formation.
- A Song is listed once even if it appears in multiple Titles or Releases; its Title/Artist/Format appearances remain available as context.
- Associated Titles, Artist context, Formats and Release/Track appearances should remain available as context.
- A many-to-many TitleLineUp relationship is recommended because a Title may span multiple formations. TitleLineUpSong is recommended to map the Songs attributable to each formation. Both are proposed relational structures pending owner confirmation and later schema design. — **Note (2026-12-11):** only the TitleFormatSong → TitleSong leg of this path was reconciled here; the TitleLineUp/TitleLineUpSong cardinality itself was not re-decided.
- The query remains limited to the studio catalog in V1.

## 5. Song identity, appearances and context

Songbook rows represent canonical `Song` identities, not Track occurrences.

A Song can appear:
- in more than one Title (e.g. Album and Single);
- in only one Format of any particular Title, under the owner-defined `(Title, Song)` uniqueness rule; — **OPEN question (b), recorded 2026-12-11:** whether this format-pertinence/uniqueness rule survives in the ReleaseMedium model and how it is expressed is not decided; do not treat it as settled.
- in several concrete Releases of that TitleFormat; — **Superseded (2026-12-08):** a Song appears in several concrete Releases via ReleaseMedium → Track.
- more than once in a particular Release tracklist, through distinct Track occurrences.

The Songbook deduplicates the Song identity but should provide its associated Titles and Artist context. When the user opens a Song, the detail view can show its TitleFormat membership and concrete Release/Track appearances. — **Superseded in part (2026-12-08):** the detail view shows its TitleSong association and concrete ReleaseMedium/Track appearances.

## 6. Suggested read-model behavior

- Return one row per canonical Song.
- Include Song identity fields and the associated Title(s).
- For Artist Songbook, include the Title(s) through which the Song is associated with the requested Artist.
- For Person Songbook, include all matching SongCredit Roles and the Title/Artist context derived through TitleFormatSong. This membership rule remains proposed pending owner confirmation. — **Superseded in part (2026-12-08):** context is derived through TitleSong.
- For Line-up Songbook, include the explicitly attributed Songs and their Title, Artist and Format context.
- Keep query filtering and pagination server-side; do not load the entire catalog into memory.
- Use focused projections and database-translatable queries.
- Keep Artist and Person queries as separate Vertical Slices because they have different membership rules, even if they share small internal projection helpers.
- Songbook is read-only and does not create or modify SongCredit, TitleCredit, TitleSong or Track data. (Was TitleFormatSong — superseded 2026-12-08.)

Exact sort order, search fields, pagination defaults and whether the UI offers Role/Title/Year filters remain open for the UI design phase.

## 7. Clean Architecture + Vertical Slices

The query capability must follow the mandatory project architecture:
- Domain defines the underlying catalog and credit semantics, not UI-specific Songbook objects.
- Application owns separate Artist, Person and Line-up Songbook query use cases, organized as feature slices because their membership rules differ.
- Infrastructure implements efficient EF Core projections and database execution.
- API exposes the transport endpoints/contracts and maps to Application results.
- Web presents Songbook navigation and results without containing catalog query logic.

Do not introduce a generic Songbook repository, a persisted Songbook table, or a new project solely for Songbook. Reuse focused query helpers only where they reduce real duplication without hiding the different membership rules.

## 8. Proposed endpoint shape (not yet an approved API contract)

- `GET /api/artists/{artistId}/songbook`
- `GET /api/people/{personId}/songbook`
- `GET /api/line-ups/{lineUpId}/songbook`

The final route, filtering, pagination and response contracts belong to API design and must be settled consistently with the existing same-origin API conventions. No endpoint or code is implemented by this document.

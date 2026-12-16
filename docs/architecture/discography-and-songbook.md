# Discography and Songbook

> **Domain reconciliation (2026-12-16):** all query paths use `TitleSong` for Title–Song membership; concrete edition tracklists remain `ReleaseMedium → Track`. Owner-approved PC-05 (2026-12-06) governs Line-up attribution: a Title has zero or one Line-up, and all Songs linked to that Title through `TitleSong` belong to that Line-up's Songbook. No `TitleLineUp` or `TitleLineUpSong` association is part of the target model. The `(Title, Song)` uniqueness rule is owner-approved (Q4, 2026-12-12): unique `(TitleId, SongId)` on `TitleSong`, with no ReleaseMedium-level uniqueness.

**Status:** Discography and Songbook are owner-defined read-only product queries for Artists, People and Line-ups. Artist and Person implementation semantics are recorded below; Line-up membership follows owner-approved PC-05 and is ready for its own read-only implementation slice.  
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
| Line-up Discography | Line-up | Distinct Titles whose optional `Title.LineUpId` references the Line-up | Title → LineUp (zero-or-one Line-up per Title; one Line-up may have many Titles) |
| Artist Songbook | Artist | Distinct Songs appearing in the Artist's Titles | Artist → Title → TitleSong → Song (was TitleFormatSong — superseded 2026-12-08) |
| Person Songbook | Person | Distinct Songs explicitly credited to the Person | Person → SongCredit → Song (owner-approved; no TitleCredit propagation) |
| Line-up Songbook | Line-up | Distinct Songs belonging through `TitleSong` to Titles associated with the Line-up | LineUp → Title (via Title.LineUpId) → TitleSong → Song |

## 2. Artist Songbook

**Recommended V1 definition:** list every distinct canonical Song that belongs to at least one TitleFormat of a Title whose primary Artist is the requested Artist. — **Superseded in part (2026-12-08):** list every distinct canonical Song linked by TitleSong to a Title of the requested Artist. (Title Artist cardinality is OPEN question (d) in the register; "primary Artist" is not re-asserted here.)

Consequences:
- The same Song is listed once even if it appears in an Album and a Single by that Artist, or across several formats and Releases.
- A Song may appear in Songbooks for multiple Artists if it is included in Titles owned by each Artist. This is catalog association, not a claim of authorship or ownership.
- The Artist Songbook includes the catalog's Songs regardless of which People wrote, performed or produced them.
- Format and Release are contextual details, not additional Song rows.
- The query is limited to the studio catalog in V1. Live material remains deferred.

## 3. Person Songbook

**Owner-approved definition:** list every distinct canonical Song for which the Person has at least one explicit `SongCredit`.

Consequences:
- Any credited Role may qualify: performance, composition, lyrics, production/arrangement or another approved Role. The query should expose the Person's Roles for each Song and may offer Role filtering.
- Multiple SongCredit rows for different Roles do not duplicate the Song; show all relevant Roles.
- If the Person has a `TitleCredit` but no `SongCredit` for a Song, that Song is **not** automatically added to the Person Songbook.
- A TitleCredit is still sufficient to include the Title in Person Discography, but it does not identify which Songs the Person contributed to.
- The Person Songbook does not automatically union the Songbook of the Person's optional individual/solo Artist. Person and Artist are separate identities; only explicit SongCredits establish Person Songbook membership.

This strict boundary avoids falsely attributing every track on an album to a producer, engineer, photographer or other person credited only at Title level. A `TitleCredit` alone never creates Songbook membership; any future album-wide credit-scope behavior would require an explicit product decision rather than implicit propagation.

## 4. Line-up Discography and Songbook

**Owner-approved definition (PC-05, 2026-12-06):** a Title may be associated with zero or one Line-up; a Line-up may be associated with zero or many Titles. If a Title has a Line-up, it must belong to the same Artist as the Title. The association is an optional `Title.LineUpId` reference, confirmed explicitly by an Administrator; selecting a Line-up as a creation template does not persist the association by itself.

**Line-up Discography:** list each distinct Title whose `LineUpId` references the requested Line-up.

**Line-up Songbook:** list each distinct canonical Song linked by `TitleSong` to any Title in that Line-up's Discography. There is no per-Song Line-up attribution: all canonical Songs belonging to an associated Title contribute to the Line-up Songbook.

Consequences:
- A Song is listed once even if it appears in multiple Titles associated with the same Line-up; preserve the associated Title and Artist context.
- A Title without a Line-up remains valid and contributes to its Artist Songbook, but not to any Line-up Discography or Songbook.
- A Person's participation in a Line-up does not automatically create `TitleCredit` or `SongCredit` rows and does not assert that Person performed every Song. Membership and work credits remain separate facts.
- Line-up membership Roles remain editable suggestions/templates; they do not become factual Song or Title credits.
- The Line-up views are read-only projections. They do not create or modify `Title.LineUpId`, `TitleSong`, `TitleCredit` or `SongCredit`.
- The query remains limited to the curated studio catalog in V1.

## 5. Song identity, appearances and context

Songbook rows represent canonical `Song` identities, not Track occurrences.

A Song can appear:
- in more than one Title (e.g. Album and Single);
- at most once in a particular Title, because `TitleSong` is unique on `(TitleId, SongId)` (owner decision Q4, 2026-12-12); there is no `(Title, Song)` uniqueness constraint at `ReleaseMedium` level.
- in several concrete Releases of that TitleFormat; — **Superseded (2026-12-08):** a Song appears in several concrete Releases via ReleaseMedium → Track.
- more than once in a particular Release tracklist, through distinct Track occurrences.

The Songbook deduplicates the Song identity but should provide its associated Titles and Artist context. When the user opens a Song, the detail view can show its TitleFormat membership and concrete Release/Track appearances. — **Superseded in part (2026-12-08):** the detail view shows its TitleSong association and concrete ReleaseMedium/Track appearances.

## 6. Suggested read-model behavior

- Return one row per canonical Song.
- Include Song identity fields and the associated Title(s).
- For Artist Songbook, include the Title(s) through which the Song is associated with the requested Artist.
- For Person Songbook, include all matching explicit SongCredit Roles and the Title/Artist context derived through TitleSong. A TitleCredit does not qualify Songs and is never propagated to them.
- For Line-up Discography and Songbook, include Titles through `Title.LineUpId` and distinct Songs through those Titles' `TitleSong` rows, retaining Title/Artist and available Release/Track context.
- Keep query filtering and pagination server-side; do not load the entire catalog into memory.
- Use focused projections and database-translatable queries.
- Keep Artist and Person queries as separate Vertical Slices because they have different membership rules, even if they share small internal projection helpers.
- Songbook is read-only and does not create or modify SongCredit, TitleCredit, TitleSong or Track data. (Was TitleFormatSong — superseded 2026-12-08.)

Exact sort order, search fields, pagination defaults and whether the UI offers Role/Title/Year filters remain open for the UI design phase.

## 7. Clean Architecture + Vertical Slices

The query capability must follow the mandatory project architecture:
- Domain defines the underlying catalog and credit semantics, not UI-specific Songbook objects.
- Application owns separate Artist, Person and Line-up Discography/Songbook query use cases, organized as feature slices because their membership rules differ.
- Infrastructure implements efficient EF Core projections and database execution.
- API exposes the transport endpoints/contracts and maps to Application results.
- Web presents Songbook navigation and results without containing catalog query logic.

Do not introduce a generic Songbook repository, a persisted Songbook table, or a new project solely for Songbook. Reuse focused query helpers only where they reduce real duplication without hiding the different membership rules.

## 8. Proposed endpoint shape (not yet an approved API contract)

- `GET /api/artists/{artistId}/songbook`
- `GET /api/people/{personId}/songbook`
- `GET /api/line-ups/{lineUpId}/discography`
- `GET /api/line-ups/{lineUpId}/songbook`

The final route, filtering, pagination and response contracts belong to API design and must be settled consistently with the existing same-origin API conventions. No endpoint or code is implemented by this document.

## Line-up Discography and Songbook implementation

The PC-05 relationship is implemented as nullable `Title.LineUpId`. A Title
may reference at most one Line-up; the Line-up and Title must belong to the
same Artist. The invariant is enforced both by the application command and
by a composite database foreign key over `(LineUpId, ArtistId)`. An
Administrator explicitly assigns or clears the association; choosing a
Line-up as a template does not assign it.

- Line-up Discography contains distinct Titles whose `LineUpId` references
  the Line-up.
- Line-up Songbook contains distinct canonical Songs reached through
  `TitleSong` from those Titles. A Song appearing on multiple associated
  Titles is listed once and retains its Title appearances.
- Public reads include only Published Line-ups, Titles and Songs; soft-deleted
  and merged Titles/Songs are excluded. Admin read context can include
  unpublished catalog records.
- Both read models are server-paginated. The Line-up detail page presents
  independent Discography and Songbook tabs and pagination.
- The Title Admin editor exposes an explicit Line-up selector; Title detail
  links to its associated Line-up, and Artist detail links to Line-up pages.

The implementation is a read-focused vertical slice plus the narrowly
required Admin association command. It does not create per-Song Line-up
credits, infer participation, propagate Person credits, or associate Titles
automatically from templates.

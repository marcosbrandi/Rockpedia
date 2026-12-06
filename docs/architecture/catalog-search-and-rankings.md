# Catalog search, genre filters and rankings

**Status:** Genre-based catalog queries and the three Dashboard Top 10 lists are owner-requested capabilities. Ranking metrics and some filter semantics remain open. This is a domain/query design proposal, not implementation authorization.

## 1. Catalog queries and rankings

The public catalog must support both search/filtering and ranking. These are composable rather than mutually exclusive. A user may retrieve records matching selected criteria, including one or more musical Genres, and optionally order the result by a defined ranking metric.

Examples:
- Top 10 Titles tagged Heavy Metal.
- Top 10 Titles tagged Hard Rock or Progressive Rock.
- Top 10 Songs appearing on Titles tagged Classic Rock.
- Artists whose catalog includes Titles tagged Krautrock, ordered by a selected Artist-ranking metric.

The same filters should be usable in ordinary catalog lists without ranking. Ranking is an ordering/selection mode over a filtered result set.

## 2. Genre filtering semantics

The accepted direct classification is TitleGenre: a canonical Title has zero or more Genre tags.

Recommended query behavior:
- **Title queries:** filter directly through TitleGenre.
- **Artist queries:** include an Artist when one or more of its Titles match the selected Genre filters. Return the Artist once, not once per matching Title; matching Titles can be included as drill-down context.
- **Song queries:** until SongGenre is approved, a Song can match a Genre filter through at least one associated TitleFormatSong → Title → TitleGenre path. The Song remains one canonical result even if it appears in several matching Titles. This is contextual filtering, not an assertion that the Song itself has that Genre.
- If SongGenre is approved later, expose direct Song classification as a distinct filter from "appears on a Title tagged with Genre". Do not merge these meanings silently.

Multiple selected Genres need explicit selection semantics:
- **OR:** match at least one selected Genre.
- **AND:** match all selected Genres.
Both are useful; the default and UI representation remain open. The query should make the selected mode explicit and preserve it in navigation/drill-down.

Genre filters can be combined with other supported dimensions such as TitleType, Artist and release period as those query capabilities are finalized. Do not assume every dimension is available for every result type.

## 3. Dashboard — three Top 10 lists

The owner requested three distinct Top 10 lists on the home Dashboard:
1. **Top 10 Artists**
2. **Top 10 Titles**
3. **Top 10 Songs**

Each list should:
- Display a deterministic ordered set of up to ten distinct canonical records.
- Show the ranking metric and supporting context (for rating-based rankings, at least average score and vote count).
- Support relevant Dashboard filters, including Genre where applicable.
- Link to the corresponding detail page.
- Offer drill-down to the complete ranked result set while preserving the selected ranking metric and filters.
- Refresh under the already owner-confirmed live Dashboard data requirement when relevant committed catalog/rating changes occur.

The three lists are separate read models/Vertical Slices because their ranking identity and filter paths differ. They are not persisted ranking entities or manually maintained Top 10 lists.

## 4. Rating-based Title and Song rankings

The owner-approved rating identities provide the basis for public Title and Song rankings:
- Title ranking operates on canonical Title, with one current 1–5 rating per user per Title.
- Song ranking operates on canonical Song, with one current 1–5 rating per user per Song.
- Title and Song ratings are independent.
- A Title's Formats and Release editions do not create extra ranking entries.
- A Song's appearances across Titles, Formats and Releases do not create extra ranking entries.

The ranking formula is not yet approved. Candidate inputs include arithmetic average, Bayesian/weighted score, vote count and minimum-vote eligibility. Tie-breaking, minimum sample size and rating lifecycle remain open. Public aggregate data should include at least AverageScore and VoteCount; the ranking score may be a separate calculated value once selected.

A Top 10 result must be deterministic. The final tie-break chain should be defined with the ranking formula (for example, ranking score, vote count, then stable canonical name/identifier), rather than relying on database row order.

## 5. Artist ranking — no Artist rating is implied

The current approved rating model contains Title and Song targets only. It does not approve an ArtistRating or direct user votes for Artists.

Therefore, the Top 10 Artists list is a required Dashboard capability, but its ranking metric remains open. Candidate approaches include:
- Derive an Artist score from ratings of its canonical Titles (for example, average of eligible Title scores, with a minimum number of rated Titles).
- Rank by another catalog/community metric such as number of ratings, rated Titles or catalog activity.
- Introduce direct Artist ratings only if separately approved as a product capability.

Do not silently create ArtistRating or claim that a Title's score is an Artist score. If the Artist ranking derives from Title ratings, define how to treat Artists with different catalog sizes, unrated Titles, minimum evidence and ties. Genre-filtered Artist rankings should include only Titles matching the selected Genre context when calculating the candidate metric, if that approach is selected.

## 6. Dashboard and query architecture

- Use focused server-side aggregate/read-model queries in PostgreSQL/EF Core. Never load the full catalog into Blazor WebAssembly to calculate rankings or filters.
- Use lightweight CQRS and separate Vertical Slices for Artist, Title and Song search/ranking capabilities. Avoid a generic polymorphic ranking engine until repeated requirements justify one.
- Pagination is required for full result pages; Dashboard Top 10 queries return at most ten records.
- Filters, selected Genres, OR/AND mode, ranking metric and sort direction must be represented in stable query/navigation state and preserved during drill-down.
- Apply authorization consistently; public ranking exposes aggregate data, not voter identities.
- Do not persist Top 10 snapshots or denormalized ranking tables initially. Compute from current catalog and rating data; consider caching only after measured performance requires it.
- Dashboard live refresh follows the existing deferred PostgreSQL trigger/change-capture/SignalR architecture direction. No new refresh mechanism is designed here.

## 7. Open decisions

| Question | Current status |
|---|---|
| Title ranking formula | Open |
| Song ranking formula | Open |
| Minimum vote thresholds and tie-breaks | Open |
| Artist Top 10 metric | Open; no ArtistRating approved |
| Direct SongGenre tagging | Open |
| Genre multi-select default (OR or AND) | Open |
| Whether ranking metric can be user-selected | Open |
| Other query dimensions and per-type applicability | Open |

## 8. Implementation boundary

This document records the product/query capabilities and recommended semantics only. It does not authorize schema changes, EF entities, migrations, API contracts/endpoints, UI, persisted ranking tables, caches or rating-policy changes. Implement only after domain closure, database/API architecture, UI workflows and conventional CRUD sequencing gates are satisfied.

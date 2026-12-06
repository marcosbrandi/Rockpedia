# Catalog search, genre filters and rankings

**Status:** Genre-based catalog queries and the three Dashboard Top 10 lists are owner-requested capabilities. The owner has approved arithmetic average of assigned ratings as the ranking criterion for Artists, Titles and Songs, requires the contributing vote count to be displayed, and approved multi-Genre OR/AND semantics with OR as the default. The owner has also approved a configurable minimum-vote policy based on both registered RockPedia users and the global volume of current Title and Song votes, plus an unsaved-settings Top 10 preview in the administrative Rankings Settings page. Initial tier values are owner-approved; the deterministic tie-break order is also owner-approved. This is a domain/query design proposal, not implementation authorization.

## 1. Catalog queries and rankings

The public catalog must support both search/filtering and ranking. These are composable rather than mutually exclusive. A user may retrieve records matching selected criteria, including one or more musical Genres, and optionally order the result by a defined ranking metric.

Examples:
- Top 10 Titles tagged Heavy Metal.
- Top 10 Titles tagged Hard Rock or Progressive Rock.
- Top 10 Songs appearing on Titles tagged Classic Rock.
- Artists whose catalog includes Titles tagged Krautrock, ordered by a selected Artist-ranking metric.

The same filters should be usable in ordinary catalog lists without ranking. Ranking is an ordering/selection mode over a filtered result set.

## 2. Genre filtering semantics

The owner-approved direct classifications are TitleGenre and SongGenre: canonical Titles and canonical Songs each have zero or more Genre tags through separate associations.

Recommended query behavior:
- **Title queries:** filter directly through TitleGenre.
- **Artist queries:** include an Artist when one or more of its Titles match the selected Genre filters. Return the Artist once, not once per matching Title; matching Titles can be included as drill-down context.
- **Song direct queries:** filter through SongGenre when the user asks for the Song's own canonical Genre tags.
- **Song contextual queries:** separately allow filtering through TitleFormatSong → Title → TitleGenre to find Songs appearing on Titles tagged with a Genre. The Song remains one canonical result even if it appears in several matching Titles. This is contextual filtering, not an assertion that the Song itself has that Genre.
- Expose direct Song classification and "appears on a Title tagged with Genre" as distinct filter dimensions. Do not merge these meanings silently.

Multiple selected Genres need explicit selection semantics:
- **OR:** match at least one selected Genre.
- **AND:** match all selected Genres.
The owner has approved both modes, with **OR as the default** and AND available as an explicit alternative. The selected mode must be explicit in the query/API state and preserved in navigation, pagination and drill-down. With one selected Genre, OR and AND naturally produce the same result; with no selected Genre, no Genre predicate is applied.

Within one Genre filter dimension, OR means any selected tag and AND means every selected tag. Separate filter dimensions combine with AND: for example, a direct SongGenre filter and a contextual TitleGenre filter must both match if both are active. Do not collapse direct Song classification and Title-context classification into one Genre selection. Genre filters can be combined with other supported dimensions such as TitleType, Artist and release period as those query capabilities are finalized. Do not assume every dimension is available for every result type.

## 3. Dashboard — three Top 10 lists

The owner requested three distinct Top 10 lists on the home Dashboard:
1. **Top 10 Artists**
2. **Top 10 Titles**
3. **Top 10 Songs**

Each list must:
- Display a deterministic ordered set of up to ten distinct canonical records.
- Rank by the arithmetic average of the ratings assigned to the ranked entity, using the applicable rating population defined below.
- Display the average score and the exact number of votes contributing to that average for every result. Vote count is mandatory context, not an optional secondary detail.
- Calculate and sort using the unrounded average; presentation rounding must not change rank order.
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

The owner has approved the arithmetic average as the ranking criterion. For each Title, calculate the mean of its current Title ratings; for each Song, calculate the mean of its current Song ratings. VoteCount is the number of current rating records included in that exact average. Do not substitute a Bayesian/weighted score or use vote count as the primary ranking metric. The two-indicator configurable minimum-vote policy is owner-approved; exact tier values, tie-breaking and rating lifecycle remain open. Public aggregate data must expose AverageScore and VoteCount.

A Top 10 result must be deterministic. The final tie-break chain should be defined with the ranking formula (for example, ranking score, vote count, then stable canonical name/identifier), rather than relying on database row order.

## 5. Artist ranking — no Artist rating is implied

The current approved rating model contains Title and Song targets only. It does not approve an ArtistRating or direct user votes for Artists.

The Top 10 Artists ranking also uses arithmetic average, derived from the current Title ratings belonging to that Artist's eligible Titles. The Artist average is the arithmetic mean of the individual Title-rating records across those Titles (a pooled vote average), not an unweighted average of each Title's already-calculated average. The displayed Artist VoteCount is the total number of Title-rating records contributing to that pooled average. Titles with no votes contribute neither score nor vote count. Song ratings do not contribute to Artist ranking. This is an aggregate of ratings on the Artist's Titles, not a direct Artist rating; do not create ArtistRating or imply that users voted directly for the Artist.

When a Genre filter is active for an Artist ranking, calculate the Artist's score and vote count only from ratings on the Artist's Titles that match the selected Genre filter. Without a Genre filter, use all eligible rated Titles belonging to the Artist. Return each Artist once. This keeps the metric and its displayed VoteCount aligned with the filtered result set.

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
| Title ranking formula | Owner-approved: arithmetic average of current Title votes |
| Song ranking formula | Owner-approved: arithmetic average of current Song votes |
| Artist Top 10 metric | Owner-approved: pooled arithmetic average of current Title votes across the Artist's eligible Titles; no direct ArtistRating |
| Display of VoteCount | Owner-approved mandatory for every Top 10 result; count must match votes included in the displayed average |
| Minimum-vote policy | Owner-approved: configurable tiers require both minimum registered-user count and minimum global current-vote count; exact tier values remain open |
| Ranking tie-breaks | Owner-approved: unrounded AverageScore DESC, VoteCount DESC, canonical display name case-insensitive ASC, stable unique ID ASC |
| Direct SongGenre tagging | Owner-approved: optional, independent many-to-many classification on canonical Song |
| Genre multi-select semantics | Owner-approved: support OR and AND; OR is the default, AND is an explicit alternative |
| Whether ranking metric can be user-selected | Open |
| Other query dimensions and per-type applicability | Open |

## 8. Configurable minimum-vote eligibility

The owner approved determining the minimum votes required for an item to enter a Top 10 from two global community-size indicators:

1. The number of registered RockPedia users.
2. The global number of current ratings across canonical Titles and Songs.

The global vote total counts each current Title or Song Rating once. It does not count rating-history events, comments, reports or collection entries. The registered-user denominator is RockPedia's local registered-user population, not the population of the central Auth-Gateway shared across consumers.

The minimum-vote policy is configurable through **Administration → Settings → Rankings**. It is represented as ordered tiers. Each tier has a minimum registered-user count, a minimum global current-vote count and the resulting minimum VoteCount required for an individual ranked item. A tier applies only when both of its community thresholds are met; the highest qualifying tier determines the item threshold. The owner-approved initial defaults are listed below. Administrators may adjust them later through Settings.

The item-level threshold is checked against the exact VoteCount contributing to that item's average:
- Title: current ratings for that canonical Title.
- Song: current ratings for that canonical Song.
- Artist: current Title-rating records pooled across its eligible Titles, applying active filters before calculating both average and VoteCount. Song ratings never contribute to Artist ranking.

If fewer than ten items qualify, return fewer than ten; do not lower the threshold automatically to fill the list. The displayed VoteCount remains the exact contributing population.

## 9. Administrative Rankings Settings and Top 10 preview

The administrative Settings page must allow Administrators to edit ranking-eligibility tiers. It must also provide a preview of the three Top 10 lists using the values currently being edited, before those values are saved.

Preview behavior:
- Recalculate the Artist, Title and Song Top 10 results using the unsaved values in the editor.
- Use the same server-side ranking query/read-model logic, filters, eligibility rules and deterministic ordering as the public rankings. Do not implement a separate preview formula.
- Show AverageScore and VoteCount for every preview result; order by the full unrounded average.
- Explain the effective tier and minimum-vote threshold derived from the current global user and vote counts.
- Show how many candidate items are excluded for insufficient votes, separately for Artists, Titles and Songs.
- Compare the saved/current configuration results with the proposed unsaved configuration, identifying new entries, removed entries and position changes.
- Preview is read-only and must not persist settings, alter ratings, write ranking snapshots or change public rankings. Only an explicit Save Settings action persists the edited configuration.
- Recompute when an edited parameter changes. The server remains authoritative for current community counts and ranking data.

The preview is an administrative decision aid, not a separate ranking product. It must preserve the same Genre filters and OR/AND semantics when a preview is requested in a filtered context.

## 10. Deterministic Top 10 tie-break order

The owner approved the following ordering for all three Top 10 rankings:

1. **AverageScore descending**, using the full unrounded arithmetic average. Display rounding must never affect ordering.
2. **VoteCount descending** when the exact averages are equal. This is a confidence/evidence preference only; it does not change the average itself.
3. **Canonical display name ascending**, using case-insensitive comparison.
4. **Stable unique identifier ascending** as the final deterministic tie-break, ensuring repeatable pagination and preview/public result consistency even if names are equal.

Apply the same order in public rankings, administrative previews and saved-versus-proposed comparisons. The exact database collation/comparison implementation must be chosen and verified for PostgreSQL during query design; the semantic requirement is case-insensitive ascending name order. No additional score weighting or confidence adjustment is implied.


## 11. Administrator-facing explanation for Rankings Settings

The **Administration → Settings → Rankings** page must include the following explanatory content near the tier editor. It is approved user-facing guidance, not merely internal documentation.

### How ranking eligibility works

The Top 10 rankings for Artists, Titles and Songs use minimum participation requirements so that a small number of votes does not produce a misleading ranking. Administrators configure these requirements globally for all three rankings.

### Community indicators

The system considers two independent indicators:

- **Registered users:** the total number of accounts registered in RockPedia.
- **Global votes:** the total number of current ratings recorded for canonical Titles and Songs.

Each current rating counts once. Changing an existing rating does not create an additional vote. Rating-history events, comments, reports and personal collection entries are not included. The user count is local to RockPedia; it does not include every identity registered in Auth-Gateway.

### Configure the tiers

Each ordered tier defines three values:

- **Minimum registered users:** the minimum RockPedia user population required for the tier.
- **Minimum global votes:** the minimum current Title and Song ratings required for the tier.
- **Minimum votes per item:** the number of contributing votes an individual ranked item must have to qualify.

Both community thresholds must be reached. The system automatically selects the highest tier for which both thresholds are satisfied. The per-item minimum from that tier is then applied to each candidate. Tier values should increase progressively so that higher tiers represent a larger and more active community. The exact initial defaults are a separate configuration decision and are not prescribed by this explanatory text.


### Owner-approved initial tier defaults

| Tier | Minimum registered users | Minimum global current votes | Minimum votes per ranked item |
|---|---:|---:|---:|
| 1 — Initial | 0 | 0 | 1 |
| 2 | 50 | 100 | 2 |
| 3 | 200 | 500 | 3 |
| 4 | 500 | 1,500 | 5 |
| 5 | 1,000 | 5,000 | 10 |

These are the initial values to seed when the Settings capability is implemented. They are defaults, not fixed limits: Administrators may revise them in the Rankings Settings page. Both global thresholds must be met to activate a tier, and the highest qualifying tier applies. For example, 600 registered users and 1,200 global votes activate Tier 3, not Tier 4, because the global-vote requirement for Tier 4 has not been reached.

### How votes are counted for each ranking

- **Top 10 Titles:** current ratings for that canonical Title.
- **Top 10 Songs:** current ratings for that canonical Song.
- **Top 10 Artists:** current Title-rating records pooled across the Artist's eligible Titles. Song ratings are never included. When filters are active, only votes from Titles matching those filters contribute to both the average and VoteCount.

The ranking score is the arithmetic average on the 1–5 scale. Only items meeting the selected tier's per-item minimum are eligible. If fewer than ten items qualify, the ranking shows fewer than ten; the system never lowers the threshold just to fill the list.

### Preview before saving

Use **Preview** to see the three Top 10 lists calculated with the unsaved values currently being edited. The preview uses the same server-side ranking rules as the public rankings and shows the effective tier, minimum-vote threshold, AverageScore, VoteCount and the number of items excluded for insufficient votes. It also compares the saved results with the proposed results, identifying new entries, removals and position changes.

Preview is read-only: it does not save settings, change ratings or alter public rankings. Changes take effect only after **Save Settings**.

## 12. Implementation boundary

This document records the product/query capabilities and recommended semantics only. It does not authorize schema changes, EF entities, migrations, API contracts/endpoints, UI, persisted ranking tables, caches or rating-policy changes. Implement only after domain closure, database/API architecture, UI workflows and conventional CRUD sequencing gates are satisfied.

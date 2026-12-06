# Ratings and Personal Collection — Domain Decision Proposal

**Status:** Title and Song rating targets/cardinalities owner-approved; remaining voting lifecycle and ranking policies proposed or open. No schema or implementation authorization  
**Date:** 2026-12-04  
**Authority:** the owner-defined Rockpedia product baseline in [Product Concept Assessment](product-concept-assessment.md).

This document separates three user-facing concepts: public numeric voting, public community comments, and a private personal catalog/collection. The Title and Song rating identities/cardinalities and the existence/scope of community comments are owner-approved. Other recommendations remain proposed until explicitly approved.

## 1. Product baseline (already accepted)

- Registered users may rate encyclopedia Albums, Singles and EPs with an integer score from 1 to 5; each vote targets the canonical Title.
- Registered users may also rate canonical Songs in the V1 studio catalog with an integer score from 1 to 5; each vote targets the canonical Song.
- Title and Song votes contribute to separate public rankings.
- Registered users may add eligible encyclopedia Titles associated with an Artist to their personal collection, including Albums, Singles and EPs, and use CRUD operations to maintain their own collection entries.
- Rating and collection membership are independent: neither operation implies the other.
- Ordinary users do not create or edit encyclopedia records.
- Owner clarification: collection is not restricted to Albums. It supports any eligible Artist-associated TitleType, explicitly including Album, Single and EP.
- Registered users may add public user-authored comments about a specific Artist, canonical Title or canonical Song. Comments are independent of ratings and do not modify shared catalog data.
- Separately, **owner-approved personal collection metadata** includes a user-authored Observations/Comments field on each collection entry; it is private collection data and is not a community comment.

## 2. The identity question: Title or Release?

The existing source schema attaches Rating and UserCollection to Release. The target product needs an explicit decision because Title and Release represent different things:

- **Title** is the canonical encyclopedia work, e.g. the album *Machine Head*.
- **Release** is a concrete edition/publication of that Title, e.g. a particular country, year, label or format edition.

### Rating alternatives

**Option A — rate a canonical Title (recommended)**

One current rating per user per eligible Title. **Owner-approved:** the public ranking is calculated per canonical Title, so different Formats and Release editions of the same Album, Single or EP contribute to one score.

Advantages:
- Matches the product language: users rate an album, single or EP as a catalog work.
- Avoids splitting votes across CD, LP, digital and regional editions.
- Makes the public ranking understandable and stable.
- Allows a user to change their current score without creating another vote.

Consequences:
- Rating references TitleId, not ReleaseId.
- Eligibility is determined by the Title's catalog type: Album, Single or EP.
- A Title with several Releases still has one current rating per user.
- Release-specific listening/edition ratings are not represented.

**Option B — rate a concrete Release**

One current rating per user per Release, as in the source schema.

Advantages:
- A vote can refer to the exact edition the user heard or owns.
- Edition-specific differences can be reflected.

Consequences:
- The same user can rate multiple editions of one Title unless an additional rule prevents it.
- Public ranking must decide whether to rank Releases or aggregate their votes to Title.
- Edition discovery and duplicate editions can fragment votes.

**Option C — rate Title, with optional edition context**

The score belongs to Title, while the user may optionally indicate which Release they listened to.

Advantages:
- Preserves one public score per canonical work while retaining edition context.

Consequences:
- More complex validation and UX.
- The selected Release must belong to the rated Title.
- Edition context must not accidentally create multiple votes.

### Recommendation

Choose **Option A** for the first release. The stated product is a ranking of albums, singles and EPs, not a ranking of pressings or editions. If edition context becomes important, it can be added independently without changing the meaning of the public score.

## 3. Rating cardinality and lifecycle

Recommended initial rule:
- One current Rating per (ApplicationUserId, TitleId).
- A user may update their score; update replaces the current score.
- Score is an integer in the inclusive range 1–5.
- Deleting a user's rating removes their contribution from the current aggregate.
- No review/comment text is stored on the Rating record. Public community comments are a separate owner-approved capability; moderation policy remains open.
- The API derives the user identity from the validated Credentials (iss, sub) mapping; never accept an authoritative user ID from the request body.
- The public aggregate should expose at least vote count and average score. Ranking tie-break and minimum-vote rules remain separate product decisions.

A rating-history/audit trail is a separate concern. Do not introduce immutable vote history unless audit, abuse prevention or analytics requirements justify it. If history is retained, it must not be confused with multiple active votes.

### Owner-approved V1 rating identity and recommended behavior

- The Rating belongs to the canonical `Title`, not a concrete `Release`; editions and Formats share the same vote identity.
- Enforce one current Rating per `(ApplicationUserId, TitleId)`. Creating when none exists adds the vote; submitting a new score for an existing vote updates that same row rather than creating vote history.
- Score is an integer from 1 through 5. The server derives the local user from the authenticated `(iss, sub)` identity mapping; the client never supplies an authoritative user ID.
- Removing a Rating withdraws the user's current contribution. The Rating record itself stores no comment/review text; community comments are a separate capability and data concern.
- Public aggregate read models should expose at least `VoteCount` and `AverageScore`. Calculate these from current ratings in PostgreSQL; do not persist a denormalized aggregate until measured performance justifies it.
- The owner has approved arithmetic average as the ranking score for Title and Song Top 10 lists. Every ranked result must display both `AverageScore` and the `VoteCount` contributing to that average. The two-indicator configurable minimum-vote policy is owner-approved; exact tier values and tie-breaking remain open.

### Ranking questions still open

1. Minimum number of votes before an item appears in the ranked list remains open.
2. Tie-breaking remains open; sorting must be deterministic and must use the unrounded arithmetic average as the primary metric.
3. Rankings may be global or filtered by supported dimensions such as type, decade, Genre or Artist; applicability is defined in the catalog query/ranking design.
4. Whether users may remove/change a vote at any time, or whether rate limits/cooldowns apply, remains open.

These affect presentation and ranking queries, but do not require changing the proposed Title-level rating identity.

### Song rating identity — owner-approved

- A Song rating belongs to the canonical `Song`, not to a Title, TitleFormat or Release appearance.
- Enforce one current rating per `(ApplicationUserId, SongId)`.
- Score is an integer from 1 through 5.
- If the same canonical Song appears in an Album and a Single, or in multiple Formats or Release editions, the user still has one Song rating. These appearances do not create additional rating slots.
- Song ratings are independent of Title ratings: a user's rating of an Album does not rate its Songs, and rating a Song does not rate the Album or Single containing it.
- V1 eligibility is limited to canonical Songs included in the studio catalog. Live/alternate recording-specific ratings are outside V1; there is no Recording-level rating target.
- The exact persistence shape (one shared Rating table with enforceable target constraints versus separate Title/Song rating records) is an implementation/schema decision and is not approved here.

### Song ranking questions still open

The Song ranking uses the approved canonical Song identity and the owner-approved arithmetic average of current Song ratings. Every Song Top 10 result must display the number of current Song votes contributing to its average. Exact minimum-vote tier values, tie-break, filters and vote update/removal policy remain open.



## 3A. Public community comments — owner-approved capability

- An authenticated registered user may publish a user-authored comment about a specific canonical `Artist`, `Title` or `Song`.
- Comments are separate from numeric Ratings: a comment does not create/change a vote, contribute to an average, or affect Top 10 rankings. A user may comment without voting, and voting does not require a comment.
- Comments are public community content associated with the referenced catalog item. They do not modify the Artist, Title or Song record and are not administrator-curated encyclopedia facts.
- Comments are also separate from private CollectionEntry `Observations/Comments`; the latter remain visible only within the user's own collection.
- The product calls for a separate comments list for each Artist, Title and Song, rather than embedding comment text in Rating or catalog entities.
- The server derives the author from the authenticated local user mapped from `(iss, sub)`; clients must not choose another author identity.
- Enforce at most one current comment per `(ApplicationUserId, target item)` for each target type (Artist, Title or Song). The same user may comment on different items and target types.
- The author may edit or delete their own comment. Deletion removes it from the public list; whether deletion is hard or soft and whether deleted comments are retained for moderation/audit are implementation/policy details.
- Users may report a comment. Administrators have moderation capability, including review and removal/hiding of reported or otherwise inappropriate comments. Exact report reasons, moderation states/actions, notification and appeal process remain open.
- Comment text must have a defined maximum length; the numeric limit and any formatting/markup rules remain open.
- Each item has a separately paginated comments list with a defined ordering. Default sort (e.g. newest first), page size, allowed sort options and pagination contract remain open.
- Rate limiting, retention and audit policy remain open.
- The persistence shape must preserve explicit target integrity for Artist, Title and Song; do not assume a generic unconstrained polymorphic `EntityType + EntityId` design without evaluating referential integrity.
## 4. Personal collection: Title or Release?

### Option A — a personal catalog of canonical Titles (recommended)

One collection membership per (ApplicationUserId, TitleId), for any eligible Artist-associated TitleType.

- CollectionEntry references the canonical Title, not a concrete Release/edition.
- The user can create/add, read, update and delete their own collection entries through user-scoped CRUD resources.
- Collection CRUD changes only the user's collection data; it never changes shared encyclopedia/catalog records.
- Each collection entry has an optional free-text `Observations`/`Comments` field, maintained through the entry's Update operation. It belongs to that user's collection entry and does not modify the shared Title. Maximum length and other validation constraints remain open.
- The same album is listed once, regardless of how many editions the user owns.
- Collection membership is private to the owner by default.

This supports collecting an Artist's works across different catalog types while avoiding edition-level physical inventory.

### Option B — collection of concrete Releases

One entry references a Release.

- Users can distinguish which edition they own.
- Multiple editions of the same Album may be recorded.
- Format and edition metadata come from the catalog Release.

This is useful for a discography/inventory application, but is more detailed than the current baseline.

### Option C — physical inventory with copies

A collection contains one or more owned-copy records, each with optional format, condition, acquisition date, location, notes and other metadata.

This is a substantially larger product capability and should not be inferred from the legacy UserCollection columns.

### Recommendation

Choose **Option A** for the first release. It is a private list of canonical Titles associated with Artists, including Albums, Singles and EPs (and other TitleTypes explicitly enabled by the catalog policy). Include the owner-approved user-authored `Observations`/`Comments` text on each entry. Do not infer physical-copy fields such as Format, Condition or copy-count from the legacy schema.

## 5. Privacy, authorization and lifecycle

Recommended safeguards:
- Only an authenticated user can create, update or remove their own Rating and CollectionEntry. Community-comment authoring is also authenticated and author identity is server-derived.
- A user cannot submit another user's identifier to act on their behalf.
- Public ranking exposes aggregates, not the identity or individual vote of each voter, unless a separate public-profile feature is approved.
- Collection entries are private by default; public sharing is outside the baseline.
- Collection CRUD must derive the owner from the authenticated principal and must not trust a client-supplied ApplicationUserId. Every read/update/delete must be scoped to that owner.
- Catalog deletion/archival must not silently cascade-delete user data. Define a catalog archival policy and preserve referential integrity.
- Title ratings apply only to Title types Album, Single and EP. Song ratings apply to canonical Songs in the V1 studio catalog.
- Collection entries apply to eligible Artist-associated Title types; Album, Single and EP are explicitly included. Eligibility for additional TitleTypes is a catalog/product policy.
- Enforce invariants in the Application/domain layer and database constraints where applicable; UI controls are not security boundaries.

## 6. Proposed conceptual model

    ApplicationUser
      ├── TitleRating (0..1 per eligible Title)
      │     └── Title (Album | Single | EP)
      ├── SongRating (0..1 per eligible Song)
      │     └── Song (V1 studio catalog)
      ├── CommunityComment (public comment on one Artist, Title or Song)
      │     └── one explicit catalog target
      └── CollectionEntry (0..1 per eligible Title)
            └── Title (Album | Single | EP | other eligible type)

The ApplicationUser is local to Rockpedia and mapped from a validated Credentials (iss, sub) identity. Credentials does not own catalog ratings or collections.

## 7. Decision register

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| RC-01 | Rating target | Canonical Title; one current rating per `(ApplicationUserId, TitleId)`, independent of Format and Release edition | Owner-approved |
| RC-02 | Title rating cardinality | One current rating per user per Title | Owner-approved |
| RC-03 | Rating score | Integer 1–5 | Baseline |
| RC-04 | Text on Rating | No review/comment text is stored in Rating; public comments are a separate capability | Owner-approved separation |
| RC-05 | Collection target | Canonical Title for any eligible Artist-associated TitleType (Album, Single, EP at minimum) | Owner clarified; target recommendation updated |
| RC-06 | Collection cardinality | One membership per user per eligible Title | Proposed |
| RC-14 | Personal collection operations | Authenticated users can create, read, update and delete their own collection entries; no catalog write access | Owner-approved |
| RC-15 | Collection entry metadata | Optional user-authored free-text Observations/Comments field; Update maintains it; validation limits remain open | Owner-approved (field); validation open |
| RC-16 | Public community comments | One current comment per user/item; author can edit/delete; users can report; admins can moderate; lists are ordered and paginated with bounded text | Owner-approved behavior; exact limits, ordering and workflow details open |
| RC-07 | Physical copy inventory | Defer | Proposed |
| RC-08 | Collection privacy | Private by default | Proposed |
| RC-09 | Ranking formula and tie-break | Define separately | Open |
| RC-10 | Rating history and cooldown | Define only if required | Open |
| RC-11 | Song rating target/cardinality | Canonical Song; one current rating per `(ApplicationUserId, SongId)`, independent of Title/Format/Release appearance | Owner-approved |
| RC-12 | Song rating score | Integer 1–5 | Owner-approved |
| RC-13 | Song ranking formula and eligibility details | Define ranking formula, minimum votes, tie-break and filters; V1 Song eligibility is studio catalog | Open |

## 8. Implementation gate

The owner has approved the Title and Song rating targets/cardinalities and the 1–5 score range, authenticated user-owned collection CRUD and its optional private Observations/Comments field, plus public user-authored comments on Artist, Title and Song. Do not create EF entities, database constraints, migrations, endpoints or UI yet: vote update/removal lifecycle, comment text maximum/formatting, default ordering/page size, moderation workflow details and retention/audit policy, ranking minimum-vote thresholds/tie-breaks/filters, and remaining collection-field validation details still require definition. This proposal intentionally does not alter source data or claim that the legacy Release-based model is correct for the target product.


## 9. Dashboard Top 10 rankings and Artist ranking boundary

The owner requested three separate Top 10 Dashboard lists: Artists, Titles and Songs. Title and Song rankings use their already approved canonical rating targets and one-current-rating-per-user cardinalities. The arithmetic-average ranking metric, configurable two-indicator minimum-vote policy and deterministic tie-break order are owner-approved; exact threshold tier values remain open.

No Artist rating target or ArtistRating model has been approved. The Top 10 Artists capability is required, but its metric remains open. A derived Artist score from its associated Title ratings is a candidate only; it must define treatment of catalog size, unrated Titles, vote volume and minimum evidence. Do not reinterpret Title ratings as direct Artist ratings.

Rankings may be combined with Genre and other catalog filters. Genre query semantics and the detailed read-model approach are documented in [Catalog search, Genre filters and rankings](catalog-search-and-rankings.md). No persisted ranking table or denormalized score is approved.


## Artist Top 10 — owner-approved derived metric

There is no direct Artist rating in the approved rating model. The owner has approved arithmetic average as the criterion for the Top 10 Artists list. Calculate it as the pooled arithmetic mean of all current Title-rating records across the Artist's eligible Titles; do not average the per-Title averages equally. Display `VoteCount` as the total number of Title-rating records contributing to the Artist average. Titles with no votes contribute neither score nor count, and Song ratings do not contribute to Artist ranking. This remains an aggregate of ratings assigned to Titles, not a direct Artist vote or an `ArtistRating` entity.

When the Artist ranking is filtered by Genre, include only votes belonging to Titles matching the selected Genre filter in both the average and VoteCount. Without a Genre filter, include all eligible rated Titles of the Artist. The configurable minimum-vote policy is owner-approved; exact tier values remain open. The tie-break order is owner-approved: unrounded AverageScore descending, VoteCount descending, case-insensitive canonical display name ascending, then stable unique ID ascending.


Public community comments, comment reports and reports of potentially incorrect catalog information are separate from numeric Ratings and personal collection observations. Their current relational design proposal is documented in [Community Comments and Catalog Reports](community-comments-and-catalog-reports.md); no Rating review-text field is reintroduced.


## 10. Configurable ranking eligibility and administrative preview — owner-approved capability

The owner approved a configurable minimum-vote policy for the Artist, Title and Song Top 10 lists. The policy must consider both the number of registered RockPedia users and the global volume of current votes. The global vote total is the sum of current ratings on canonical Titles and canonical Songs; it excludes rating-history events, comments, reports and collection entries. It is a RockPedia-local community measure, not a count of all identities in Auth-Gateway.

The policy is managed by Administrators in **Administration → Settings → Rankings** through ordered tiers. Each tier specifies minimum registered users, minimum global current votes and the minimum VoteCount required for an individual ranked item. Both community thresholds must be met for a tier to apply; the highest qualifying tier determines the item threshold. Exact tier boundaries and values remain open. A list may contain fewer than ten items if fewer than ten meet the threshold; the system must not relax the threshold automatically.

The item VoteCount is always the exact population contributing to AverageScore. For Artist, it is the pooled current Title-rating count across eligible Titles after active filters; for Title and Song it is the corresponding canonical item's current rating count. Song ratings do not contribute to Artist ranking.

The Rankings Settings page must provide an unsaved-configuration preview of all three Top 10 lists. It must use the same server-side query/read-model logic and ranking rules as public results; show unrounded ordering, AverageScore and VoteCount; explain the active threshold and excluded-item counts; and compare saved/current results with proposed results, including additions, removals and position changes. Editing settings and previewing must not persist anything or mutate ratings/public rankings. Only explicit Save Settings persists the new configuration. The tie-break policy is owner-approved: unrounded AverageScore descending, VoteCount descending, case-insensitive canonical display name ascending, then stable unique ID ascending.

This is a product/workflow requirement only. It does not authorize Settings entities, schema, migrations, API endpoints, ranking implementation or UI before the normal architecture and implementation gates.

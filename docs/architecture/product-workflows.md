# Product workflows and capability mapping

Status: **Design analysis**
Date: 2026-12-04
Authority: the owner-defined baseline in [product concept assessment](product-concept-assessment.md).

This document maps the agreed product behavior to the current source implementation. It separates observed behavior from baseline requirements, recommendations and unresolved decisions. It is not an implementation specification or authorization to change the database.

## 1. Status vocabulary

- **Observed** — directly present in inspected source code, schema, endpoint or UI.
- **Baseline** — explicitly defined by the product owner.
- **Proposed** — a design recommendation, not yet an approved domain decision.
- **Open** — requires a deliberate decision before implementation.

## 2. Main product areas

Rockpedia has three related but distinct areas:

1. **Encyclopedia:** shared catalog information maintained by administrators and readable by everyone.
2. **Personal collection:** a registered user's own selection of eligible Artist-associated Titles already in the encyclopedia, including Albums, Singles and EPs.
3. **Community interaction:** separate public rankings derived from registered users' 1–5 votes for canonical Titles and Songs, plus public user-authored comments on Artists, Titles and Songs.

A user's rating does not add an item to their collection. Adding a Title to a collection does not create a rating. Comments are independent of both ratings and private collection observations.

## 3. User workflows

### 3.1 Anonymous visitor — explore the encyclopedia

**Baseline**
1. Open the public application without signing in or creating an account.
2. Open the home dashboard and inspect catalog statistics and breakdowns.
3. Select a statistic or chart segment to drill down into the corresponding filtered records.
4. Browse artists and their catalog titles.
5. Open a title to inspect its songs and available releases.
6. Open a release to inspect its edition-specific tracklist and metadata.
7. Consult people entries and their documented involvement with artists or musical works.
8. Search the catalog by canonical Artist/Person names or their registered aliases; alias matches open the existing canonical record rather than creating or suggesting a separate identity. Alias collision handling and candidate presentation remain search-design details.

**Observed in the source**
- Artist, Title, Song, Release, TitleSong and Track read endpoints exist.
- Basic artist/title/song/release pages exist.
- Release detail can show tracks.
- No dashboard, purpose-built aggregate endpoints, public ranking page, people catalog, or complete search/filter workflow was found.
- Some list endpoints load complete collections and related entities rather than providing a deliberate paged/read-model contract.

**Gap**
The existing UI is a CRUD-oriented prototype. It is not yet the public read-first encyclopedia experience in the baseline.

### 3.2 Registered user — rate an encyclopedia item

**Baseline**
1. Sign in through the Auth-Gateway identity platform using the RockPedia-owned BFF.
2. Open an eligible Album, Single or EP, or a Song in the V1 studio catalog.
3. Submit a score from 1 to 5 for the selected Title or Song.
4. See the score reflected in the corresponding public aggregate ranking.
5. Title and Song ratings are independent; rating a Title does not rate its Songs, and rating a Song does not rate its Titles.

**Observed in the source**
- Rating stores ReleaseId, UserId and Score; the API validates Score between 1 and 5.
- EF configuration defines a unique index on (ReleaseId, UserId). This means one current rating per user per concrete Release in the current schema; it is not an absent uniqueness rule.
- The endpoint accepts UserId from the submitted Rating body rather than deriving it from a validated authenticated identity.
- Read endpoints expose ratings without user scoping.
- A basic ratings CRUD page exists, including a Review field.
- No aggregate ranking calculation or public ranking page was found.

**Owner-approved rating identities**
- **Title:** canonical Title, one current vote per `(ApplicationUserId, TitleId)`, so editions/formats do not split the ranking.
- **Song:** canonical Song, one current vote per `(ApplicationUserId, SongId)`, even when the Song appears in multiple Titles, Formats or Releases.
- Title and Song ratings are independent and feed separate rankings.

**Open**
- What initial values should be used for the configurable minimum-vote tiers? The arithmetic-average metric and tie-break order are owner-approved.
- Can a user remove a vote, or only change it?
- Are rankings separated by item type, genre, period or other dimensions?

**Proposed**
Use one current vote per user per canonical Title or canonical Song, according to the selected ranking. Keep Title and Song aggregates separate. Rank by unrounded arithmetic average descending, then VoteCount descending, case-insensitive canonical display name ascending, and stable unique ID ascending. Minimum-vote eligibility uses configurable tiers requiring both minimum registered RockPedia users and minimum global current Title+Song votes; exact tier values remain open. Vote update/removal lifecycle remains to be specified. No implementation is authorized by these domain approvals alone.


### 3.3 Registered user — publish and consult community comments

**Baseline**
1. Authenticate through Auth-Gateway using the RockPedia-owned BFF.
2. Open an Artist, Title or Song detail page.
3. Add a user-authored comment about that specific catalog item.
4. Consult the separate comments list associated with that Artist, Title or Song.

Comments are public community content, not canonical catalog edits. They do not change the item's data, create or alter a numeric Rating, or contribute to any ranking. A user may comment without voting. The private Observations/Comments field on a CollectionEntry remains separate and is not part of this public list.

**Owner-approved**
- Registered users may add public comments to Artist, Title and Song.
- Each item has a separate list of associated comments.
- Author identity is derived server-side from the authenticated local user mapped from `(iss, sub)`; a client cannot post as another user.
- Ordinary users gain no permission to edit shared Artist, Title or Song catalog data.

**Open**
- Enforce one current comment per `(ApplicationUserId, target item)`; the same user may comment on multiple items.
- Authors may edit/delete their own comments. Deletion visibility/retention and behavior when an account is disabled/deleted need policy detail.
- Comments have a maximum text length, ordered lists and pagination. Exact character limit, formatting, default sort, page size and rate limits remain open.
- Users may report comments; Administrators may review and moderate/remove them. Exact moderation states, report reasons, notifications, appeals, retention and audit policy remain open.
- Exact FK-backed relational persistence shape for the three target types remains open.

No implementation is authorized by this capability decision alone.

### 3.4 Registered user — maintain a personal catalog/collection

**Baseline**
1. Authenticate through Auth-Gateway using the RockPedia-owned BFF.
2. Browse the encyclopedia and select an eligible Title already in the catalog.
3. Add that Title to the user's personal collection.
4. Read/list and inspect the user's own collection.
5. Update the user-maintained data associated with their collection entries through collection CRUD operations, including the optional Observations/Comments text for each Title.
6. Remove a Title from the collection without deleting or modifying the encyclopedia record.

The collection CRUD boundary is strictly user-owned: a user may create, read, update and delete only their own collection entries. These operations do not grant permission to create or edit canonical Artist, Title, Song or Release data. Collection membership is independent of rating. The Observations/Comments text is part of the user's collection entry, is maintained through Update, and never changes the shared catalog Title or another user's entry.

**Observed in the source**
- UserCollection stores UserId and ReleaseId plus optional Format, Condition and Notes.
- CRUD endpoints exist.
- Collection reads are not scoped to the current user.
- UserId is accepted from the request body; no validated principal ownership check was found.
- No verified “my collection” workflow or duplicate policy exists.
- No unique constraint was found for collection entries.

**Owner-approved**
- A registered user can add eligible catalog Titles to their personal collection and use CRUD operations to maintain their own collection data.
- Each collection entry includes an optional user-authored free-text Observations/Comments field; Update is used to maintain this text.
- CRUD applies to the user's collection records, not to shared encyclopedia/catalog entities.

**Open**
- What validation limits (for example, maximum text length) should apply to the owner-approved optional Observations/Comments field?
- Does the collection remain a simple personal catalog/list, or should it represent owned physical copies?
- If a user has two copies, should they be two entries? Are Format, Condition and Notes needed?

**Proposed**
Use canonical Title as the collection target for any eligible Artist-associated TitleType (Album, Single, EP at minimum). Expose user-scoped CRUD for collection entries. One membership per user per Title remains the proposed duplicate policy. The Observations/Comments text field is owner-approved; its maximum length and other validation constraints remain open. Other entry metadata and whether physical-copy inventory/multiple copies are supported remain open; do not infer Format, Condition or copy-count fields until specified.

### 3.6 Registered user — report potentially incorrect encyclopedia information

**Baseline**
1. Open an Artist, Person, Title, Song or another shared encyclopedia record.
2. Use the report-incorrect-information action associated with that record.
3. Submit an alert describing what appears to be incorrect.
4. Administrators receive the report for review and decide whether the canonical catalog information needs correction.

**Owner-approved**
- Registered ordinary users can alert Administrators about potentially incorrect information in shared encyclopedia records.
- This is a report/suggestion for administrative review, not an edit request that automatically changes the catalog. Only Administrators may change canonical records.
- This capability is distinct from reporting an inappropriate community comment. The two report purposes must not be conflated.

**Open**
- Exact report fields (e.g. specific field/relationship, explanation, suggested value and optional supporting Source/URL).
- Whether reports can be anonymous (default assumption: authenticated registered user, consistent with ordinary-user capabilities).
- Duplicate-report handling, report status and lifecycle, user visibility of progress/outcome, notifications, rate limits, retention and audit.
- Whether the same moderation/reporting administration surface can host both report types while preserving their distinct target and workflow semantics.

No automatic catalog mutation or implementation is authorized by this capability decision alone.

### 3.5 Administrator — maintain the encyclopedia and research policy

**Baseline**
1. Authenticate as an administrator.
2. Create, edit and delete encyclopedia records.
3. Maintain artists, titles, songs, releases and the people/credits catalog as those capabilities are defined.
4. Ensure that user ratings and collection entries do not accidentally become catalog-editing permissions.
5. Maintain and refine the normative Markdown research criteria and workflow documents in the version-controlled repository. Criteria changes are administrator-governed and reviewable; ordinary users cannot edit these files or change research policy.

**Observed in the source**
- CRUD endpoints and UI forms exist for artists, titles, songs and releases.
- No effective authentication or role authorization was found on those write endpoints.
- The current UI exposes write controls without a visitor/registered/admin boundary.
- Artist/title/song delete operations use hard deletion; release delete is a soft delete.
- Referential delete behaviors differ by relationship and need a deliberate policy.

**Gap**
The current implementation does not satisfy the administrator-only maintenance requirement. Hiding UI controls alone is not authorization; enforcement must be on the API and data-access boundary.

**Proposed**
Use Rockpedia-local authorization roles/permissions based on the validated Auth-Gateway subject. Auth-Gateway authenticates; Rockpedia authorizes encyclopedia maintenance. Keep the policy centralized and test every write use case at the API/application boundary. This Administrator-only boundary applies to all shared catalog CRUD, including bibliographic Sources and Evidence, and to any future research-policy maintenance workflow. Only Administrators may refine the normative Markdown criteria in the repository; no in-app editor is implied. Ordinary users may vote, publish their own community comments, report potentially incorrect encyclopedia information and maintain their own personal collections, in addition to read access. Comments and correction reports are user-generated content/workflow inputs, not shared canonical catalog CRUD.

### Person maintenance form — administrator workflow

**Baseline behavior:**

The Person form uses a **“Solo Artist?”** checkbox to express the optional `Person.ArtistId` relationship.

1. Enter the person's `BirthName` and other approved Person fields.
2. If **Solo Artist?** is checked, display a required artist/public-name field.
3. On creation, save the Person and create the linked Artist automatically; assign the newly generated `Artist.Id` to `Person.ArtistId`.
**Proposed edit safeguards:** when editing an existing linked Person, initialize the checkbox as checked and load its `Artist.Name`; saving a name change updates the linked Artist. If the checkbox is cleared, unlink the Person only and do not automatically delete the Artist, which may be referenced elsewhere. Deletion should be a separate administrator operation with reference checks.
6. The Person/Artist creation and relationship assignment must be atomic. Validation or persistence failure must not leave orphaned or partially saved records.

This is a UI convenience backed by a server-side application invariant. Hiding or showing fields in Blazor is not sufficient validation; the application use case must enforce the required artist name and transaction boundary.

## 4. Catalog navigation and relationship map

The existing source suggests this navigation spine:

```text
Artist
  └── Title (canonical Album / Single / EP concept)
        └── TitleFormat (Title + Format, e.g. CD or LP)
              ├── TitleFormatSong (Songs belonging to this TitleFormat)
              └── Release (concrete edition of this TitleFormat)
                    └── Track (actual Song occurrence and position on that Release)
                          └── Song (canonical Song identity, reusable across Titles)
```

The following distinctions must remain explicit:

- **Artist** is a credited musical act (band, solo act or project).
- **Person** is an individual human being with **BirthName**. A solo performer has a Person record whose optional `ArtistId` points to a distinct individual/solo Artist identity; the public/stage name is stored in that Artist record's `Name` field. Band participation is represented separately through a membership association. The RockLib-V1 Person model is only a basic biography seed; Rockpedia currently has no Person domain entity.
- **Person.ArtistId** optionally identifies the Person's individual/solo Artist identity; it does not represent band membership.
- **Membership** is a separate association describing a person's relationship with a band/Artist over time. It is not the same as a recording credit.
- **Credit/participation** identifies who performed, wrote, produced or otherwise contributed to a particular catalog object.
- **Title** is the canonical catalog identity; **Release** is a concrete publication/edition.
- **TitleFormatSong** defines Song membership for one Title + Format; **Track** is the actual sequence on a specific Release.

**Open:** exact credit roles, which catalog objects accept credits, how collaborations and compilations work, and whether Song needs a separate Recording concept. See [Artist Membership and Musical Credits](artist-membership-and-credits.md) for the detailed relational design proposal and [Title, Release, Song and Recording](title-release-song-recording.md) for the catalog identity and versioning alternatives.

## 4A. Catalog search, Genre filters and ranking

The owner requested composable catalog queries by one or more Genres and/or ranking order, plus three independent Top 10 lists on the home Dashboard: Artists, Titles and Songs. The detailed query model is documented in [Catalog search, Genre filters and rankings](catalog-search-and-rankings.md).

- A query may filter by Genre without ranking, rank an unfiltered set, or combine Genre and other supported filters with a ranking metric.
- Title Genre filtering uses the owner-approved TitleGenre association. Artist filtering by Genre is contextual through matching Titles. Until SongGenre is approved, Song Genre filtering is contextual through Titles containing the Song; it must not be represented as intrinsic Song classification.
- The Dashboard must show separate Top 10 Artists, Top 10 Titles and Top 10 Songs lists. Each is a server-side query/read model, links to detail, and supports drill-down preserving filters and ranking context.
- Title and Song rankings use their owner-approved canonical rating identities and arithmetic average. All three Top 10 lists share the approved tie-break order: unrounded average DESC, VoteCount DESC, case-insensitive canonical name ASC, stable unique ID ASC. Minimum-vote policy uses configurable user-count and global-current-vote tiers; exact tier values remain open.
- Artist ranking metric remains open. No direct Artist rating or ArtistRating model is approved. A possible derived score from associated Title ratings must be explicitly defined before use.
- Multiple selected Genre semantics (OR/AND) remain open.

This is a product/query capability definition only; no query endpoint, ranking persistence, cache or UI is implemented.

## 5. Dashboard and drill-down workflow

**Baseline**
The home page is a statistics dashboard over the encyclopedia. Aggregate values and breakdowns must link to the records represented by those values.

**Proposed initial information architecture**
- Summary cards: Artists, People, Albums, Singles, EPs, Songs and Releases.
- Breakdown views: titles by decade, genre and artist; releases by format and period.
- Each card/segment links to a filtered catalog list.
- A selected artist or title can be opened from the list into its detail page.

These are candidate metrics, not a final dashboard specification. Counts must use consistent definitions (for example, distinguish canonical Titles from concrete Releases).

**Technical constraints**
- API endpoints should return aggregate read models computed by PostgreSQL/EF queries.
- Do not fetch the entire encyclopedia into WebAssembly to calculate dashboard totals.
- Drill-down URLs/contracts should preserve the selected dimension and filters.
- MudBlazor is the approved UI component library.
- No JavaScript. Verify that any selected chart/visualization component does not require JS interop. If no viable .NET/Blazor option exists, document the limitation and obtain explicit owner approval before an exception.

### Live dashboard refresh

**Owner-confirmed requirement:** when relevant catalog data is updated in the database, the Dashboard must reflect the committed change for connected users without manual refresh. This applies to affected statistical cards and chart breakdowns.

**Current architecture (accepted and integrated):** PostgreSQL transactional outbox capture and per-replica LISTEN/NOTIFY wake-up feed bounded Server-Sent Events (SSE) streams. Statement-level PostgreSQL triggers record changes for the explicit table set in [`20261225120000_DashboardChangeOutbox`](../../src/Rockpedia.Infrastructure/Persistence/Migrations/20261225120000_DashboardChangeOutbox.cs); direct SQL and external writes to those covered tables are captured as well. Do not generalize this to tables without a corresponding trigger. SSE carries small invalidation events only; clients re-query authoritative dashboard aggregates through HTTP. Initial connection/reconnection reloads the current snapshot. SignalR is rejected and removed from the Rockpedia dashboard path; it is not a fallback. See [ADR-006](../decisions/ADR-006-live-ui-updates-sse.md) and the [project roadmap](../project-roadmap.md) for implementation and validation evidence.

**Scope boundary:** the earlier 2026-12-06 proposal for trigger-based capture and SignalR dispatch is historical and superseded by ADR-006 and the integrated outbox/SSE implementation. Trigger-based capture is implemented for the explicit table set in the migration linked above; tables outside that set are not proven covered. Any future expansion of change capture must preserve durable post-commit semantics, batching, duplicate handling, multi-instance dispatch and reconnect recovery.

## 6. Authorization matrix

RockPedia defines three effective access roles: `Visitor`, `User` and `Admin`. Visitor is anonymous and has no persisted local profile or role assignment; User and Admin are local roles for authenticated profiles. The first Admin is bootstrapped from the configured `Bootstrap:AdminEmail` setting as specified in [Local-user lifecycle](local-user-lifecycle.md).

| Operation | Visitor (anonymous) | User | Admin |
|---|---:|---:|---:|
| Read public encyclopedia | Allow | Allow | Allow |
| Read public ranking | Allow | Allow | Allow |
| Submit/change own rating | Deny | Allow | Allow |
| Read own personal collection | Deny | Allow | Allow |
| Add/remove own collection membership | Deny | Allow | Allow |
| Read another user's private collection | Deny | Deny by default | Deny by default |
| Create/update/delete encyclopedia records | Deny | Deny | Allow |
| Manage application roles/permissions | Deny | Deny | Allow, subject to separate admin policy |

Administrator access to private user data is not implied merely by encyclopedia maintenance. Ordinary users have no write access to shared catalog entities or research criteria; their write capabilities are limited to their own ratings and personal collection entries. Any moderation/support access must be a separate explicit policy. Administrators review incorrect-information reports and decide whether to make canonical corrections; reporting does not grant ordinary users catalog write access.

## 7. Cross-cutting rules and risks

- Never trust a client-supplied UserId for ownership. Resolve the authenticated subject and local profile server-side.
- Scope personal collection CRUD and rating operations to the current user; collection CRUD must never grant write access to shared catalog records.
- Enforce admin permissions on the API, not only in the UI.
- Keep user actions separate from encyclopedia maintenance.
- Define delete/archive behavior before implementing catalog deletion; preserve references needed by ratings and collections.
- Avoid exposing EF entities directly as public API contracts.
- Use pagination and explicit filters for catalog lists; avoid unbounded graph loading.
- Build dashboard aggregate queries as read models, not by downloading entity collections.
- Preserve source provenance for researched people, membership and credit facts if the encyclopedia is to be curated reliably.

## 8. Open decisions register

| ID | Decision | Why it matters | Current status |
|---|---|---|---|
| PD-01 | Title rating target/cardinality | Canonical Title; one current vote per `(ApplicationUserId, TitleId)`, independent of Format/Release edition | Owner-approved |
| PD-09 | Song rating target/cardinality | Canonical Song; one current vote per `(ApplicationUserId, SongId)`, independent of Title/Format/Release appearance | Owner-approved |
| PD-02 | Collection targets Title or Release and eligible TitleTypes | Owner clarified: canonical Title; Album, Single and EP at minimum | Resolved for initial scope |
| PD-03 | Initial values for configurable minimum-vote tiers | Defines when an item is eligible for public ranking | Open |
| PD-04 | Song means composition or recording | Affects versions, live recordings and credits | Open |
| PD-05 | Person, membership and credit scope | Defines the people encyclopedia | Open |
| PD-06 | Catalog deletion/archive policy | Protects references and user-generated data | Open |
| PD-07 | First dashboard metrics and filters | Defines useful aggregate queries and drill-down routes | Proposed |
| PD-08 | Genre taxonomy and inclusion boundary | Defines catalog eligibility and navigation | Open |

## 9. Recommended delivery sequence

1. Define the remaining ranking policy and vote lifecycle; the owner has approved canonical Title and canonical Song as separate rating targets, and clarified the collection target/minimum eligible types.
2. Define Person, Artist membership and credits to the minimum depth required by the encyclopedia.
3. Define Title/Release and Song/Recording semantics, date precision and delete lifecycle.
4. Specify public read contracts, pagination and catalog navigation.
5. Specify dashboard aggregates and drill-down contracts.
6. Specify rating and collection use cases, ownership invariants and ranking read model.
7. Specify admin catalog maintenance and API authorization.
8. Only then design EF mappings and migrations.

No schema, migration, seed data, source application code or production data is changed by this analysis.


## 10. Person–Artist relationship lifecycle follow-up

The Person form's Solo Artist checkbox is the baseline creation workflow only. The product owner explicitly requires the future UI and business-rule design to revisit how an existing Person can be disconnected from or associated with a different solo Artist.

The future design must treat these as separate operations: associate an existing Artist; unlink Person.ArtistId while preserving the Artist; replace the linked Artist without moving the old Artist's catalog references; rename the same Artist identity; and delete an Artist only under a separately defined dependency and history policy. Unlinking must not mean deleting. Replacing must not mean renaming. The exact screens, confirmation steps, validation, audit behavior and deletion policy remain open and must not be inferred from the checkbox state.

## 11. Domain model closure checklist

Before EF Core entities and migrations are designed, the following boundaries must be explicit:

- Artist versus Person identity; direct solo identity versus band membership versus work-specific credit.
- Title versus Release; canonical song list versus edition tracklist.
- Song semantics and whether a separate Recording is needed.
- Multi-artist/collaboration representation and credit attachment points.
- Initial values for configurable minimum-vote tiers; tie-break policy is owner-approved.
- Personal collection target and eligible TitleTypes; the owner has clarified canonical Title and Album/Single/EP minimum, while physical-copy inventory remains out of scope.
- Genre taxonomy, date precision, source provenance and catalog lifecycle/deletion behavior.
- Local user profile and server-derived ownership/authorization from Auth-Gateway identity.

A proposal may be prepared for each item, but a proposal must remain labeled as such until the product owner accepts it.

## 12. Owner-confirmed studio catalog and discography behavior (2026-12-06)

**Accepted first-version baseline:** the encyclopedia covers Artists and their studio-recorded works. Live recordings/releases are deferred. V1 does not introduce a Recording entity: Song is the canonical song identity and Track associates that Song with a concrete Release.

Each Title has a list of Songs. Each Song may have its own Person/Role credits, while the Title may separately have general Person/Role credits. These are independent levels; neither is inferred from the other.

A future **Discography** query/view will list Titles related to an Artist, Person or Line-up:
- Artist: Titles belonging to that Artist.
- Person: Titles where the Person has a TitleCredit or at least one SongCredit.
- Line-up: Titles associated with that formation as a historical/template reference. Association with a Line-up does not imply every member participated in the Title.

Discography is a read/query projection over catalog relationships, not necessarily a persisted domain entity or table. Line-up is also a reusable initial template for new Titles and Songs; suggested members/Roles remain editable and do not automatically become credits.

This approval does not settle the full Role taxonomy, detailed membership dates, collaborations, rating identity/formula, genre or catalog lifecycle policy.


## 6. Person, Line-up and credit workflows

### 6.1 Administrator — maintain a Person

- Create one canonical Person per human being; BirthName is the accepted identity field.
- Optionally link the Person to their individual/solo Artist through Person.ArtistId. The Artist public name remains in Artist.Name.
- Do not create a new Person merely because the same human appears under a different credited name.
- Biography fields, aliases, date precision and source evidence remain subject to the Person domain closure.
- The Person's global profile must not store a permanent list of musical Roles; Roles are contextual.

### 6.2 Administrator — maintain an Artist Line-up

- Open an Artist and create/select a historical Line-up.
- Add official member Persons to the Line-up.
- Assign one or more suggested Roles to each LineUpMember.
- Record formation/member period information only to the precision supported by the available facts.
- A return to the Artist is represented as a later formation/membership period, not by erasing earlier history.
- Touring-only, guest, session, rehearsal and audition participants are not automatically official Line-up members.

The exact relationship between Line-up periods and individual membership periods, and whether a separate ArtistMembership entity is needed, remain proposed/open as documented in the domain design.

### 6.3 Administrator — create a Title using a Line-up template

- Select the Artist and, where appropriate, a historical Line-up as the starting template.
- Show its People and Roles as editable suggestions.
- Remove Persons who did not participate, change suggested Roles and add guest/session contributors as needed.
- Explicitly create TitleCredit rows for confirmed Title-level contributions.
- Do not create credits automatically just because a Person appears in the selected Line-up.

A persistent explicit TitleLineUp relationship is required for Line-up Discography. The recommended cardinality is many-to-many because a Title may span multiple formations. For precise Line-up Songbook results, the recommended TitleLineUpSong association explicitly maps each formation to the TitleFormatSong rows attributed to it. These are proposed relationships pending owner confirmation; exact fields, provenance and lifecycle remain for schema design.

### 6.4 Administrator — maintain TitleCredit and SongCredit

- TitleCredit captures a Person's general participation across a Title.
- SongCredit captures a Person's contribution to a canonical Song.
- The same Person may have different Roles at the two levels.
- A TitleCredit does not generate SongCredits; SongCredits do not generate a TitleCredit.
- A guest/session contributor can receive a credit without being a Line-up member.
- For V1, SongCredit is attached to Song and shared by every Title appearance of that canonical Song. It is not edition/recording-specific.
- No ReleaseCredit, TrackCredit or Recording-specific attribution is included in V1.

### 6.5 Discography queries

- Artist Discography lists Titles by the Artist's primary relationship.
- Person Discography returns distinct Titles from TitleCredit and SongCredit relationships through Song → TitleFormatSong → Title.
- Line-up Discography derives distinct Titles through TitleLineUp. The recommended relationship is many-to-many.

These workflows describe the intended domain behavior. They do not imply that Person CRUD, Line-up CRUD, credit CRUD or their persistence has been implemented.


## 8. Format-specific catalog navigation

The owner clarified that a Song may belong to only one Format of a given Title. This is a unique Title + Song membership rule; the canonical Song itself remains reusable across different Titles.

The target navigation is therefore:

- Artist Discography lists canonical Titles, not a separate entry for each Format or Release.
- Title detail exposes its available TitleFormats.
- A selected TitleFormat shows the Songs associated with that format and the concrete Releases available in it. The format-level Song set is the union of Songs represented by its known Releases; a Song need not appear on every edition. An edition-exclusive bonus Song is shown in the Track list only for the Releases that contain it.
- A selected Release shows its own Track list, which is authoritative for that edition. Each Track has a deterministic Sequence within the Release plus optional printed Disc/Side/Track position; the same Song may occur more than once at different positions. A Release inherits its Format from its TitleFormat and represents a concrete edition, not a physical copy.
- Person Discography follows TitleCredit and SongCredit through Song → TitleFormatSong → Title and returns distinct Titles.

The previous Title-wide `TitleSong` relationship is superseded by the proposed `TitleFormatSong` relationship. This is a domain-model refinement, not an application implementation. See [Title, Format, Song and Release tracklist model](title-format-song-model.md). No default sequence is recommended on TitleFormatSong in V1; Release Tracks define order. The same Song may have multiple Track occurrences on one Release if the edition repeats it. Exact track-position constraints remain open before schema design.


## 9. Songbook queries

Songbook is a distinct catalog read view alongside Discography:
- **Artist Songbook** lists distinct canonical Songs appearing in any TitleFormat of the Artist's Titles.
- **Person Songbook** is currently recommended to list distinct canonical Songs with an explicit SongCredit for the Person, including credited Roles. This rule remains pending owner confirmation.
- **Line-up Songbook** lists distinct canonical Songs explicitly attributed to the Line-up through TitleLineUpSong → TitleFormatSong. A Title may involve multiple Line-ups, so TitleLineUp alone does not imply that every Song belongs to every associated formation. It is not the union of the members' Person Songbooks.
- A Song is listed once even when it appears in multiple Titles, Formats or Releases; its Title/Artist appearances are shown as context.
- Under the current Person Songbook recommendation, a TitleCredit alone does not add every Song from that Title to the Person Songbook; it remains sufficient for Person Discography.
- The optional Person.ArtistId link does not automatically union the individual Artist Songbook into the Person Songbook.
- TitleLineUp is required for Line-up Discography; many-to-many is recommended. TitleLineUpSong is recommended to scope the Songs attributed to each formation. Both remain proposed pending owner confirmation and schema design.

These definitions are query semantics, not new persisted entities. See [Discography and Songbook](discography-and-songbook.md) for the detailed read-model and Vertical Slice proposal. Exact filtering, sorting, paging and response contracts remain part of later UI/API design.


## Community feedback and catalog correction reports

The relational design recommendations and the separation between community comments, comment reports and catalog information reports are documented in [Community Comments and Catalog Reports](community-comments-and-catalog-reports.md). The design is a proposal only; it does not authorize schema or implementation.


## Administrative ranking settings and preview

Administrators must be able to configure the minimum-vote eligibility policy for the Artist, Title and Song Top 10 lists in **Administration → Settings → Rankings**. The policy uses configurable ordered tiers based on both the number of registered RockPedia users and the global number of current ratings across canonical Titles and Songs. Both minimum community thresholds must be met for a tier to apply. The selected tier supplies the minimum VoteCount required for an individual ranked item. The owner-approved initial defaults are: (1) 0 users, 0 global votes, 1 vote per item; (2) 50 users, 100 global votes, 2 per item; (3) 200 users, 500 global votes, 3 per item; (4) 500 users, 1,500 global votes, 5 per item; and (5) 1,000 users, 5,000 global votes, 10 per item. These are adjustable defaults. The global vote count excludes rating history, comments, reports and collection entries.

The page must provide a live preview based on the unsaved values currently being edited. It shows all three Top 10 results with AverageScore and VoteCount, the effective tier/threshold, and counts of items excluded for insufficient votes. It compares saved/current results with proposed results and highlights additions, removals and position changes. Preview calculations reuse the same server-side ranking queries and rules as public rankings; they must not use a separate implementation or calculate over a client-downloaded catalog. The preview is read-only: changes are persisted only after an explicit Save Settings action.

This workflow does not authorize implementation ahead of the domain, database, API and conventional CRUD gates.


### Administrator — configure and preview ranking eligibility

**Owner-approved workflow**
1. Open **Administration → Settings → Rankings**.
2. Review the current RockPedia registered-user count and global count of current Title and Song ratings.
3. Configure ordered tiers. Each tier defines a minimum registered-user count, a minimum global current-vote count, and a minimum contributing VoteCount per ranked item.
4. Understand that both community thresholds must be met; the highest qualifying tier is selected automatically. Its per-item minimum is applied to the Artist, Title and Song candidate lists.
5. Use **Preview** to calculate all three rankings with the unsaved values. Review the effective tier and threshold, AverageScore, VoteCount, insufficient-vote exclusions, additions, removals and position changes against the saved configuration.
6. Select **Save Settings** to persist the changes. Preview alone never changes saved settings or public rankings.

**Required explanatory guidance in the page**
The page must explain that registered users are counted from RockPedia's local user population, while global votes count current ratings on canonical Titles and Songs once each. Rating-history events, comments, reports and collection entries are excluded. Title and Song rankings count their own current ratings. Artist ranking pools current Title-rating records across eligible Titles and never includes Song votes; active filters constrain the contributing Titles and VoteCount. The score is the arithmetic average. Items below the active per-item minimum are excluded, and a list may contain fewer than ten items rather than relaxing the threshold. The detailed approved page copy and semantics are maintained in [Catalog search, genre filters and rankings](catalog-search-and-rankings.md).

The explanatory text and initial tier defaults are owner-approved. The numerical defaults are documented in [Catalog search, genre filters and rankings](catalog-search-and-rankings.md).


## Owner approval — Line-up and membership temporal semantics (2026-12-06)

The owner approved the temporal model in `docs/architecture/artist-membership-and-credits.md`:
- `LineUp.StartDate/EndDate` describe the known period of a historical formation occurrence.
- `LineUpMember.StartDate/EndDate` independently describe the known period of an individual's membership in that occurrence; membership may begin after the formation starts or end before it does.
- Each endpoint is independently optional. Missing dates mean unknown and must not be interpreted as an open-ended/current interval or inferred from the parent Line-up.
- An official roster change creates a new LineUp occurrence. A later return, including a reconstitution of the same roster, is represented by another occurrence.
- A Person appears at most once in one LineUp occurrence; rejoining belongs to a later occurrence.
- Partial dates preserve supported precision (year, year/month, or complete date); missing components are never invented. Ambiguous chronology is retained for review rather than asserted as exact.

This approves domain semantics only. It does not approve EF entities, mappings, database types/constraints, migrations, endpoints or UI. The broader formation/Title attribution, Role taxonomy and provenance decisions remain open.


## Owner approval — Title belongs to at most one Line-up (2026-12-06)

For Line-up Discography and Songbook, the owner chose the simpler catalog relationship:
- A Title may be associated with zero or one Line-up; a Line-up may have zero or many Titles.
- If assigned, the Line-up must belong to the same Artist as the Title.
- All Songs belonging to an associated Title are included in that Line-up's Songbook. There is no track-by-track or per-Song Line-up association.
- A Title without a Line-up is valid and still contributes to the Artist Songbook.
- The Line-up chosen as an editable initial template during Title creation is not automatically a persisted historical association; the Administrator explicitly confirms it.

This replaces the earlier many-to-many TitleLineUp and TitleLineUpSong proposal. The catalog is a curated studio-work selection intended to complete the Artist's studio Songbook meaningfully, not an exhaustive list of all commercial titles/editions. The inclusion policy for compilations and Greatest Hits remains open.

## Owner approval — contextual Role vocabulary (2026-12-06)

When an Administrator maintains a Line-up or work credits, the application uses one reusable Role vocabulary with context-specific applicability:

- Line-up membership suggestions: Vocals, Guitar, Bass, Drums, Keyboards, Percussion.
- General Title credits: Producer, Co-producer, Arranger, Recording Engineer, Mixing Engineer, Mastering Engineer, Vocals, Guitar, Bass, Drums, Keyboards.
- Song-specific credits: Vocals, Backing Vocals, Guitar, Bass, Drums, Keyboards, Percussion, Composer, Lyricist, Arranger.

The initial list is extensible, not exhaustive. Only Roles explicitly valid for the current context may be selected. A Role may be reused in more than one context where allowed; Producer, for example, is not a Line-up membership Role. Roles describe a Person's contribution in that context and are not global Person attributes.

This approval defines the initial vocabulary and workflow semantics only; persistence and UI implementation remain deferred until their design gates.

## Owner approval — Person Songbook (2026-12-06)

A Person's Songbook lists canonical Songs with an explicit `SongCredit` for that Person. A general `TitleCredit` does not automatically attribute every Song on that Title to the Person. The Person's Discography remains broader and includes a Title when the Person has either a `TitleCredit` or at least one `SongCredit`. This lets users distinguish general album participation from song-specific participation.

This defines the catalog/query behavior only; persistence and UI implementation remain subject to their respective design gates.


## 10. Catalog entity detail pages and navigation

The detail page is the central place to inspect and, for Administrators, maintain each canonical entity. Use a tabbed layout so the primary CRUD form remains focused while related catalog views are available without losing entity context.

### Artist

- **Info** — primary Artist fields and Administrator CRUD.
- **Line-up** — historical Line-ups for the Artist, where applicable.
- **People / Roles** — People associated through LineUp membership, with their contextual roles; this is not a substitute for Title/Song credits.
- **Titles** — the Artist's curated Titles, with filtering, sorting and server-side pagination.
- **Songbook** — distinct canonical Songs across the Artist's Titles, with filtering, sorting and server-side pagination.
- **References** — bibliographic Sources associated with the Artist.

### Person

- **Info** — primary Person fields and Administrator CRUD, including the optional solo Artist relationship.
- **Artists** — Artists associated through LineUp membership, plus the optional individual/solo Artist link, with the relationship context made clear.
- **Titles** — the Person's Discography: Titles with a TitleCredit or at least one SongCredit.
- **Songbook** — only canonical Songs with an explicit SongCredit for this Person; a TitleCredit alone does not imply every Song.
- **References** — bibliographic Sources associated with the Person.

### Title

- **Info** — primary Title fields and Administrator CRUD.
- **Songs** — canonical Songs belonging to each TitleFormat, with the relevant Format context.
- **Line-up** — the optional zero-or-one historical Line-up association for the Title, if present.
- **Credits** — separate Title-level credits and Song-level credits; do not infer Song participation from a TitleCredit.
- **Releases / Formats** — available TitleFormats and their concrete Releases/editions.
- **References** — bibliographic Sources associated with the Title.

### Song

- **Info** — primary Song fields and Administrator CRUD.
- **Titles** — Titles/TitleFormats in which the canonical Song appears.
- **Credits** — Person/Role SongCredits for the canonical Song.
- **References** — bibliographic Sources associated with the Song.

### Tab visibility by user role

The tab set is role-sensitive and consistent across Artist, Person, Title and Song detail pages:

- **Ordinary users:** show a relationship/content tab only when it contains information to browse. If the tab has no records, omit it entirely. The primary Info tab remains visible.
- **Administrators:** always show every tab defined for that entity, including tabs whose relationship lists are empty. Administrators can create, edit or delete the associated catalog data, so an empty tab remains an entry point to its CRUD workflow and must present the relevant create action or empty-state guidance.
- This rule applies to all applicable tabs, including Line-ups, People / Roles, Titles, Songbooks, Artists, Songs, Credits, Releases / Formats and References. A tab whose relationship is structurally optional (for example, a Title's Line-up) is still shown to Administrators.
- Hiding an empty tab for an ordinary user is a presentation decision only; it does not change authorization, data availability or the underlying relationship.

Related lists must use server-side filtering, sorting and pagination rather than loading the full catalog into the browser.

### Global list interaction standard

All application lists that present catalog or user-facing records must follow the same interaction pattern, not only the top-level Artist, Person, Title and Song lists. This includes related-entity lists inside detail tabs, administrative lists, and other record-list views wherever row expansion is meaningful.

- **Single-row expansion:** each list instance allows at most one expanded row at a time. Expanding another row collapses the previously expanded row in that list.
- **Inline preview:** an explicit expand/details control reveals a compact, context-appropriate, read-only summary of the record's primary information. The fields vary by record/list type; the interaction pattern remains consistent. The preview is not an editing surface and does not replace a full detail page.
- **Full detail navigation:** selecting a record row or its canonical name opens that record's dedicated detail page when one exists. If a record has no dedicated detail page, its row action must follow the navigation/action defined for that list rather than implying a nonexistent detail page.
- **Distinct actions:** the expand control must be visually and behaviorally separate from row selection/navigation. Expanding or collapsing must never trigger navigation or another row action.
- **Role-based actions:** the preview is available consistently to ordinary users and Administrators. Administrative CRUD actions remain on the appropriate full page or explicitly authorized workflow; expansion itself does not grant or expose unauthorized actions.
- **List state:** expansion is presentation-only. Search, filters, sorting, pagination and other list state remain intact wherever those capabilities are supported by the list.
- **Contextual content:** the preview shows only the useful summary for that list's record type. It must not reproduce all related tabs or cause the full related catalog to be loaded into the browser.
- **Responsive behavior:** the expanded content must remain usable on narrow screens and must not depend on a fixed desktop-only grid layout.

Implement this standard using an appropriate MudBlazor table/data-grid expansion pattern, confirming the exact component API and responsive behavior during UI implementation. A modal is not the primary entity-detail surface. Lists where expansion is technically or semantically inapplicable must provide a consistent, documented exception rather than silently adopting a different interaction.

### Multi-select filters and Tag Box controls

Filters may use a **Tag Box / multi-select control** when the field supports selecting more than one value. This is an available standard filter presentation, not a requirement to use it for every field.

- Use it for suitable controlled vocabularies and other fields whose query semantics genuinely support multiple selected values (for example, Genre, where applicable).
- Display selected values as removable tags/chips; allow searching the available options, selecting multiple values without closing the control after each selection, and clearing all selections.
- The control's option source and selection cardinality must reflect the field's actual domain/query contract. Do not imply that a single-valued relationship or attribute accepts multiple values merely because the UI control can.
- Apply filtering through server-side queries and preserve the selected values, filter mode, sorting and pagination context through list navigation and drill-down.
- Define how multiple selected values combine according to each field's meaning. For Genre, retain the already approved behavior: OR is the default and AND is an explicit alternative. Do not assume that Genre's OR/AND rule automatically applies to every other multi-select field.
- Use MudBlazor's suitable multi-selection/tag presentation where available; confirm the exact component and responsive behavior during UI implementation. No custom JavaScript is required or implied.

This pattern is optional per filter field and does not alter domain cardinality, catalog relationships or authorization.

### Global search

RockPedia provides one global search experience for finding canonical catalog records across Artist, Person, Title and Song.

- **Application-wide entry point:** a compact global search field is available in the application top bar, including while the user is on entity detail pages or other application areas.
- **Home-level destination:** Home includes a top-level `Search` tab alongside `Home`, `Artist`, `Person`, `Title` and `Song`. These are main application tabs, above the tabs belonging to an individual entity detail page.
- **Submission and navigation:** submitting a query from the top bar navigates to the Home-level `Search` tab and displays the results for that query. The search experience is not a modal and does not open a separate standalone page.
- **Search scope:** search across canonical Artist, Person, Title and Song names. Artist and Person searches also match their approved aliases; an alias match resolves to the existing canonical identity and never creates or presents a duplicate identity. Do not infer alias support for Title or Song.
- **Grouped results:** present matching records in distinct Artist, Person, Title and Song groups, with the entity type clearly identifiable and a result count for each group. Provide a type filter so the user can narrow the displayed groups/results.
- **Result interaction:** search results follow the global expandable-list interaction standard: an explicit control may reveal a compact read-only preview, while selecting the canonical record or its name opens its dedicated detail page. Expansion and navigation remain separate actions.
- **Query and list state:** preserve the submitted query when navigating between results and returning to the Search results. Use server-side search and pagination; do not load the full catalog into the browser.

This defines product navigation and search behavior only. It does not authorize a specific search algorithm, database/index design, alias persistence model, API contract, route/component implementation or UI implementation. Use the existing role-based authorization rules for actions available from the shared UI; global search does not grant catalog-edit permissions to ordinary users.

### Cross-entity navigation

Whenever an Artist, Person or Title is displayed as a foreign-key relationship or related record on another page, its canonical name must link to its own detail page. Apply this consistently in tables, lists, search results, credits, memberships, selectors where navigation is appropriate, and drill-down views. The same principle should apply to canonical Song links. Do not render a navigable canonical relationship as inert plain text.

The tabbed detail-page structure is a product/UI requirement, not approval of specific Blazor components, routes, API contracts, entities or persistence schema. MudBlazor remains the standard UI component library, subject to the project's no-JavaScript rule.


## Owner-approved access model — anonymous visitor, User and Administrator (2026-12-06)

- **Visitor is anonymous**, not a persisted RockPedia profile or role. No local ApplicationUser is created for someone who only browses.
- Anonymous visitors may navigate public catalog pages, lists, global search and public read-only content. They cannot vote, comment, manage a personal collection, report catalog information or use administrative actions.
- A registered local **User** may use ordinary-user capabilities after successful Auth-Gateway authentication, RockPedia local-user resolution and local authorization.
- **Administrator** is a RockPedia-local role. Admin-only CRUD and administrative operations are shown only where applicable and remain enforced server-side.
- The application keeps a common MudBlazor shell and navigation structure. The available action buttons vary by effective authorization: Admin sees relevant catalog CRUD actions; User sees only permitted personal/community actions; anonymous Visitor sees no write actions.
- The MudBlazor template's existing user-administration icon in the upper-right is the entry point to user administration and is visible only to Administrators. It is not the login/register entry point.
- Provide a RockPedia entry experience for **Sign in** and **Register**. Both initiate the Auth-Gateway flow through the RockPedia BFF; RockPedia does not collect or store provider passwords and does not implement a parallel local credential system. Auth-Gateway owns the hosted authentication experience.
- Registration is open through Auth-Gateway (owner decision, 2026-12-12). Enabled upstream providers are an Auth-Gateway usage/configuration decision, not a Rockpedia product decision.
- After successful authentication, RockPedia resolves the local profile using the exact validated `(iss, sub)` pair and automatically provisions an unseen identity as `User`/`Active`. Email is not an identity key; the only automatic Administrator assignment is the one-time configured `Bootstrap:AdminEmail` selector when no Administrator exists.

This is a product/access and integration decision. It does not authorize schema, endpoints, BFF package installation, OIDC client registration, migrations, UI components or authentication implementation.


## 7. Authentication, anonymous access and user administration — owner decisions 2026-12-06

### Anonymous visitor

- Visitor is an anonymous person, not a persisted RockPedia profile or application role.
- Anonymous visitors may browse the public encyclopedia, dashboard and public search.
- Anonymous visitors cannot vote, publish comments, maintain personal collections or submit catalog-correction reports.
- Authentication is required only when entering a registered-user capability. The public browsing experience must not force account creation.

### Auth-Gateway and RockPedia BFF

- **Owner-approved architecture:** RockPedia integrates with Auth-Gateway from the beginning through a RockPedia-owned server-side Backend for Frontend (BFF).
- The BFF is the browser authentication/session boundary. OIDC Authorization Code + PKCE, confidential-client code redemption, token custody and session handling remain server-side. Access, refresh and ID tokens must never be exposed to Blazor WebAssembly or browser storage.
- Auth-Gateway owns central identity authentication, upstream identity providers and OIDC issuer behavior. RockPedia owns its local application profile, local roles/permissions, authorization decisions, user-owned data and its BFF session boundary.
- The stable external identity mapping is the validated exact pair `(iss, sub)`; email and display name are profile attributes, never identity keys or automatic account-linking keys.
- RockPedia's local authorization must be enforced server-side. A successful Auth-Gateway sign-in does not grant RockPedia Administrator privileges.
- The BFF architecture choice is accepted for RockPedia. The exact public `AuthGateway.Bff` package API, Blazor/browser integration, cookie/CSRF behavior, hosting topology, client registration, scopes/audience and logout/revocation details remain subject to joint contract validation. Do not treat a proposed package contract or isolated POC as a released production package.
- Registration is open through Auth-Gateway, and unseen validated identities are automatically provisioned locally as `User`/`Active` (owner decisions, 2026-12-12). Client registration/scopes/audience and runtime configuration still require final-phase validation; enabled upstream providers remain an Auth-Gateway usage/configuration decision.

### Login and registration entry

- RockPedia provides sign-in and registration entry points that initiate the registered OIDC authorization flow through its BFF.
- The actual authentication/provider experience is hosted by Auth-Gateway; RockPedia does not collect or store upstream provider passwords and does not implement a parallel local-password login.
- Registration availability is governed by the separately approved Auth-Gateway policy for the RockPedia OIDC client. Until that policy is decided and configured, the UI must not promise unrestricted public registration.

### Local user administration

- The existing MudBlazor administrative template's user-administration icon in the upper-right area is the entry point to RockPedia's user-administration area.
- That entry point and its administrative operations are visible only to Administrators.
- The user-administration area manages RockPedia-local profiles, roles/permissions and local account state; it does not manage Auth-Gateway credentials, upstream providers or central identities.
- The shared application shell remains consistent across anonymous visitors, registered users and Administrators. Available actions and administrative navigation are determined by effective RockPedia permissions.
- Administrators receive catalog CRUD actions where applicable. Registered users receive only their permitted actions (ratings, comments, own collections and catalog-correction reports). Anonymous visitors receive read-only navigation.

This section records product and integration decisions only. It does not authorize implementation, schema changes, endpoint creation, package installation, Auth-Gateway client registration or production authentication rollout.

## Current owner-approved recording-aware catalog model (2026-12-08)

The older navigation spine in this document is historical and superseded where it describes TitleFormat-owned Releases or Track → Song/TitleFormatSong. The current model is: TitleSong (Title + Song + required default position); Release (may contain multiple Titles and has no required Artist); ReleaseFormat; ReleaseMedium (ordered medium within Release); Track (within ReleaseMedium, with source Title, RecordingVersion and explicit Artist association(s)); Recording (specific performance of Song); RecordingVersion (mix/edit/remaster variant of that same performance). Track.Title must also be associated with the Release containing its ReleaseMedium. Recording.Artist and Track.Artist are independent. Song composition credits remain on Song and are not copied to Recording/Track. See [domain-closure-proposal.md](domain-closure-proposal.md) for the authoritative owner decision register.

## Owner-approved catalog lifecycle and community workflow separation (2026-12-08)

Shared catalog records use Admin-managed `Draft`, `Published` and `Archived` states. Only Admin may create/edit/publish/archive shared catalog records. A User's CatalogInformationReport is a report to Admin, never a catalog edit or an editorial approval request.

Comments, ratings, collections and reports are separate user/community resources, not catalog records. Community comment moderation (hide/remove/restore) and report review are separate from catalog publication. Neither moderation nor report review is an editorial approval workflow and neither directly mutates canonical catalog data.

The precise catalog transition graph, public visibility of Draft/Archived, Published edit/revision behavior and restore semantics remain open. Exact moderation/report status transitions remain open in the dedicated community document.

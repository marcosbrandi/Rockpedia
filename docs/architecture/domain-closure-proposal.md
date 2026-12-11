# Domain closure proposal

Status: **Consolidated recommendation — pending product-owner confirmation**
Date: 2026-12-04

> **P0 reconciliation note (2026-12-11):** the owner-approved model of 2026-12-08 (Song = canonical composition; Recording = one specific performance; RecordingVersion = variant with exactly one default per Recording; Title → TitleSong → Song; Release may contain multiple Titles, including by different Artists, with no required Artist; ReleaseFormat reusable catalog; ReleaseMedium concrete medium with a required ReleaseFormat; the only tracklist is ReleaseMedium → Track) supersedes the old V1 model described in §§2–3, 4, 6 (DC-06), 12, 13 and 14 of this document (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Those sections are marked as historical/superseded below and retained as history. The four scope questions from the old V1 model were decided by the owner on 2026-12-11 — see "Open scope questions carried from the 2026-12-06 V1 model" in the owner decision register. P0 items 1–5 remain closed at the semantic level; the implementation gate remains conditioned on documentary reconciliation and is **not** released by this reconciliation.

This document is the working decision surface for closing the first Rockpedia domain model. It consolidates the owner-defined product baseline, observed source capabilities and proposed refinements. It is not an EF Core schema or migration specification.

The consolidated PostgreSQL relational recommendation is documented separately in [relational model proposal](relational-model-proposal.md). That proposal is a design artifact only and does not authorize EF Core entities, mappings or migrations.

## 1. Authority and evidence

- **Owner baseline:** the official product concept and explicit decisions recorded in product-concept-assessment.md and ADRs.
- **Source evidence:** implementation found in the four source repositories, summarized in source-capability-assessment.md.
- **Recommendation:** a target model proposed here to make the first release coherent.
- **Open:** requires explicit product-owner confirmation before implementation.

A source implementation is evidence of prior design, not automatic product approval. In particular, the old ReleaseId foreign keys for ratings and collections do not settle the intended product identity.

## 2. Recommended conceptual model

| Aggregate/concept | Recommended responsibility | First-release position |
|---|---|---|
| Artist | Public/catalog musical identity: band, solo identity, or musical project | Include |
| Person | Human identity; BirthName required | Include |
| Person.ArtistId | Optional FK to that Person's individual/solo Artist identity; Artist.Name stores public name | Accepted |
| LineUp / LineUpMember | Historical Artist formation and official Person membership | Preferred V1 membership source; separate direct ArtistMembership only if a distinct requirement cannot be represented by a formation |
| Credits | Specific musical contributions by Person or Artist to catalog objects | Define minimum scope before schema |
| Title | Canonical catalog identity for album, single, EP and other supported title types | Include |
| Song | Canonical song identity used by tracklists | Include; semantics explicitly documented |
| TitleFormatSong | Canonical Song membership in one TitleFormat | Use unordered format-specific membership; Track owns concrete Release order |
| Release | Concrete publication/edition of one TitleFormat | Include; inherits its Format |
| Track | Ordered song placement on a specific Release | Preserve |
| Genre | Controlled classification with optional independent TitleGenre and SongGenre associations | Include; Title and Song tagging owner-approved |
| Rating | User's current 1–5 vote | Include; owner-approved targets are canonical Title and canonical Song, each with one current vote per user |
| UserCollection / CollectionEntry | User's personal catalog of eligible canonical Titles associated with an Artist (e.g. Album, Single, EP) | Include; target = Title; optional user-authored Observations/Comments field maintained through Update |
| ApplicationUser | Rockpedia-local profile and authorization context | Include with Auth-Gateway identity integration |
| Source/Evidence | Provenance for researched facts | Recommended; determine minimal scope |

### Core relationships

- Artist has catalog Titles.
- Person may optionally point to one individual/solo Artist through Person.ArtistId.
- Person may participate in several Artists through LineUpMember → LineUp → Artist; a direct ArtistMembership remains an alternative only if a separate requirement exists.
- Person and Artist may each receive specific credits; membership is not a credit.
- Title has one or more TitleFormats; each TitleFormat has its own TitleFormatSong membership and may have multiple concrete Releases.
- Release has an edition-specific track sequence through Track.
- Rating and collection membership are independent relationships owned by ApplicationUser.
- A collection entry references a canonical Title, not a concrete Release/edition. It is not limited to Albums: any eligible Artist-associated TitleType may be collected, including Album, Single and EP. The collection is a personal catalog/list, not a physical-copy inventory.

### Person and Artist invariants

1. Person is a human being; Artist is a musical identity.
2. BirthName belongs to Person; Artist.Name is the catalog-facing/public name.
3. Do not add Person.ArtistName.
4. Person.ArtistId is optional and means only the linked individual/solo identity.
5. A Person may have that solo identity and also be a member of one or more bands.
6. Person.ArtistId must not encode band membership or a work-specific credit.
7. The Solo Artist? checkbox is the baseline create workflow. Create Person, Artist and FK assignment atomically.
8. Future UI/domain work must distinguish associating an existing Artist, unlinking, replacing, renaming and deleting. Unlinking must not implicitly delete; replacement must not transfer historical references automatically. Full lifecycle rules remain open.

### Owner-approved Artist and Person aliases (2026-12-06)

- Artist supports aliases for former names, abbreviations and spelling variants.
- Person supports aliases for stage names, pseudonyms and spelling/name variants.
- Search by a canonical name or any alias resolves to the existing canonical Artist or Person; aliases do not create separate identities or duplicate catalog records.
- Artist aliases and Person aliases belong to their respective identity types. Artist.Name remains the public/catalog name for a solo Artist; it is not automatically copied to the linked Person's aliases. A stage name may additionally be a Person alias when it is genuinely used as an alternate name for that human.
- A name printed in a particular source credit remains source-specific evidence and is not automatically a Person alias.

This approves domain behavior only. Alias storage shape, categories, temporal metadata, normalization, uniqueness/collision handling and administration UX remain open for later schema/application design. Alias collision handling remains open; an alias match alone must never trigger automatic merging of canonical identities. No EF entity/mapping, migration, endpoint, API or UI is authorized by this decision.

### Title and Release invariants

- Title is the canonical album/single/EP catalog identity.
- Release is a concrete publication or edition of exactly one TitleFormat and inherits its Format.
- Format is not sufficient to uniquely identify a Release; different editions may share a format.
- TitleFormatSong is unordered catalog membership for a Format; Track is the ordered occurrence on a concrete Release.
- Updating TitleFormatSong must not silently rewrite existing Release Track rows.
- The current source's Release model and tracklist are useful prior art, not a complete edition/pressing model.

## 3. Recommended first-release boundaries

> **Superseded (owner decision 2026-12-08):** this section describes the old V1 model (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). It is retained as history only; the current model is Song → Recording → RecordingVersion, Title → TitleSong → Song, and Release → ReleaseMedium → Track (see the owner decision register in this document). Do not use this section as the current target.

### Include

- Public read access to the curated encyclopedia.
- Administrator-only catalog create/update/delete use cases.
- Artist and Person identities, with a minimal band-membership relationship.
- Title, TitleFormat, TitleFormatSong, Release and Track. — **Superseded (2026-12-08):** `TitleFormat`/`TitleFormatSong` are replaced by `ReleaseFormat`/`ReleaseMedium`/`TitleSong` (see the owner decision register, section C).
- Numeric ratings are scores only (1–5), with no comment text embedded in Rating. Public community comments are a separate owner-approved capability attached to Artist, Title or Song.
- A personal catalog of eligible Artist-associated Titles (including Albums, Singles and EPs), not a physical-copy inventory.
- Public ranking derived from user votes.
- Server-side ownership and authorization based on the validated Credentials subject and Rockpedia-local profile.
- Dashboard aggregates and drill-down over catalog records.

### Defer

- Multiple solo identities/aliases per Person.
- Complex membership timelines and full touring/session/guest taxonomy.
- Detailed credit taxonomy and every possible credit target.
- Recording entity and alternate-performance/version modeling; V1 is studio-only and does not distinguish alternate takes, live performances, remixes or re-recordings. — **Superseded (2026-12-08):** Recording/RecordingVersion are now part of the approved model. Whether V1 remains studio-only or live/alternative recordings become catalogable was decided by the owner on 2026-12-11 — see open question (a) in the register.
- Detailed pressings, manufacturing variants, multi-medium inventory and physical-copy tracking.
- Community comments on Artist, Title and Song, comment reporting/moderation, and catalog-information reports are now owner-approved V1 capabilities; their proposed relational model and operational workflows are documented separately. They remain documentation-only until schema/implementation is explicitly authorized.
- Community edits, offline sync and mobile client remain deferred. Personal collection Observations/Comments remain private entry metadata.
- Rich biography, image processing and advanced external-source ingestion.

## 4. Recommended defaults for unresolved decisions

These are recommendations, not accepted decisions.

| Topic | Recommendation | Reason |
|---|---|---|
| Rating target | Canonical Title | Product ranks albums/singles/EPs, not CD/LP editions; editions should not split the public score by default |
| Collection target | Canonical Title of any eligible Artist-associated type (Album, Single, EP, and other approved TitleTypes) | One consistent catalog identity; supports collecting an artist's different work types without tying membership to a specific edition |
| Rating cardinality | One current rating per user per Title; editing replaces the current score | Simple behavior; matches the source's one-current-rating constraint but moves identity from Release to Title |
| Ranking | Arithmetic average plus vote count; sort by average only with a minimum-vote policy explicitly selected | Transparent, explainable baseline; threshold still needs owner choice |
| Collection cardinality | One membership per user per Title; add/remove membership | A personal catalog of works, not a physical-copy inventory; the same rule applies across eligible TitleTypes |
| Song semantics | Song is a canonical named song identity; track duration and edition-specific title/notes belong to Track | Avoid treating duration as invariant across versions/editions |
| Recording | Defer unless the first catalog needs separate identities for studio/live/remix/acoustic versions | Avoid premature entity growth; preserve a migration path | **Superseded (2026-12-08):** Recording/RecordingVersion are now approved; every Recording has exactly one default RecordingVersion. |
| Primary Artist | Keep one primary Artist per Title in the first release; design explicit multi-artist credits before collaborations/compilations are entered | Existing source has one ArtistId; do not overload it | **Decided 2026-12-11 (see question (d) in the register):** a Title has exactly one Artist, confirming the 2026-12-06 definition. |
| Membership | LineUpMember with LineUp and Person; membership periods/roles remain to be defined | Derives Person–Artist membership through a historical formation without duplicating the same fact |
| Credits | Model only the required roles and targets for first catalog data; avoid polymorphic EntityType/EntityId without FK integrity | Keeps referential integrity |
| Deletion | Restrict deletion when dependent catalog/history/user records exist; prefer archive/inactive status where appropriate | Prevent accidental loss of historical references |
| Provenance | Store source references for factual Person/membership/credit assertions | Music encyclopedia needs traceable research |

## 5. Source-derived constraints and corrections

- Legacy Rockpedia source has Artist, Title, Song, TitleSong, Release and Track. Preserve the useful separation between catalog Song membership and concrete Release placement, but replace TitleSong in the target model with TitleFormatSong and keep edition order on Track. — **Superseded (2026-12-08):** the target model now keeps `TitleSong` (Title–Song association with default/initial position, independent of Release) and replaces `TitleFormat`/`TitleFormatSong` with `ReleaseFormat`/`ReleaseMedium` (see the owner decision register, section C).
- Source Rating points to Release and has unique (ReleaseId, UserId); it validates 1–5 but does not enforce authenticated ownership.
- Source UserCollection points to Release and contains optional format/condition/notes, but it does not establish a verified personal collection experience or duplicate policy.
- Source has no Person in its music domain. RockLib-V1 has only a basic Person record with name/real-name and biographical fields; it does not model memberships or credits.
- Source write endpoints do not demonstrate the required administrator-only authorization boundary.
- Source does not demonstrate a public aggregate ranking, dashboard drill-down, reliable user scoping or finished artwork/offline sync.
- RockLibNew and RockLibV2 provide technical patterns, not additional music-domain requirements.

## 6. Decisions requiring owner confirmation

The following are the remaining product decisions that materially affect the initial domain schema. **Owner clarification received:** collection entries must support any eligible work associated with an Artist, not Albums only; Album, Single and EP are explicit examples. This resolves the collection target to canonical Title rather than Release. The precise eligibility policy for less common/future TitleTypes remains a catalog/product rule, not a reason to bind collection entries to Release.

| ID | Decision | Recommended default |
|---|---|---|
| DC-01 | Should a rating belong to Title or Release? | **Owner-approved:** canonical Title; one current vote per user per Title |
| DC-02 | Should collection membership belong to Title or Release, and which TitleTypes are eligible? | **Owner-approved:** canonical Title; Album, Single and EP are eligible examples; other TitleTypes follow catalog eligibility policy |
| DC-03 | Is arithmetic average with vote count an acceptable ranking baseline, and should a minimum-vote threshold apply? | Average + count; threshold still needs value/policy |
| DC-04 | Is one primary Artist per Title acceptable for the first release? | Yes, with explicit future collaboration support |
| DC-05 | Is LineUpMember sufficient as the official membership fact, without a second direct ArtistMembership? | Prefer LineUpMember; use historical LineUp occurrences and separate formation/member periods as proposed in artist-membership-and-credits.md; retain direct ArtistMembership only for a distinct fact not represented by a formation |
| DC-06 | Must first release distinguish multiple recordings/versions of a Song? | **Owner-approved (2026-12-06, superseded 2026-12-08):** no; studio-only V1, defer Recording and alternate-performance modeling — **this row is historical only.** The 2026-12-08 owner decision supersedes it: Recording/RecordingVersion are approved and Track references a RecordingVersion. Whether V1 remains studio-only was decided by the owner on 2026-12-11 — see open question (a) in the register. |
| DC-07 | What initial Genre taxonomy and query facets are required? | Controlled catalog; TitleGenre and SongGenre approved; OR/AND supported with OR default; exact taxonomy/hierarchy open |
| DC-08 | Which credit roles and catalog targets must be supported in the first release? | Person-level TitleCredit and SongCredit are owner-approved; exact starter Role vocabulary and applicability remain proposed (see artist-membership-and-credits.md) |
| DC-09 | Should catalog deletion be restricted/archived when references exist? | Yes; no cascading deletion of history or user data |
| DC-10 | What minimum source/provenance data is mandatory for curated facts? | Source references for biographical and historical assertions |

For the detailed membership and credit model, see [Artist Membership and Musical Credits](artist-membership-and-credits.md). For Title/Release/Song/Recording semantics and first-release alternatives, see [Title, Release, Song and Recording](title-release-song-recording.md). Both are proposals and do not approve schema or migrations.

> **Superseded (2026-12-08):** DC-06 as recorded above (studio-only V1, defer Recording) is historical. The current approved model distinguishes Recordings and RecordingVersions; see the owner decision register in this document.

## 7. Exit criteria before schema and implementation

Domain design can move to EF Core entity/mapping design when:

1. DC-01, DC-03 and DC-04 are explicitly decided; DC-02 is resolved as canonical Title with Artist-associated eligible TitleTypes (Album, Single, EP at minimum).
2. The initial Person/Artist membership and credit scope is defined.
3. Song semantics and the need (or non-need) for Recording are explicit.
4. Genre and date precision are sufficiently defined for the first catalog slice.
5. Delete/archive and user-data preservation rules are documented.
6. The domain invariants are reflected in application use cases and tests.
7. No unresolved choice would force a known destructive or high-cost schema redesign.

Until then, keep the foundation PR as documentation-only and do not generate migrations.

## 12. Owner-confirmed first-version studio catalog boundary (2026-12-06)

**Superseded (owner decision 2026-12-08).** The studio-only V1 boundary, the `TitleFormat`/`TitleFormatSong` model and the exclusion of Recording recorded in this section are historical only. The current model is Song → Recording → RecordingVersion, Title → TitleSong → Song, Release → ReleaseMedium → Track, with multi-Title Releases. Retained as history; do not use as the current target. The "exactly one Artist per Title" sentence below was not superseded by the 2026-12-08 approvals — it was confirmed by the owner on 2026-12-11; see question (d) in the register.

**Accepted by the product owner (2026-12-06; superseded 2026-12-08 as noted above).** This decision was authoritative over conflicting alternatives elsewhere in this proposal at the time.

The first version is an encyclopedia of Artists and their studio-recorded works. Studio Albums, Singles, EPs and other supported studio TitleTypes are included. Live recordings and live releases are explicitly deferred to a possible future version.

V1 catalog relationships:
- `Title` identifies the canonical studio catalog item and has a TitleType.
- `TitleFormat` identifies a medium/format in which the Title is available; format is distinct from TitleType. — **Superseded (2026-12-08):** replaced by `ReleaseFormat` (reusable catalog) + `ReleaseMedium` (concrete medium in a Release, with a required ReleaseFormat).
- `Release` identifies a concrete publication/edition of a Title/format.
- `Song` is the canonical song identity; it can appear in multiple Titles.
- Legacy `TitleSong` represented a Title-wide song list; it is superseded in the target V1 model by unordered `TitleFormatSong` membership, while concrete order belongs to `Track`. — **Superseded (2026-12-08):** `TitleSong` is restored as the Title–Song association (with default/initial position, independent of Release); `TitleFormatSong` is replaced (see register, section C).
- `Track` identifies a Song's placement in a concrete Release.
- No independent `Recording` entity is part of V1. — **Superseded (2026-12-08):** Recording/RecordingVersion are now approved.
- `TitleCredit` represents general Person/Role participation in a Title; `SongCredit` represents Person/Role participation specific to a Song. The two levels are independent and are not copied into each other automatically.

A Line-up is an Artist formation record that supports historical lookup and can be selected as an initial template when creating a Title/Songs. Its members and Roles are suggestions only; administrators can remove, change or supplement them. Line-up membership does not automatically create Title or Song credits.

The absence of Recording is a deliberate V1 simplification. If future scope adds live recordings, alternate takes, remixes or distinct re-recordings, introduce and design that extension before cataloging those distinctions. — **Superseded (2026-12-08)** as to the absence of Recording. This approval does not close the full Role taxonomy, rating policy, genre, dates or lifecycle decisions. Separately, the owner has confirmed that each Title belongs to exactly one Artist; multi-Artist Title ownership is not supported in V1. A collaboration or compilation that needs a single catalog owner must be represented by one Artist identity for that Title. — **Decided 2026-12-11 (see question (d) in the register):** a Title has exactly one Artist, confirming this sentence.


## 13. Person, membership, Role and credit design refinement (2026-12-06)

> **Superseded (owner decision 2026-12-08):** this section describes the old V1 model (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). It is retained as history only; the current model is Song → Recording → RecordingVersion, Title → TitleSong → Song, and Release → ReleaseMedium → Track (see the owner decision register in this document). Do not use this section as the current target.

The owner-approved semantics for Person/Artist identity, Line-up, TitleCredit and SongCredit are detailed in [Person, Artist Membership, Line-ups, Roles and Credits](artist-membership-and-credits.md).

### Recommended domain shape — still proposed where noted

- Keep Person and Artist as separate identities; Person.BirthName is the human birth name, and optional Person.ArtistId identifies only the individual/solo Artist identity.
- Use a controlled Role catalog. Roles belong to contextual associations, not globally to Person.
- Use LineUp → LineUpMember → Person to represent the People in an Artist formation. Use LineUpMemberRole for one or more suggested Roles. This is the recommended V1 replacement for a second direct ArtistMembership table, pending owner confirmation.
- Use explicit TitleCredit(Title, Person, Role) and SongCredit(Song, Person, Role) associations. They are independent and never auto-propagate.
- Do not add ReleaseCredit, TrackCredit or Recording to V1. — **Superseded (2026-12-08)** as to Recording: Recording/RecordingVersion are now approved. (ReleaseCredit/TrackCredit remain not approved.)
- Derive Person Discography from TitleCredit and SongCredit → Song → TitleFormatSong → Title; return distinct Titles. — **Superseded (2026-12-08):** the path is now SongCredit → Song → TitleSong → Title (TitleFormatSong is replaced).

### Important open points before schema design

- Confirm whether LineUpMember is sufficient as the official membership fact; a separate ArtistMembership should be added only if a distinct membership fact cannot be represented through LineUp.
- Whether a Title is related to one or multiple Line-ups for historical Discography.
- Line-up/membership date precision and periods.
- Initial Role vocabulary and context applicability.
- Exact Person biography fields, credited-as/detail metadata and provenance.
- Artist-level collaboration credits.

These are domain-design questions. No EF entities, mappings, migrations or UI are authorized by this proposal.


## 14. Format-specific Song membership — owner clarification (2026-12-06)

**Superseded (owner decision 2026-12-08).** The `Title → TitleFormat → TitleFormatSong → Song` chain, the Release-of-one-TitleFormat rule and the "no default sequence" direction in this section are historical only. `TitleFormat`/`TitleFormatSong` are replaced by `ReleaseFormat`/`ReleaseMedium`/`TitleSong` (see the register, section C). Whether the `(Title, Song)` format-pertinence/uniqueness rule survives in the new model is OPEN — see open question (b) in the register; whether TitleSong carries a default/initial position is OPEN — see open question (c).

The owner clarified that a Song can belong to only one Format of a given Title, while the same canonical Song may be reused in other Titles (for example, an Album and a Single).

This supersedes the earlier Title-wide `TitleSong` recommendation in the V1 model. The proposed relationship chain is:

`Title → TitleFormat → TitleFormatSong → Song` — **superseded chain (2026-12-08); current chain: `Title → TitleSong → Song`, with `Release → ReleaseMedium → Track`.

A concrete `Release` belongs to one `TitleFormat`; its `Track` rows represent the actual Song occurrences and order for that edition. Track must only reference a Song that belongs to the same TitleFormat as its Release. This invariant must be enforced by persistence, not only by UI or endpoint validation. The membership uniqueness is at `(Title, Song)` scope, preventing one Song from being assigned to both LP and CD formats of the same Title. A TitleFormatSong association means that the Song occurs in at least one Release of that format; it does not imply that every edition contains it. Edition-exclusive bonus tracks are represented by Track rows only on the Releases that contain them. No default sequence is recommended on TitleFormatSong in V1; concrete Release Track order is authoritative. — **Superseded (2026-12-08):** this paragraph describes the replaced TitleFormat model. The current tracklist is `ReleaseMedium → Track`, where Track references its source Title and a RecordingVersion. Whether the `(Title, Song)` uniqueness rule survives is OPEN (question (b)); whether TitleSong has a default/initial position is OPEN (question (c)).

The detailed proposal is in [Title, Format, Song and Release tracklist model](title-format-song-model.md). The owner-defined one-Format-per-Title membership behavior and Title + Song uniqueness are accepted. Exact composite key strategy and concrete Track position constraints remain to be finalized before schema design. A Song may appear more than once on a concrete Release if represented by separate Track occurrences. No entity, EF mapping, migration, endpoint or UI is created by this clarification.


## 15. Musical genre tags — Title and Song confirmed (2026-12-06)

The owner confirmed that each canonical Title may have optional genre tags and may carry more than one tag at the same time. The target domain uses a controlled Genre catalog and an explicit many-to-many TitleGenre relationship. Examples include Hard Rock, Classic Rock, Heavy Metal, Krautrock and Progressive Rock. Genre is a catalog-managed vocabulary covering genres, subgenres and useful style labels; it is not a fixed enum, free-text field or exclusive classification. Tags attach to canonical Title, not individual Releases or Formats.

The owner later explicitly approved optional, independent Song tagging through SongGenre. Both TitleGenre and SongGenre are many-to-many associations to the controlled Genre catalog; neither inherits from or aggregates into the other. Artist-level tags and taxonomy hierarchy/aliases remain open. Query filtering supports OR and AND across multiple selected Genres, with OR as the default.

The detailed recommendation and source lineage are in [Musical genre classification](genre-classification.md). Legacy Rockpedia's `Genre` enum is historical prior art only; the target model refines it into an extensible controlled catalog. No entities, mappings, migrations, endpoints, UI or automatic classification were implemented. Intelligent ingestion remains deferred until conventional CRUD is operational.


## Source / Evidence — domain closure status (2026-12-06)

**Recommended, pending owner confirmation:** separate reusable Source records from claim-specific Evidence records; attach Evidence to LineUp, LineUpMember, TitleCredit and SongCredit through strongly typed FK-backed associations. The evidence aspect must identify the exact assertion (formation existence/name/start/end, membership/individual start/end/role, or Title/Song credit participation/role/detail). Conflicting evidence must be retained and referred for editorial review.

Recommended minimum provenance is source evidence for LineUp existence, official membership and work credits, plus endpoint-specific evidence for each populated historical membership/formation date. Whether unverified facts may be published, mandatory evidence policy, exact fields, confidence/review states and normalized persistence shape remain open.

See [Source and Evidence model](source-evidence-model.md). This is domain design only; no persistence or intelligent-ingestion implementation is authorized.


## Administrator-only catalog and research-policy maintenance — owner-confirmed (2026-12-06)

- Only Administrators may create, edit or delete shared RockPedia encyclopedia/catalog data. This includes Artists, People, Titles, Songs, line-ups/memberships, credits, bibliographic Sources and Evidence.
- Ordinary users may browse the catalog, vote on eligible Titles and Songs, and create/read/update/delete only their own personal collection entries. They cannot modify shared catalog data or research policy.
- Only Administrators may refine the normative research criteria and workflow documents maintained as Markdown files in the version-controlled RockPedia repository. Changes remain reviewable through Git history/pull requests. This does not imply an in-app Markdown editor or authorize ordinary users to change criteria.
- Future intelligent ingestion is an administrator-operated catalog-maintenance capability. Research agents may prepare findings/proposals but cannot write canonical data directly; an authorized administrator reviews and explicitly approves promotion.
- Repository criteria are the canonical policy source. Research runs should retain the criteria version/commit used so later edits do not alter the historical basis of an earlier review.

This authorization boundary applies to the shared encyclopedia and research-policy maintenance, not to private user data. Administrator access to another user's personal collection or rating is not implied.


## Public community comments — owner-confirmed capability (2026-12-06)

Registered users may publish public, user-authored comments about a specific Artist, canonical Title or canonical Song. Each of those catalog item types has a separate associated comments list. Comments are independent of numeric Ratings and Top 10 calculations, do not modify canonical catalog records, and are distinct from private CollectionEntry Observations/Comments. The authenticated local user is the author; clients cannot supply another user's identity. This is user-generated community content and does not weaken the administrator-only shared catalog CRUD boundary. Comment cardinality, edit/delete lifecycle, validation, ordering, reporting/moderation, retention and relational persistence shape remain open. No implementation is authorized by this capability decision.


## Public community comment lifecycle — owner-confirmed (2026-12-06)

- Enforce one current comment per `(ApplicationUserId, target item)` for each supported target type: Artist, Title and Song. The same user may comment on many different items.
- The author may edit or delete their own comment. Deletion removes the comment from public display; exact hard/soft deletion and retention/audit behavior remain to be defined.
- Users may report comments. Administrators may review and moderate comments, including hiding/removing inappropriate content. Exact moderation states, report reasons, notifications and appeal process remain open.
- Comment text has a maximum length; the numeric maximum and formatting rules remain open.
- Each Artist, Title and Song has its own comments list, with ordering and pagination. Default order, page size and optional sort choices remain open.
- The server derives author identity from the authenticated local user; client-supplied author IDs are not trusted. Comments do not alter canonical catalog data or rating aggregates.
- Persistence must enforce uniqueness and referential integrity for all three target types. The precise FK-backed schema remains open; avoid an unconstrained polymorphic target reference.

This closes the user-visible capability/lifecycle decisions but does not authorize schema, EF entities, migrations, endpoints, UI or implementation. Moderation details and numeric presentation/validation limits remain design work.


## User reports of potentially incorrect encyclopedia information — owner-confirmed (2026-12-06)

Registered ordinary users must have a way to alert Administrators that information in a shared encyclopedia record may be incorrect. The report is associated with the relevant catalog record and is routed for administrative review. Administrators decide whether a canonical correction is warranted and perform any catalog change under the existing Administrator-only CRUD policy. A report never edits or automatically updates the shared record. This capability is distinct from reporting inappropriate community comments; their purposes, targets and review semantics must remain distinguishable.

The basic user capability and administrative-review boundary are owner-approved. Exact report payload (field/relationship pointer, explanation, suggested correction, optional Source/URL), duplicate handling, statuses/lifecycle, user-visible tracking, notifications, rate limits, retention/audit and whether administration surfaces are shared with comment reports remain open. No report entity, schema, endpoint, UI or notification implementation is authorized by this decision.


The recommended relational shape and remaining design questions for community comments, comment reports and incorrect-catalog-information reports are consolidated in [Community Comments and Catalog Reports](community-comments-and-catalog-reports.md). Typed foreign keys and database constraints are recommended; exact schema remains unapproved.


## 8. Consolidated community and user-contribution model (recommendation)

This section consolidates community interactions with the existing ApplicationUser, Rating and CollectionEntry concepts. It is a conceptual/relational recommendation, not an approved physical schema.

### 8.1 Ownership and separation

All user-owned records reference the RockPedia-local `ApplicationUser`. The authenticated external identity remains mapped by the existing `(iss, sub)` integration; no feature accepts an authoritative user ID from the client.

| Concept | Owner | Target | Visibility / effect |
|---|---|---|---|
| Rating | ApplicationUser | One canonical Title or Song | Public aggregate; score 1–5; contributes only to the corresponding ranking |
| CollectionEntry | ApplicationUser | One eligible canonical Title | Private; optional Observations; no public rating effect |
| CommunityComment | ApplicationUser | One Artist, Title or Song | Public text; no catalog or rating mutation |
| CommentReport | ApplicationUser (reporter) | One CommunityComment | Private administrative review |
| CatalogInformationReport | ApplicationUser (reporter) | One shared catalog record | Private administrative review; never edits catalog |
| CommentModerationAction | Administrator | One CommunityComment | Audit of hide/remove/restore decisions |
| ReportReviewAction | Administrator | One report | Append-only review history |

These are separate records and use cases. A Rating must not contain review/comment text; a CollectionEntry observation must not become public; a CommunityComment must not count as a vote; a report must not become a catalog edit.

### 8.2 Suggested relational invariants

- `Rating`: one current row per (ApplicationUserId, TitleId) OR (ApplicationUserId, SongId), with exactly one target FK populated; enforce 1–5 score and uniqueness with separate partial unique indexes. The target-specific CHECK and indexes prevent a user from accidentally having both a Title and Song rating in one row.
- `CollectionEntry`: FK to ApplicationUser and Title; unique (ApplicationUserId, TitleId); Observations nullable and private. The unique pair is the recommended interpretation of one personal catalog membership per Title.
- `CommunityComment`: one row with exactly one of ArtistId, TitleId or SongId; author FK; plain-text Body; CreatedAt/UpdatedAt; separate author-deletion and moderation visibility state. Enforce one current comment per author/target with three partial unique indexes.
- `CommentReport`: FK to CommunityComment and reporter ApplicationUser; reason, optional details and submission time. Do not enforce a universal one-report-per-user/comment constraint; separate reports may contain materially different context.
- `CatalogInformationReport`: reporter FK, required explanation, optional suggested correction and supporting URL, one typed target FK, submission timestamp and current workflow state. Its exact target FK set must match the catalog entities approved for user reporting.
- `CommentModerationAction`: FK to CommunityComment and acting Administrator; action (hide/remove/restore), timestamp, reason and optional internal note.
- `CommentReportReviewAction` and `CatalogInformationReportReviewAction`: each has a typed FK to its corresponding report, acting Administrator, transition/outcome, timestamp and resolution/internal note. Separate tables preserve FK integrity without a generic target ID.
- Use database CHECK constraints, foreign keys, unique/partial indexes and application validation together. Never rely only on UI checks.

### 8.3 Important comment uniqueness nuance

The partial unique index should exclude only comments explicitly deleted by their author, not comments hidden or removed by an Administrator. Otherwise an author could evade a moderation removal by immediately posting a replacement. Keep author deletion distinct from moderation status (for example, nullable `AuthorDeletedAt` plus a moderation visibility/status field). A hidden/removed comment remains the author's current comment until author deletion or a separately approved administrative lifecycle decision. Preserve the comment row for report/audit references.

### 8.4 Catalog report target integrity and growth

The current product model points toward reportable targets including Artist, Person, Title, Song, LineUp, LineUpMember, TitleCredit, SongCredit, TitleFormat, Release and Track. A single report table with nullable typed FKs plus an exactly-one-target CHECK is feasible, but its constraint grows as target types are added. Keep this as a trade-off to validate during schema design; alternative is separate report tables by target family, not an unconstrained `TargetType + TargetId`. Source/Evidence targets should be added only after their public/catalog lifecycle is closed.

The field/relationship locator should be a stable, validated key from a server-defined allow-list for the selected target type. It is contextual metadata, never a dynamic property name or write instruction. Suggested correction remains untrusted text and must be reviewed by an Administrator.

### 8.5 Aggregate and query boundaries

- Rating aggregates and Top 10 calculations read only current Rating rows. Community comments, reports, collection observations and moderation actions never enter rating calculations.
- Public comments queries filter to the public-visible moderation state and non-author-deleted records, then apply deterministic ordering (recommended newest first with Id as a stable tie-breaker) and server-side pagination.
- Comment/report administration queries are separate from public catalog read models. Reporter-facing report status, if approved, is scoped to the authenticated reporter.
- Collection reads/writes are always scoped by authenticated ApplicationUser; client-supplied ApplicationUserId is ignored/rejected.
- Report and moderation history is not exposed in public catalog endpoints.

### 8.6 Lifecycle and deletion

Preserve report and review-action records when comments are hidden/removed or catalog records are retired. Prefer restrictive deletion/soft-retirement of referenced catalog records over cascading away report history. Account deletion/anonymization and legal retention need an explicit privacy policy before implementation. Do not choose cascade behavior merely for EF convenience.



## Owner decision: independent Song genre tagging — 2026-12-06

The owner explicitly confirmed that canonical Songs may have optional Genre tags, independently of Title genre tags. The V1 domain therefore includes both `TitleGenre` and `SongGenre`, each as a many-to-many association to the shared controlled `Genre` catalog. A Title or Song may have zero, one or multiple Genres.

The associations are independent: Title genres are not copied to Songs, and Title genres are not inferred by aggregating Song genres. A Song reused across Albums, Singles, EPs, TitleFormats or Releases retains one canonical SongGenre classification. Genre queries distinguish direct Song classification through SongGenre from contextual filtering through the Genres of Titles containing that Song. The owner also approved supporting both OR and AND for multi-Genre selection, with OR as the default. Artist-level genre tags and Genre hierarchy/aliases remain open.

This is a domain/product approval only. It does not approve a physical schema, EF entities/mappings, migrations, API contracts/endpoints, UI or intelligent-ingestion implementation. V1 SongGenre classifies the canonical Song identity, not individual recordings or performances; revisit that boundary if a future Recording/version model is approved.


## Owner decision: Genre multi-select query semantics — 2026-12-06

The owner approved supporting both OR and AND when users select multiple Genre tags, with OR as the default.

- OR matches a record with at least one of the selected Genres.
- AND matches a record with every selected Genre.
- With one selected Genre, the modes are equivalent; with no selected Genre, no Genre predicate is applied.
- The selected mode must be explicit query state and preserved through navigation, pagination and drill-down.
- The mode applies within each Genre classification dimension. If multiple distinct dimensions are active (for example, direct SongGenre and contextual TitleGenre), those dimensions combine with AND, while each dimension independently applies its selected OR/AND mode.
- Direct Song classification and Title-context classification remain distinct filter dimensions.

This is a query/product behavior approval only. It does not authorize persistence changes, API implementation, UI implementation or schema changes.


## Owner clarification — configurable ranking eligibility and Settings preview (2026-12-06)

The owner approved that Top 10 minimum-vote eligibility must consider both community size and actual participation:
- Registered RockPedia user count.
- Global count of current ratings across canonical Titles and canonical Songs.

The global total counts current Rating records, not historical vote changes, comments, reports or collection entries. It is a RockPedia-local community measure. The policy is to be configurable by Administrators in **Administration → Settings → Rankings**, using ordered tiers with minimum registered-user count, minimum global current-vote count and resulting minimum VoteCount per ranked item. Both community thresholds must be met for a tier to apply; the highest qualifying tier determines the item threshold. Exact tier boundaries/default values remain open.

The owner also requested a preview of the resulting Top 10 Artists, Titles and Songs using unsaved Settings values. The preview must reuse the public rankings' server-side calculation/query logic; show AverageScore and VoteCount; disclose effective thresholds and exclusions; compare saved/current results with proposed results; and identify additions, removals and position changes. Previewing must not persist Settings or alter public rankings. Explicit Save Settings is the persistence boundary.

For Artist eligibility, the item's VoteCount remains the pooled count of current Title-rating records across eligible Titles after active filters; Song votes are excluded. Title and Song eligibility use their own canonical current-rating counts. If fewer than ten items meet the selected threshold, show fewer than ten rather than silently relaxing it.

Exact tier values and ranking tie-breaks remain open. This is a product/workflow decision only; no schema, Settings entity, endpoint, ranking implementation, migration or UI is authorized by this clarification.


## Owner clarification — deterministic Top 10 tie-break order (2026-12-06)

The owner approved the same deterministic ordering for Artist, Title and Song Top 10 results:
1. Full, unrounded arithmetic AverageScore descending.
2. VoteCount descending when the exact averages are equal.
3. Canonical display name ascending, case-insensitive.
4. Stable unique identifier ascending as the final deterministic tie-break.

VoteCount is a secondary evidence/confidence preference only; it does not modify the average. The ordering must be identical in public rankings and unsaved Settings previews, and must remain stable for pagination and comparison. The concrete PostgreSQL collation/comparison implementation remains a query-design/verification detail. Exact threshold tier values remain open. This clarification authorizes documentation only, not implementation.


## Owner decision — initial ranking threshold tier values (2026-12-06)

The owner approved the following initial defaults for **Administration → Settings → Rankings**:

| Tier | Minimum registered RockPedia users | Minimum global current Title + Song votes | Minimum contributing votes per ranked item |
|---|---:|---:|---:|
| 1 — Initial | 0 | 0 | 1 |
| 2 | 50 | 100 | 2 |
| 3 | 200 | 500 | 3 |
| 4 | 500 | 1,500 | 5 |
| 5 | 1,000 | 5,000 | 10 |

Both community thresholds must be met, and the highest qualifying tier applies. The per-item minimum is then enforced against the exact VoteCount contributing to each item's average: Title's own current Title votes; Song's own current Song votes; Artist's pooled current Title votes across eligible Titles after active filters, never Song votes. If fewer than ten items qualify, show fewer than ten rather than reducing the threshold.

These values are initial defaults, not hard-coded limits. Administrators may change the ordered tiers in Rankings Settings. The page's explanatory guidance and unsaved Top 10 preview remain required; only explicit Save Settings persists edits. The example values are not a schema or implementation approval.

This closes the initial threshold-default decision. It does not authorize implementation ahead of the project's domain, database, API and conventional CRUD gates.


## Owner decision — Line-up and membership temporal semantics (2026-12-06)

The owner approved the temporal model specified in [Person, Artist Membership, Line-ups, Roles and Credits](artist-membership-and-credits.md): the LineUp period and each LineUpMember period are independent; all date endpoints are independently optional and missing values mean unknown; official roster changes create new historical LineUp occurrences; returns (including reconstituted rosters) create new occurrences; a Person appears at most once per occurrence; and partial date precision is preserved without inventing missing components. Ambiguous chronology is retained for editorial review.

This is a domain decision only. It does not approve persistence schema, EF mappings, migrations, API endpoints or UI. The Title–Line-up relationship, Role vocabulary/applicability and Source/Evidence policy remain open.


## Owner decision — optional single Line-up per Title (2026-12-06)

The owner rejected the proposed many-to-many TitleLineUp and per-Song TitleLineUpSong model as unnecessary complexity for RockPedia's intended catalog. A Title may belong to zero or one Line-up. A Line-up may therefore have zero or many associated Titles. If assigned, the Line-up must belong to the same Artist as the Title. All canonical Songs belonging to that Title contribute to the Line-up Songbook; there is no per-Song formation attribution. A Title without a Line-up remains valid and still contributes to the Artist Songbook. This association does not create Person credits, and selecting a Line-up as a creation template does not automatically establish the historical association.

The intended catalog is a curated studio-work catalog to complete an Artist's studio Songbook meaningfully, not an exhaustive inventory of every commercial title/edition. Inclusion rules for compilations/Greatest Hits remain open; do not add them merely for exhaustive release coverage, but consider them when they add relevant studio-song coverage otherwise missing.

This supersedes the earlier proposed many-to-many/per-Song association. The decision approves domain semantics only, not EF entity shape, FK/composite constraints, migrations, API or UI.

## Owner decision — contextual Role vocabulary (2026-12-06)

The owner approved one reusable Role definition catalog with explicit context applicability. The initial vocabulary is:

- **LineUpMemberRole:** Vocals, Guitar, Bass, Drums, Keyboards, Percussion.
- **TitleCredit:** Producer, Co-producer, Arranger, Recording Engineer, Mixing Engineer, Mastering Engineer, Vocals, Guitar, Bass, Drums, Keyboards.
- **SongCredit:** Vocals, Backing Vocals, Guitar, Bass, Drums, Keyboards, Percussion, Composer, Lyricist, Arranger.

The vocabulary is a starter set, not exhaustive; additions are driven by documented catalog needs. A Role can be shared across contexts only where explicitly allowed. Invalid combinations must be rejected (for example, Producer is not a LineUpMemberRole). Roles remain contextual to membership or credit associations and are never permanent Person attributes. Do not create separate Role catalogs per context or a generic rules engine.

The design preserves the distinction from RockCatalog's global PersonRole pattern, which stores roles directly on Person. RockPedia requires contextual membership/work roles instead.

This approves domain semantics and initial vocabulary only. Exact Role-to-context persistence, EF mappings, constraints, seed implementation, migrations, endpoints and UI remain for later design.

## Owner decision — Person Songbook eligibility (2026-12-06)

The owner confirmed that a Person's Songbook contains only canonical Songs with an explicit `SongCredit` for that Person. A `TitleCredit` alone does not imply participation in every Song on the Title. Person Discography remains broader: it includes a Title when the Person has either a `TitleCredit` or at least one `SongCredit`. This keeps general Title participation distinct from song-specific contribution.

This closes the Person Songbook attribution rule at the domain/query level only. It does not authorize schema, EF mappings, migrations, endpoints, query implementation or UI.


---

# Owner decision register — consolidated decisions from 2026-12-08

**Authority:** This section records explicit owner decisions made after the earlier domain proposals. Where it conflicts with older recommendations or proposals in this document or linked documents, this newer decision register takes precedence. It does not silently approve a persistence schema, migration, API or UI implementation.

## A. Person activity, Roles and templates

### Person activity periods

- Person activity periods are independent of biographical dates.
- A Person may have multiple activity periods; interruptions and returns must be representable without overwriting earlier periods.
- Do not infer activity periods from birth/death dates or from Artist, Line-up, Membership or credit dates.
- Exact activity-period attributes, activity taxonomy and evidence requirements remain open for schema design.

### Shared Role catalog

- RockPedia has one reusable Role catalog shared by contextual relationships, including Line-up membership roles and credits such as Recording, Song, Title and Release credits where those contexts are supported.
- The same Role definition may be reused in different contexts; do not create duplicate Role records solely because the context differs.
- Role aliases preserve alternate, historical or source-specific nomenclature without duplicating the canonical Role.
- Role catalog items are administered by Admin. An item in use cannot be physically deleted; it may be deactivated and later reactivated. Deactivation prevents new use/suggestions but preserves existing historical references. Reactivation makes it available again without changing existing relationships.
- The shared Role catalog does not make a Role a permanent factual attribute of a Person.

### Person default Roles

- A Person may have **more than one** default Role. This supersedes the earlier one-default-role alternative.
- Person default Roles are templates/suggestions for relevant Person/Role forms, not evidence and not factual credits or memberships.
- A template may prefill candidate values only. The user must confirm, change or remove each suggestion. It must not create relationships automatically, establish participation, or dynamically inherit later changes.
- Deactivating a default Role removes it from future suggestions but does not erase historical associations.
- The exact association name and persistence shape remain open; do not model these suggestions as proof of a global PersonRole fact.

## B. Artist formations, Memberships and contextual roles

- A Line-up belongs to one Artist and may exist without Membership records while historical research is incomplete.
- A Membership may exist without any Role when official participation is established but the function is unknown.
- A Person may have multiple Memberships in the same Artist, preserving separate passages, Line-ups and periods. A Person may also participate in different Artists simultaneously.
- A Membership has its own period, independent of the overall Line-up period. Incompatible known dates should produce an administrative warning, not an automatic block. Unknown or partial dates do not prevent entry.
- A Membership may have multiple Roles. Each MembershipRole has its own independent period; a Role period need not cover the whole Membership period.
- A Person may exercise multiple Roles simultaneously in one Membership. A departure from a Role followed by a return is represented by separate period records; do not overwrite the earlier interval.
- Line-up and Artist periods are independent. Ending a Line-up does not automatically close Memberships or their Roles. Ending an Artist does not automatically close its Line-ups, Memberships or Role periods.
- Line-up names need not be unique at data-entry time. When homonymous Line-ups exist within the same Artist, the application adds a differentiator on save (for example, `Mark II (a)` and `Mark II (b)`). The differentiator is administrative/display disambiguation, not necessarily part of the historically official name. The system generates it and Admin may adjust it. Name/differentiator changes do not change the Line-up identity or its relationships.
- A Line-up may have unknown overall dates; a Membership may have unknown or approximate dates. Do not invent missing precision or infer one period from another.

## C. Catalog relationships and structural integrity

- Catalog entities may be created progressively without requiring all complementary relationships to exist. In particular, Artist may have no Line-up or Title; Title may have no Song or Release; Song may have no Title or Recording; Recording may have no Release or Track; Release may temporarily have no Title association while its work is unidentified; Line-up may have no Membership; Membership may have no Role.
- This permission for incomplete catalog knowledge does not remove structural ownership/context FKs that define an entity's identity. Required structural relationships and optional complementary relationships must be distinguished explicitly in the eventual relational model.
- A Track may be associated only with a Title that is also associated with the ReleaseMedium containing that Track. Enforce the consistency across Track, Title and ReleaseMedium, including multi-medium/box-set cases.
- Track-to-RecordingVersion associations may describe a whole version or a selected time range. Start and End are optional; when both are present, Start must precede End. When RecordingVersion duration is known, the range must fit within it. When duration is unknown, validate Start < End but do not invent a maximum bound. Ranges from different RecordingVersions may overlap. Track duration remains independent of summing source ranges.
- Recording and RecordingVersion are distinct concepts in the latest owner discussion. This explicitly conflicts with older V1 text that deferred Recording and alternate-performance modeling. The latest decisions are recorded here, but the older V1 scope and linked documents have not yet been fully reconciled. **Do not use the old “no Recording in V1” statement as settled without resolving this document-level conflict.**
- Song composition credits remain attached to Song. They are not automatically copied to Recording or Track, including when a Track represents a medley.
- Recording.Artist and Track.Artist are independent associations with different meanings; neither is inferred from the other.
- Release may contain Titles by different Artists. Release does not require its own Artist; Artists are determined through associated Titles.
- A Release may temporarily have no Title association while identification is pending; it may be associated later.
- A Title may exist independently of any Release. A Song may exist independently of Title and Recording. A Recording may exist independently of Release and Track.
- **Destination of `TitleFormat`/`TitleFormatSong` (reconciled 2026-12-11, per the owner decision of 2026-12-08): `TitleFormat` and `TitleFormatSong` are REPLACED — not retained alongside the new model.** Mapping: `TitleFormat` → `ReleaseFormat` (reusable format catalog) + `ReleaseMedium` (concrete medium inside a Release, with position and a required ReleaseFormat); `TitleFormatSong` → `TitleSong` (canonical Title–Song association, independent of Release); Release of a single TitleFormat → multi-Title `Release` via `ReleaseMedium → Track` (Track belongs to a ReleaseMedium and references its source Title and a RecordingVersion). **The old and new models must not coexist as duplicate abstractions.** Any remaining `TitleFormat`/`TitleFormatSong` text in this repository is historical and superseded, retained only as design rationale.

## D. Person/Artist memberships versus contributions

- Official membership and work-specific contribution remain independent facts.
- A Person may be an official member and also have one or more credits for the same Artist.
- A Person with no official Membership may still have credits associated with an Artist through Songs, Recordings, Titles or Releases.
- Credits alone never create Membership; Membership never creates Credits.
- Person → Artists presents Official Memberships separately from Other Contributions. Other Contributions are derived only from explicit Credits; no inference from dates or other members.
- Artist → People/Roles presents Official Members separately from Other Contributors. A Person may appear in both categories for the same Artist.

## E. Catalog administration, templates and lifecycle

- Shared catalog CRUD is Admin-only. User does not create or edit shared catalog records. User write access is limited to the already-defined user-facing capabilities, including personal collection/notes and public community comments, ratings and catalog-information reports as previously specified. Visitor is read-only.
- Do not put comments, notes, ratings, collections or reports into the shared catalog's editorial publication workflow. Community-comment moderation is moderation, not editorial approval.
- Catalog states discussed are Draft, Published and Archived, administered by Admin. The exact transitions, public visibility of Archived records, revision/version behavior when editing a Published record, and publication semantics remain **pending**. In particular, no User-submitted catalog edit or approval workflow is authorized.
- Catalog templates reuse existing records to prefill relevant forms. The user confirms, edits or removes suggestions. Templates never create links automatically, are not evidence, and do not provide dynamic inheritance.
- For administrable catalogs, Admin may create, rename, deactivate and reactivate items. Items in use cannot be physically deleted. Deactivated items are unavailable for new associations/suggestions but remain visible on existing records and are not automatically replaced. Aliases may be maintained where useful.

## F. Identity and authorization

- Auth-Gateway remains responsible for central authentication and identity. RockPedia owns local ApplicationUser/profile, authorization and the application role assignment.
- There are only three access contexts: `Visitor`, `User` and `Admin`. Do not create configurable/custom role profiles.
- Visitor is anonymous and is not a persisted account Role. Visitor can read public/published catalog content and cannot write.
- An authenticated account receives User by default. Admin is an explicit RockPedia-local authorization assignment, subject to the existing Auth-Gateway integration and documented bootstrap mechanism.
- Do not duplicate or redesign the existing Auth-Gateway Admin bootstrap. Its established integration configuration remains the source for first-admin provisioning; identity linking uses validated `(iss, sub)`, never email equality.
- User may use only the explicitly approved user capabilities. User cannot create/edit Artists, People, Titles, Songs, Releases, Recordings, Line-ups, memberships, credits or other shared catalog records.
- Authorization must be enforced server-side as well as reflected in UI visibility.

## G. Audit and access logging

### Change audit

- Every database write operation must generate historical audit information, not only exceptional administrative operations.
- The audit identifies the affected entity/record, operation, timestamp, actor and before/after values where applicable.
- The CRUD page for a record displays the timestamp and user of its last change.
- Audit covers human users, Admins, agents, integrations and automated processes; automated actors identify the agent/process and execution where available.
- Failed write attempts are recorded distinctly from successful persisted changes. A rolled-back transaction is not represented as a persisted data change; record the rollback and cause.
- All writes in one logical compound operation share a transaction/correlation identifier. Preserve the relationship between its individual changes.
- Audit history is immutable through the application, including for Admin. No UI edit/delete operation exists.
- Full history is available from the relevant record and through an Admin-wide query with entity, user, operation and period filters.
- Admin can export audit history as CSV and JSON.
- Exact before/after serialization, sensitive-field redaction, retention, integrity/tamper-evidence and operational storage details remain open.

### Access log

- Access logging is separate from change audit and covers anonymous Visitors and authenticated accounts.
- Record timestamp, full client IP, authenticated local user when available, access context (Visitor/User/Admin), requested resource/page, User-Agent, HTTP result/status, Referer when supplied, and authentication-flow events involving Auth-Gateway (failed attempts, redirects, callbacks/returns and validation outcome).
- Never log passwords, access/refresh/ID tokens, cookies, secrets or other credential material.
- Access-log consultation is Admin-only. Logs are immutable through the application; automatic retention cleanup is the only approved deletion path.
- Retention period is configurable by Admin within the limits of the privacy policy and applicable law. Full IP is retained for security/investigation but visibility is restricted.
- Admin has aggregate access statistics, including unique visitors, authenticated users, popular pages and access trends, with filters by period, access context, page and origin. Distinguish total requests from unique visitors. Authenticated uniqueness uses local account identity; anonymous uniqueness is an approximation based on IP + User-Agent.
- Privacy/legal review, exact retention defaults, proxy/trusted-forwarder IP handling, anonymization and aggregate metric definitions remain open.

## H. Community features — preserve the earlier decisions

This section is a guard against reopening or conflating already-defined capabilities:

- Ratings are numeric 1–5 and independent from comments and personal collections. They target canonical Title and Song according to the previously approved semantics; comments/reports/collections do not affect rating averages or Top 10 rankings.
- Community comments are public user-generated content on Artist, Title and Song, separate from ratings and private collection observations. A registered User may create, edit and delete their own comment; one current comment per author/target. Comments are moderated by Admin. Moderation actions such as hide/remove/restore are not an approval workflow and do not edit the catalog.
- Comment reports target comments. CatalogInformationReports alert Admin to potentially incorrect shared catalog information; they are not edits and never directly mutate the catalog. Admin decides whether a correction is warranted and makes any catalog change separately.
- Personal collection entries and their private Observations/Comments are private to their owner and distinct from public CommunityComments.
- Visitors cannot create comments, ratings, collections or reports.
- Existing open details in the dedicated community/report and collection documents remain pending; do not replace them with new assumptions.

## I. Consolidated pending decisions — priority order

The following are the actual unresolved items to close before schema/API/UI implementation. Do not ask the owner to reconfirm decisions already marked approved above.

### P0 — Resolve contradictions across the current documentation

1. **Closed at domain-semantics level (2026-12-08):** Recording/RecordingVersion semantics, Release with multiple Titles and no required Artist, ReleaseFormat/ReleaseMedium, and Track → RecordingVersion/Title/Artist/ReleaseMedium. Exact persistence keys, structural FKs and constraints remain P1.
2. **Closed at domain-semantics level (2026-12-08):** Release may contain multiple Titles, including Titles by different Artists; no required direct Release.Artist. Track keeps its own explicit Artist association(s).
3. **Closed at domain-semantics level (2026-12-08):** Track belongs to ReleaseMedium, references its source Title and a RecordingVersion; Recording.Artist and Track.Artist are independent. Song composition credits remain on Song.
4. **Closed at domain-semantics level (2026-12-08):** factual contextual Roles remain distinct from multiple Person DefaultRoles, which are form suggestions only. Exact persistence shape remains P1.
5. **Closed at domain-semantics level (2026-12-08):** Admin-only Draft/Published/Archived catalog lifecycle is separate from user comments, ratings, collections and report review; comment moderation is not editorial approval. Exact transitions/visibility/revision behavior remain P2.

## Open scope questions carried from the 2026-12-06 V1 model — decided by the owner 2026-12-11

The following four questions were open after the 2026-12-08 owner approvals. They were **decided by the owner on 2026-12-11** (answers recorded below). The old V1 directions quoted in each item are retained as history; where an owner decision below conflicts with an old direction, the owner decision prevails. The branch search for prior discussion of these questions is recorded in `PROJECT_MEMORY.md` ("Owner decisions on the four open scope questions — 2026-12-11").

(a) **Studio-only scope — decided 2026-12-11:** agent data loading is basically studio-only, but the application must be prepared to register any type of recording (live, alternate takes, remixes, re-recordings, etc.). Prior discussion found: the 2026-12-06 V1 boundary was studio-only with no Recording entity (see §§3, 12, DC-06, all superseded as to Recording); no prior statement distinguished the scope of agent data loading from the application's cataloging capability — that distinction is new in this owner decision. Note: criteria-driven intelligent catalog ingestion remains a future, administrator-operated phase; agents research and prepare proposals and do not write canonical records directly.
(b) **Title–Song membership and ReleaseMedium as template — decided 2026-12-11:** TitleSong is Title-level membership — Title and Song belong to the Title. A ReleaseMedium may inherit the Title's data as a template. Prior discussion found: no prior statement addressed ReleaseMedium inheriting TitleSong data as a template. This decision is consistent with the general template principle in §E ("Catalog templates reuse existing records to prefill relevant forms. The user confirms, edits or removes suggestions. Templates never create links automatically, are not evidence, and do not provide dynamic inheritance."): a template prefills candidate values for confirmation; it does not create links automatically and does not provide dynamic inheritance. The exact persistence expression of any `(Title, Song)` uniqueness invariant in the ReleaseMedium model remains P1.
(c) **TitleSong default/initial position — decided 2026-12-11:** the default position lives on the Title (TitleSong stores the required default/initial position) and is inherited by the ReleaseMedium. This confirms the 2026-12-08 register statement and resolves the conflict with the earlier 2026-12-06 direction of "no default sequence", which was stated for TitleFormatSong (see §14) and is superseded for TitleSong. Prior evidence: legacy `TitleSong.cs` (`TitleId`, `SongId`, `TrackNumber`) and `.github/copilot-instructions.md` ("Title: Album/EP/Single with default tracklist (TitleSongs)") on `main`/`master`.
(d) **Title Artist cardinality — decided 2026-12-11 (confirmation of the existing definition):** a Title has exactly one Artist. Source of the existing definition: §12 of this document (2026-12-06 owner-confirmed boundary): "the owner has confirmed that each Title belongs to exactly one Artist; multi-Artist Title ownership is not supported in V1. A collaboration or compilation that needs a single catalog owner must be represented by one Artist identity for that Title." Also recorded in the §4 table ("Keep one primary Artist per Title in the first release") and in the legacy implementation on `main`/`master` (`Title.cs`: non-nullable `Guid ArtistId` with a single `Artist` navigation). No conflict: the 2026-12-08 approvals (multi-Title Releases, Titles by different Artists in one Release) do not change Title-level cardinality.

> **Reconciliation confirmation (2026-12-11):** P0 items 1–5 above remain **closed at the domain-semantics level** as recorded on 2026-12-08. The implementation gate remains conditioned on documentary reconciliation of the affected documents; this reconciliation does **not** release the gate. Do not create or modify schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure on the basis of this reconciliation alone.

### P1 — Close exact domain and persistence details

6. Exact entity/relationship/field design for Person activity periods, Person DefaultRoles, MembershipRole periods, RecordingVersion ranges, ReleaseMedium persistence and multi-Title Release. ReleaseMedium → ReleaseFormat is approved as exactly one required format; Track position is required and unique within its ReleaseMedium only. Position representation and whether gaps are allowed remain open.
7. Exact date/precision representation and chronology warning rules for Person activity, Line-up, Membership and MembershipRole.
8. Role alias representation, normalization/collision behavior and catalog-specific alias policy.
9. Line-up differentiator persistence/display behavior and deterministic generation/adjustment rules.
10. Entity identity/uniqueness, FK/check/unique constraints, delete/archive/merge/reversal semantics, and transaction boundaries.
11. Audit event schema, before/after redaction, failed-operation capture, rollback/correlation semantics, immutable storage and retention.
12. Access log schema, trusted-proxy IP resolution, privacy policy, retention defaults, unique-visitor calculation and statistics definitions.

### P2 — Close operational and UX details

13. Draft/Published/Archived transitions, whether archived records are public, edit/revision behavior for published records, and restore semantics.
14. Exact User write permissions for all already-approved community/personal capabilities; preserve existing policy rather than adding generic catalog CRUD.
15. Admin screens for audit/access logs, filters, export, statistics and privacy/retention configuration.
16. Last-modified display behavior for records changed by agents, integrations and automated jobs.
17. Community comment/report detail fields, limits, moderation/report states, rate limits, retention and privacy details already marked open in their dedicated document.
18. Exact public catalog visibility rules for Draft and Archived records and treatment of unpublished related records.

**Implementation gate:** this register is documentation of decisions and open questions. Do not create or modify schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure until the P0 contradictions are reconciled and the relevant P1/P2 details are approved.

## Owner decision — recording identity and multi-Title release model (2026-12-08)

**Approved semantic distinction:**
- `Song` is the canonical musical composition.
- `Recording` is one specific captured performance of that composition. A materially different performance is a different Recording.
- `RecordingVersion` is a variant of the same Recording, such as a mix, edit, remaster or other version that does not constitute a new performance.
- A Recording belongs to one Song; a Song may have multiple Recordings; a Recording may have multiple RecordingVersions.

**Approved catalog structure, consolidated with the owner decisions already recorded above:**
- `TitleSong` links a canonical Title to a Song and stores the required default/initial position of that Song in the Title. It exists independently of any Release and is not a Release tracklist.
- `Release` is a concrete publication and may contain multiple Titles, including Titles by different Artists. Release has no required direct Artist; its associated Titles provide that context.
- `ReleaseFormat` is the reusable/administered format catalog. `ReleaseMedium` is a concrete medium within a Release, has an ordering position, and may have an optional identifier.
- The only Release tracklist is `ReleaseMedium → Track`. A Track belongs to a ReleaseMedium, references its source Title, and references a RecordingVersion. The RecordingVersion resolves through Recording to Song.
- Track also has its own explicit Artist association(s). These are independent from Recording.Artist; neither association is inferred from the other.
- The Track's Title must be consistent with the ReleaseMedium's Release: that Release must also be associated with the same Title. Enforce this invariant across multi-medium and box-set cases.
- Where a Recording has no distinct version, Track uses its default RecordingVersion. Do not create duplicate Recording identities merely to satisfy a Track.
- Song composition credits remain attached to Song and are not copied to Recording or Track, including for medleys.

This closes the semantic P0 contradiction between the earlier no-Recording studio V1 proposal and the later approved Recording/RecordingVersion model. It also supersedes the old one-TitleFormat-per-Release and TitleFormat-owned tracklist model. Exact relational keys, required structural FKs, optional relationships, position constraints, persistence/constraint implementation of the mandatory default RecordingVersion and multi-Title integrity remain P1 schema-design work. These domain decisions do not authorize schema, migrations, API, UI or agent-runtime implementation.

## Owner decision — Person DefaultRoles versus factual contextual Roles (2026-12-08)

P0 conflict #4 is closed at domain-semantics level:
- Factual Roles remain contextual to MembershipRole, TitleCredit, SongCredit and other explicitly supported work contexts. They are not permanent factual Person attributes.
- Separately, a Person may have multiple DefaultRoles used only as form templates/suggestions.
- DefaultRoles prefill candidate values only. The user confirms, changes or removes each suggestion. They are not evidence, do not assert participation, do not create relationships automatically and do not dynamically inherit changes.
- The shared Role catalog remains reusable. Deactivation removes a Role from future suggestions while preserving historical contextual associations.
- Exact DefaultRole association name and persistence shape remain P1.

This clarifies, rather than reverses, the earlier rule against a global factual PersonRole.

## Owner decision — catalog publication lifecycle versus community moderation (2026-12-08)

P0 conflict #5 is closed at domain-semantics level:
- Shared catalog records use the states `Draft`, `Published` and `Archived`, administered by Admin.
- Shared catalog creation, editing, publication and archival are Admin-only. User-submitted CatalogInformationReports alert Admin but do not edit records or enter an editorial approval queue.
- Community comments, ratings, personal collections/observations, CommentReports and CatalogInformationReports are not shared catalog records and do not participate in the Draft/Published/Archived lifecycle.
- Comment moderation is a separate administrative moderation process (including hide/remove/restore as supported by the approved capability); it is not editorial approval and does not publish or change a catalog record.
- Report review is separate from both catalog publication and comment moderation. A catalog report never directly changes its target record.

The exact catalog state-transition graph, public visibility of Draft/Archived records, edit/revision behavior for Published records and restore semantics remain P2. Exact comment/report moderation states and transition rules remain open in the community design. No User catalog-edit or editorial-approval workflow is authorized.


## Owner decision — mandatory default RecordingVersion (2026-12-08)

**Approved by the product owner.** Every `Recording` must have exactly one `RecordingVersion` designated as its default version. This is a domain integrity invariant, not merely a UI convenience.

- Each `Recording` has one and only one default `RecordingVersion` belonging to that same Recording.
- A `Recording` may have additional non-default versions.
- Every `Track` references a `RecordingVersion` explicitly. When no specific variant is identified for the Track, it references the default `RecordingVersion` of its Recording.
- A Track does not leave its version choice implicit, and a Recording must not have zero or multiple defaults.

The semantic rule is closed. The relational representation and enforcement strategy (including circular-FK avoidance, uniqueness and transactional creation/update behavior) remain P1 schema-design work. This approval does not authorize EF Core entities/mappings, migrations, endpoints, contracts, UI or runtime implementation.


## Owner decision — ReleaseMedium has exactly one ReleaseFormat (2026-12-08)

**Approved by the product owner.** Each `ReleaseMedium` must be associated with exactly one `ReleaseFormat`.

- `ReleaseFormat` remains the reusable, Admin-managed catalog of formats.
- Each concrete `ReleaseMedium` belongs to one `Release` and has exactly one required `ReleaseFormat`.
- A `Release` may contain multiple `ReleaseMedium` records, and those media may use different formats.
- A `ReleaseMedium` cannot have no format or multiple formats.

This closes the domain cardinality/optionality question. Exact FK/unique constraints, delete/deactivation behavior and persistence details remain part of P1 schema design. This approval does not authorize schema, migrations, API, UI or runtime implementation.


## Owner approval — Track position is scoped to ReleaseMedium (2026-12-08)

**Approved by the product owner.** Every `Track` must have a position within its owning `ReleaseMedium`, and that position is unique only within that same medium.

- A `ReleaseMedium` has its own ordered track sequence.
- Two Tracks in the same ReleaseMedium cannot share a position.
- Tracks in different ReleaseMedium records may share the same position, including media belonging to the same Release (for example, Track 1 on CD 1 and Track 1 on CD 2).
- Position is not globally unique and is not unique across the whole Release.

The semantic scope and uniqueness rule are closed. Exact position data type/representation, whether gaps are allowed, and any additional ordering conventions remain P1 schema/design details. This approval does not authorize entities, EF mappings, migrations, endpoints, contracts, UI or runtime implementation.

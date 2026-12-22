# Domain closure proposal

Status: **Owner decision register — Q1–Q11, P1-A to P1-D, P2-13 to P2-18 and step-3 decisions owner-approved (2026-12-11/2026-12-12); historical sections retained as marked history**
Date: 2026-12-04 (register last reconciled 2026-12-12, B1 pass; post-merge, scoped-construction-release and slice-2 owner-answer notes added 2026-12-12)

> **P0 reconciliation note (2026-12-11):** the owner-approved model of 2026-12-08 (Song = canonical composition; Recording = one specific performance; RecordingVersion = variant with exactly one default per Recording; Title → TitleSong → Song; Release may contain multiple Titles, including by different Artists, with no required Artist; ReleaseFormat reusable catalog; ReleaseMedium concrete medium with a required ReleaseFormat; the only tracklist is ReleaseMedium → Track) supersedes the old V1 model described in §§2–3, 4, 6 (DC-06), 12, 13 and 14 of this document (no Recording, studio-only, `TitleFormat`/`TitleFormatSong`, Release of a single TitleFormat). Those sections are marked as historical/superseded below and retained as history. The four scope questions from the old V1 model were decided by the owner on 2026-12-11 — see "Open scope questions carried from the 2026-12-06 V1 model — decided by the owner 2026-12-11" in the owner decision register below. P0 items 1–5 remain closed at the semantic level. The documentary reconciliation was completed (2026-12-11, B1 label pass 2026-12-12); the implementation gate is nevertheless **not** released — see the gate reassessment in this register.

This document is the owner decision register for the Rockpedia domain model. It consolidates the owner-defined product baseline, observed source capabilities, the historical proposals that led to each decision, and the decisions themselves; where an older section conflicts with a later owner decision, the later decision prevails and the older text is marked historical/superseded. It is not an EF Core schema or migration specification.

The consolidated PostgreSQL relational recommendation is documented separately in [relational model proposal](relational-model-proposal.md). That document records the owner-approved relational model (P1-A/P1-B) and does not authorize EF Core entities, mappings or migrations while the implementation gate is closed.

## 1. Authority and evidence

- **Owner baseline:** the official product concept and explicit decisions recorded in product-concept-assessment.md and ADRs.
- **Source evidence:** implementation found in the four source repositories, summarized in source-capability-assessment.md.
- **Recommendation:** a target model proposed here to make the first release coherent.
- **Open:** requires explicit product-owner confirmation before implementation.

A source implementation is evidence of prior design, not automatic product approval. In particular, the old ReleaseId foreign keys for ratings and collections do not settle the intended product identity.

## 2. Recommended conceptual model

> **B1 reconciliation note (2026-12-12):** Historical (2026-12-04): the table below is the pre-recording-aware recommendation. The current owner-approved model is stated in the register sections below; rows that conflict (TitleFormatSong, Release of one TitleFormat, credits scope) are superseded.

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
8. Future UI/domain work must distinguish associating an existing Artist, unlinking, replacing, renaming and deleting. Unlinking must not implicitly delete; replacement must not transfer historical references automatically. Full lifecycle rules are owner-approved (step 3, 3.1, 2026-12-12).

### Owner-approved Artist and Person aliases (2026-12-06)

- Artist supports aliases for former names, abbreviations and spelling variants.
- Person supports aliases for stage names, pseudonyms and spelling/name variants.
- Search by a canonical name or any alias resolves to the existing canonical Artist or Person; aliases do not create separate identities or duplicate catalog records.
- Artist aliases and Person aliases belong to their respective identity types. Artist.Name remains the public/catalog name for a solo Artist; it is not automatically copied to the linked Person's aliases. A stage name may additionally be a Person alias when it is genuinely used as an alternate name for that human.
- A name printed in a particular source credit remains source-specific evidence and is not automatically a Person alias.

This approves domain behavior only. Alias storage shape, categories, temporal metadata, normalization, uniqueness/collision handling and administration UX were owner-approved in step 3 (3.1, 2026-12-12). an alias match alone must never trigger automatic merging of canonical identities. No EF entity/mapping, migration, endpoint, API or UI is authorized by this decision.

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
- Recording entity and alternate-performance/version modeling; V1 is studio-only and does not distinguish alternate takes, live performances, remixes or re-recordings. — **Superseded (2026-12-08):** Recording/RecordingVersion are now part of the approved model. Whether V1 remains studio-only or live/alternative recordings become catalogable was decided by the owner on 2026-12-11 — see decided scope question (a) in the register.
- Detailed pressings, manufacturing variants, multi-medium inventory and physical-copy tracking.
- Community comments on Artist, Title and Song, comment reporting/moderation, and catalog-information reports are now owner-approved V1 capabilities; their proposed relational model and operational workflows are documented separately. They remain documentation-only until schema/implementation is explicitly authorized.
- Community edits, offline sync and mobile client remain deferred. Personal collection Observations/Comments remain private entry metadata.
- Rich biography, image processing and advanced external-source ingestion.

## 4. Recommended defaults for unresolved decisions

> **B1 reconciliation note (2026-12-12):** Historical (2026-12-04): every default below was subsequently decided by the owner (2026-12-06 to 2026-12-12) as recorded in the register; rows are retained as history.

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

> **B1 reconciliation note (2026-12-12):** Historical (2026-12-04): DC-01 to DC-10 were all resolved by later owner decisions (2026-12-06 to 2026-12-12) recorded in this register; the table is retained as history and must not be read as still requiring confirmation.

The following are the remaining product decisions that materially affect the initial domain schema. **Owner clarification received:** collection entries must support any eligible work associated with an Artist, not Albums only; Album, Single and EP are explicit examples. This resolves the collection target to canonical Title rather than Release. The precise eligibility policy for less common/future TitleTypes remains a catalog/product rule, not a reason to bind collection entries to Release.

| ID | Decision | Recommended default |
|---|---|---|
| DC-01 | Should a rating belong to Title or Release? | **Owner-approved:** canonical Title; one current vote per user per Title |
| DC-02 | Should collection membership belong to Title or Release, and which TitleTypes are eligible? | **Owner-approved:** canonical Title; Album, Single and EP are eligible examples; other TitleTypes follow catalog eligibility policy |
| DC-03 | Is arithmetic average with vote count an acceptable ranking baseline, and should a minimum-vote threshold apply? | Average + count; threshold still needs value/policy |
| DC-04 | Is one primary Artist per Title acceptable for the first release? | Yes, with explicit future collaboration support |
| DC-05 | Is LineUpMember sufficient as the official membership fact, without a second direct ArtistMembership? | Prefer LineUpMember; use historical LineUp occurrences and separate formation/member periods as proposed in artist-membership-and-credits.md; retain direct ArtistMembership only for a distinct fact not represented by a formation |
| DC-06 | Must first release distinguish multiple recordings/versions of a Song? | **Owner-approved (2026-12-06, superseded 2026-12-08):** no; studio-only V1, defer Recording and alternate-performance modeling — **this row is historical only.** The 2026-12-08 owner decision supersedes it: Recording/RecordingVersion are approved and Track references a RecordingVersion. Whether V1 remains studio-only was decided by the owner on 2026-12-11 — see decided scope question (a) in the register. |
| DC-07 | What initial Genre taxonomy and query facets are required? | Controlled catalog; TitleGenre and SongGenre approved; OR/AND supported with OR default; exact taxonomy/hierarchy open |
| DC-08 | Which credit roles and catalog targets must be supported in the first release? | Person-level TitleCredit and SongCredit are owner-approved; exact starter Role vocabulary and applicability remain proposed (see artist-membership-and-credits.md) |
| DC-09 | Should catalog deletion be restricted/archived when references exist? | Yes; no cascading deletion of history or user data |
| DC-10 | What minimum source/provenance data is mandatory for curated facts? | Source references for biographical and historical assertions |

For the detailed membership and credit model, see [Artist Membership and Musical Credits](artist-membership-and-credits.md). For Title/Release/Song/Recording semantics and first-release alternatives, see [Title, Release, Song and Recording](title-release-song-recording.md). Both are proposals and do not approve schema or migrations.

> **Superseded (2026-12-08):** DC-06 as recorded above (studio-only V1, defer Recording) is historical. The current approved model distinguishes Recordings and RecordingVersions; see the owner decision register in this document.

## 7. Exit criteria before schema and implementation

> **B1 reconciliation note (2026-12-12):** Historical (2026-12-04): the domain exit criteria below were met by the decisions recorded in this register through 2026-12-12. The implementation gate nevertheless remains not released for the separate reasons in the gate reassessment below.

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
- Use LineUp → LineUpMember → Person to represent the People in an Artist formation. Use LineUpMemberRole for one or more suggested Roles. This is the owner-approved V1 replacement for a second direct ArtistMembership table (step 3, 3.1, 2026-12-12).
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

**Superseded (owner decision 2026-12-08).** The `Title → TitleFormat → TitleFormatSong → Song` chain, the Release-of-one-TitleFormat rule and the "no default sequence" direction in this section are historical only. `TitleFormat`/`TitleFormatSong` are replaced by `ReleaseFormat`/`ReleaseMedium`/`TitleSong` (see the register, section C). The `(Title, Song)` uniqueness was decided as Q4 (2026-12-12) and TitleSong carries the required default/initial position (scope question (c), decided 2026-12-11).

The owner clarified that a Song can belong to only one Format of a given Title, while the same canonical Song may be reused in other Titles (for example, an Album and a Single).

This supersedes the earlier Title-wide `TitleSong` recommendation in the V1 model. The proposed relationship chain is:

`Title → TitleFormat → TitleFormatSong → Song` — **superseded chain (2026-12-08); current chain: `Title → TitleSong → Song`, with `Release → ReleaseMedium → Track`.

A concrete `Release` belongs to one `TitleFormat`; its `Track` rows represent the actual Song occurrences and order for that edition. Track must only reference a Song that belongs to the same TitleFormat as its Release. This invariant must be enforced by persistence, not only by UI or endpoint validation. The membership uniqueness is at `(Title, Song)` scope, preventing one Song from being assigned to both LP and CD formats of the same Title. A TitleFormatSong association means that the Song occurs in at least one Release of that format; it does not imply that every edition contains it. Edition-exclusive bonus tracks are represented by Track rows only on the Releases that contain them. No default sequence is recommended on TitleFormatSong in V1; concrete Release Track order is authoritative. — **Superseded (2026-12-08):** this paragraph describes the replaced TitleFormat model. The current tracklist is `ReleaseMedium → Track`, where Track references its source Title and a RecordingVersion. The `(Title, Song)` uniqueness was decided as Q4 (2026-12-12); TitleSong has the required default/initial position (scope question (c), decided 2026-12-11).

The detailed proposal is in [Title, Format, Song and Release tracklist model](title-format-song-model.md). The owner-defined one-Format-per-Title membership behavior and Title + Song uniqueness are accepted. Exact composite key strategy and concrete Track position constraints remain to be finalized before schema design. A Song may appear more than once on a concrete Release if represented by separate Track occurrences. No entity, EF mapping, migration, endpoint or UI is created by this clarification.


## 15. Musical genre tags — Title and Song confirmed (2026-12-06)

The owner confirmed that each canonical Title may have optional genre tags and may carry more than one tag at the same time. The target domain uses a controlled Genre catalog and an explicit many-to-many TitleGenre relationship. Examples include Hard Rock, Classic Rock, Heavy Metal, Krautrock and Progressive Rock. Genre is a catalog-managed vocabulary covering genres, subgenres and useful style labels; it is not a fixed enum, free-text field or exclusive classification. Tags attach to canonical Title, not individual Releases or Formats.

The owner later explicitly approved optional, independent Song tagging through SongGenre. Both TitleGenre and SongGenre are many-to-many associations to the controlled Genre catalog; neither inherits from or aggregates into the other. Artist-level tags (none direct in V1; derived from Published Titles) and taxonomy hierarchy/aliases were owner-approved in step 3 (3.3, 2026-12-12). Query filtering supports OR and AND across multiple selected Genres, with OR as the default.

The detailed recommendation and source lineage are in [Musical genre classification](genre-classification.md). Legacy Rockpedia's `Genre` enum is historical prior art only; the target model refines it into an extensible controlled catalog. No entities, mappings, migrations, endpoints, UI or automatic classification were implemented. Intelligent ingestion remains deferred until conventional CRUD is operational.


## Source / Evidence — domain closure status (2026-12-06)

**Owner-approved (step 3, 3.1, 2026-12-12):** separate reusable Source records from claim-specific Evidence records; attach Evidence to LineUp, LineUpMember, TitleCredit and SongCredit through strongly typed FK-backed associations. The evidence aspect must identify the exact assertion (formation existence/name/start/end, membership/individual start/end/role, or Title/Song credit participation/role/detail). Conflicting evidence must be retained and referred for editorial review.

Recommended minimum provenance is source evidence for LineUp existence, official membership and work credits, plus endpoint-specific evidence for each populated historical membership/formation date. Unverified-fact publication, mandatory evidence policy, fields, confidence/review states and persistence shape were owner-approved in step 3 (3.1, 2026-12-12): evidence is a publish warning with an internal unverified flag for manual CRUD, and agent-ingested facts require evidence before approval.

See [Source and Evidence model](source-evidence-model.md). This is domain design only; no persistence or intelligent-ingestion implementation is authorized.


## Administrator-only catalog and research-policy maintenance — owner-confirmed (2026-12-06)

- Only Administrators may create, edit or delete shared RockPedia encyclopedia/catalog data. This includes Artists, People, Titles, Songs, line-ups/memberships, credits, bibliographic Sources and Evidence.
- Ordinary users may browse the catalog, vote on eligible Titles and Songs, and create/read/update/delete only their own personal collection entries. They cannot modify shared catalog data or research policy.
- Only Administrators may refine the normative research criteria and workflow documents maintained as Markdown files in the version-controlled RockPedia repository. Changes remain reviewable through Git history/pull requests. This does not imply an in-app Markdown editor or authorize ordinary users to change criteria.
- Future intelligent ingestion is an administrator-operated catalog-maintenance capability. Research agents may prepare findings/proposals but cannot write canonical data directly; an authorized administrator reviews and explicitly approves promotion.
- Repository criteria are the canonical policy source. Research runs should retain the criteria version/commit used so later edits do not alter the historical basis of an earlier review.

This authorization boundary applies to the shared encyclopedia and research-policy maintenance, not to private user data. Administrator access to another user's personal collection or rating is not implied.


## Public community comments — owner-confirmed capability (2026-12-06)

Registered users may publish public, user-authored comments about a specific Artist, canonical Title or canonical Song. Each of those catalog item types has a separate associated comments list. Comments are independent of numeric Ratings and Top 10 calculations, do not modify canonical catalog records, and are distinct from private CollectionEntry Observations/Comments. The authenticated local user is the author; clients cannot supply another user's identity. This is user-generated community content and does not weaken the administrator-only shared catalog CRUD boundary. Comment cardinality, edit/delete lifecycle, validation, ordering, reporting/moderation, retention and relational persistence shape are owner-approved (P2-17, 2026-12-12). No implementation is authorized by this capability decision.


## Public community comment lifecycle — owner-confirmed (2026-12-06)

- Enforce one current comment per `(ApplicationUserId, target item)` for each supported target type: Artist, Title and Song. The same user may comment on many different items.
- The author may edit or delete their own comment. Deletion removes the comment from public display; exact hard/soft deletion and retention/audit behavior remain to be defined.
- Users may report comments. Administrators may review and moderate comments, including hiding/removing inappropriate content. Exact moderation states, report reasons, notifications and appeal process are owner-approved (P2-17, 2026-12-12).
- Comment text maximum length (2,000 characters) and formatting rules are owner-approved (P2-17, 2026-12-12).
- Each Artist, Title and Song has its own comments list, with ordering and pagination. Default order (newest first), page size (20, cursor pagination) and sort choices are owner-approved (P2-17, 2026-12-12).
- The server derives author identity from the authenticated local user; client-supplied author IDs are not trusted. Comments do not alter canonical catalog data or rating aggregates.
- Persistence must enforce uniqueness and referential integrity for all three target types. The FK-backed schema is owner-approved design (P1-A/P2-17); avoid an unconstrained polymorphic target reference.

This closes the user-visible capability/lifecycle decisions but does not authorize schema, EF entities, migrations, endpoints, UI or implementation. Moderation details and numeric presentation/validation limits remain design work.


## User reports of potentially incorrect encyclopedia information — owner-confirmed (2026-12-06)

Registered ordinary users must have a way to alert Administrators that information in a shared encyclopedia record may be incorrect. The report is associated with the relevant catalog record and is routed for administrative review. Administrators decide whether a canonical correction is warranted and perform any catalog change under the existing Administrator-only CRUD policy. A report never edits or automatically updates the shared record. This capability is distinct from reporting inappropriate community comments; their purposes, targets and review semantics must remain distinguishable.

The basic user capability and administrative-review boundary are owner-approved. Exact report payload, duplicate handling, statuses/lifecycle, user-visible tracking, notifications, rate limits and retention/audit are owner-approved (P2-17, 2026-12-12). No report entity, schema, endpoint, UI or notification implementation is authorized by this decision.


The recommended relational shape and remaining design questions for community comments, comment reports and incorrect-catalog-information reports are consolidated in [Community Comments and Catalog Reports](community-comments-and-catalog-reports.md). Typed foreign keys and database constraints are recommended; exact schema design is owner-approved (P1-A/P2-17, 2026-12-12); implementation remains gated.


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

The associations are independent: Title genres are not copied to Songs, and Title genres are not inferred by aggregating Song genres. A Song reused across Albums, Singles, EPs, TitleFormats or Releases retains one canonical SongGenre classification. Genre queries distinguish direct Song classification through SongGenre from contextual filtering through the Genres of Titles containing that Song. The owner also approved supporting both OR and AND for multi-Genre selection, with OR as the default. Artist-level genre tags (none direct in V1) and Genre hierarchy/aliases were owner-approved in step 3 (3.3, 2026-12-12).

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

The global total counts current Rating records, not historical vote changes, comments, reports or collection entries. It is a RockPedia-local community measure. The policy is to be configurable by Administrators in **Administration → Settings → Rankings**, using ordered tiers with minimum registered-user count, minimum global current-vote count and resulting minimum VoteCount per ranked item. Both community thresholds must be met for a tier to apply; the highest qualifying tier determines the item threshold. Exact tier boundaries/default values are owner-approved (2026-12-06 initial tiers; step 3, 3.4).

The owner also requested a preview of the resulting Top 10 Artists, Titles and Songs using unsaved Settings values. The preview must reuse the public rankings' server-side calculation/query logic; show AverageScore and VoteCount; disclose effective thresholds and exclusions; compare saved/current results with proposed results; and identify additions, removals and position changes. Previewing must not persist Settings or alter public rankings. Explicit Save Settings is the persistence boundary.

For Artist eligibility, the item's VoteCount remains the pooled count of current Title-rating records across eligible Titles after active filters; Song votes are excluded. Title and Song eligibility use their own canonical current-rating counts. If fewer than ten items meet the selected threshold, show fewer than ten rather than silently relaxing it.

Exact tier values and ranking tie-breaks are owner-approved (2026-12-06). This is a product/workflow decision only; no schema, Settings entity, endpoint, ranking implementation, migration or UI is authorized by this clarification.


## Owner clarification — deterministic Top 10 tie-break order (2026-12-06)

The owner approved the same deterministic ordering for Artist, Title and Song Top 10 results:
1. Full, unrounded arithmetic AverageScore descending.
2. VoteCount descending when the exact averages are equal.
3. Canonical display name ascending, case-insensitive.
4. Stable unique identifier ascending as the final deterministic tie-break.

VoteCount is a secondary evidence/confidence preference only; it does not modify the average. The ordering must be identical in public rankings and unsaved Settings previews, and must remain stable for pagination and comparison. The concrete PostgreSQL collation/comparison implementation remains a query-design/verification detail. Exact threshold tier values are owner-approved (2026-12-06). This clarification authorizes documentation only, not implementation.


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

This is a domain decision only. It does not approve persistence schema, EF mappings, migrations, API endpoints or UI. The Title–Line-up relationship, Role vocabulary/applicability and Source/Evidence policy were owner-approved in step 3 (3.1, 2026-12-12).


## Owner decision — optional single Line-up per Title (2026-12-06)

The owner rejected the proposed many-to-many TitleLineUp and per-Song TitleLineUpSong model as unnecessary complexity for RockPedia's intended catalog. A Title may belong to zero or one Line-up. A Line-up may therefore have zero or many associated Titles. If assigned, the Line-up must belong to the same Artist as the Title. All canonical Songs belonging to that Title contribute to the Line-up Songbook; there is no per-Song formation attribution. A Title without a Line-up remains valid and still contributes to the Artist Songbook. This association does not create Person credits, and selecting a Line-up as a creation template does not automatically establish the historical association.

The intended catalog is a curated studio-work catalog to complete an Artist's studio Songbook meaningfully, not an exhaustive inventory of every commercial title/edition. Inclusion rules for compilations/Greatest Hits were owner-approved in step 3 (3.2: compilation seeded, curated-only, one-Artist rule); do not add them merely for exhaustive release coverage, but consider them when they add relevant studio-song coverage otherwise missing.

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

> **B1 reconciliation note (2026-12-12):** Status: owner-approved — Person activity periods and DefaultRoles as P1-D (2026-12-12), Role aliases as Q7, Person/credits detail as step 3 (3.1).

### Person activity periods

- Person activity periods are independent of biographical dates.
- A Person may have multiple activity periods; interruptions and returns must be representable without overwriting earlier periods.
- Do not infer activity periods from birth/death dates or from Artist, Line-up, Membership or credit dates.
- Exact activity-period attributes, activity taxonomy and evidence requirements are owner-approved (P1-D, 2026-12-12).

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
- The association name and persistence shape are owner-approved (P1-D: `person_default_roles`, no context column); do not model these suggestions as proof of a global PersonRole fact.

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

> **B1 reconciliation note (2026-12-12):** Status: owner-approved — structural semantics 2026-12-08, constraints P1-A and delete/merge/redirect/retire P1-C (2026-12-12).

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
- Catalog states discussed are Draft, Published and Archived, administered by Admin. The exact transitions, public visibility of Archived records, revision/version behavior when editing a Published record, and publication semantics were subsequently decided as P2-13 and P2-18, **approved by the owner on 2026-12-12** (see “P2 operational and UX items — approved by the owner (2026-12-12)” below). In particular, no User-submitted catalog edit or approval workflow is authorized.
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

> **B1 reconciliation note (2026-12-12):** Status: owner-approved — Q9 (audit) and Q10 (access log), including all subpoints (2026-12-12). Only the production trusted-proxy CIDR values depend on the HML/PRD topology decision.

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
- Exact before/after serialization, sensitive-field redaction, retention, integrity/tamper-evidence and operational storage details are owner-approved (Q9 subpoints, 2026-12-12).

### Access log

- Access logging is separate from change audit and covers anonymous Visitors and authenticated accounts.
- Record timestamp, full client IP, authenticated local user when available, access context (Visitor/User/Admin), requested resource/page, User-Agent, HTTP result/status, Referer when supplied, and authentication-flow events involving Auth-Gateway (failed attempts, redirects, callbacks/returns and validation outcome).
- Never log passwords, access/refresh/ID tokens, cookies, secrets or other credential material.
- Access-log consultation is Admin-only. Logs are immutable through the application; automatic retention cleanup is the only approved deletion path.
- Retention period is configurable by Admin within the limits of the privacy policy and applicable law. Full IP is retained for security/investigation but visibility is restricted.
- Admin has aggregate access statistics, including unique visitors, authenticated users, popular pages and access trends, with filters by period, access context, page and origin. Distinguish total requests from unique visitors. Authenticated uniqueness uses local account identity; anonymous uniqueness is an approximation based on IP + User-Agent.
- Privacy/legal review, exact retention defaults, proxy/trusted-forwarder IP handling, anonymization and aggregate metric definitions were **owner-approved on 2026-12-12 (Q10 remaining subpoints)**; see “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” in section I. Only the production trusted-proxy CIDR values remain dependent on the HML/PRD topology being decided.


### P1 audit and access-log persistence (2026-12-11)

**Status:** Documentation only. This subsection records what is decided about audit and access-log persistence. The table shapes and the remaining Q9–Q10 subpoints were **owner-approved on 2026-12-12**; see “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” in section I. It creates no schema, migration, endpoint, contract, UI or runtime. Search scope: same full re-search as the P1 status update in section I (all architecture documents, ADRs, `PROJECT_MEMORY.md`, `AGENTS.md`, legacy `master`/`main` and `copilot/complete-implementation-plan`).

#### Change audit — decided (register §G, owner 2026-12-08)

- Every database write operation generates historical audit information, not only exceptional administrative operations.
- The audit identifies the affected entity/record, operation, timestamp, actor and before/after values where applicable.
- The CRUD page for a record displays the timestamp and user of its last change.
- Audit covers human users, Admins, agents, integrations and automated processes; automated actors identify the agent/process and execution where available.
- Failed write attempts are recorded distinctly from successful persisted changes. A rolled-back transaction is not represented as a persisted data change; record the rollback and cause.
- All writes in one logical compound operation share a transaction/correlation identifier; the relationship between its individual changes is preserved.
- Audit history is immutable through the application, including for Admin. No UI edit/delete operation exists.
- Full history is available from the relevant record and through an Admin-wide query with entity, user, operation and period filters.
- Admin can export audit history as CSV and JSON.

**Decided audit event fields for local-user lifecycle events** ([local-user-lifecycle.md](local-user-lifecycle.md) §11): immutable event ID, UTC timestamp, event type/outcome, actor and target local IDs when available, correlation ID and controlled reason. Never store tokens, authorization codes, full claims or unnecessary personal data. Restrict audit access. Retention/export/integrity controls were decided under **Q9** (owner-approved 2026-12-12; see section I).

**Owner-approved (2026-12-12, Q9):** an append-only `AuditEvent` table: immutable `Id`; `OccurredAtUtc` (UTC timestamp); `ActorType` (human user / Admin / agent / integration / automated process) and `ActorId` (local ApplicationUser ID when available, otherwise agent/process identifier and execution reference); `CorrelationId` / `TransactionId` shared by one logical compound operation; `EntityType` + `EntityId` (typed, never a generic polymorphic reference without integrity); `Operation` (create/update/delete/compound step); `BeforeJson` / `AfterJson` as PostgreSQL `JSONB` snapshots (PostgreSQL is the decided platform, ADR-001); `Outcome` (succeeded / failed / rolled back) with `FailureReason` for failed and rolled-back attempts; no update/delete API on this table (immutability enforced in application and, at schema design, by revoking write privileges outside the audit writer). Integrity: each row stores a SHA-256 hash chaining the previous row's hash and the row payload (prior art, not a decision: RockCatalog knowledge entries are chunked and SHA-256 hashed — see [reference-project-assessment.md](reference-project-assessment.md)). Redaction: never persist passwords, tokens, cookies, secrets, authorization codes or full claim payloads (decided); the exact sensitive-field redaction list/rules were **owner-approved on 2026-12-12 (Q9 remaining subpoints)**; see section I.

**Owner-approved remaining subpoints (2026-12-12, Q9):** sensitive-field redaction list/rules, retention period, integrity detail and operational storage are decided in “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” in section I. (Serialization format — JSONB — and integrity mechanism — SHA-256 hash-chaining — were accepted by the owner 2026-12-12.) The privacy/legal review required before production full-IP access logging is likewise an approved requirement under Q10; it is a pre-production compliance step, not an open design decision.

#### Access log — decided (register §G, owner 2026-12-08)

- Access logging is separate from change audit and covers anonymous Visitors and authenticated accounts.
- Record timestamp, full client IP, authenticated local user when available, access context (Visitor/User/Admin), requested resource/page, User-Agent, HTTP result/status, Referer when supplied, and authentication-flow events involving Auth-Gateway (failed attempts, redirects, callbacks/returns and validation outcome).
- Never log passwords, access/refresh/ID tokens, cookies, secrets or other credential material.
- Access-log consultation is Admin-only. Logs are immutable through the application; automatic retention cleanup is the only approved deletion path.
- Retention period is configurable by Admin within the limits of the privacy policy and applicable law. Full IP is retained for security/investigation but visibility is restricted.
- Admin has aggregate access statistics, including unique visitors, authenticated users, popular pages and access trends, with filters by period, access context, page and origin. Distinguish total requests from unique visitors. Authenticated uniqueness uses local account identity; anonymous uniqueness is an approximation based on IP + User-Agent.

**Owner-approved (2026-12-12, Q10):** an append-only `AccessLog` table with the decided fields above, plus `ForwardedForRaw` (the received forwarding header, stored separately and never trusted by itself) and `ResolvedClientIp` (populated under the owner-approved topology-independent trusted-proxy rule — see Q10 in section I; only the production trusted-proxy CIDR values remain dependent on the HML/PRD topology being decided). Statistics are computed from this table (total requests vs unique visitors, per the decided definitions); no separate aggregate cache is proposed.

**Owner-approved remaining subpoints (2026-12-12, Q10):** retention defaults, proxy/trusted-forwarder IP resolution (topology-independent rule), anonymization rules, aggregate metric definitions and the required privacy/legal review are decided in “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” in section I. The production trusted-proxy CIDR values are a dependency on the HML/PRD topology/reverse proxy being decided (ADR-001 defers hosting/topology/reverse proxy to a joint decision across AI-Gateway, Auth-Gateway and Rockpedia; [target-architecture.md](target-architecture.md) §36), not a pending owner decision on the rule itself.

## H. Community features — preserve the earlier decisions

> **B1 reconciliation note (2026-12-12):** Status: owner-approved — community detail as P2-14/P2-17 (2026-12-12).

This section is a guard against reopening or conflating already-defined capabilities:

- Ratings are numeric 1–5 and independent from comments and personal collections. They target canonical Title and Song according to the previously approved semantics; comments/reports/collections do not affect rating averages or Top 10 rankings.
- Community comments are public user-generated content on Artist, Title and Song, separate from ratings and private collection observations. A registered User may create, edit and delete their own comment; one current comment per author/target. Comments are moderated by Admin. Moderation actions such as hide/remove/restore are not an approval workflow and do not edit the catalog.
- Comment reports target comments. CatalogInformationReports alert Admin to potentially incorrect shared catalog information; they are not edits and never directly mutate the catalog. Admin decides whether a correction is warranted and makes any catalog change separately.
- Personal collection entries and their private Observations/Comments are private to their owner and distinct from public CommunityComments.
- Visitors cannot create comments, ratings, collections or reports.
- Existing open details in the dedicated community/report and collection documents remain pending; do not replace them with new assumptions.

## I. Consolidated pending decisions — priority order (historical heading; all items decided by 2026-12-12)

The following are the actual unresolved items to close before schema/API/UI implementation. Do not ask the owner to reconfirm decisions already marked approved above.

### P0 — Resolve contradictions across the current documentation

1. **Closed at domain-semantics level (2026-12-08):** Recording/RecordingVersion semantics, Release with multiple Titles and no required Artist, ReleaseFormat/ReleaseMedium, and Track → RecordingVersion/Title/Artist/ReleaseMedium. Exact persistence keys, structural FKs and constraints remain P1.
2. **Closed at domain-semantics level (2026-12-08):** Release may contain multiple Titles, including Titles by different Artists; no required direct Release.Artist. Track keeps its own explicit Artist association(s).
3. **Closed at domain-semantics level (2026-12-08):** Track belongs to ReleaseMedium, references its source Title and a RecordingVersion; Recording.Artist and Track.Artist are independent. Song composition credits remain on Song.
4. **Closed at domain-semantics level (2026-12-08):** factual contextual Roles remain distinct from multiple Person DefaultRoles, which are form suggestions only. Exact persistence shape remains P1.
5. **Closed at domain-semantics level (2026-12-08):** Admin-only Draft/Published/Archived catalog lifecycle is separate from user comments, ratings, collections and report review; comment moderation is not editorial approval. Exact transitions/visibility/revision behavior were subsequently decided as P2-13 and P2-18, **approved by the owner on 2026-12-12** (see below).

## Open scope questions carried from the 2026-12-06 V1 model — decided by the owner 2026-12-11

The following four questions were open after the 2026-12-08 owner approvals. They were **decided by the owner on 2026-12-11** (answers recorded below). The old V1 directions quoted in each item are retained as history; where an owner decision below conflicts with an old direction, the owner decision prevails. The branch search for prior discussion of these questions is recorded in `PROJECT_MEMORY.md` ("Owner decisions on the four open scope questions — 2026-12-11").

(a) **Studio-only scope — decided 2026-12-11:** agent data loading is basically studio-only, but the application must be prepared to register any type of recording (live, alternate takes, remixes, re-recordings, etc.). Prior discussion found: the 2026-12-06 V1 boundary was studio-only with no Recording entity (see §§3, 12, DC-06, all superseded as to Recording); no prior statement distinguished the scope of agent data loading from the application's cataloging capability — that distinction is new in this owner decision. Note: criteria-driven intelligent catalog ingestion remains a future, administrator-operated phase; agents research and prepare proposals and do not write canonical records directly.
(b) **Title–Song membership and ReleaseMedium as template — decided 2026-12-11:** TitleSong is Title-level membership — Title and Song belong to the Title. A ReleaseMedium may inherit the Title's data as a template. Prior discussion found: no prior statement addressed ReleaseMedium inheriting TitleSong data as a template. This decision is consistent with the general template principle in §E ("Catalog templates reuse existing records to prefill relevant forms. The user confirms, edits or removes suggestions. Templates never create links automatically, are not evidence, and do not provide dynamic inheritance."): a template prefills candidate values for confirmation; it does not create links automatically and does not provide dynamic inheritance. The exact persistence expression of any `(Title, Song)` uniqueness invariant in the ReleaseMedium model remains P1.
(c) **TitleSong default/initial position — decided 2026-12-11:** the default position lives on the Title (TitleSong stores the required default/initial position) and is inherited by the ReleaseMedium. This confirms the 2026-12-08 register statement and resolves the conflict with the earlier 2026-12-06 direction of "no default sequence", which was stated for TitleFormatSong (see §14) and is superseded for TitleSong. Prior evidence: legacy `TitleSong.cs` (`TitleId`, `SongId`, `TrackNumber`) and `.github/copilot-instructions.md` ("Title: Album/EP/Single with default tracklist (TitleSongs)") on `main`/`master`.
(d) **Title Artist cardinality — decided 2026-12-11 (confirmation of the existing definition):** a Title has exactly one Artist. Source of the existing definition: §12 of this document (2026-12-06 owner-confirmed boundary): "the owner has confirmed that each Title belongs to exactly one Artist; multi-Artist Title ownership is not supported in V1. A collaboration or compilation that needs a single catalog owner must be represented by one Artist identity for that Title." Also recorded in the §4 table ("Keep one primary Artist per Title in the first release") and in the legacy implementation on `main`/`master` (`Title.cs`: non-nullable `Guid ArtistId` with a single `Artist` navigation). No conflict: the 2026-12-08 approvals (multi-Title Releases, Titles by different Artists in one Release) do not change Title-level cardinality.

> **Reconciliation confirmation (2026-12-11; B1 label pass 2026-12-12):** P0 items 1–5 above remain **closed at the domain-semantics level** as recorded on 2026-12-08, and the documentary reconciliation is complete. This does **not** release the gate; the single current gate statement is the gate reassessment in this register (2026-12-12). Do not create or modify schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure on the basis of this reconciliation alone.

### P1 — Close exact domain and persistence details

6. Exact entity/relationship/field design for Person activity periods, Person DefaultRoles, MembershipRole periods, RecordingVersion ranges, ReleaseMedium persistence and multi-Title Release. ReleaseMedium → ReleaseFormat is approved as exactly one required format; Track position is required and unique within its ReleaseMedium only. Position representation and gaps were decided as Q3 (2026-12-12: `int`, unique within parent, gaps permitted). — **Historical status 2026-12-11:** see 'P1 status update — persistence closure step 2 (2026-12-11)' below.
7. Exact date/precision representation and chronology warning rules for Person activity, Line-up, Membership and MembershipRole. — **Status 2026-12-11:** see 'P1 status update — persistence closure step 2 (2026-12-11)' below.
8. Role alias representation, normalization/collision behavior and catalog-specific alias policy. — **Status 2026-12-11:** see 'P1 status update — persistence closure step 2 (2026-12-11)' below.
9. Line-up differentiator persistence/display behavior and deterministic generation/adjustment rules. — **Status 2026-12-11:** see 'P1 status update — persistence closure step 2 (2026-12-11)' below.
10. Entity identity/uniqueness, FK/check/unique constraints, delete/archive/merge/reversal semantics, and transaction boundaries. — **Status 2026-12-11:** see 'P1 status update — persistence closure step 2 (2026-12-11)' below.
11. Audit event schema, before/after redaction, failed-operation capture, rollback/correlation semantics, immutable storage and retention. — **Status 2026-12-11:** see 'P1 status update — persistence closure step 2 (2026-12-11)' below.
12. Access log schema, trusted-proxy IP resolution, privacy policy, retention defaults, unique-visitor calculation and statistics definitions. — **Status 2026-12-11:** see 'P1 status update — persistence closure step 2 (2026-12-11)' below.


### P1 status update — persistence closure step 2 (2026-12-11)

**Status:** Documentation only. This update records what the P1 persistence items (6–12 above) now rest on after a full re-search of the record (2026-12-11). It creates no schema, migration, endpoint, contract, UI or runtime, and it does not release the implementation gate.

**Search scope (2026-12-11):** all architecture documents on `foundation/architecture`, the five ADRs in `docs/decisions/`, `PROJECT_MEMORY.md`, `AGENTS.md`, `docs/development/docker-aspire.md`, the legacy code and `.github/copilot-instructions.md` on `master`/`main`, and the `copilot/complete-implementation-plan` branch (same legacy content as `main`; no `docs/` directory, no `PROJECT_MEMORY.md`, no `AGENTS.md`). `main` and `master` have no `docs/` directory. No P1 persistence decision was found outside `foundation/architecture` except the legacy conventions cited under Q2.

**Labels (as used on 2026-12-11; all items below were decided by 2026-12-12):** **Owner-approved** = decided by the owner (source cited). **Recommended** = proposed in an existing design document at the time. **Proposal — pending owner approval** = proposed in that step because no prior decision was found; every such proposal was subsequently approved on 2026-12-12. **Open question (Qn)** = no decision found at the time, or the sources conflicted; Q1–Q11 were all decided by 2026-12-12.

| P1 item | Status after step 2 |
|---|---|
| 6. Entity/relationship/field design (activity periods, DefaultRoles, MembershipRole periods, RecordingVersion ranges, ReleaseMedium, multi-Title Release) | Partially closed: decided semantics recorded in the register (§§A–C and the 2026-12-08 decisions) and in `relational-model-proposal.md` §13. Exact keys/FKs/constraints are **owner-approved 2026-12-12 (P1-A)** (`relational-model-proposal.md` §13.2); activity-period/DefaultRoles shapes are **owner-approved 2026-12-12 (P1-D)** (see "P1 proposals without a Q code" below); key strategy is **owner-approved 2026-12-11: UUIDv7** and soft-delete is **owner-approved 2026-12-11: `IsDeleted` flag applies** (Q2 FULLY DECIDED by the owner 2026-12-11: UUIDv7 keys, `IsDeleted` soft-delete, snake_case names always in English); Track/Recording Artist cardinality is **owner-approved 2026-12-12 (Q11)**: Track and Recording each require at least one Artist, via `TrackArtist` and many-to-many `RecordingArtist` joins respectively; the two remain independent. |
| 7. Date/precision representation and chronology warning rules | Temporal semantics **owner-approved**; persistence representation **owner-approved 2026-12-11 (Q6 DECIDED)**: string column `YYYY-MM-DD` with optional month/day, plus string `precision` column. **Owner-approved 2026-12-12 (Q6):** closed `precision` set (`exact`/NULL, `circa`, `before`, `after`, `on_or_before`, `on_or_after`) and interval-based chronology warnings that warn without blocking only on definite inconsistency. See below. |
| 8. Role alias representation, normalization/collision behavior and catalog-specific alias policy | Alias semantics **owner-approved**; semantic scope **decided by the owner 2026-12-11 (Q7)**: translations of a Role name (e.g. "guitar"/"guitarra") are the **same Role in different languages** — not distinct Roles and not aliases; translations are a separate **localization** matter. Representation **owner-approved 2026-12-11 (Q7)**: genuine aliases are persisted in a separate `RoleAlias` table; normalization, collision and catalog-wide policy for genuine aliases are **owner-approved 2026-12-12 (Q7)**; "vocal" and "lead vocals" are distinct Roles. See below. |
| 9. Line-up differentiator persistence/display behavior and deterministic generation/adjustment rules | Differentiator behavior **owner-approved**; persistence **owner-approved 2026-12-12 (Q8)**: nullable text `Differentiator` column, display as name + differentiator, partial unique index `(ArtistId, Name, Differentiator) WHERE Differentiator IS NOT NULL`; deterministic generation/adjustment rules **owner-approved 2026-12-12 (Q8 remaining subpoints)**. See below. |
| 10. Entity identity/uniqueness, FK/check/unique constraints, delete/archive/merge/reversal semantics, transaction boundaries | Decided semantics; **Q1, Q3, Q4, Q5 owner-approved 2026-12-12** (see consolidated list below); **Q11 owner-approved 2026-12-12** (Track/Recording Artist cardinality; see consolidated list below); constraint table, default-version representation and delete/merge/redirect/retire semantics and transaction boundaries are **owner-approved 2026-12-12 (P1-A, P1-B, P1-C)** (see "P1 proposals without a Q code" below). Delete behavior: RESTRICT/NO ACTION, no cascade-delete (P1-A/P1-C). |
| 11. Audit event schema, before/after redaction, failed-operation capture, rollback/correlation semantics, immutable storage and retention | Decided semantics (register §G, "P1 audit and access-log persistence (2026-12-11)"); table shape **owner-approved 2026-12-12 (Q9)**: append-only `AuditEvent`, `BeforeJson`/`AfterJson` JSONB, SHA-256 hash-chaining; redaction list/rules, retention, integrity detail and operational storage **owner-approved 2026-12-12 (Q9 remaining subpoints)**. See below. |
| 12. Access log schema, trusted-proxy IP resolution, privacy policy, retention defaults, unique-visitor calculation and statistics definitions | Decided fields and unique-visitor approximation (register §G); table shape **owner-approved 2026-12-12 (Q10)**: append-only `AccessLog`, `ForwardedForRaw` stored separately from the resolved IP, no separate aggregate cache; retention defaults, topology-independent proxy IP resolution rule, anonymization, metric definitions and privacy/legal review **owner-approved 2026-12-12 (Q10 remaining subpoints)**. Only the production trusted-proxy CIDR values remain dependent on the HML/PRD topology/reverse proxy being decided (ADR-001). See below. |

#### Dates and precision (P1 item 7)

**Owner-approved temporal semantics (2026-12-06):** Person activity periods are independent of biographical dates; a Person may have multiple activity periods. Line-up overall period and each Membership period are independent; MembershipRole periods are independent of the Membership period; a Person may exercise multiple Roles simultaneously in one Membership, and a departure from a Role followed by a return is represented by separate period records, never by overwriting. Both endpoints of any period are optional independently; a missing date means **unknown**, not "still active", "from the beginning" or "until the end". Do not infer one period from another. Incompatible known dates produce an administrative warning, not an automatic block. Unknown or partial dates do not prevent entry. Sources: register §§A–B; [artist-membership-and-credits.md](artist-membership-and-credits.md) §2 (PC-04, owner-approved 2026-12-06).

**Recommended (superseded by owner decision 2026-12-11, Q6 — see below), not owner-approved:** a structured partial calendar date with Year required and Month/Day optional; precision inferred from the populated components; no sentinel strings and no invented components; real calendar combinations validated when month/day are present; a year-only start remains year-only (do not silently turn it into January 1); if partial endpoints do not establish an unambiguous order or overlap, retain the recorded precision and flag the chronology for review. Sources: [artist-membership-and-credits.md](artist-membership-and-credits.md) §2; [relational-model-proposal.md](relational-model-proposal.md) §3.2 (nullable Year/Month/Day components; Month requires Year; Day requires Month; database CHECK on component dependency and basic numeric ranges; application validates calendar validity; end must not precede start when both can be compared); [domain-refinement-proposal.md](domain-refinement-proposal.md) §5 (explicit year/month/day precision, applied consistently to birth/death dates, membership intervals, Title dates and Release dates). [domain-model.md](domain-model.md) §4 proposes as a refinement replacing year/month/day triplets with "a carefully defined date/precision value or nullable date fields plus explicit precision" — compatible in intent with the triplet recommendation; the exact storage type is not settled by either text.

**Owner-approved (2026-12-11, Q6 DECIDED):** persist partial dates as a string column in `YYYY-MM-DD` format, where month (`MM`) and day (`DD`) are optional, so a date formats according to the values available; plus an additional string column `precision` indicating `before`, `after`, `circa`, etc. This replaces the pending triplet proposal (`Year`/`Month`/`Day` integer components) and the date-plus-precision alternative discussed above — neither applies anymore. Ranges are expressed as period start/end dates, each stored in this same format. **Owner-approved (2026-12-12, Q6 proposal accepted):** allowed `precision` values are the closed set `exact` (also the meaning of NULL/absent), `circa`, `before`, `after`, `on_or_before` and `on_or_after`. Chronology warnings compare each partial date as the interval it may denote and warn (never block) only on a definite inconsistency; ambiguous overlap or either side being `circa` produces at most a soft "possible inconsistency" note in the admin form. Display format (owner-approved 2026-12-11, Q6 refinement): dates are displayed textually, e.g. "April, 1969", "before May, 1970", "Circa 1980", "April 1st, 1978". The language varies according to the user's locale; date localization is future work, to be implemented.

#### Role aliases (P1 item 8)

**Owner-approved (2026-12-08, register §A):** RockPedia has one reusable Role catalog shared by contextual relationships (Line-up membership roles and credits such as Recording, Song, Title and Release credits where those contexts are supported). The same Role definition may be reused in different contexts; do not create duplicate Role records solely because the context differs. Role aliases preserve alternate, historical or source-specific nomenclature without duplicating the canonical Role. Role catalog items are administered by Admin; an item in use cannot be physically deleted; it may be deactivated and later reactivated. Deactivation prevents new use/suggestions but preserves existing historical references.

**Owner-approved (2026-12-11, Q7 semantic scope decided):** translations of a Role name are the **same Role in different languages, not distinct Roles and not aliases**. For example, "guitar" (English) and "guitarra" (Portuguese) are the same Role — the same word, the same meaning, in different languages. Translations are a separate matter — **localization**, to be handled as localization — not Role aliases. This is consistent with the starter vocabulary in [artist-membership-and-credits.md](artist-membership-and-credits.md) §3, which lists each Role once (e.g. "guitar"); "guitarra" is the Portuguese translation of that same Role, not an additional Role. Genuine Role aliases (alternate, historical or source-specific nomenclature for the same Role) still exist as a concept; their persistence representation is owner-approved 2026-12-11 (separate `RoleAlias` table, Q7 below). **Owner-approved (2026-12-12, Q7 proposal accepted):** normalization, collision behavior and catalog-wide policy below apply, and "vocal" and "lead vocals" are distinct Roles.

**Recommended, not owner-approved:** a Role definition has a stable key, display name, optional category/description and active status; candidate categories include performance, composition, production and technical work; the starter vocabulary (vocals, guitar, bass, drums, keyboards, percussion, composer, lyricist, producer, arranger, engineers, etc.) is for validation/seed planning, not an owner-approved exhaustive list; applicability is contextual (a Role may be valid in some contexts and not others; the application must reject invalid combinations; prefer an explicit `RoleContext` join or equivalent validated metadata over hard-coded enums or a generic rules engine). Sources: [artist-membership-and-credits.md](artist-membership-and-credits.md) §3 (PC-06/PC-07: proposed, owner confirmation pending).

**Owner-approved (2026-12-11, Q7 representation decided):** a separate `RoleAlias` table (`RoleId` FK → Role, required; `Alias` text, required; optional `Note` for the alias's provenance/kind) — for genuine aliases only; it does not cover translations, which are localization, not aliases (see the owner decision above). **Owner-approved (2026-12-12, Q7 persistence mechanics decided):** normalization trims and collapses internal whitespace and compares case-insensitively and diacritic-insensitively, preserving the entered alias text for display and storing the normalized form for uniqueness/search. The normalized alias is unique per Role; the same normalized alias may exist for different Roles but is flagged ambiguous, so search returns all matching Roles for the admin to pick; an alias normalizing to another Role's canonical name is blocked unless an Admin explicitly overrides with a note. Aliases are catalog-wide and shared, not per-context; they inherit the Role's applicable contexts and never create a new context.

#### Line-up differentiator (P1 item 9)

**Owner-approved (2026-12-08, register §B):** Line-up names need not be unique at data-entry time. When homonymous Line-ups exist within the same Artist, the application adds a differentiator on save (for example, `Mark II (a)` and `Mark II (b)`). The differentiator is administrative/display disambiguation, not necessarily part of the historically official name. The system generates it and Admin may adjust it. Name/differentiator changes do not change the Line-up identity or its relationships.

**Owner-approved (2026-12-12, Q8):** store the differentiator as a nullable text column on Line-up (`Differentiator`, NULL when no homonym exists); display is `Name` plus the differentiator when present; enforce uniqueness with a partial unique index `(ArtistId, Name, Differentiator) WHERE Differentiator IS NOT NULL`. **Owner-approved remaining subpoints (2026-12-12, Q8):** the deterministic generation/adjustment rules are decided in “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” below.

### Consolidated questions for the owner (P1 step 2) — Q1–Q11, all decided by 2026-12-12

Owner decisions recorded 2026-12-11: Q2 in full, Q6 (main decision) and the semantic scope and representation of Q7. **Owner decisions recorded 2026-12-12:** the pending proposals for **Q1, Q3, Q4, Q5, Q8, Q9 and Q10 are accepted** as stated in each item below. For **Q6, Q7 and Q11** the owner first asked for proposals and then **approved those proposals on 2026-12-12**; they are recorded below as owner decisions. The remaining Q8 generation/adjustment, Q9 redaction/retention/integrity/storage and Q10 retention/proxy/anonymization/metrics/legal-review subpoints were subsequently **approved by the owner on 2026-12-12** (see below). The P1 proposals without a Q code (P1-A to P1-D) were **approved by the owner on 2026-12-12**; see below. The P2 operational/UX items (P2-13 to P2-18) were also **approved by the owner on 2026-12-12**; see below. The step-3 domain decisions (3.1–3.4) were subsequently **approved by the owner on 2026-12-12**; see below.

- **Q1 — DECIDED by the owner 2026-12-12.** The owner decision register in this document prevails over the stale "OPEN" labels for scope questions (a)–(d) in [domain-model.md](domain-model.md) and [title-release-song-recording.md](title-release-song-recording.md); those labels are corrected to point at the register (questions (a)–(d) were decided 2026-12-11).
- **Q2 — Key/table conventions for the new model. FULLY DECIDED by the owner 2026-12-11.** **Owner-approved (2026-12-11):** the key strategy for the recording-aware model is **UUIDv7** for primary keys. **Owner-approved (2026-12-11):** soft-delete **applies** to the recording-aware model, with the legacy `IsDeleted` flag carried over from `master` `.github/copilot-instructions.md` ("Database Identity"). This replaces the legacy convention in `master` `.github/copilot-instructions.md` ("Database Identity") of `Guid` primary keys with `HasDefaultValueSql("gen_random_uuid()")` (random UUIDv4); that legacy key-generation convention is superseded for the new model and must not be carried over. [domain-entity-catalog.md](domain-entity-catalog.md) §11 had explicitly left key strategy unapproved ("persistence design is deliberately deferred"); the owner decision above now settles it. The "Surrogate `Id` (type per Q2)" entries in [relational-model-proposal.md](relational-model-proposal.md) §13.2 now resolve to UUIDv7. **Owner-approved (2026-12-11):** table, column and other database names use **snake_case** and are **always in English**. This confirms the legacy snake_case table/column mapping convention in `master` `.github/copilot-instructions.md` ("DbContext Configuration" / "Naming": tables snake_case, e.g. `app_users`, `created_at`), which carries over to the new model, extended to all database names (tables, columns, indexes, constraints) and with the explicit rule that names are always in English. Q2 is now fully decided; no part of it remains open. The Supabase/hosting parts of that same instructions file are already superseded by ADR-001/ADR-005 (.NET 11, Aspire, PostgreSQL, no Supabase). (Concurrency token strategy — PostgreSQL `xmin` vs application-managed version — is an implementation decision per [relational-model-proposal.md](relational-model-proposal.md) §8.3 and needs no owner answer.)
- **Q3 — DECIDED by the owner 2026-12-12.** Positions are `int NOT NULL`, unique within their parent (`Track.Position` unique within its `ReleaseMedium`; `TitleSong.DefaultPosition` unique within its `Title`; `ReleaseMedium.Position` unique within its `Release`); gaps are permitted. `DiscNumber`, `Side` and other printed track-number fields are deferred.
- **Q4 — DECIDED by the owner 2026-12-12.** `TitleSong` is unique on `(TitleId, SongId)` — the same Song does not appear twice in one Title's default list. There is no `(Title, Song)` uniqueness invariant at `ReleaseMedium` level.
- **Q5 — DECIDED by the owner 2026-12-12.** Bonus tracks are permitted as Track-only rows; a Track is not required to have a corresponding `TitleSong` membership row. The Track's Title must still be associated with the Release containing its `ReleaseMedium` (decided 2026-12-08).
- **Q6 — Dates: DECIDED by the owner 2026-12-11; remaining proposal approved 2026-12-12.** **Owner-approved (2026-12-11):** partial dates are stored as a string column in `YYYY-MM-DD` format, where month (`MM`) and day (`DD`) are optional, so a date formats according to the values available; plus an additional string column `precision` indicating `before`, `after`, `circa`, etc. This replaces the pending triplet proposal (`Year`/`Month`/`Day` integer components) and the date-plus-precision alternative. Ranges are expressed as period start/end dates in the same format. **Owner-approved (2026-12-12, Q6 proposal accepted):** the chronology warning rules and closed `precision` value set below. Display format (owner-approved 2026-12-11, Q6 refinement): dates are displayed textually, e.g. "April, 1969", "before May, 1970", "Circa 1980", "April 1st, 1978". The language varies according to the user's locale; date localization is future work, to be implemented. **Owner-approved (2026-12-12):** (1) Allowed `precision` values are a closed set: `exact` (also the meaning of NULL/absent), `circa`, `before`, `after`, `on_or_before`, `on_or_after`. Rationale: covers the owner's examples plus bounded uncertainty without free-text variants; ranges keep using separate start/end dates, so no `between` value is needed. (2) Chronology warnings compare each partial date as the interval it may denote (`YYYY` = that whole year, `YYYY-MM` = that whole month, `YYYY-MM-DD` = that day; `before X` ends the day before X's interval starts, `after X` starts the day after X's interval ends, `on_or_before`/`on_or_after` include X's interval; `circa` keeps the stated interval but marks it approximate). Warn (never block) only on a definite inconsistency: a period whose end interval finishes before its start interval begins; death definitely before birth; a membership/role/line-up period definitely outside the containing person lifespan, artist activity or line-up period. If the intervals merely overlap ambiguously, or either side is `circa`, show at most a soft "possible inconsistency" note in the admin form, not a chronology warning. Rationale: partial dates should not generate false alarms, and `circa` explicitly signals approximation.
- **Q7 — Role aliases: DECIDED by the owner 2026-12-11 (semantic scope and representation); remaining proposal approved 2026-12-12.** **Owner-approved (2026-12-11):** translations of a Role name — e.g. "guitar" (English) / "guitarra" (Portuguese) — are the **same Role in different languages**: not distinct Roles and not aliases; translations are a separate matter (**localization**), to be handled as localization, not as Role aliases. This corrects an earlier incorrect recording (commit `056454f2`, reverted in `e11baf7f`) that had treated the translated names as distinct Roles. The translation case was decided 2026-12-11; "vocal" vs "lead vocals" was decided with the Q7 proposal approval on 2026-12-12 (distinct Roles, below). **Owner-approved (2026-12-11, Q7 representation decided):** genuine Role aliases are persisted in a separate `RoleAlias` table (`RoleId` FK → Role, required; `Alias` text, required; optional `Note` for the alias's provenance/kind) — for genuine aliases only; it does not cover translations, which are localization, not aliases. **Owner-approved (2026-12-12, Q7 persistence mechanics decided):** (1) Normalization for matching: trim, collapse internal whitespace, compare case-insensitively and diacritic-insensitively, while preserving the alias text as entered for display; store the normalized form alongside for uniqueness/search. (2) Uniqueness/collision: the normalized alias is unique per Role (the same alias cannot be registered twice for one Role); the same normalized alias may exist for different Roles, but is then flagged ambiguous — search returns all matching Roles and the admin must pick; an alias that normalizes to another Role's canonical name is blocked unless an Admin explicitly overrides with a note. (3) Policy: aliases are catalog-wide and shared, not per-context; an alias inherits the contexts in which its Role is applicable and never creates a new context. (4) "vocal" vs "lead vocals": treat as distinct Roles — `lead vocals` is the principal vocal role, `vocal` is the generic/unspecified vocal credit — not aliases of each other. Rationale: sources distinguish principal from generic vocal credits, and merging them would lose that information; translations of either name remain localization, per the 2026-12-11 decision.
- **Q8 — DECIDED by the owner 2026-12-12 (persistence and remaining subpoints).** The Line-up differentiator is stored in a nullable text column `Differentiator` (NULL when no homonym exists); display is name plus differentiator when present; uniqueness is enforced by a partial unique index `(ArtistId, Name, Differentiator) WHERE Differentiator IS NOT NULL`. The deterministic generation/adjustment rules were **approved by the owner on 2026-12-12** — see “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” below.
- **Q9 — DECIDED by the owner 2026-12-12 (table shape and remaining subpoints).** Audit is an append-only `AuditEvent` table with `BeforeJson`/`AfterJson` as PostgreSQL JSONB snapshots and SHA-256 hash-chaining between rows (see register §G). Sensitive-field redaction list/rules, retention period, integrity detail and operational storage were **approved by the owner on 2026-12-12** — see “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” below.
- **Q10 — DECIDED by the owner 2026-12-12 (table shape and remaining subpoints).** Access log is an append-only `AccessLog` table; `ForwardedForRaw` is stored separately from the resolved client IP; no separate aggregate cache. Retention defaults, the topology-independent proxy/trusted-forwarder IP resolution rule, anonymization, aggregate metric definitions and the required privacy/legal review were **approved by the owner on 2026-12-12** — see “Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)” below and register §G. Only the production trusted-proxy CIDR values remain dependent on the HML/PRD topology/reverse proxy being decided; that is a topology dependency, not a pending owner decision on the rule.
- **Q11 — Track/Recording Artist cardinality: DECIDED by the owner 2026-12-12.** **Owner-approved (2026-12-12):** (1) Track must have at least one Artist: `TrackArtist` join table, unique on `(TrackId, ArtistId)`, with an optional ordering position for display; a Track with no Artist may exist only while its catalog record is Draft and blocks publication. (2) Recording must likewise have at least one Artist, as a many-to-many `RecordingArtist` join unique on `(RecordingId, ArtistId)` (not a single FK), because a captured performance can be a collaboration; same Draft-only exception before publication. (3) `RecordingArtist` and `TrackArtist` remain independent — neither is inferred or copied from the other automatically; the UI may offer the other side as a prefill template for admin confirmation. Rationale: collaborations are normal in this catalog, a single FK would force a false primary artist, and requiring at least one Artist at publication keeps discography queries complete without blocking draft data entry.

### P2 — Close operational and UX details

13. Draft/Published/Archived transitions, whether archived records are public, edit/revision behavior for published records, and restore semantics.
14. Exact User write permissions for all already-approved community/personal capabilities; preserve existing policy rather than adding generic catalog CRUD.
15. Admin screens for audit/access logs, filters, export, statistics and privacy/retention configuration.
16. Last-modified display behavior for records changed by agents, integrations and automated jobs.
17. Community comment/report detail fields, limits, moderation/report states, rate limits, retention and privacy details already marked open in their dedicated document.
18. Exact public catalog visibility rules for Draft and Archived records and treatment of unpublished related records.

**Owner-approved 2026-12-12:** see “P2 operational and UX items — approved by the owner (2026-12-12)” below for P2-13 to P2-18. They are owner decisions.

> **Post-merge note (2026-12-12):** items (3) exact-SHA CI evidence and (4) PR #4 Draft/review/ready in the gate reassessment below were resolved on 2026-12-12 — CI run #323 passed on head `bcd7be01`, a formal comment review was posted on PR #4, and PR #4 was marked ready and merged into `master` (merge commit `5f48cfb8`) with the owner's explicit authorization. The implementation gate remains not released for the remaining reasons below (Auth-Gateway, final local validation grouped into a final phase on the owner's local machine, HML/PRD, trusted-proxy CIDRs, Q10 privacy/legal review); see `PROJECT_MEMORY.md` for the post-merge reassessment. The reassessment text below is retained as history.

> **Scoped construction release note (2026-12-12):** the owner decided on 2026-12-12 that (i) Rockpedia registration is **open via Auth-Gateway**, and which upstream providers are enabled is an Auth-Gateway usage/configuration decision, not a Rockpedia construction decision — the public-registration policy item in the gate reassessment below is therefore closed; (ii) HML/PRD/delivery decisions and everything requiring the owner's local machine (final local scaffold validation, Auth-Gateway runtime validation, end-to-end tests) are grouped into a **final phase after app construction**; and (iii) construction is authorized to start now in vertical slices, each with the owner's approval and green CI before merge, without depending on the owner's local machine. This is a scoped release for construction only — the implementation gate is **not** fully released: authentication and protected writes remain closed until Auth-Gateway validation in the final phase, and production infrastructure/deployment and the Q10 privacy/legal sign-off remain gated. Where the gate reassessment below says the owner has not authorized implementation or that public registration remains open, this note prevails; the reassessment text is retained as history. See `PROJECT_MEMORY.md`, "Open registration, sequencing and scoped construction release — 2026-12-12".

**Implementation gate — NOT released (reassessed 2026-12-12):** the step-3 domain decisions (3.1 Person/membership/credits, 3.2 collection TitleType eligibility, 3.3 Genre taxonomy, 3.4 dashboard metrics) were **approved by the owner on 2026-12-12** (see below). With this approval, the domain-decision blockers recorded in this register are cleared: P0 contradictions reconciled, Q1–Q11 decided (including all Q8/Q9/Q10 subpoints), the P1 proposals without a Q code (P1-A to P1-D) approved, the P2 operational/UX items (P2-13 to P2-18) approved, and the step-3 decisions approved. This approval does not by itself release implementation: the owner has not explicitly authorized starting schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure, and separate recorded gates remain: (1) Auth-Gateway integration gates — validate the proposed `AuthGateway.Bff` public API in a compiled consumer sample; real-browser Blazor and antiforgery/cookie tests; exact OIDC client configuration/scopes/audience; durable BFF session/ticket storage and Data Protection; cookie/CSRF/topology; logout/revocation alignment; and the public-registration policy for Rockpedia, which remains open; (2) final local validation of the scaffold — Aspire startup and container health/readiness, browser access to Blazor WebAssembly and same-origin API routing, PostgreSQL runtime readiness/migrations/persistence across container restarts, authentication integration with Auth-Gateway, per-application PostgreSQL least-privilege provisioning in the integrated AppHost, and real user workflows/end-to-end tests; (3) exact-SHA CI evidence for the current head — prior build/image-build evidence must not be attributed to later SHAs, and check runs for the pre-approval head `2c13b5b6` could not be verified through the GitHub connector on 2026-12-12 (403, resource not accessible by integration), so no CI pass is claimed for it or for the commits recording this approval; (4) PR #4 remains Draft/open against `master`, its description and review focus were updated on 2026-12-12 to reflect the decisions now recorded, and no reviews or comments are recorded on it — obtain review and an explicit owner decision to mark it ready and/or merge. Production-only dependencies also remain: joint HML/PRD hosting/domains/reverse-proxy/TLS/registry/CI-CD/deployment decisions across AI-Gateway, Auth-Gateway and Rockpedia; production trusted-proxy CIDR values; and the Q10 privacy/legal review before enabling production access logging with full IP addresses. Do not create or modify schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure until the owner explicitly releases the implementation gate and the integration/validation gates relevant to the slice in question are satisfied.

### P1 proposals without a Q code — approved by the owner (2026-12-12)

**Status:** the four proposals below were prepared on 2026-12-12 at the owner's request and **approved by the owner on 2026-12-12**; they are owner decisions, recorded here with their approved content unchanged. Nothing here authorizes schema, migrations, endpoints, contracts, UI or runtime by itself, and the implementation gate remains not released for the reasons recorded in the gate paragraph above (the remaining Q8/Q9/Q10 subpoints, the P2 items and the step-3 decisions were approved by the owner on 2026-12-12; see below).

#### P1-A — Complete constraints table for the recording-aware model (owner-approved 2026-12-12)

Full table: [relational-model-proposal.md](relational-model-proposal.md) §13.2 (revised 2026-12-12, owner-approved as P1-A). Summary of the approved decision:

- Physical conventions: plural snake_case table names (`songs`, `recordings`, `recording_versions`, `titles`, `title_songs`, `releases`, `release_titles`, `release_formats`, `release_media`, `tracks`, `track_artists`, `recording_artists`); snake_case columns, always in English (Q2 decided); surrogate UUIDv7 `id` primary key on every entity and join row (Q2 decided); catalog entity tables carry `is_deleted boolean NOT NULL DEFAULT false` (Q2 decided), `created_at`/`updated_at timestamptz NOT NULL`; unique indexes on catalog entities are partial `WHERE NOT is_deleted`; pure association rows (`release_titles`, `track_artists`, `recording_artists`) have no `is_deleted` and are hard-deleted when the association is removed, with history preserved by the audit log (Q9 decided); every FK is `RESTRICT`/`NO ACTION`, no cascade-delete in the catalog.
- Required FKs: `recordings.song_id`; `recording_versions.recording_id`; `titles.artist_id` (exactly one Artist) and `titles.title_type_id`; `title_songs.title_id`/`song_id`; `release_titles.release_id`/`title_id`; `release_media.release_id`/`release_format_id`; `tracks.release_medium_id`/`title_id`/`recording_version_id` (plus redundant `tracks.release_id` for composite-FK enforcement); `track_artists.track_id`/`artist_id`; `recording_artists.recording_id`/`artist_id`.
- Uniques/checks: `title_songs` unique `(title_id, song_id)` and `(title_id, default_position)` (Q3/Q4 decided); `release_titles` unique `(release_id, title_id)`, zero Titles allowed while identification is pending; `release_formats.code` unique, `is_active` deactivation instead of physical delete when in use; `release_media` unique `(release_id, position)` (Q3 decided) and `(id, release_id)`; `tracks` unique `(release_medium_id, position)` (Q3 decided), composite FKs `(release_medium_id, release_id)` → `release_media (id, release_id)` and `(release_id, title_id)` → `release_titles (release_id, title_id)` so the Track's Title must belong to the Release owning its medium, no `title_songs` membership required (Q5 decided), optional start/end offsets with `>= 0` and `start < end` checks; `track_artists`/`recording_artists` unique pairs with optional `display_position` (Track side Q11 decided; Recording side proposed symmetric); at-least-one-Artist for Track and Recording enforced transactionally at publication, Draft-only exception (Q11 decided); position columns CHECK `> 0`.
- **Corrections to the 2026-12-11 table, made so the proposal (now approved as P1-A) matches approved Q decisions:** PKs are UUIDv7, not "type per Q2"; soft-delete and snake_case-English naming are incorporated (Q2); positions and `(Title, Song)` uniqueness reflect Q3/Q4/Q5 as decided, not open; `RecordingArtist` is the many-to-many join approved in Q11 — the earlier nullable-single-FK alternative is withdrawn; `TrackArtist` gains the optional display position approved in Q11.
- Rationale: one uniform key/soft-delete/naming convention, database-enforced cross-consistency instead of UI-only validation, and partial uniques so soft-deleted rows never block legitimate re-creation.

#### P1-B — Default RecordingVersion representation (owner-approved 2026-12-12)

As proposed on 2026-12-11 ([relational-model-proposal.md](relational-model-proposal.md) §13.3), with the soft-delete interaction added; **approved by the owner on 2026-12-12 (P1-B)**:

- No `DefaultRecordingVersionId` FK on `recordings` (avoids the circular FK and deferred-constraint creation ordering).
- `recording_versions.is_default boolean NOT NULL DEFAULT false` with partial unique index `UNIQUE (recording_id) WHERE is_default AND NOT is_deleted` — at most one live default, enforced by the database.
- At-least-one default enforced transactionally: creating a Recording and its first RecordingVersion is one transaction and the first version is the default; changing the default clears the old flag and sets the new one in one transaction; soft-deleting the default version is rejected unless a replacement default is designated in the same transaction; no committed transaction may leave a Recording with zero defaults.
- Application validation mirrors the constraint; the partial unique index is the final authority for concurrent writers.
- Rationale: the invariant "exactly one default" (owner-approved 2026-12-08) is split between a database guarantee (at most one) and a transactional guarantee (at least one), without circular references.

#### P1-C — Delete, merge, redirect, retire and transaction boundaries (owner-approved 2026-12-12)

- **Delete:** catalog records are never cascade-deleted and referenced catalog/provenance history is never physically deleted. Deleting a catalog record means soft-delete (`is_deleted = true`, Q2 decided); normal queries exclude soft-deleted rows. Physical deletion is allowed only for pure association rows (joins) and for never-published, unreferenced Draft mistakes with no audit/report/rating/comment history — everything else is soft-delete, archive or merge. All catalog FKs are `RESTRICT`/`NO ACTION`; removing a parent never silently removes children.
- **Retire/archive vs. soft-delete:** `Archived` (lifecycle state; P2 transitions approved by the owner on 2026-12-12, see below) retires a legitimate record from active/public use while keeping it a first-class historical record; soft-delete marks a record as erroneous/duplicate and removes it from normal use. Admin-managed catalog items in use (Role, ReleaseFormat, Genre, TitleType, etc.) are deactivated (`is_active = false`) and can be reactivated, never physically deleted while referenced.
- **Merge:** an explicit Admin workflow for duplicates. The Admin picks a survivor and one or more merged records, sees a preview (references to repoint, unique-constraint collisions such as duplicate join rows or position conflicts, and fields that differ), resolves collisions explicitly, and confirms. Execution is a single transaction: repoint every FK from merged to survivor, deduplicate association rows that would collide, write the audit event(s) with before/after snapshots, and soft-delete each merged record with `merged_into_id` (nullable self-FK, CHECK `merged_into_id <> id`), `merged_at`, `merged_by` and `merge_reason` recorded. No merge is automatic or agent-executed without Admin confirmation.
- **Redirect:** a merged (or otherwise superseded) record's ID keeps resolving: reads by the old ID redirect to the survivor (following `merged_into_id` chains, flattened on merge so chains stay one hop; cycles are rejected by validation), so external links, ratings, comments and reports that referenced the old ID keep working and are shown against the survivor. Redirect is a resolution rule, not a second copy of the data.
- **Reversal:** merge is **not automatically reversible** in V1 — the preview/confirmation step and the audit snapshots are the safeguard; undoing a merge is a manual Admin correction using the audit record, not an unmerge button. Restoring a plain soft-deleted (non-merged) record is allowed and simply clears `is_deleted`, subject to the partial unique indexes.
- **Transaction boundaries:** each Admin command (create, edit, publish, archive, soft-delete, restore, merge, default-version change) executes as one database transaction including its audit event; multi-row invariants (exactly-one default, at-least-one Artist at publication, Track/Title/Release cross-consistency, merge repointing) are checked inside that transaction, with database constraints as final authority. Optimistic concurrency on Admin-edited records prevents silent overwrite; the token mechanism remains an implementation decision.
- Rationale: history and provenance are never destroyed by deletion, duplicates converge on one identity without breaking references, and every destructive-looking operation is explicit, previewed, audited and atomic.

#### P1-D — Person activity periods and Person DefaultRoles (owner-approved 2026-12-12)

Consistent with what is already decided: activity periods are independent of biographical dates, a Person may have several, interruptions/returns are separate records, endpoints are independently optional and a missing date means unknown (not "still active"); DefaultRoles are several, form-template suggestions only, never evidence, never creating relationships, no dynamic inheritance.

- **`person_activity_periods`** (owner-approved 2026-12-12): surrogate UUIDv7 `id`; `person_id` FK → `persons` (required, RESTRICT); `activity_type_id` FK → `person_activity_types` (nullable — unknown/unspecified activity is allowed); `start_date`/`end_date` as string `YYYY-MM-DD` with optional month/day plus `start_precision`/`end_precision` string columns using the closed Q6 set (`exact`/NULL, `circa`, `before`, `after`, `on_or_before`, `on_or_after`); `is_ongoing boolean NOT NULL DEFAULT false` with CHECK that `is_ongoing` implies `end_date IS NULL` — this keeps "end unknown" (both null/false) distinct from "known to be ongoing", which the decided missing-date semantics require; optional `note` text; `is_deleted`, `created_at`, `updated_at`. No overlap exclusion: overlapping periods are allowed (parallel activities); chronology warnings follow the Q6 interval rules (warn, never block, only on definite inconsistency).
- **Activity taxonomy** (owner-approved 2026-12-12): an Admin-managed catalog table `person_activity_types` (`id` UUIDv7, unique `code`, `name`, optional `description`, `is_active`), seeded with a starter set — `performing`, `songwriting`, `recording`, `production`, `other` — extensible by Admin without code changes, deactivated instead of deleted when in use. This mirrors the Role/Genre catalog pattern instead of a hard-coded enum.
- **Evidence** (owner-approved 2026-12-12): evidence is optional to save an activity period; an optional typed association `person_activity_period_evidence` (`id`, `person_activity_period_id`, `evidence_id`, unique pair) links Source/Evidence records when available, and the admin form shows a soft "no evidence recorded" note when none is linked. Making evidence mandatory is left to the step-3 provenance decision; this decision does not pre-empt it.
- **`person_default_roles`** (owner-approved 2026-12-12 — the association name): surrogate UUIDv7 `id`; `person_id` FK → `persons` (required, RESTRICT); `role_id` FK → `roles` (required, RESTRICT); optional `display_order int` for suggestion ordering in forms, unique `(person_id, display_order) WHERE display_order IS NOT NULL AND NOT is_deleted`; unique `(person_id, role_id)` partial `WHERE NOT is_deleted`; `is_deleted`, `created_at`, `updated_at`. No context column: suggestions are filtered at form time by the Role's applicable contexts, and a deactivated Role simply stops being suggested while the row is preserved. A DefaultRole row asserts nothing factual and creates no membership/credit relationship.
- Rationale: periods stay independent, partial/uncertain dates reuse the approved Q6 representation, "ongoing" is explicit instead of inferred from a missing end, the taxonomy is data not code, and DefaultRoles remain pure form templates with a simple, auditable shape.


### Remaining Q8, Q9 and Q10 subpoints — approved by the owner (2026-12-12)

**Status: APPROVED BY THE OWNER on 2026-12-12 — owner decisions.** The owner asked for proposals for the remaining Q8, Q9 and Q10 subpoints on 2026-12-12 and approved them the same day; they are recorded here with their approved content unchanged. The already-approved parts of Q8, Q9 and Q10 are not reopened here. For Q10, only the production trusted-proxy CIDR values remain dependent on the HML/PRD topology being decided — a topology dependency, not a pending owner decision on the rule. Nothing in this subsection authorizes schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure by itself, and the implementation gate remains not released for the reasons recorded in the gate paragraph above (the P2 items and the step-3 decisions were approved by the owner on 2026-12-12; see below).

#### Q8 — owner-approved deterministic Line-up differentiator generation and adjustment

Already decided: the differentiator is a nullable text column, display is name plus differentiator when present, uniqueness is enforced by the partial unique index `(ArtistId, Name, Differentiator) WHERE Differentiator IS NOT NULL`, homonymous Line-ups within the same Artist receive a system-generated differentiator on save (for example `Mark II (a)` and `Mark II (b)`), Admin may adjust it, and name/differentiator changes do not change Line-up identity or relationships.

Approved generation and adjustment rules:

1. **Homonym group.** The group is all non-soft-deleted Line-ups of the same Artist whose names match after trimming and collapsing internal whitespace, compared case- and diacritic-insensitively. Draft, Published and Archived records all count, because all three can be referenced historically. The stored `Name` keeps the Admin-entered spelling; only grouping is normalized.
2. **When a differentiator is assigned.** Assignment happens in the same transaction as the save that creates the homonymy (create, rename, or moving a Line-up to another Artist):
   - a Line-up that is alone in its group keeps `Differentiator = NULL`, unless the Admin explicitly entered a custom differentiator;
   - when a second homonym appears, the pre-existing record receives `(a)` if it has no differentiator, and the new record receives the lowest unused generated value — normally `(b)`;
   - if the pre-existing record already has an Admin-entered custom differentiator, it is kept unchanged and the new record receives the lowest unused generated value.
3. **Generated sequence.** Lowercase parenthesized letters in spreadsheet order: `(a)`, `(b)`, …, `(z)`, `(aa)`, `(ab)`, …. Generated values already used in the group — including values held by soft-deleted or merged records — are skipped and never reused, so an old citation such as “Mark II (b)” can never silently start pointing at a different formation.
4. **No automatic renumbering or clearing.** Renaming, soft-deleting, archiving, merging or restoring a homonym never renumbers, reassigns or clears the differentiator of any other record, and never clears the differentiator of a record that becomes alone in its group. Stability of references is preferred over compactness; gaps in the sequence are expected and harmless.
5. **Rename or Artist change.** The renamed/moved record keeps its current differentiator when entering the new group. If it then collides with an existing differentiator in that group, or the group now has homonyms and it has none, the system assigns the lowest unused generated value in the same transaction and shows the result to the Admin. The group it left is not renumbered.
6. **Delete, archive and merge.** Soft-delete and archive keep the differentiator on the record. On merge, the survivor keeps its own differentiator and the merged record keeps its differentiator on the tombstone/redirect; if the survivor's differentiator would collide with another live record in its group, the merge preview must ask the Admin to choose a replacement, suggesting the lowest unused generated value. Restoring a soft-deleted record re-checks the group: on collision, the restore preview suggests the lowest unused generated value and requires Admin confirmation before completing.
7. **Admin adjustment.** The Admin may replace a generated differentiator with custom text (for example `(1970)` or `(second formation)`), trimmed, at most 32 characters, never an empty string. A custom value must still be unique within the group. Custom values that look like generated values are treated as used and skipped by the generator. Clearing a differentiator back to NULL is allowed only when the record is alone in its group; while homonyms exist, saving with an empty differentiator reassigns the lowest unused generated value instead of leaving an ambiguous display name. Every assignment, adjustment and clearing is audit-logged with before/after values.
8. **Concurrency.** Generation runs under a transaction-scoped lock on the homonym group (Artist plus normalized name), with the partial unique index as the final guard; a uniqueness conflict retries the assignment deterministically rather than failing the Admin's save with a raw database error.

Justification: deterministic, stable and never-reused suffixes keep citations and audit history unambiguous, while custom values preserve historically meaningful disambiguation that a letter sequence cannot express.

#### Q9 — owner-approved audit redaction, retention, integrity and operational storage

Already decided: append-only `AuditEvent` with `BeforeJson`/`AfterJson` as PostgreSQL JSONB and SHA-256 hash-chaining between rows; every write generates audit information; history is immutable through the application, including for Admin; Admin can query and export CSV/JSON; passwords, tokens, cookies, secrets, authorization codes and full claim payloads are never persisted.

Approved redaction rules:

1. **Classification first, pattern matching second.** Every auditable field is classified in a registry as catalog/internal, personal, or sensitive/secret. Catalog/internal values are stored in before/after. Personal values are minimized: the event stores the actor/target local IDs and the names of changed fields, not copies of email addresses or profile contents. Sensitive/secret values are never stored, in any form — not even hashed, because a hash of a low-entropy secret can be brute-forced.
2. **Never-persist list.** Passwords and password hashes, access/refresh/ID tokens, cookies, session identifiers, authorization and recovery codes, MFA seeds, API keys, private keys, connection strings, secrets of any kind, full identity claim payloads, and security answers. For a change to such a field, the event records only the field name and `changed: true`.
3. **Private user content.** Private collection observations/notes and other owner-only content are audited by metadata only (record ID, operation, changed field names); the content itself is not copied into the audit log. Public comments may include their body, since it is already public, subject to the length cap below.
4. **Redaction marker.** A redacted value is stored as `{"redacted": true, "reason": "sensitive_field"}` (or `"personal_field"`), never as NULL, so “value was present but redacted” stays distinguishable from “value was absent”.
5. **Defense in depth.** Before persistence, nested JSON is scanned recursively: keys whose normalized names match password/token/secret/cookie/authorization/api_key/private_key/session/claim patterns are redacted regardless of registry classification; URL query strings are stripped of credential-like parameters; failed/rolled-back attempts store a controlled failure code and a sanitized message, never the submitted sensitive payload. New fields default to redacted until classified, so an unclassified field cannot leak by omission.
6. **Large and binary values.** Before/after never embeds binary/base64 content. Files and images are referenced by ID plus SHA-256 content hash, byte size and media type. Long text is capped (approved cap: 10,000 characters per field) with an explicit truncation marker and the full-value hash.
7. **Exports** (CSV/JSON) contain exactly the redacted stored form. There is no unredacted export path.

Approved retention:

- Successful catalog, Admin and account-lifecycle audit events are retained for the life of the catalog — they are the provenance history of the encyclopedia. No automatic deletion.
- Failed and rolled-back attempt events are retained for 1 year, then may be purged by the retention job described below.
- Any future shortening of these periods requires an owner/legal decision recorded here; retention is never silently reduced by configuration.

Approved integrity and anti-tamper mechanism:

- Each row carries a monotonic sequence number (separate from its UUIDv7 ID) that defines chain order, plus `hash_algorithm_version`, `previous_hash` and `row_hash`.
- `row_hash = SHA-256(previous_hash || canonical_payload)`, where the canonical payload is a versioned canonical JSON serialization (UTF-8, sorted keys, normalized numbers and timestamps) of every stored field except the hash fields themselves. The first row chains from a fixed genesis constant.
- Appends are serialized through a transaction-scoped lock so the chain can never fork under concurrent writers; the audit row is written in the same transaction as the change it records (failed/rolled-back attempts in their own transaction).
- A daily verification job recomputes the chain and reports gaps, forks or mismatches as a security alert. A daily checkpoint (last sequence, row count, head hash) is exported to storage outside the application database, so rewriting history inside the database alone cannot also rewrite the checkpoints.
- Database privileges enforce the append-only rule below the application: the application role may INSERT and SELECT on the audit table, but not UPDATE or DELETE. The retention purge of failed/rolled-back events runs under a separate privileged job, deletes only whole expired monthly segments, and first writes a checkpoint manifest (segment, sequence range, count, first/last hash) so the remaining chain stays verifiable.

Approved operational storage:

- Same PostgreSQL database initially, in a dedicated `audit` schema, physical table `audit_events` (snake_case, always in English, per Q2). A separate store is not adopted until volume or compliance requires it.
- Monthly range partitioning by occurrence timestamp, so retention, archival and verification operate on whole segments. Partitions older than 24 months may be detached and archived to immutable object storage as compressed JSONL plus the checkpoint manifest, restorable for Admin query/export.
- Indexes: `(entity_type, entity_id, occurred_at DESC)` for per-record history, `(actor_id, occurred_at DESC)`, `(correlation_id)`, and a BRIN index on occurrence time/sequence for period scans.

Justification: classification-based redaction with a default-deny fallback prevents leaks from future fields; keeping successful-change history indefinitely matches an encyclopedia's provenance needs, while the hash chain plus external checkpoints makes tampering detectable even by someone with database access.

#### Q10 — owner-approved access-log retention, proxy IP resolution, anonymization, metrics and privacy/legal review

Already decided: append-only `AccessLog` with the decided fields, `ForwardedForRaw` stored separately from the resolved client IP and never trusted by itself, no separate aggregate cache, consultation Admin-only, retention configurable by Admin within the privacy policy and applicable law, full IP retained for security/investigation with restricted visibility, authenticated uniqueness by local account identity, anonymous uniqueness approximated by IP + User-Agent, and never logging passwords, tokens or cookies.

Approved retention defaults:

- Raw identifiable access-log rows: **90 days** by default, Admin-configurable between 30 and 180 days within the privacy policy.
- Authentication/security events (failed attempts, callbacks, validation outcomes): **180 days** by default, because investigation of account attacks needs a longer window.
- Anonymized daily aggregates (see below): retained **5 years**, then reviewed.
- A daily retention job deletes or anonymizes expired rows and audit-logs only aggregate counts of what it removed. A legal hold, when declared, suspends deletion for the held period and is itself audit-logged.

Approved proxy/trusted-forwarder IP resolution (topology-independent rule):

- The resolved client IP is the TCP peer address **unless** the peer belongs to the configured trusted-proxy CIDR list. The list is empty by default — trust no forwarder — and is populated only when the HML/PRD topology is known. This makes the rule decidable now; only the production CIDR values remain dependent on the HML/PRD topology/reverse proxy being decided (ADR-001); this is a topology dependency, not a pending owner decision on the rule.
- When the peer is trusted, parse `X-Forwarded-For` right-to-left, stripping hops that are themselves trusted proxies; the first untrusted address is the resolved client IP. If every hop is trusted, the leftmost address is used. A forwarding header received from an untrusted peer is stored raw in `ForwardedForRaw` but ignored for resolution.
- Only one forwarding mechanism is honored at a time (`X-Forwarded-For` by default; RFC 7239 `Forwarded` only if explicitly enabled), never a mixture. Malformed addresses, empty entries and chains longer than a configured cap (approved cap: 10 hops) make resolution fall back to the peer address and flag the row.
- Each row also stores how the IP was resolved (`peer`, `trusted_forwarded_for`, or `unresolved`) and the trusted-hop count, so statistics and investigations can tell measured data from spoofable data. `ForwardedForRaw` is length-capped and stored only in the raw retention window.

Approved anonymization:

- When raw retention expires, rows are deleted; the daily aggregates kept beyond that point contain no IP, user ID, User-Agent string, Referer or query string.
- For any retained statistical detail beyond the raw window: IPv4 truncated to /24 and IPv6 to /48, User-Agent reduced to browser family/major version and device class, Referer reduced to origin, requested resource reduced to its normalized route template, and timestamps bucketed to the day.
- Anonymous unique-visitor counting inside the raw window uses a daily visitor key: `HMAC-SHA256(daily_salt, resolved_ip || user_agent)`. The salt rotates daily and is destroyed after the raw window, so visitor keys cannot be linked across days or reversed to an IP after the salt is gone. The raw IP itself remains available only inside the raw window, for security/investigation, as already decided.

Approved aggregate metric definitions:

- **Total requests:** count of logged HTTP requests in the period, excluding health/readiness probes. Static assets and API calls are counted separately from page views, never silently merged.
- **Page views:** successful (2xx/3xx) GET/HEAD requests to HTML page routes, excluding API routes, static assets, health probes and requests flagged as bots.
- **Unique visitors (per period):** distinct authenticated local user IDs plus distinct anonymous daily visitor keys. The same person browsing anonymously and then logged in counts twice — this limitation is shown wherever the metric is displayed. Period uniques are computed over the whole period, never by summing daily uniques.
- **Authenticated users:** distinct local user IDs with at least one request in the period.
- **Sessions (approximate):** for anonymous visitors, a new session starts after 30 minutes of inactivity for the same visitor key; authenticated sessions use the local session identifier hash when available.
- **Popular pages:** page views grouped by normalized route (with catalog record identity where the route identifies one), ordered by views descending, ties broken by route ascending for determinism.
- **Trends:** daily and weekly page views, unique visitors and error rate (4xx and 5xx shares of total requests), each compared with the previous equal-length period. Reporting days use a configured site timezone (approved default `America/Sao_Paulo`); stored timestamps remain UTC.
- **Bots:** requests are flagged, not deleted, by User-Agent patterns and behavior; bot traffic is excluded from page-view/visitor metrics by default, with an Admin toggle to include it.
- **Authentication metrics:** failed attempts, successful callbacks and validation failures counted separately, with distinct-account counts for failures.

Approved privacy/legal review requirement — required before production access logging with full IP is enabled:

- Confirm the lawful basis and stated purposes for access logging under the LGPD, and publish a privacy notice covering what is logged, why, retention periods and data-subject rights (access, correction, deletion, objection) with a contact/DPO channel.
- Record the processing activity (purpose, categories of personal data — IP address and User-Agent are personal data —, retention, recipients/processors, international transfers from hosting and Auth-Gateway) and assess whether a data-protection impact report (RIPD) is required.
- Verify processor contracts and data locations for hosting, reverse proxy/CDN and Auth-Gateway once the HML/PRD topology is decided; the trusted-proxy CIDR list is filled in only from that topology.
- Confirm no analytics/tracking cookies are introduced by access logging itself; if any are added later, consent requirements are reviewed separately.
- Define incident-response, breach-notification, legal-hold and data-subject-request procedures that cover access logs and audit logs, including how deletion requests interact with audit-history immutability and security retention.
- Until this review is signed off by the owner (with legal advice as needed), production access logging stays disabled or minimized (no full-IP retention); this approved requirement is not legal advice and does not replace that review.

Justification: short raw retention with long-lived anonymized aggregates keeps security value without building an indefinite browsing history; the trust-nothing-by-default proxy rule is safe under any future topology; and explicit metric definitions prevent the Admin statistics from quietly changing meaning over time.


### P2 operational and UX items — approved by the owner (2026-12-12)

**Status: APPROVED BY THE OWNER on 2026-12-12 — owner decisions.** The owner asked for proposals for the P2 operational/UX items on 2026-12-12 and approved them the same day; the six items below (P2-13 to P2-18) are recorded here with their approved content unchanged. Nothing here authorizes schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure by itself. The already-decided boundaries are not reopened: shared catalog CRUD is Admin-only; catalog states are `Draft`, `Published` and `Archived`; comments, ratings, collections and reports are outside the editorial lifecycle; Visitor is read-only; User write access is limited to the approved personal/community capabilities; audit and access-log persistence follow the owner-approved Q9/Q10 decisions. The implementation gate remains not released for the reasons recorded in the gate paragraph above; the step-3 domain decisions were approved by the owner on 2026-12-12 (see below).

#### P2-13 — Draft/Published/Archived transitions (owner-approved 2026-12-12)

Already decided: Admin-only shared catalog; states `Draft`/`Published`/`Archived`; community moderation and report review are not editorial approval; soft-delete, merge and redirect follow the approved P1-C semantics and are distinct from lifecycle state.

Approved transition graph (Admin-only, every transition audit-logged with actor, timestamp, previous/new state and optional reason):

- **Create → `Draft`.** Every new shared catalog record starts as `Draft`, including records loaded by agents; there is no direct creation as `Published`. Rationale: agent data loading is basically studio-only and bulk-created, so a human publication step is the quality gate.
- **`Draft` → `Published` (publish).** Allowed only when the record passes publication validation: required structural relationships present, approved invariants satisfied (including at-least-one Artist for Track and Recording, Q11), and no unresolved merge/redirect tombstone. Chronological warnings (Q6) and unpublished directly-related records are shown to the Admin and require explicit confirmation, but do not block publication by themselves. Publishing records `first_published_at` (preserved across later archive/republish cycles) and `published_at` for the current publication.
- **`Published` → `Archived` (archive).** Retires a legitimate record from active/public use (P1-C). Archiving never cascades: related records keep their own states.
- **`Archived` → `Published` (restore/republish).** Re-runs publication validation; on success the record becomes public again with its history, ratings, comments and collection references intact.
- **No `Published` → `Draft` (no unpublish), no `Draft` → `Archived`, no `Archived` → `Draft`.** A mistaken or duplicate Draft is soft-deleted or merged (P1-C), not archived; a Published record that must leave public use is archived, so its history stays distinguishable from a never-published draft.
- **Editing by state.** `Draft` and `Archived` records are freely editable by Admin and stay in their state. Editing a `Published` record is an in-place correction that becomes public immediately on save — there is no separate draft revision copy in V1 — guarded by optimistic concurrency and full before/after audit; the Admin UI warns that the change is immediately public. Rationale: a revision-copy workflow doubles every catalog screen and merge rule for a single-Admin encyclopedia; audit history already preserves what changed.
- **State changes are per record.** Publishing or archiving a parent never automatically publishes or archives related records; bulk state changes, if offered later, execute as individually validated transitions sharing one correlation ID, with per-record success/failure reported.
- **Soft-delete and merge stay orthogonal.** Soft-deleting is allowed from any state by Admin and restoring a plain soft-deleted record returns it to its pre-delete state; merged records redirect to the survivor (P1-C) regardless of state.

#### P2-14 — Exact User write permissions (owner-approved 2026-12-12)

Already decided: only three access contexts (`Visitor`, `User`, `Admin`), no custom role profiles; Visitor anonymous and read-only; User cannot create/edit shared catalog records; authorization enforced server-side; author/owner identity always derived from the authenticated local user, never client-supplied.

Approved permission matrix (✓ = allowed, — = denied; "own" = only records owned by the authenticated account):

| Capability | Visitor | User | Admin |
|---|---|---|---|
| Read public (`Published`) catalog, dashboard and public comments | ✓ | ✓ | ✓ |
| Read `Draft`/`Archived` catalog records and Admin queues | — | — | ✓ |
| Create/edit/publish/archive/soft-delete/restore/merge shared catalog records | — | — | ✓ |
| Maintain administrable catalogs (Role, Genre, ReleaseFormat, TitleType, aliases, templates) | — | — | ✓ |
| Rate a `Published` Title/Song; change or withdraw own rating | — | own | own |
| Personal collection: add/remove entry, edit own private observations | — | own | own |
| Public comment on `Published` Artist/Title/Song; edit/delete own comment | — | own | own |
| Report a comment; report incorrect catalog information | — | ✓ | ✓ |
| Read own reports and their status/resolution ("My reports") | — | own | own |
| Moderate comments (hide/remove/restore); review reports | — | — | ✓ |
| Audit log, access log, statistics, privacy/retention configuration | — | — | ✓ |
| Ranking/settings configuration; Admin role assignment | — | — | ✓ |
| Own profile/preferences and in-app notifications | — | own | own |

Additional approved rules: an Admin account may use the User capabilities as itself (its own ratings, collection and comments), but Admin rights never grant editing another user's rating, private collection/observations or comment text — Admin moderates comments (hide/remove/restore) and reviews reports instead. There is no impersonation in V1. Ownership violations return the same response as a non-existent record, so private data cannot be probed by ID. A suspended account (Admin action, audit-logged with reason) keeps Visitor-level read access and loses all write capabilities until reinstated; suspension does not delete or hide the account's existing public comments by itself.

#### P2-15 — Admin screens for audit and access logs (owner-approved 2026-12-12)

Already decided: audit history available per record and through an Admin-wide query with entity/user/operation/period filters, CSV/JSON export, immutable through the application; access-log consultation Admin-only, aggregate statistics with period/context/page/origin filters, retention configurable within the approved Q10 bounds; Q9/Q10 persistence, redaction, retention, integrity, anonymization and metric definitions.

Approved screens:

- **Audit log explorer (Admin → Audit).** Filterable list: period, actor type and actor, entity type and record, operation, outcome (succeeded/failed/rolled back) and correlation ID; cursor pagination, newest first. Row detail shows the redacted before/after diff, actor and execution reference, correlation ID and hash-chain position/verification status. The same history appears as a **History tab** on each catalog record's Admin page, pre-filtered to that record.
- **Audit export.** CSV/JSON export of the current filter (exported form is exactly the redacted stored form, Q9); a period bound is required, large exports run as a background job with download when ready, and every export is itself audit-logged with filter and row count.
- **Integrity status.** A status panel shows the last daily chain-verification result, last external checkpoint (sequence, count, head hash) and any verification failure as a prominent alert; no UI action edits or deletes audit rows.
- **Access statistics (Admin → Access statistics).** The Q10 metrics as dashboard cards and trend charts: total requests, page views, unique visitors (with the double-count limitation shown), authenticated users, approximate sessions, popular pages, error rate and authentication metrics; filters for period, access context, page/route and origin; bot traffic excluded by default with an Admin toggle to include it. Reporting timezone defaults to `America/Sao_Paulo` (Q10 approved), stored timestamps stay UTC.
- **Access-log explorer.** Raw rows filterable by period, context, user, route, status and resolved IP; full IP and User-Agent are masked by default and revealed per row by an explicit click that is audit-logged. Aggregate CSV export is allowed; raw-row export requires a stated reason, is audit-logged, and is limited to the raw retention window.
- **Privacy/retention configuration.** One settings screen showing the approved policy values: raw retention days (editable only within 30–180), authentication-event retention, aggregate retention, legal-hold toggle with reason, trusted-proxy CIDR list (empty and disabled until the HML/PRD topology is decided), and the privacy/legal review sign-off status required before production full-IP logging (Q10). Audit retention is displayed read-only — shortening it is an owner/legal decision, not a settings toggle. Every configuration change is audit-logged with before/after values.

#### P2-16 — Last-modified display (owner-approved 2026-12-12)

Already decided: the CRUD page for a record displays the timestamp and user of its last change; audit covers humans, Admins, agents, integrations and automated processes, with automated actors identifying the agent/process and execution where available.

Approved display rules:

- **Admin record header** shows "Last modified {absolute date/time in the site timezone} by {actor}" with a relative-time tooltip, plus "Created {date/time} by {actor}" when different. Actor rendering by type: human/Admin display name (never email or IP); agent as `Agent: {agent name}` with the execution/run reference in the tooltip; integration as `Integration: {name}`; automated job as `System job: {job name}`. A deleted/anonymized human actor renders as "Former user". An actor-type badge distinguishes automated changes from human edits at a glance.
- **Source of truth** is the latest successful audit event affecting the record (including state transitions and merge/restore); failed or rolled-back attempts never count as modification. A compound operation shows its operation label (for example "Published", "Merged into …") linking Admins to the History tab filtered by correlation ID.
- **Public pages** show only "Last updated {date}" (no actor), derived from the last successful change to the published record, so encyclopedia freshness is visible without exposing Admin/agent identities. Seed/imported records with no audit event show "Imported" with the import date instead of a fabricated user.

#### P2-17 — Community comments and reports, complete detail (owner-approved 2026-12-12)

Already decided: public comments on Artist/Title/Song, one current comment per author/target, author edits/deletes own, Admin moderates hide/remove/restore, comment reports and catalog-information reports are distinct and never edit the catalog, Visitor cannot create, author/reporter identity server-derived. The dedicated document's initial proposals are **maintained explicitly, not duplicated, and approved as part of P2-17**: text limits of 2,000 characters (comment body, catalog-report explanation, suggested correction, resolution summary) and 1,000 characters (optional report details), plain text in V1, and the suggested status models in [community-comments-and-catalog-reports.md](community-comments-and-catalog-reports.md) §8. The approved detail below completes the remaining detail around those maintained values.

- **Comment fields and formatting.** Required body, trimmed, 1–2,000 characters; exactly one target (Artist, Title or Song, `Published` only for new comments); plain text with line breaks preserved, no HTML/Markdown/images/mentions in V1; URLs are auto-linked with `rel="nofollow ugc noopener"`, at most 3 per comment; output encoding always. `created_at`, `updated_at` and an "edited" marker when the author edits.
- **Ordering and pagination.** Default newest first, optional oldest first; page size 20 with cursor pagination and a visible-comment count; hidden/removed/author-deleted comments never appear in public lists or counts.
- **Author lifecycle.** The author may edit or delete their own visible comment at any time. Author deletion is a soft-delete that frees the one-current-comment slot. A comment hidden or removed by a moderator cannot be edited or author-deleted to evade moderation: it keeps occupying the author's slot until the Admin restores it or releases the slot, preventing immediate reposting of removed content.
- **Moderation.** States `Visible` / `Hidden` / `Removed`; transitions hide, remove and restore are explicit Admin actions with a reason category (spam, harassment, hate/discrimination, personal information, off-topic, copyright, other) and optional internal note, each recorded as a moderation action. A report alone never auto-hides a comment in V1. The author sees the moderation state and a concise reason in "My comments"; reporter identity and internal notes are never exposed.
- **Comment reports.** Reason categories as already specified in the dedicated document §7.2, optional details up to 1,000 characters. One active report per reporter per comment — resubmitting while one is open returns the existing report instead of creating a duplicate; after closure, a new report requires materially new context. States and transitions: `Submitted` → `UnderReview` → `ActionTaken` / `NoAction` / `Duplicate` → `Closed`, recorded in append-only review history; `ActionTaken` requires a linked moderation action.
- **Catalog-information reports.** Reason categories as already specified in §7.1 (incorrect, missing, duplicate, incorrect relationship/credit/membership, outdated, other); explanation required (2,000), suggested correction optional (2,000), up to 3 supporting URLs (HTTP/HTTPS, each at most 2,048 characters, treated as untrusted references, never automatically a Source). Target coverage for V1, updating the dedicated document's list to the approved recording-aware model (`TitleFormat` is replaced and drops out): Artist, Person, Title, Song, LineUp, LineUpMember, TitleCredit, SongCredit, Release, ReleaseMedium, Track, Recording and RecordingVersion, via typed FKs with exactly-one-target CHECK; Source/Evidence targets wait for the step-3 provenance decisions. An optional field/relationship locator uses a stable allowlisted key per target type. States: `Submitted` → `UnderReview` → `AcceptedForCorrection` → `Corrected`, or `NotSubstantiated` / `Duplicate` / `UnableToVerify` / `OutOfScope` → `Closed`; `Corrected` is set only after the separate Admin catalog edit is saved. Resolution summary (2,000) is required for terminal outcomes except a plain duplicate link.
- **Duplicates.** No hard uniqueness per user/target for catalog reports (different fields/evidence are different reports). The Admin queue suggests likely duplicates by target + locator + open state; the Admin links duplicates to a primary report (`duplicate_of`), preserving every submission and reporter attribution. Queue order is oldest unreviewed first, filterable by status, target type, reason and date. Report counts and reporter identities are never public.
- **Reporter feedback, notifications and appeals.** "My reports" lists the reporter's own submissions with target, date, status and final resolution summary; internal notes and other reporters stay private. In-app notifications (no email/push in V1) inform the reporter of terminal outcomes and the comment author of moderation actions, visible on next visit with an unread badge. There is no formal appeal workflow in V1: a reporter may submit a new report with materially new evidence, and a comment author may send one reconsideration request per moderation action, which the Admin answers by restoring or confirming.
- **Rate limits (Admin-configurable defaults).** Comments: 5 creations/hour and 20/day per account, 20 edits/hour. Reports (both kinds combined): 3/hour and 10/day. Accounts younger than 24 hours: 2 comments and 2 reports total. Identical repeated submissions are rejected as duplicates. Exceeding a limit returns a clear retry-after message; limits are abuse controls, not domain rules, and Admin accounts are exempt.
- **Retention, account lifecycle and privacy.** Comments, reports, moderation actions and review history are soft-deleted/retained for audit and never cascade-deleted when a target is archived, merged or soft-deleted; merged targets redirect report/comment references to the survivor (P1-C). Disabling/suspending an account stops writes and leaves existing public comments in place unless moderated. Deleting an account anonymizes the public author display to "Deleted user" (the author may delete own comments first), deletes private collection entries/observations, removes the account's ratings from aggregates, and anonymizes reporter identity on retained reports while audit actor IDs remain pseudonymous — all subject to the Q10 privacy/legal review. Reporter identity is never shown to comment authors or the public.

#### P2-18 — Public visibility of Draft and Archived records (owner-approved 2026-12-12)

Already decided: Visitor reads public/published content and cannot write; `Archived` retires a legitimate record from active/public use (P1-C); ratings, comments, collections and reports are outside the editorial lifecycle. This decision is coordinated with P2-13 so the two cannot contradict each other.

Approved visibility rules:

- **`Published` is the only public state.** Visitor and User see only `Published` records in pages, search, autocomplete, lists, discographies, songbooks, dashboard statistics, rankings/Top 10, sitemaps and API responses. Counts and aggregates are computed over public records only, so Draft/Archived existence cannot be inferred from totals.
- **`Draft` and `Archived` are Admin-only.** Direct URLs for Draft/Archived records return the same not-found response as a non-existent record for Visitor/User — no existence leak, no "archived" banner in V1. Admin sees all states, with a clear state badge and a "view as Visitor" preview that applies exactly these rules.
- **Unpublished related records are omitted publicly.** A Published record's public page lists only its Published related records (for example Titles, Songs, Tracks' source Titles, Line-ups, credits): Draft/Archived relations are omitted entirely rather than shown as dead links or placeholders, and public tracklists keep the approved Track positions, so gaps are possible and honest. Publication validation (P2-13) warns the Admin about unpublished directly-related records before publishing.
- **Community data follows target visibility.** New ratings, comments, collection entries and reports are accepted only on `Published` targets. Existing ratings/comments/collection entries on a record that becomes Archived (or returns to non-public by any path) are preserved but hidden publicly and excluded from aggregates while the target is not Published; the owner still sees their own rating/collection entry in their private lists, labelled unavailable/archived, and everything reappears unchanged if the record is republished. Reports already open on a record stay reviewable by Admin regardless of its state.
- **Merged and soft-deleted records** keep the approved P1-C behavior: merged IDs redirect to the survivor (and inherit the survivor's visibility), soft-deleted records are not public and do not resolve for Visitor/User.

Justification for P2-13 to P2-18 as a set: a single public state keeps every public query, aggregate and permission check simple and leak-free; in-place editing of Published records with full audit fits a single-Admin encyclopedia better than a revision-copy workflow; and completing the comment/report detail around the already-proposed limits and status models avoids reopening settled capability decisions.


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

The exact catalog state-transition graph, public visibility of Draft/Archived records, edit/revision behavior for Published records and restore semantics were subsequently decided as P2-13 and P2-18, and exact comment/report moderation states and transition rules as P2-17, all **approved by the owner on 2026-12-12** (see “P2 operational and UX items — approved by the owner (2026-12-12)” above). No User catalog-edit or editorial-approval workflow is authorized.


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


## Step-3 domain decisions — approved by the owner (2026-12-12)

**Status: APPROVED BY THE OWNER on 2026-12-12 — owner decisions.** The owner asked for proposals for the step-3 domain decisions on 2026-12-12 and approved them the same day; the four items below (3.1–3.4) are recorded here with their approved content unchanged. Already-decided boundaries are not reopened: `Person` and `Artist` are different identities; `BirthName` is the minimum Person identity field; Person/Artist aliases are approved capabilities; official membership is independent of credits; `TitleCredit` and `SongCredit` are independent and composition credits stay on `Song`; `ReleaseCredit` and `TrackCredit` are not approved; collection entries target the canonical `Title` and Album, Single and EP are eligible; `Genre` is an administered catalog with independent `TitleGenre`/`SongGenre` tags and OR-default multi-genre filtering; the dashboard Top 10 lists rank by arithmetic average with mandatory VoteCount, the Artist metric is pooled from eligible Title ratings with no `ArtistRating`, and the minimum-vote tiers and tie-break order are approved. The implementation gate is reassessed at the end of this section; this approval alone does not release it.

### 3.1 Person, membership and credits scope

**Biographical fields (approved by the owner 2026-12-12).** `Person` carries: `birth_name` (required, trimmed, 1–200 characters); optional `birth_date`/`death_date` in the owner-approved Q6 partial-date form (string `YYYY-MM-DD` with optional month/day, plus `precision`); optional `birth_place_text`/`death_place_text` (trimmed, whitespace-collapsed, diacritics preserved for display, with a case- and diacritic-insensitive normalized search key); and optional `birth_country_code`/`death_country_code` as ISO 3166-1 alpha-2 codes. There is no `Place` entity in V1: free text plus country code is enough for an encyclopedia entry, and a place catalog can be extracted later without changing the displayed values. No stored `is_living` flag (derived from the absence/presence of a death date, never asserted separately), no cause of death, no nationality field and no occupation field in V1 — what a Person did is expressed by contextual Roles, not by a Person attribute. An optional plain-text `biography_summary` (maximum 5,000 characters) is proposed for the Person page. Chronology follows Q6: death definitively before birth warns, never blocks; future birth/death dates warn. Justification: this is the smallest field set that supports discography lookup and disambiguation without copying the legacy catalog's string dates, sentinels or speculative fields.

**Person–individual Artist link (approved by the owner 2026-12-12; maintains the earlier proposal).** `person.artist_id` is a nullable foreign key with a partial unique index over live rows, so the link is one-to-one in both directions: one Person links to at most one individual Artist, and one individual Artist links to at most one Person. Lifecycle: linking is an Admin action allowed only when both sides are currently unlinked, with a preview naming both identities and an audit event; unlinking is allowed at any time, cascades to nothing, and leaves the Artist's discography, memberships and credits untouched; replacing a link is one atomic unlink-plus-link transaction with explicit confirmation, never a merge of identities; renaming `artist.name` and `person.birth_name` are independent edits, and neither automatically creates or updates an alias on the other side (the UI may suggest one for Admin confirmation). Soft-deleting a Person or Artist that is still linked requires unlinking first or using the P1-C merge flow; a referenced Person/Artist is archived or merged, not physically deleted. The atomic "Solo Artist?" create-and-link workflow is maintained. Justification: the link asserts "this human is this solo act", so accidental many-to-one links would corrupt both identities, while unlink/replace must stay possible because catalog research corrects mistakes.

**Official membership (approved by the owner 2026-12-12; maintains the earlier proposal).** `LineUpMember` remains the only official-membership fact in V1; no direct `ArtistMembership` table is created. An official member whose formation is unknown is represented by a `LineUp` occurrence with no designation and unknown dates, not by a second membership fact. Current/former roster, membership periods and returns are all derived from Line-up occurrences. A separate `ArtistMembership` is revisited only if a real catalog case needs an official membership period that no formation occurrence can represent, and that case must be recorded before the table is added. Justification: two tables asserting the same fact would eventually disagree; an undesignated Line-up already covers the unknown-formation case.

**Role vocabulary and applicability (approved by the owner 2026-12-12).** `Role` fields: `id` (UUIDv7), `canonical_name` (unique after Q7-style normalization), stable `slug` (unique, never changed by a rename), `category` (one of `performance`, `composition`, `production`, `technical`, `other`), optional `description`, `display_order`, and `is_active` (deactivate/reactivate, never physical delete while referenced). Applicability is persisted explicitly in a `role_contexts` join (`role_id` + `context`, unique per pair), where `context` is one of `line_up_member`, `title_credit`, `song_credit`, `recording_credit`; invalid Role/context combinations are rejected by the application and, where practical, by constraints. Category is descriptive grouping only and never substitutes for context applicability. The seed vocabulary extends the earlier starter list without claiming exhaustiveness — performance: lead vocals, vocals, backing vocals, lead guitar, rhythm guitar, acoustic guitar, bass guitar, drums, percussion, keyboards, piano, organ, synthesizer, harmonica, violin, cello, flute, saxophone, trumpet; composition: composer, lyricist, arranger, orchestrator; production: producer, co-producer, executive producer; technical: recording engineer, mixing engineer, mastering engineer, editor. `lead vocals` and `vocals` are distinct Roles, per the approved Q7 decision; translations of any Role name are localization, not aliases or distinct Roles. New Roles are added only when real catalog facts require them. Justification: an explicit applicability join is auditable and seedable, unlike hard-coded enums or a generic rules engine.

**Credit detail and uniqueness (approved by the owner 2026-12-12).** `TitleCredit`, `SongCredit` and the proposed `RecordingCredit` each carry optional `credited_as` (maximum 200 characters, the name as printed for that credit) and optional `credit_detail` (maximum 500 characters, for example "12-string guitar" or "additional production"), plus optional `display_order`. Uniqueness is one row per target + Person + Role + normalized `credit_detail` (empty detail treated as one value), so the same Person can hold the same Role twice on one target only with genuinely different details, and exact duplicates are blocked. A printed name in a source is evidence for that credit; it becomes a Person alias only by explicit Admin action. Justification: real liner notes distinguish multiple contributions under one Role, but accidental duplicate rows must stay impossible.

**Artist-level and Recording/Release credits (approved by the owner 2026-12-12).** No `TitleArtistCredit`/`SongArtistCredit` in V1: a Title keeps exactly one Artist, a collaboration is represented by its own collaboration Artist identity, and featured performers on a concrete performance are represented by the already-approved `TrackArtist`/`RecordingArtist` associations. A new `RecordingCredit` (Person + Recording + Role, contexts `performance`/`production`/`technical`) is proposed for performance-specific credits — who actually played or engineered that captured performance. When `RecordingCredit` rows exist for a Recording they are authoritative for that performance; `SongCredit` performance rows remain the canonical/default studio attribution for the Song and are never copied to or from `RecordingCredit` automatically (the UI may offer them as a template for Admin confirmation). Composition credits stay only on `Song`. `ReleaseCredit` remains not approved in V1: edition-specific credits (for example a reissue remastering engineer) are deferred, recorded for now in evidence/notes, and revisited only with a recorded catalog need; `TrackCredit` is not created, because Track is a placement, not a credit target. Justification: this gives live/alternate performances correct attribution without reopening the approved credit boundaries or duplicating facts.

**Provenance minimum (proposal; maintains the earlier proposal, with the manual-CRUD rule kept).** `Source` fields: `source_type` (`book`, `article`, `website`, `liner_notes`, `interview`, `official`, `discography_database`, `other`), required `title`, optional `author`, `publisher`, publication date in Q6 partial-date form, `url`, `accessed_at`, `language`, optional identifier (ISBN/ISSN/DOI), `notes`, `is_active`. `Evidence` fields: `source_id`, optional `excerpt` (maximum 2,000 characters), optional `locator` (page, section or timestamp), `aspect` (the exact assertion supported, for example membership existence, membership start, membership end, credit role), `stance` (`supports`, `contradicts`, `context`), categorical `confidence` (`high`, `medium`, `low` — not numeric, to avoid false precision), `review_status` (`unverified`, `verified`, `disputed`, `rejected`), `reviewed_by`/`reviewed_at`, and `notes`. Evidence attaches through typed joins per assertion target (Line-up existence, `LineUpMember`, `TitleCredit`, `SongCredit`, `RecordingCredit`, Person biography field, Artist/Person identity), never through an untyped polymorphic reference. The earlier proposal is maintained as a publication-readiness rule, not a save blocker: Draft facts may be saved without evidence (manual Admin CRUD is never blocked by missing references), but publishing a Line-up, an official membership or a Title/Song/Recording credit with no supporting evidence raises an explicit Admin warning that must be confirmed, and the record is flagged internally as unverified; agent-ingested facts must arrive with their Sources/Evidence and cannot be approved without them. Contradicting evidence sets the assertion to `disputed` until an Admin resolves it; rejected evidence is retained, never deleted, so the editorial history stays auditable. Public pages show the entity-level References list of Sources; excerpts and review internals are Admin-only. Justification: provenance must be strong enough to trust the encyclopedia without making manual cataloguing unusable.

**Person and Artist aliases (approved by the owner 2026-12-12).** Typed tables, not a shared polymorphic table: `person_aliases` and `artist_aliases`, each with owner FK, `alias` text (1–200 characters), normalized form, `alias_type`, optional `valid_from`/`valid_to` in Q6 partial-date form, optional `note` and `display_order`. Alias types: Person — `stage_name`, `pseudonym`, `former_name`, `spelling_variant`, `other`; Artist — `former_name`, `abbreviation`, `spelling_variant`, `alternate_billing`, `other`. Normalization follows the approved Q7 rule (trim, whitespace collapse, case- and diacritic-insensitive comparison, display text preserved). The normalized alias is unique per owner; the same alias may belong to different owners and is then flagged ambiguous, with search returning all matches for disambiguation; an alias equal to another same-type canonical name is allowed only with an explicit Admin override and note, because real stage names do collide. Search ranks exact canonical-name matches first, then exact alias matches, then partial matches; an alias match never authorizes an automatic merge. Administration is an Aliases tab on the Person/Artist editor with duplicate/ambiguity warnings inline. Justification: typed tables keep referential integrity, and the Q7 normalization/collision rules keep identity aliases consistent with Role aliases.

### 3.2 Collection TitleType eligibility

**Proposal.** Eligibility is a property of the administered `TitleType` catalog, not of individual Titles: each TitleType carries `is_collection_eligible` and a separate `is_rating_eligible`, both Admin-managed, and a newly created TitleType defaults to not eligible for either until an Admin enables it. The proposed seed TitleTypes are `album`, `ep`, `single`, `compilation`, `live_album`, `soundtrack`, `demo`, `box_set` and `other`; collection-eligible at seed are album, EP, single, compilation, live album, soundtrack, demo and box set, while `other` is not eligible. Compilation eligibility applies only to curated Titles that already satisfy the catalog inclusion policy and the exactly-one-Artist rule; it does not authorize adding compilations merely for exhaustive release coverage. Only `Published` Titles can be added, per approved P2-18; existing entries on a Title that later becomes ineligible or Archived are preserved, labelled unavailable, and block only new additions. Changing a type's eligibility never deletes user entries. The private `observations` field is optional plain text, trimmed, maximum 2,000 characters, line breaks allowed, no markup in V1, empty input stored as NULL, audited by metadata only. Justification: a per-type flag makes the rule explicit and changeable without schema changes, while the seed list covers the discography shapes a collector actually owns.

### 3.3 Genre taxonomy

**Proposal.** `Genre` remains a flat administered catalog with an optional `parent_genre_id` self-reference, maximum depth two (root plus subgenre), cycles rejected, and `is_active` deactivate/reactivate instead of physical delete while referenced. Fields: `id` (UUIDv7), `canonical_name` (unique after normalization), stable `slug` (unique, unchanged by renames), optional `description`, `display_order`, `is_active`. Proposed seed, coherent with the Classic Rock / Hard Rock / Heavy Metal focus — roots: Classic Rock, Hard Rock, Heavy Metal, Progressive Rock, Blues Rock, Folk Rock, Psychedelic Rock, Southern Rock, Glam Rock, Punk Rock, Alternative Rock, Arena Rock; subgenres: under Heavy Metal — NWOBHM, Thrash Metal, Speed Metal, Death Metal, Black Metal, Doom Metal, Power Metal, Progressive Metal, Symphonic Metal, Folk Metal, Groove Metal, Metalcore, Nu Metal, Glam Metal; under Hard Rock — Blues-based Hard Rock is expressed by multi-tagging rather than a child, so Hard Rock starts without children; under Progressive Rock — Symphonic Prog, Krautrock, Canterbury Scene, Zeuhl; under Alternative Rock — Grunge, Britpop, Indie Rock; under Punk Rock — Hardcore Punk, Post-Punk, New Wave. Classic Rock, Hard Rock and Heavy Metal are roots, not parents of each other: they are overlapping era/style umbrellas, expressed by multi-tagging a Title/Song, not by hierarchy. `genre_aliases` is a typed table (for example "Hair Metal" → Glam Metal, "NWOBHM" expanded form as alias of the abbreviation or vice versa) with Q7-style normalization, unique normalized alias per Genre, the same alias allowed across Genres only flagged ambiguous, and alias equal to another Genre's canonical name blocked without Admin override and note. No direct `ArtistGenre` in V1: Artist genre presence is derived from its Published Titles, so it can never disagree with the discography; a direct tag is revisited only for Artists with no catalogued Titles. No `RecordingGenre` in V1: classification stays on Title and Song; a Recording displays its Song/Title genre context without asserting its own. The filter control is a searchable multi-select with chips, explicit OR/AND toggle (OR default, as approved), selected genres preserved in navigation/drill-down state, and selecting a parent genre includes its subgenres by default with an explicit "include subgenres" toggle to turn that off; counts shown beside genres count distinct Published Titles (or Songs, in Song context) and never double-count a record with several selected genres. Justification: a two-level taxonomy is enough to browse metal/rock discographies without turning genre into a fragile ontology, and derived Artist genres keep one source of truth.

### 3.4 Dashboard metrics

**Proposal.** Beyond the three approved Top 10 lists, the dashboard shows, over `Published` records only (soft-deleted and Draft/Archived excluded everywhere, per P2-18): catalog totals (Artists, People, Titles split by TitleType, Songs, Releases, Recordings); community totals (current Title ratings, current Song ratings, public comments, registered users shown only as a rounded public count if at all — exact user counts stay Admin-only); rating distribution (count of current ratings per score 1–5, Titles and Songs separately); most-collected Titles (distinct collection entries per Title, shown only above a minimum of 5 collectors so private collections cannot be probed, labelled as collectors, never naming users); most-commented Artists/Titles/Songs (visible public comments only); latest additions (10 most recently published Titles with publication timestamp, linking to the record); Titles by decade (count of Published Titles by original Title year decade, unknown years grouped as "Unknown" and excluded from the chart axis but shown as a footnote count); and top Genres by Published Title count (distinct Titles per Genre, subgenres counted both in themselves and, only when "include subgenres" is on, in their parent). Every indicator states its population in a subtitle (for example "Published Titles only") and drills down to the filtered list that produced it. Drill-down/filter dimensions, combinable with AND across dimensions and OR/AND inside the Genre dimension as approved: Genre (direct Title/Song tags, plus the distinct "appears on a Title tagged" contextual dimension for Songs), TitleType, Artist, decade or year range, minimum VoteCount, and free-text search; applicability is explicit per result type (Titles: genre/type/artist/decade; Songs: direct genre/contextual genre/artist/decade via Title; Artists: genre via Titles/decade via Titles) and inapplicable dimensions are hidden, not silently ignored. Expansion behavior: each dashboard section starts as a summary card, expands in place to show up to 25 rows, and offers "view all" drill-down to the full filtered page; expansion and filter state live in the URL so links are shareable and the back button restores them. Preferences: authenticated users may persist dashboard filters, expanded sections and sort choices in their local profile (versioned settings, resettable to defaults); Visitors keep state only in the URL/session. Ranking metric: the Top 10 definition does not change — it always ranks by the approved arithmetic average; full ranked list pages additionally allow sorting by average, VoteCount, name or year, and the chosen sort is part of the persisted preference, so user-selectable ordering exists without redefining what "Top 10" means. Live refresh updates numbers in place with a subtle "updated" indication and never reorders a list while the user is interacting with it; the new order applies on refresh/navigation. Justification: these indicators describe the encyclopedia and its community without inventing new rating semantics, and every number can be traced to the exact filtered set behind it.

> **Post-merge note (2026-12-12):** items (3) exact-SHA CI evidence and (4) PR #4 Draft/review/ready in the gate reassessment below were resolved on 2026-12-12 — CI run #323 passed on head `bcd7be01`, a formal comment review was posted on PR #4, and PR #4 was marked ready and merged into `master` (merge commit `5f48cfb8`) with the owner's explicit authorization. The implementation gate remains not released for the remaining reasons below (Auth-Gateway, final local validation grouped into a final phase on the owner's local machine, HML/PRD, trusted-proxy CIDRs, Q10 privacy/legal review); see `PROJECT_MEMORY.md` for the post-merge reassessment. The reassessment text below is retained as history.

> **Scoped construction release note (2026-12-12):** the owner decided on 2026-12-12 that (i) Rockpedia registration is **open via Auth-Gateway**, and which upstream providers are enabled is an Auth-Gateway usage/configuration decision, not a Rockpedia construction decision — the public-registration policy item in the gate reassessment below is therefore closed; (ii) HML/PRD/delivery decisions and everything requiring the owner's local machine (final local scaffold validation, Auth-Gateway runtime validation, end-to-end tests) are grouped into a **final phase after app construction**; and (iii) construction is authorized to start now in vertical slices, each with the owner's approval and green CI before merge, without depending on the owner's local machine. This is a scoped release for construction only — the implementation gate is **not** fully released: authentication and protected writes remain closed until Auth-Gateway validation in the final phase, and production infrastructure/deployment and the Q10 privacy/legal sign-off remain gated. Where the gate reassessment below says the owner has not authorized implementation or that public registration remains open, this note prevails; the reassessment text is retained as history. See `PROJECT_MEMORY.md`, "Open registration, sequencing and scoped construction release — 2026-12-12".

**Implementation gate — NOT released (reassessed 2026-12-12):** the step-3 domain decisions (3.1 Person/membership/credits, 3.2 collection TitleType eligibility, 3.3 Genre taxonomy, 3.4 dashboard metrics) were **approved by the owner on 2026-12-12** (see below). With this approval, the domain-decision blockers recorded in this register are cleared: P0 contradictions reconciled, Q1–Q11 decided (including all Q8/Q9/Q10 subpoints), the P1 proposals without a Q code (P1-A to P1-D) approved, the P2 operational/UX items (P2-13 to P2-18) approved, and the step-3 decisions approved. This approval does not by itself release implementation: the owner has not explicitly authorized starting schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure, and separate recorded gates remain: (1) Auth-Gateway integration gates — validate the proposed `AuthGateway.Bff` public API in a compiled consumer sample; real-browser Blazor and antiforgery/cookie tests; exact OIDC client configuration/scopes/audience; durable BFF session/ticket storage and Data Protection; cookie/CSRF/topology; logout/revocation alignment; and the public-registration policy for Rockpedia, which remains open; (2) final local validation of the scaffold — Aspire startup and container health/readiness, browser access to Blazor WebAssembly and same-origin API routing, PostgreSQL runtime readiness/migrations/persistence across container restarts, authentication integration with Auth-Gateway, per-application PostgreSQL least-privilege provisioning in the integrated AppHost, and real user workflows/end-to-end tests; (3) exact-SHA CI evidence for the current head — prior build/image-build evidence must not be attributed to later SHAs, and check runs for the pre-approval head `2c13b5b6` could not be verified through the GitHub connector on 2026-12-12 (403, resource not accessible by integration), so no CI pass is claimed for it or for the commits recording this approval; (4) PR #4 remains Draft/open against `master`, its description and review focus were updated on 2026-12-12 to reflect the decisions now recorded, and no reviews or comments are recorded on it — obtain review and an explicit owner decision to mark it ready and/or merge. Production-only dependencies also remain: joint HML/PRD hosting/domains/reverse-proxy/TLS/registry/CI-CD/deployment decisions across AI-Gateway, Auth-Gateway and Rockpedia; production trusted-proxy CIDR values; and the Q10 privacy/legal review before enabling production access logging with full IP addresses. Do not create or modify schema, migrations, endpoints, contracts, UI, agent runtime or production infrastructure until the owner explicitly releases the implementation gate and the integration/validation gates relevant to the slice in question are satisfied.

**Slice-2 owner answers (2026-12-12):** the owner answered the seven open
questions of the slice-2 catalog-core plan as follows, without reopening any
recorded decision: (1) slice 2 carries structural fields only; descriptive
fields are deferred to a dedicated next step and must not be forgotten;
(2) an undesignated Line-up's default name is formed from its start date and
end date (start date – end date); (3) the Q9 append-only `AuditEvent` table
enters already in slice 2, so P2-13 transitions are audit-logged from the
start; (4) the P1-C merge columns (`merged_into_id`, `merged_at`,
`merged_by`, `merge_reason`) are created only when the merge function exists;
(5) `TitleSong` and `TitleType` have no lifecycle of their own (association
and administered catalog with `is_active`) — proposal accepted; (6)
`is_rating_eligible` follows the same seed list as `is_collection_eligible`
(step 3.2), with `other` ineligible; (7) the physical lifecycle-state column
is named `status` everywhere. See `PROJECT_MEMORY.md`, "Slice-2 owner
answers — 2026-12-12".


## Artist Type owner decision — 2026-12-22

The owner decided that an Artist has exactly one `Type`, represented by a code-defined enum rather than an administrable catalog entity.

Initial enum values:

- `Band` — a band or group identity, regardless of the number of members.
- `SoloArtist` — an individual musical identity.
- `Project` — a distinct musical project identity, including projects with variable or unconventional line-ups.

`Duo` and `Trio` are not separate values because member count does not define a distinct Artist identity type. `Group` is also omitted as a redundant generic category. The initial list is intentionally limited to these three values and may be extended by a future owner decision.

This decision settles the domain representation only. It does not add an `Artist.Type` property, EF Core mapping, database column, migration, API contract, endpoint or UI. When implementation is authorized, the field must be persisted as the enum and existing Artist rows must receive an explicitly reviewed backfill/default strategy; no classification should be inferred silently from Artist names or line-ups. No database migration is currently required because the property does not yet exist.

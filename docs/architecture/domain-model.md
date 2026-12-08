# Canonical music catalog domain

## 1. Modeling principles

The catalog must distinguish a canonical musical work/release concept from the concrete editions that are published and collected.

The legacy Rockpedia model contains a useful distinction between Title-level Song membership and Release-level Track placement. Preserve that distinction, but refine the Title-level association to be Format-specific. See [Title, Format, Song and Release tracklist model](title-format-song-model.md).

## 2. Core concepts

| Concept | Meaning | Key relationships |
|---|---|---|
| Artist | Public/credited musical identity: band, solo act, stage name or other musical project | Has many Titles; linked to zero or more People through explicit person–artist relationships and credits |
| Person | Individual human being involved in creating or performing music; records BirthName | Optional `ArtistId` points to that person's individual/solo Artist identity; its public name is stored in `Artist.Name`; band participation and specific credits are separate |
| Song | Canonical Song identity for the studio catalog | Reused across Titles; V1 SongCredit attaches to Song and does not distinguish alternate recorded performances |
| Title | Canonical named work associated with one primary Artist; e.g. an album, EP or single as a catalog title | Has available formats through TitleFormat and Releases through those formats |
| Format | Reusable medium definition (LP, CD, K7, SP, etc.) | Associated with Titles through TitleFormat | 
| TitleFormat | A particular Format in which a Title is available | Joins Title and Format; owns format-specific Song membership and Releases | 
| TitleFormatSong | Declares that a canonical Song belongs to one TitleFormat | Joins TitleFormat and Song; unique for a given parent Title + Song |
| Release | A concrete edition/publication of one TitleFormat | Belongs to one TitleFormat; has its own Tracks |
| Track | A Song's occurrence and position on a specific Release | Joins Release and the corresponding TitleFormatSong; carries edition-specific ordering and notes |
| TitleRating (conceptual) | A user's 1–5 vote for an eligible Title (Album, Single or EP) | **Owner-approved:** canonical Title; one current vote per `(ApplicationUserId, TitleId)`, independent of Format and Release edition |
| SongRating (conceptual) | A user's 1–5 vote for a canonical Song in the V1 studio catalog | **Owner-approved:** canonical Song; one current vote per `(ApplicationUserId, SongId)`, independent of every Title, TitleFormat or Release appearance |
| UserCollection / CollectionEntry | A user's personal selection of eligible Artist-associated catalog Titles (Album, Single, EP, etc.) | Owner-approved user-scoped CRUD; target is canonical Title, not Release; each entry has optional user-authored Observations/Comments text maintained through Update. One entry per user per eligible Title remains proposed |

| ApplicationUser | Rockpedia-local profile and authorization identity | Maps to a stable subject issued by Auth-Gateway |

## 3. Why TitleFormatSong and Track are different

`TitleFormatSong` declares that a canonical Song belongs to a specific TitleFormat. This is necessary because a Song may exist on the CD version of a Title but not on its LP version. A Title-wide Song list would incorrectly imply that every Song is available in every format.

`Track` is the actual occurrence and position of a Song on one concrete Release. Different editions of the same TitleFormat may have different orders, omissions or edition-specific tracklist details.

The same Song may belong to only one Format of a given Title, so uniqueness is at the (Title, Song) level. Do not store a default sequence on TitleFormatSong in V1; ordering belongs to the concrete Release Track list. Later edits to TitleFormatSong must never silently rewrite historical Release Tracks. See [Title, Format, Song and Release tracklist model](title-format-song-model.md) for the detailed proposal.

```mermaid
flowchart TB
    Artist --> Title
    Person -->|optional Person.ArtistId (individual/solo identity)| Artist
    Person --> LineUpMember --> LineUp --> Artist
    Person -.-> Title
    Person -.-> Song
    Title --> TitleFormat
    TitleFormat --> TitleFormatSong
    TitleFormatSong --> Song
    TitleFormat --> Release
    Release --> Track
    Track --> TitleFormatSong
    Title --> TitleRating
    Song --> SongRating
    Title --> UserCollection
    ApplicationUser --> TitleRating
    ApplicationUser --> SongRating
    ApplicationUser --> UserCollection
```

## 4. Domain rules to preserve or refine

### Accepted baseline

- Person stores **BirthName** (nome de nascimento).
- A person's individual/solo public or stage name is stored once, as `Artist.Name` on the Artist record referenced by optional `Person.ArtistId`; there is no duplicate `Person.ArtistName` field.
- A solo performer's Person record may point through optional `Person.ArtistId` to a separate Artist record representing that person's individual/solo identity. This is a direct foreign-key relationship, not a generic membership or credit relationship.
- In the Person create/edit UI, a **“Solo Artist?”** checkbox expresses whether the Person has that linked individual Artist identity. When checked for a Person without one, the form requires an artist/public name, creates the Artist automatically, and assigns its new Id to `Person.ArtistId` in the same transaction as the Person save. The artist name is stored only in `Artist.Name`.
- A Title has one primary Artist in the current V1 model; explicit multi-Artist collaboration and featured-Artist credits remain to be defined before such catalog data is entered.
- Person is part of the product baseline and must be connected to documented involvement in music.
- A solo artist is still an Artist identity, linked to the Person who performs under that identity; Person and Artist are not mutually exclusive or interchangeable.
- A band is an Artist identity whose official members are represented through the recommended `LineUpMember → LineUp → Artist` path; `Person.ArtistId` does not represent band membership. A Person may have a solo Artist identity and separately participate in one or more bands. A separate direct ArtistMembership remains an alternative only if a distinct requirement cannot be represented through a Line-up.
- Keep person-to-artist associations distinct from specific recording/work credits.
- A Title can have multiple Releases.
- A Release belongs to exactly one TitleFormat.
- A Title has available formats through TitleFormat.
- Song membership is scoped to TitleFormat through TitleFormatSong; a Song belongs to at most one Format within a given Title (unique Title + Song), but can be reused in other Titles.
- A Release has its own ordered tracklist through Track.
- A Title can have multiple Releases within the same TitleFormat, with edition-specific tracklists.
- Ratings and collection entries belong to the local application user, not to Auth-Gateway.
- Release-specific date fields may override/fill more precise publication data than the Title-level date.

### Person form behavior

**Baseline interaction:**

- The checkbox is checked when `Person.ArtistId` is populated and unchecked when it is null.
- When checked, show a required artist/public-name field. For a new link, use it to create the Artist.
- Creating the Person, creating the linked Artist and assigning `Person.ArtistId` must be one atomic transaction. A failure must not leave a partially created Person or Artist.
**Proposed edit safeguards:** when editing an existing linked Person, initialize the checkbox as checked and load the linked `Artist.Name`; saving a name change updates that Artist. If the checkbox is cleared, unlink the Person but do not automatically delete the Artist, because it may be referenced by titles, credits or other catalog records. Deletion should remain a separate, integrity-checked operation.
- The server-side use case must enforce these rules; the checkbox is a UI representation, not the integrity boundary.

### Product-alignment decisions (must be resolved before implementation)

- **Title rating target — owner-approved:** attach each vote to the canonical `Title`, not a concrete `Release`, with one current rating per `(ApplicationUserId, TitleId)`. Votes for the same Album, Single or EP are combined across Formats and Release editions. Eligibility follows the rating product baseline unless expanded deliberately. The legacy Release-based relationship is source history, not the target design.
- **Song rating target — owner-approved:** attach each vote to the canonical `Song`, with one current rating per `(ApplicationUserId, SongId)`. The same Song receives one rating identity even when it appears on multiple Titles (for example, an Album and a Single), Formats or Releases. This is a separate ranking from Title ratings; neither rating is inferred from the other. V1 Song rating eligibility is limited to Songs in the studio catalog.
- **Personal catalog/collection target — owner clarified:** collection entries reference the canonical `Title`, not a concrete `Release`. The collection is not Albums-only: it supports eligible Artist-associated TitleTypes, explicitly including Album, Single and EP. It is a personal catalog/list, not physical-copy inventory. The eligibility of additional/future TitleTypes is a catalog policy.
- Numeric rating is 1–5. Written reviews are not part of the current product baseline, even though the legacy `Rating` entity has a `Review` field.

### Proposed refinements (require domain review before implementation)

- Replace the current year/month/day triplets with a carefully defined date/precision value or nullable date fields plus explicit precision, rather than allowing invalid combinations such as month 15.
- Define other Person metadata and the band-membership association. `BirthName` and optional `Person.ArtistId` are the baseline; the individual artist name comes from the linked `Artist.Name`. Keep this separate from band membership and work-specific credits. Detailed biographies and historical lineup timelines may be phased later.
- Model multi-artist credits explicitly if compilation, collaborations or split releases need them. Do not overload the single `ArtistId` field.
- Decide whether Song represents a composition, a recording, or a trackable song identity. If different recordings/versions matter, introduce a separate Recording concept rather than conflating them.
- Define release edition identity: format alone may not distinguish pressing, country, label, catalog number, remaster, reissue or version.
- Define uniqueness constraints based on real domain identity, not just display names.
- Define soft-delete and audit semantics consistently.

## 5. RockLib-V1 person concept

RockLib-V1 contains a small `Person` model with display name, real name, birth date/place and death place. Its display/real-name fields are useful prior art, but the target semantics are now explicitly BirthName plus an optional link to the person's individual Artist identity. This is a partial starting point for the Person concept required by the product baseline, but it lacks relationships/credits. Person must not be merged into Artist: a Person is a human being, while Artist is the public musical identity. A solo performer therefore has both a Person record and a linked solo Artist record; a band is an Artist linked to its participating People. One Person can participate in a band and also perform under a separate solo Artist identity.

## 6. Application identity and user data

The current Rockpedia `User` entity must be redesigned around the Auth-Gateway boundary.

Auth-Gateway owns authentication and the stable identity subject. Rockpedia owns its local application profile, roles/permissions, ratings and collections. Never link or merge identities solely because email strings match. The mapping should use the validated issuer and subject (or a stable subject scoped by the agreed Auth-Gateway issuer).

## 7. Existing schema is a baseline, not a final contract

The existing EF schema, migration and seed data are useful references. They are not automatically the final schema. Before generating new migrations, review:

- key and index strategy;
- required/optional values;
- cascade/restrict behavior;
- legacy ordering behavior: source `TitleSong` and `Track` constraints must be assessed separately; the target model replaces `TitleSong` with `TitleFormatSong` (unordered) and keeps edition order on `Track`;
- rating uniqueness at the intended product identity level (the source currently has a unique (ReleaseId, UserId) index) and score range;
- collection duplicate policy;
- audit fields and actor identity;
- concurrency behavior;
- soft-delete semantics;
- date precision;
- edition and credit modeling.

No production data migration or schema application is authorized by this document.


## 8. Person–Artist relationship lifecycle

The initial **“Solo Artist?”** checkbox workflow is the accepted creation interaction, not a complete lifecycle-management design.

The following operations must be considered in a future administrator UI and application-use-case design:

| Operation | Meaning | Current status |
|---|---|---|
| Create linked solo Artist | Create Person and individual Artist together; assign Person.ArtistId | Baseline |
| Associate an existing Artist | Link a Person to an already cataloged individual Artist without creating a duplicate | Future design |
| Unlink | Clear Person.ArtistId while preserving both records | Proposed safeguard |
| Replace association | Point Person to a different Artist, preserving the old Artist and its catalog references | Future design |
| Rename Artist | Change the public/catalog name of the same Artist identity | Separate operation; semantics to validate |
| Delete Artist | Remove an Artist record only after dependency and historical-reference checks | Open lifecycle policy |

Unlinking, replacing, renaming and deleting are different operations and must not be implemented as interchangeable checkbox side effects. Clearing the checkbox must not cascade-delete the Artist. An Artist may be referenced by Titles, memberships or credits. Replacing a Person's linked Artist must not silently reassign those references.

The exact UI, authorization, validation, audit and dependency rules remain open. This lifecycle is a required future design topic, not a claim that all operations are already implemented or fully specified.

## 9. Minimum conceptual model and relationship boundaries

The following is the current target vocabulary. It describes domain concepts, not final table names or EF Core mappings. `TitleSong` belongs only to the inspected legacy schema and is not a target V1 relationship.

| Concept | Responsibility | Relationship rule |
|---|---|---|
| Artist | Catalog-facing musical identity: band, solo identity or musical project | Owns catalog-facing name; may be linked to People, Titles and credits |
| Person | Human identity involved in music | Has BirthName; optional direct ArtistId for one individual/solo identity |
| LineUp | One historical occurrence of an Artist formation | Belongs to one Artist; optional overall period; groups official member Persons through LineUpMember; also serves as an editable template |
| LineUpMember | A Person's membership in a specific historical LineUp occurrence | Joins LineUp and Person; has its own optional membership period; suggested Roles are contextual and do not create work credits |
| TitleLineUp | Explicit association between a catalog Title and a historical LineUp | Recommended many-to-many; enables Line-up Discography; one Title may involve multiple formations |
| TitleLineUpSong | Associates a TitleLineUp with a TitleFormatSong | Recommended explicit song scope for Line-up Songbook; target must belong to the same Title as TitleLineUp |
| ArtistMembership (alternative, not preferred) | Direct Person–Artist membership independent of a formation | Keep only if a real V1 requirement exists that cannot be represented by LineUpMember; never encode band membership in Person.ArtistId |
| Credit (conceptual) | Specific contribution by a Person or Artist | Separate from membership and solo identity; exact relational design remains open |
| Title | Canonical catalog item such as album, single or EP | Has one primary Artist in the current V1 proposal; explicit multi-Artist collaboration/featured-Artist relationships remain open |
| Song | Canonical Song identity for the studio catalog | Reused across Titles; V1 SongCredit attaches to Song and does not distinguish alternate recorded performances |
| Format | Reusable physical/media format definition (LP, CD, K7, SP, etc.) | Separate from TitleType; EP is a TitleType, not a Format |
| TitleFormat | Availability/configuration of a Title in one Format | Joins canonical Title to Format; one Title may have multiple Formats |
| TitleFormatSong | Canonical Song membership in one TitleFormat | Unique at Title + Song scope; does not carry track order |
| Release | Concrete publication/edition of a TitleFormat | Belongs to one TitleFormat; inherits Format and carries edition-specific metadata |
| Track | One occurrence of a TitleFormatSong on a concrete Release | Stores deterministic sequence and edition-specific disc/side/track position |

| Rating | Current user's numeric vote | One score from 1 to 5; owner-approved target is canonical Title, one current vote per `(ApplicationUserId, TitleId)` |
| CollectionEntry (current source name: UserCollection) | Membership of an eligible Artist-associated Title in a user's personal catalog | Independent of Rating; canonical Title target; Album, Single and EP explicitly eligible |
| ApplicationUser | Rockpedia-local profile and authorization context | Linked to validated Auth-Gateway issuer/subject; owns ratings and collection entries |
| Genre | Controlled catalog vocabulary for musical genres, subgenres and style labels | Owner-confirmed optional many-to-many TitleGenre and SongGenre tagging; the two classifications are independent |
| Source/Evidence (proposed) | Provenance for researched catalog facts | Recommended for biographical, membership and discographical assertions; scope open |

The recommended Line-up Discography path is TitleLineUp → Title. The recommended Line-up Songbook path is TitleLineUp → TitleLineUpSong → TitleFormatSong → Song. TitleLineUp is many-to-many because one Title may span more than one historical formation. TitleLineUpSong explicitly scopes which Songs on that Title are attributed to each formation; it must reference a TitleFormatSong belonging to the same Title as its parent TitleLineUp. This avoids treating every Song on a multi-Line-up Title as belonging to every associated formation. Neither relationship creates Person credits. This is a proposed relational shape, not an approved schema.

The model must not introduce a generic polymorphic EntityType + EntityId foreign-key substitute for Artist/Person credits unless referential integrity is explicitly solved. Prefer explicit foreign keys or a normalized credited-party design with enforceable references.

## 10. Domain invariants to carry into application design

- A Person is a human identity; an Artist is a musical identity. Neither is a subtype of the other.
- Person.BirthName is the person's name at birth. The public name of a linked solo identity is stored once in Artist.Name.
- Person.ArtistId is optional and identifies only that Person's directly linked individual/solo Artist identity. It is not band membership or a work credit.
- The same Person may have a linked solo Artist identity and participate in multiple bands.
- Membership and specific credits are separate concepts. A LineUpMember relationship never creates TitleCredit or SongCredit automatically.
- The proposed temporal model separates a LineUp's overall period from each LineUpMember's individual period. Unknown endpoints remain unknown; partial dates preserve supported precision without invented components.
- The proposed occurrence model records a new LineUp when the official roster changes; a later return is another historical occurrence rather than rewriting a previous formation. This remains pending owner confirmation.
- Line-up Discography uses the explicit TitleLineUp association. The recommended Line-up Songbook traverses TitleLineUpSong to explicitly attributed TitleFormatSong rows and canonical Songs, not through member Persons. A Title may have multiple associated Line-ups.
- A Title is not a Release. A Release must belong to exactly one TitleFormat and inherits its Format.
- `TitleFormatSong` is an unordered format-level catalog association; `Track` is the ordered occurrence on a concrete Release. Changing catalog membership must not silently rewrite concrete edition tracklists.
- Rating and collection membership are independent user actions.
- Title ratings target canonical Title and are restricted to eligible Title types (Album, Single and EP); one current vote per `(ApplicationUserId, TitleId)` is owner-approved.
- Song ratings target canonical Song in the V1 studio catalog; one current vote per `(ApplicationUserId, SongId)` is owner-approved. A Song appearing in multiple Titles, Formats or Releases still has one rating identity. Title and Song ratings are independent.
- Collection selection targets canonical Title and is not restricted to Albums; eligible Artist-associated TitleTypes include Album, Single and EP at minimum.
- Authenticated users have CRUD permissions over their own collection entries only. Collection operations must not grant write access to shared catalog entities; ownership is derived server-side from the validated principal.
- Each personal CollectionEntry includes an optional user-authored free-text Observations/Comments field. The user maintains it through Update; it is scoped to that user's entry and cannot modify the shared Title or another user's data. Maximum length and other validation constraints remain open.
- Only administrators may create, edit or delete encyclopedia data. A registered user may manage only their own ratings and collection.
- User identity and ownership are derived server-side from the validated Auth-Gateway subject and local profile, never trusted from a client-supplied UserId.
- Deleting catalog records must not accidentally delete or orphan user ratings/collection entries or historical credits/memberships.

## 11. Minimum first-release scope versus deferred depth

Recommended minimum scope for the first catalog implementation:

- Artist and Person identities with the accepted direct solo-identity relationship.
- A historical LineUp formation with LineUpMember associations as the recommended V1 source of official membership; a separate direct ArtistMembership remains an alternative only if a distinct requirement is identified.
- Title, TitleFormat, TitleFormatSong, Release and Track, preserving canonical Song membership separately from concrete edition track placement. `TitleFormatSong` has no default sequence; `Track` owns edition order.
- Numeric Rating only; no written review.
- A personal catalog of eligible Artist-associated Titles (Album, Single, EP at minimum), without physical-copy inventory, condition or multiple-copy management.
- Administrator-only catalog maintenance and public read access.
- Provenance fields or source references for researched facts where feasible.

Do not silently add a full Recording entity, detailed pressing/medium inventory, complex temporal lineups, rich biography system, review moderation, offline synchronization or community editing to the first schema. These remain refinements requiring evidence and scope decisions.

## 12. Application-user lifecycle reference

The lifecycle of the Rockpedia-local ApplicationUser, including first-login provisioning, local status, role assignment, suspension/reactivation, account closure, identity reassociation, user-data ownership and session interaction, is specified in [Rockpedia Local-User Lifecycle](local-user-lifecycle.md).

That document is a proposed policy and does not approve schema or implementation. The local identity remains keyed by the validated Auth-Gateway issuer and subject; email is not an identity key.

## 13. Owner-confirmed first-version studio catalog scope (2026-12-06)

**Accepted by the product owner.** This section supersedes earlier open/proposed alternatives in this document where they conflict with the approved first-version scope.

- Rockpedia V1 is an encyclopedia of Artists and their studio-recorded works.
- Studio Albums, Singles, EPs and other explicitly supported studio TitleTypes are in scope. Live recordings and live releases are deferred to a possible future version.
- No independent `Recording` entity is introduced in V1.
- `Song` is the canonical song identity for the studio catalog.
- `Track` links a `Song` to a concrete `Release` and carries edition-specific ordering/metadata.
- `SongCredit` links a `Person` and `Role` directly to a canonical `Song` for V1. It describes the person's contribution to that studio song, with the known limitation that V1 does not distinguish alternate performances/recordings of the same Song.
- `TitleCredit` remains a separate relationship for general participation in a Title. Neither credit level is inferred automatically from the other.
- A future Recording/versioning extension may be introduced if the catalog later includes live material, alternate takes, remixes, re-recordings or other distinct recorded performances.

This approval does not finalize the complete Role taxonomy, multi-Artist collaboration rules, rating policy, genre taxonomy, date precision or deletion/archive policy. It authorizes domain documentation only; it does not create entities, migrations, endpoints or UI.


## 14. Person, Line-up, Role and credit relationships

The owner-approved V1 semantics and the proposed relational shape are detailed in [Person, Artist Membership, Line-ups, Roles and Credits](artist-membership-and-credits.md).

Key boundaries:
- Person is a human identity; Artist is a musical identity. Optional Person.ArtistId points only to the Person's individual/solo Artist.
- Official membership is distinct from guest/session/touring participation and from work credits.
- Line-up is an Artist formation and an editable template. Its suggested People/Roles never create credits automatically.
- Role is a reusable definition referenced by a contextual membership/credit association; it is not a global Person attribute.
- TitleCredit and SongCredit are independent Person/Role relationships. No automatic propagation exists between them.
- V1 SongCredit attaches to canonical Song; it does not distinguish alternate recorded performances.
- Discography is a query over relationships, not a required persisted entity.

The recommended V1 shape uses LineUpMember as the official membership association, deriving Person–Artist membership through LineUp → Artist; a separate direct ArtistMembership is not recommended unless a distinct requirement cannot be represented by a formation. This remains a proposal pending owner confirmation. TitleLineUp is required for Line-up Discography; many-to-many is recommended. TitleLineUpSong is recommended to scope Songs attributed to each formation for Line-up Songbook. Exact fields, provenance and lifecycle remain open. No schema or migrations are approved by this section.


## 15. Discography and Songbook queries

The product includes two complementary read-only catalog views: **Discography** lists canonical Titles; **Songbook** lists canonical Songs. Both are query projections, not persisted entities. Their subject-specific membership rules are documented in [Discography and Songbook](discography-and-songbook.md).

- Artist Discography: distinct Titles owned by the Artist.
- Person Discography: distinct Titles reached through either TitleCredit or SongCredit → Song → TitleFormatSong → Title.
- Line-up Discography: distinct Titles through the explicit TitleLineUp relationship.
- Artist Songbook: distinct Songs associated with any TitleFormat of the Artist's Titles.
- Person Songbook: distinct Songs with an explicit SongCredit for that Person (recommended; pending owner confirmation).
- Line-up Songbook: distinct Songs explicitly attributed to the Line-up through TitleLineUpSong → TitleFormatSong.

TitleCredit does not automatically add every Song on that Title to a Person's Songbook. The Person's Title may appear in Person Discography through TitleCredit, while only explicitly SongCredited Songs appear in Person Songbook. The optional Person.ArtistId link also does not implicitly union an individual's Artist Songbook into their Person Songbook.

These are read-model capabilities and must be implemented as separate Vertical Slices for Artist, Person and Line-up, with focused server-side projections. No Songbook entity/table is required.

## 16. Format-specific Song membership

The owner clarified that a Song can belong to only one Format of a given Title. The previous Title-wide `TitleSong` relationship cannot express this rule and is superseded in the target domain model by `TitleFormatSong`.

The proposed shape and its remaining schema questions are documented in [Title, Format, Song and Release tracklist model](title-format-song-model.md).

Key consequences:
- `TitleFormat` is the association between a canonical Title and a reusable Format.
- `TitleFormatSong` associates a canonical Song with one specific TitleFormat.
- `Release` belongs to exactly one TitleFormat, inherits its Format and represents one concrete edition; a TitleFormat can have many Releases.
- `Track` records the actual occurrence of a valid TitleFormatSong on a concrete Release, with unique total Sequence and edition-specific Disc/Side/Track position.
- Persistence must enforce that a Track's Release and TitleFormatSong belong to the same TitleFormat.
- Artist Discography continues to return canonical Titles; it does not multiply rows by format or Release.
- Person Discography traverses Song → TitleFormatSong → Title and returns distinct Titles.

The owner-defined one-Format-per-Title membership rule is accepted and must be enforced by a unique constraint at Title + Song scope. The exact composite key/FK mapping and filtered/partial position-index implementation remain to be finalized; the conceptual invariants are documented. TitleFormatSong is a format-level catalog association and does not imply presence on every Release; edition-exclusive bonus Songs have Track rows only on Releases that contain them. No default sequence is recommended for TitleFormatSong in V1. No schema, entity, migration, endpoint or UI is implemented by this documentation update.


## 17. Musical genre classification

Musical genre tagging is documented in [Musical genre classification](genre-classification.md).

- **Owner-confirmed:** a canonical Title may have zero or more Genre tags through an explicit many-to-many TitleGenre relationship.
- Genre is a controlled, administrator-maintained catalog vocabulary, not an enum or arbitrary free text. It may include genres, subgenres and commonly used style labels such as Hard Rock, Classic Rock, Heavy Metal, Krautrock and Progressive Rock.
- Genre assignments are non-exclusive and optional. They belong to canonical Title, not to Release or TitleFormat, so all editions/formats of that Title share the classification.
- **Owner-confirmed:** a canonical Song may also have zero or more independent Genre tags through SongGenre. Song tags do not inherit Title tags, and Title tags are not aggregated from Songs.
- Artist-level tagging, strict hierarchy, aliases, automatic classification and query OR/AND behavior are not decided here.

No schema, EF entity, migration, endpoint or UI is created by this domain clarification.


## 18. Catalog Genre queries and Top 10 rankings

The owner requested composable catalog queries that can filter by one or more Genres and/or apply a ranking, and three distinct Top 10 Dashboard lists: Artists, Titles and Songs. Detailed semantics are documented in [Catalog search, Genre filters and rankings](catalog-search-and-rankings.md).

- Title Genre filters use TitleGenre directly.
- Artist Genre filters are contextual: an Artist matches when its catalog contains a Title with the selected Genre.
- Song queries distinguish direct SongGenre classification from contextual filtering through matching Titles containing the canonical Song; these are separate filter meanings.
- Dashboard Top 10 lists are separate server-side read models for Artist, Title and Song, with drill-down preserving filter and ranking context.
- Title and Song ranking identities are their approved canonical rating targets; formulas, minimum votes and tie-breaks remain open.
- Artist Top 10 is required, but its metric remains open. No ArtistRating/direct Artist vote is approved. A derived score from Title ratings is only a candidate pending definition.
- Multi-Genre query semantics are owner-confirmed: support OR and AND, with OR as the default.

No ranking entity/table, query endpoint, cache, EF mapping, migration or UI is created by this documentation update.


## Source and Evidence provenance — proposed domain boundary

`Source` identifies a reusable publication, archive item or online reference. `Evidence` records a specific claim/observation extracted from a Source and attaches to the exact catalog assertion through typed FK-backed associations. Candidate assertion targets are LineUp, LineUpMember, TitleCredit and SongCredit. Avoid generic polymorphic `EntityType + EntityId` references.

Evidence must distinguish formation existence from formation dates, member participation from each member date endpoint, and credit participation from the credited Role/detail. Contradictory sources remain recorded and are surfaced for editorial review; canonical domain values are not replaced by unreviewed evidence. The detailed field and relationship proposal is in [Source and Evidence model](source-evidence-model.md).

This is a recommended provenance design, not an owner-approved schema. Mandatory evidence policy, exact metadata/aspect vocabularies, confidence/review lifecycle and persistence shape remain open. No entities, EF mappings, migrations, endpoints, CRUD screens or research automation are implemented.

## Authoritative domain correction — approved recording-aware catalog (2026-12-08)

This section supersedes conflicting earlier sections in this file that describe a TitleFormat-owned Release, TitleFormatSong track membership, a single primary Artist per Title, or no Recording in V1. Those passages are historical proposals and must not be used as the current target model.

- `Song` is the canonical composition.
- `Recording` identifies one captured performance of a Song. A materially different performance is a separate Recording.
- `RecordingVersion` identifies a variant of the same Recording (for example mix, edit or remaster), not a new performance.
- `TitleSong` links Title and Song and stores the required default/initial Song position for that Title. It is independent of Release.
- `Release` may contain multiple Titles, including Titles by different Artists, and has no required Artist of its own.
- `ReleaseFormat` is the reusable format catalog; `ReleaseMedium` is a concrete, ordered medium within a Release, with an optional identifier.
- `ReleaseMedium` owns the only Release tracklist. Each `Track` belongs to a ReleaseMedium, references its source Title and a RecordingVersion, and has explicit Artist association(s).
- Each `Track` has a required position unique within its owning ReleaseMedium; different media may reuse the same position.
- Track.Title must also be associated with the Release that owns its ReleaseMedium. This consistency is required for multi-Title and multi-medium releases.
- `Recording.Artist` and `Track.Artist` are independent explicit associations; neither is inferred from the other.
- Song composition credits stay on Song and are not copied to Recording or Track.

Every Recording must have exactly one default RecordingVersion; each Track references a RecordingVersion explicitly and uses that default when no specific variant is identified. The persistence representation and enforcement constraints for this invariant, along with other exact keys, optional versus required complementary relationships and constraints, remain open schema-design work. No schema or implementation is authorized by this correction.

## Owner-approved Person DefaultRoles clarification (2026-12-08)

The statement that Role is not a global Person attribute applies to factual membership and credit Roles. It does not prohibit the separately approved Person DefaultRoles template association.

A Person may have multiple DefaultRoles used only to prefill relevant forms. They are suggestions, not evidence or factual PersonRole/credit/membership records; users confirm, edit or remove them, and they never create contextual relationships automatically or inherit dynamically. The exact persistence shape remains open.


## Owner-approved default RecordingVersion invariant (2026-12-08)

Every `Recording` must have exactly one `RecordingVersion` designated as its default. A Recording may have additional non-default versions. Every `Track` references a specific RecordingVersion; when no particular variant is identified, it references the default version belonging to that Recording. Zero defaults and multiple defaults are invalid domain states. The database representation and enforcement strategy remain schema-design work; this decision does not authorize implementation.


## Owner-approved ReleaseMedium → ReleaseFormat cardinality (2026-12-08)

Each concrete `ReleaseMedium` must reference exactly one required `ReleaseFormat`. A `Release` may contain multiple media, and different media within the same Release may use different formats. `ReleaseFormat` remains a reusable/administered catalog. Missing or multiple formats for a ReleaseMedium are invalid. The exact relational constraints and persistence behavior remain schema-design work; no implementation is authorized by this semantic decision.


## Owner-approved Track position invariant (2026-12-08)

Every `Track` has a required position within its owning `ReleaseMedium`. Position uniqueness is scoped to that ReleaseMedium only: positions cannot repeat within one medium, but may repeat across different media of the same Release. Each ReleaseMedium therefore owns its independent ordered track sequence. The position's exact representation and whether gaps are allowed remain open schema/design details; no implementation is authorized.

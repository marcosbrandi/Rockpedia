# Person, Artist Membership, Line-ups, Roles and Credits

> **P0 reconciliation note (2026-12-11):** the statements in §4 ("studio-only V1 catalog") and §5 ("no independent Recording entity in V1") are **superseded** by the owner decision of 2026-12-08 (Recording/RecordingVersion approved; Track references a RecordingVersion through its ReleaseMedium). They are retained as history and marked below. Song composition credits remain on Song.

**Status:** Owner-approved domain semantics for TitleCredit, SongCredit and Line-up purpose; proposed relational design; no persistence schema approved.  
**Date:** 2026-12-06

This document defines the boundaries between a human Person, a public Artist identity, official membership in an Artist formation, a reusable Role definition, and a Person's contribution to a Title or Song. It is a domain design proposal, not an EF Core schema or migration specification.

## 1. Person and Artist are different identities

- `Person` represents one human being.
- `Artist` represents a musical identity: band, solo act, duo, trio, project or other credited act.
- `Person.BirthName` is the human identity's birth name. Do not duplicate an individual Artist's public/stage name in Person.
- Optional `Person.ArtistId` links the Person to their individual/solo Artist identity. `Artist.Name` is the public/catalog name.
- This optional link is not band membership and is not a work credit.
- A Person can have an individual Artist identity, belong to multiple band/project formations and receive credits on works without being a member of the credited Artist.

The current create workflow remains: the “Solo Artist?” choice creates/links the Artist and Person atomically. A unique constraint on the nullable Person.ArtistId is recommended so one individual Artist identity is not accidentally linked to multiple people. The full unlink/replace/rename/delete lifecycle remains separately governed by reference checks.

### Person information

The minimum accepted identity field is BirthName. BirthDate, DeathDate, BirthPlace and DeathPlace are useful biographical attributes already seen in RockLib-V1/RockCatalog, but date precision, place normalization, optionality and further biography fields must be settled in the wider Person/domain closure. Do not copy RockCatalog's string dates or unknown-date sentinels into the new model. Do not add CauseOfDeath or calendar-specific fields merely because RockCatalog has them.

### Owner-approved aliases and alternate names (2026-12-06)

Both canonical identity types support aliases:

- **Artist aliases** represent alternate names of the musical identity, including former names, abbreviations and spelling variants.
- **Person aliases** represent alternate names of the same human being, including stage names, pseudonyms and spelling/name variants.
- Catalog search must resolve a match on either the canonical name or any alias to the existing canonical Artist or Person. An alias is not a separate Artist or Person and must not create a duplicate identity.
- Artist and Person aliases remain scoped to their respective identity types. A solo Artist's public name remains Artist.Name; do not automatically duplicate every Artist name into the linked Person's aliases. A stage name may also be a Person alias when it is genuinely used as an alternate name for that human.
- Aliases do not replace Person.BirthName or the canonical Artist.Name / Person identity fields. They provide additional lookup names.
- A name printed beside a specific credit in a source remains source-specific evidence/provenance; it is not automatically promoted to a Person alias.

The owner approved these domain capabilities only. Whether aliases are stored as a shared entity/table or typed owned collections, alias categories, temporal metadata, normalization, uniqueness/collision handling, and administration UX remain schema/application design details. Alias normalization and collision handling remain open search-design details; an alias match alone must never be treated as authorization to merge canonical identities.

## 2. Official membership and Line-up

A Person–Artist relationship has to answer whether the Person was an official member of the Artist, not merely whether the Person worked with or appeared alongside the Artist.

The owner-approved Line-up concept has two purposes:
1. historical lookup of an Artist's formations;
2. an editable initial template when an administrator creates a Title and its Songs.

### Proposed relational shape

- `LineUp` belongs to exactly one `Artist`.
- `LineUpMember` associates a `Person` with a `LineUp`.
- `LineUpMemberRole` associates one or more `Role` definitions with a LineUpMember.
- A Line-up represents one **historical occurrence of a formation** of an Artist, with an optional designation/name and optional overall period.
- A Person can appear in multiple Line-ups for the same Artist, allowing returns and formation changes to be represented without overwriting history.

**Recommendation:** use LineUpMember as the canonical official-membership fact for V1, deriving the Person's Artist membership through LineUp → Artist. Avoid creating a second direct ArtistMembership table that duplicates the same fact. Revisit a separate ArtistMembership only if the product needs official membership periods that cannot be represented by a Line-up.

### Owner-approved temporal semantics (2026-12-06)

The owner approved a temporal model that separates the historical formation from each Person's membership in it:

- `LineUp.StartDate` / `LineUp.EndDate` describe the known period of that particular historical formation.
- `LineUpMember.StartDate` / `LineUpMember.EndDate` describe the known period in which that Person belonged to that formation. A Person may join after the formation began or leave before it ended.
- Both endpoints are optional independently. A missing date means **unknown**, not “still active”, “from the beginning” or “until the end”. Do not infer a Person's membership dates from the Line-up dates.
- If the official roster changes, close the historical formation and create a new LineUp occurrence for the new formation. A later return to the Artist is represented by another LineUp occurrence; even if the same roster is reconstituted later, it is a distinct historical occurrence. A stable display designation may be reused, but it is not the identity.
- Under this owner-approved occurrence-based model, a Person appears at most once in a given LineUp. Rejoining after an intervening formation is represented in the later LineUp, not by reopening or rewriting the old membership.
- LineUpMember remains the official membership fact. Do not add a second direct ArtistMembership merely to store the same dates.

This is intentionally a **formation-history** model, not a complete employment/contract history. Touring-only, guest and session participation remain outside official membership unless separately supported by the catalog's membership policy.

#### Partial and uncertain dates

Historical music sources often provide only a year or month/year. The recommended domain representation is a structured partial calendar date with Year required and Month/Day optional; precision is inferred from the populated components. Do not use sentinel strings or invent missing components. Validate real calendar combinations when month/day are present.

Preserve the precision actually supported by evidence. For example, a year-only start remains year-only; do not silently turn it into January 1. If partial endpoints do not establish an unambiguous chronological order or overlap, retain the recorded precision and flag the chronology for review rather than asserting an exact interval. Exact storage types, comparison helpers and database constraints belong to later schema design.

A source may support the Line-up's overall period but not an individual's exact joining/leaving dates. Provenance should therefore be attachable to the specific temporal assertion it supports, not merely to the Artist or Person in general. Where evidence conflicts, retain the conflict for editorial resolution; do not silently choose a date.

This recommendation preserves the distinction between an official member and other kinds of participation:
- official band/project member → LineUpMember;
- guest/session contributor → TitleCredit and/or SongCredit when there is a documented work contribution;
- touring-only musician → not an official Line-up member under the current catalog policy; may have a work credit only when the relevant studio work supports it;
- producer, composer or lyricist → credit, not Artist membership.

The Line-up's members and Roles are **suggestions**, not definitive credits. When creating a Title or Song, the UI may prepopulate editable suggestions from a selected Line-up. The administrator must explicitly confirm, remove, change or add contributors. Selecting a Line-up never creates TitleCredit or SongCredit rows automatically.

### Relationship between a Line-up and a Title

The owner confirmed that a Title may belong to **zero or one Line-up only**. The catalog does not need to attribute individual tracks to multiple formations.

**Owner-approved conceptual rule (2026-12-06):**
- A Title may have an optional reference to one `LineUp`.
- A Line-up may be associated with zero or many Titles.
- When a Title has a Line-up, all canonical Songs belonging to that Title are included in that Line-up's Songbook projection. There is no per-Song Line-up attribution.
- A Title without a Line-up remains valid and contributes to the Artist Songbook, but not to a Line-up Songbook.
- If a Title is associated with a Line-up, that Line-up must belong to the same Artist as the Title. Enforce this invariant in the application and reinforce it with relational constraints during schema design.
- This association is a catalog-level classification/history link. It is not a Person credit and does not create `TitleCredit` or `SongCredit`.
- Selecting a Line-up as an initial template during Title creation is a separate UI interaction; the administrator must explicitly confirm the optional Title–Line-up association.

This replaces the earlier many-to-many `TitleLineUp` plus per-track `TitleLineUpSong` proposal. Neither association is part of the target model.

The intended catalog is not an exhaustive inventory of every title ever made available by an Artist. It is a curated studio-work catalog intended to represent the Artist's studio Songbook meaningfully. The exact inclusion policy for compilations and Greatest Hits collections remains open; they should not be added merely to reproduce every commercial release, but may be considered when they contribute relevant studio-song coverage that is otherwise missing.


## 3. Role is a reusable definition, not a global Person attribute

A Role describes *what a Person did in a particular context*. It is not a permanent property of the Person.

**Recommendation:** use a controlled `Role` catalog referenced by context-specific associations:
- LineUpMemberRole;
- TitleCredit;
- SongCredit.

A Role definition may have a stable key, display name, optional category/description and active status. Exact fields and the taxonomy remain proposed. Candidate categories include performance, composition, production and technical work; the first-release list must be based on actual catalog needs rather than an exhaustive enum.

Examples for discussion (not an approved exhaustive list):
- performance: vocals, backing vocals, guitar, bass, drums, keyboards, percussion;
- composition: composer, lyricist;
- production: producer, co-producer, arranger;
- technical: recording engineer, mixing engineer, mastering engineer.

The same Person may have several Roles in the same context and different Roles on different Songs. A Line-up Role is only a suggested role in that historical formation; a TitleCredit/SongCredit Role is the documented contribution to that work.

Do **not** copy RockCatalog's `PersonRole` design as the RockPedia model. That entity attaches roles globally to a Person and can make “drummer” look like a permanent Person attribute. RockPedia needs contextual roles on membership/credit associations. A Role catalog can be shared without assigning Roles directly to Person.

### Recommended initial Role catalog boundary (proposal)

Keep one reusable `Role` definition catalog, but treat applicability as contextual rather than assuming every Role is valid everywhere. For the first release, the recommended contexts are:

| Context | Purpose | Candidate initial Roles |
|---|---|---|
| LineUpMemberRole | Suggested function of a Person in a historical Artist formation | Vocals, Guitar, Bass, Drums, Keyboards, Percussion |
| TitleCredit | General contribution across a studio Title | Producer, Co-producer, Arranger, Recording Engineer, Mixing Engineer, Mastering Engineer, Vocals, Guitar, Bass, Drums, Keyboards |
| SongCredit | Contribution to one canonical Song | Vocals, Backing Vocals, Guitar, Bass, Drums, Keyboards, Percussion, Composer, Lyricist, Arranger |

This is a **starter vocabulary for validation and seed-data planning, not an owner-approved exhaustive list**. Add a Role only when required by actual catalog facts. A Role may be valid in more than one context, but the application must reject invalid combinations. Prefer a small explicit applicability definition (for example, a `RoleContext` join or equivalent validated metadata) over hard-coded broad enums or a generic rules engine. Exact persistence shape remains for schema design.

Do not conflate a musical instrument/function with the Person's identity. A guitarist can have a different contextual Role on another Song or Title. Composer and Lyricist are contribution Roles, not membership roles by default. A Person may hold multiple Roles on the same target when each represents a distinct documented contribution.

Role applicability may differ by context (for example, a producer role is not a Line-up membership role). The initial application/domain validation should prevent invalid combinations. Add a separate Role-to-context mapping only if the real taxonomy requires it; do not introduce a generic rules engine prematurely.

## 4. Two independent V1 credit relationships

> **Superseded in part (2026-12-08):** this section's "studio-only V1 catalog" framing is historical. Recording/RecordingVersion are now approved; Track references a RecordingVersion through its ReleaseMedium and carries explicit Artist association(s). TitleCredit and SongCredit remain as described; Song composition credits remain on Song and are not copied to Recording or Track.

The owner explicitly approved two credit levels for the studio-only V1 catalog:

### TitleCredit

Describes a Person's general participation across a canonical Title.

Examples: album-level producer, arranger, engineer, or a musician credited generally across the album.

Conceptual fields:
- TitleId;
- PersonId;
- RoleId;
- optional credit detail (for example, “additional production”);
- optional display-as value when the printed credit differs from the canonical Person name.

### SongCredit

Describes a Person's specific participation in a canonical Song in the studio catalog.

Examples: vocals, guitar, bass, drums, keyboards, composer or lyricist for that Song.

Conceptual fields:
- SongId;
- PersonId;
- RoleId;
- optional credit detail (for example, “12-string guitar” or “backing vocals”);
- optional display-as value when the printed credit differs from the canonical Person name.

A Person may have a TitleCredit, SongCredits, both or neither. The same Person may have multiple Roles on different Songs and may have a different Role at Title level and Song level.

### Rules

- TitleCredit and SongCredit are independent facts.
- A TitleCredit is **not** automatically copied to every Song on the Title.
- SongCredits are **not** automatically promoted to TitleCredit.
- LineUpMember and LineUpMemberRole do not automatically create credits.
- A guest/session contributor may receive a work credit without being an official Line-up member.
- Each credit identifies a Person and a Role. The Title's primary Artist remains represented by the existing Title–Artist relationship.
- Artist-level collaboration/featured-Artist credits are not part of this Person-credit design. If required, define explicit Artist-credit relationships; do not overload PersonId or use an untyped polymorphic EntityType/EntityId reference.

**Recommended uniqueness:** one association per target + Person + Role. If the catalog needs multiple distinct instances of the same Role for the same Person and target, define a meaningful discriminator before schema design rather than allowing accidental duplicate rows.

## 5. V1 SongCredit semantics and boundaries

> **Superseded in part (owner decision 2026-12-08).** The "no independent Recording entity in V1" simplification and the "no live/alternate-take/remix/re-recording-specific performer attribution" exclusion below are historical. Recording/RecordingVersion are now approved, and Track references a RecordingVersion through its ReleaseMedium. SongCredit still attaches directly to canonical Song, and Song composition credits remain on Song (not copied to Recording or Track). Whether V1 remains studio-only or live/alternative recordings become catalogable is OPEN — see open question (a) in the [domain-closure-proposal.md](domain-closure-proposal.md) register.

For V1, SongCredit attaches directly to canonical Song. It describes the Person's contribution to that studio-catalog Song and does not distinguish alternate performances or recordings of the same Song.

This is an explicit, accepted simplification:
- no independent Recording entity in V1; — **Superseded (2026-12-08).**
- no ReleaseCredit or TrackCredit in the initial model;
- no live, alternate-take, remix or re-recording-specific performer attribution; — **Superseded (2026-12-08)** as a model exclusion; catalog scope remains OPEN question (a).
- Track remains the placement of a Song in a concrete Release, not a separate credit target. — **Superseded in part (2026-12-08):** Track belongs to a ReleaseMedium and references its source Title and a RecordingVersion.

A Song can appear in more than one Title (for example, an Album and a Single). Because SongCredit belongs to the canonical Song, the credit is shared by all Title appearances of that Song. If future catalog facts require different credits for different recorded versions, introduce a Recording/versioning concept before storing those distinctions. — **Superseded in part (2026-12-08):** the Recording/RecordingVersion concept is now approved; exact credit-target taxonomy for Recordings remains subject to domain/schema closure.

## 6. Discography projections

Discography is a query/read model, not necessarily a persisted domain entity.

- **Artist Discography:** Titles whose primary Artist is that Artist.
- **Person Discography:** distinct Titles with a TitleCredit for the Person, plus Titles containing a Song with a SongCredit for the Person through TitleFormatSong. — **Superseded (2026-12-08):** the path is now SongCredit → Song → TitleSong → Title (TitleFormatSong is replaced).
- **Line-up Discography:** Titles whose optional LineUp reference points to that Line-up.

Queries must return distinct Titles when the same Person has both a TitleCredit and SongCredits on Songs appearing in that Title, or when the same Song appears in multiple Title relationships.

## 7. Persistence and integrity recommendations

Prefer explicit typed association tables:
- LineUpMember;
- LineUpMemberRole;
- TitleCredit;
- SongCredit.

Each association should have ordinary foreign keys. Avoid one generic Credit table with nullable target columns unless there is a compelling, enforceable schema design; never use a polymorphic EntityType + EntityId pair that bypasses FK integrity.

Recommended constraints to evaluate during schema design:
- unique Person.ArtistId where not null;
- unique Person per LineUp;
- unique LineUpMember + Role;
- unique Title + Person + Role;
- unique Song + Person + Role;
- restrict/archive behavior for referenced Persons, Artists, Line-ups, Titles and Songs rather than cascading away historical catalog facts.

The exact provenance/source model, audit fields, date precision, deletion policy and concurrency behavior remain part of the wider schema design. No ingestion-specific persistence is implied.

## 8. Reference-project assessment and lineage

- **RockLib-V1:** provides a basic Person with Name, RealName, BirthDate, BirthPlace and DeathPlace. It has no membership or credit model in the inspected source. RockPedia refines it to BirthName plus an optional individual Artist link and contextual membership/credits.
- **RockCatalog:** provides a canonical Person and an atemporal Person–Artist membership pair. Its PersonRole is global to Person rather than scoped to a membership or work. RockPedia preserves the one-Person-across-many-Artists principle, but refines membership through historical Line-ups and roles through contextual association rows. RockCatalog's calendar-specific birth-date representation and eligibility policy are not copied as universal Person/credit rules.
- **Legacy Rockpedia:** has no Person, Line-up or credit domain in the inspected implementation. Its Artist/Title/Release/Track concepts remain separate and do not define these relationships.

These references are source lineage, not a mandate to preserve their limitations.

## 9. Decisions still open

| ID | Decision | Recommended direction | Status |
|---|---|---|---|
| PC-01 | Exact Person biographical fields and date precision | BirthName required; add only useful optional facts with explicit precision | Open |
| PC-02 | Is Person.ArtistId one-to-one? | Enforce unique nullable FK | Proposed |
| PC-03 | Does LineUpMember replace a direct ArtistMembership table? | Yes for V1; derive membership through Line-up | Proposed |
| PC-04 | Line-up and membership date semantics | Separate LineUp overall period from each LineUpMember period; support partial dates and unknown endpoints as in section 2 | **Owner-approved 2026-12-06** |
| PC-05 | Title–Line-up cardinality and Song scope | A Title optionally references one LineUp; all Songs of that Title contribute to the Line-up Songbook; no per-Song attribution | **Owner-approved 2026-12-06** |
| PC-06 | Initial Role catalog and categories | Start with the contextual starter vocabulary in section 3; extend only for documented catalog needs | Proposed; owner confirmation pending |
| PC-07 | Role applicability per context | A Role may be shared across contexts only where explicitly allowed; reject invalid combinations | Proposed; exact mapping deferred to schema/application design |
| PC-08 | Are credit detail and credited-as fields required in V1? | Optional fields if source/catalog data needs them | Open |
| PC-09 | Are artist-level credits/collaborations required? | Keep one primary Artist in V1; define explicit Artist credits if needed | Open |
| PC-10 | Minimum provenance/source data for membership and credits | Source evidence should support the specific membership and date assertions it establishes; conflicts require editorial review | Proposed; scope and storage open |

## 10. Implementation boundary

This design does not authorize EF Core entities, mappings, migrations, endpoints, UI or intelligent-ingestion components. Complete the product/domain decisions first, then define the database and UI, and only later implement conventional CRUD. RockCatalog-inspired intelligent ingestion remains a separate future phase after the CRUD application is operational.


## 7. Source and Evidence provenance — proposed

The recommended provenance model separates a reusable `Source` record from an `Evidence` record describing a specific claim or observation extracted from that source. One Source may support many Evidence records. Evidence should attach to the exact assertion through typed, FK-backed associations rather than a generic `EntityType + EntityId` reference.

Candidate typed targets:
- `LineUpEvidence` → formation existence/name and, separately, formation StartDate or EndDate.
- `LineUpMemberEvidence` → official membership, member StartDate/EndDate and contextual membership Role.
- `TitleCreditEvidence` → Person participation, credited Role and relevant credit detail.
- `SongCreditEvidence` → Person participation, credited Role and relevant credit detail.

The typed association should identify the assertion aspect it supports. A source establishing membership does not automatically establish exact joining/leaving dates; evidence for each populated temporal endpoint must be attachable separately. Likewise, TitleCredit does not imply participation in every Song, and a membership source does not establish every musical credit.

Preserve contradictory sources and record whether each supports, contradicts, qualifies or cannot establish the assertion. Keep the canonical domain value separate from evidence; surface conflicts for editorial review rather than silently selecting a source. Source authority is contextual, not a universal ranking. A short excerpt or faithful paraphrase and precise locator are preferred over storing full source text.

Recommended provenance minimum is one source-backed assertion for LineUp existence, official LineUpMember membership and each TitleCredit/SongCredit; each populated historical date endpoint should have evidence specifically supporting that endpoint. Whether unverified assertions may be published, the exact mandatory policy, confidence scale and review lifecycle remain open.

The complete proposal, including Source metadata, Evidence fields, conflict handling, reference findings and deferred implementation boundary, is in [Source and Evidence model](source-evidence-model.md). This remains a domain proposal: no schema, entity, migration, endpoint, CRUD UI or intelligent-ingestion workflow is approved by it.

## Owner approval — contextual Role vocabulary (2026-12-06)

The owner approved the recommended separation between a reusable Role catalog and the contexts in which each Role is valid. A Role is not a permanent Person attribute, and the same Role definition may be reused across contexts only when explicitly allowed.

The approved starter vocabulary is:

| Context | Initial Roles |
|---|---|
| LineUpMemberRole | Vocals, Guitar, Bass, Drums, Keyboards, Percussion |
| TitleCredit | Producer, Co-producer, Arranger, Recording Engineer, Mixing Engineer, Mastering Engineer, Vocals, Guitar, Bass, Drums, Keyboards |
| SongCredit | Vocals, Backing Vocals, Guitar, Bass, Drums, Keyboards, Percussion, Composer, Lyricist, Arranger |

This is an initial vocabulary, not a closed or exhaustive taxonomy. New Roles may be added when supported by actual catalog facts. Context applicability is explicit: for example, Producer is valid for TitleCredit but not LineUpMemberRole. The same Role may be allowed in multiple contexts, but invalid combinations must be rejected.

Keep the single reusable Role definition catalog; do not create separate Role catalogs per context, attach Role directly to Person, or introduce a generic rules engine. The exact persistence representation of applicability (for example, a small RoleContext association or equivalent validated metadata) remains a schema/application design detail.

This approves domain vocabulary and applicability semantics only. It does not approve EF entities/mappings, database schema/constraints, seed implementation, migrations, endpoints or UI.

## Owner approval — Person Songbook eligibility (2026-12-06)

A Person's Songbook includes only canonical Songs for which that Person has an explicit `SongCredit`. A `TitleCredit` alone does not include every Song belonging to that Title in the Person's Songbook. This preserves the distinction between general participation in a Title and specifically documented participation in an individual Song.

The Person Discography remains broader: it includes Titles where the Person has either a `TitleCredit` or at least one `SongCredit`. Therefore, a Person may appear in the Discography of a Title without every Song on that Title appearing in the Person Songbook.

This is a domain/query semantic decision only. It does not authorize schema, EF mappings, migrations, endpoints, query implementation or UI.

## Owner-approved Recording and Track credit boundary (2026-12-08)

The earlier statements in this document that exclude Recording from V1 or state that Track only places a canonical Song on a Release are superseded.

- Song composition credits remain attached to Song.
- Recording and RecordingVersion distinguish a captured performance from its mix/edit/remaster variants.
- A materially different performance is a separate Recording.
- Track references RecordingVersion through its ReleaseMedium and separately carries explicit Artist association(s).
- Recording.Artist and Track.Artist have independent meanings and are not inferred from each other.
- Do not copy Song composition credits automatically to Recording or Track, including for medleys.
- Release may contain multiple Titles; Track identifies its source Title, which must also be associated with the containing Release.

Exact credit target taxonomy and persistence shape remain subject to domain/schema closure. This correction does not authorize schema or implementation.

## Owner-approved clarification — Person default Roles are templates (2026-12-08)

The earlier wording in §3 that says Roles are never associated with Person must be read narrowly: **factual/contextual Roles are never a permanent global Person attribute**, but the owner has approved a separate Person DefaultRoles association for form suggestions.

- A Person may have multiple default Roles.
- These defaults are templates/suggestions for relevant Person/Role forms only; they are not evidence, factual credits, MembershipRoles or proof that the Person performed that function.
- A form may prefill candidate values. The user confirms, changes or removes each suggestion; no relationship is created automatically and no dynamic inheritance occurs.
- Deactivating a Role removes it from future suggestions but does not erase historical contextual associations.
- Keep the shared reusable Role catalog. Do not model Person DefaultRoles as factual global PersonRole.
- Exact persistence shape and association naming remain open.

This clarification supersedes any broad reading of “do not attach Roles to Person”; it does not weaken the contextual nature of factual membership and credit Roles.

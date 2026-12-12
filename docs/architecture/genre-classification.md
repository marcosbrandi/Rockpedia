# Musical genre classification

**Status:** Title and Song tagging are owner-confirmed V1 domain requirements. This document defines domain behavior and recommended relationships, not a physical database schema or implementation authorization.

## Purpose

Rockpedia classifies canonical catalog works with optional, multiple musical-genre tags. Examples include Hard Rock, Classic Rock, Heavy Metal, Krautrock and Progressive Rock. A Title or Song may have no genre assigned, one genre, or several genres.

The vocabulary covers genres, subgenres and commonly used style labels. It should not force every label into a rigid musicological hierarchy: terms such as Classic Rock are useful catalog facets even though they may describe a broad style or period rather than a narrowly defined genre.

## Canonical Genre vocabulary

Use a reusable, administrator-maintained `Genre` catalog rather than a C# enum or arbitrary free-text values.

Recommended conceptual attributes:
- Stable identifier.
- Canonical display name.
- Optional description/definition to help administrators apply labels consistently.
- Optional active/retired status so obsolete labels can be withdrawn from new assignments without erasing historical catalog data.

Do not require a parent Genre in V1. Genre relationships and subgenre trees can become contentious, and some labels do not fit a strict hierarchy. If a hierarchy or synonym/alias system becomes necessary, design it as an explicit later extension. The canonical vocabulary should avoid duplicate labels that differ only by casing or incidental whitespace; exact normalization, slug and alias rules remain for schema/application design.

Genre assignment is descriptive and non-exclusive. It does not imply a ranking, a primary genre, or that all users/editorial sources agree on a single classification.

## Title tagging — owner-confirmed

A canonical `Title` may be associated with zero or more Genres through a many-to-many `TitleGenre` relationship.

- A Title may have no assigned Genre.
- A Title may have one Genre or several Genres simultaneously.
- A Genre may classify many Titles.
- The association belongs to canonical Title, not to Release or TitleFormat. Different editions and formats of the same Title share its catalog-level genre classification. — **Superseded in part (2026-12-08):** `TitleFormat` is replaced by `ReleaseFormat`/`ReleaseMedium`; the association still belongs to canonical Title, not to Release or ReleaseMedium.
- Genre assignment does not affect TitleType, Format, Release identity, Track membership, credits or ratings.

This is an owner-approved domain requirement. Exact table/key/index design remains part of later persistence design.

## Song tagging — owner-confirmed

A canonical `Song` may be associated with zero or more Genres through a separate many-to-many `SongGenre` relationship.

- A Song may have no assigned Genre.
- A Song may have one Genre or several Genres simultaneously.
- A Genre may classify many Songs.
- Song classification belongs to the canonical Song identity and is independent of the Titles, TitleFormats and Releases in which that Song appears. — **Superseded in part (2026-12-08):** `TitleFormat` is replaced; Song classification is independent of the Titles, ReleaseMedia and Releases in which that Song appears, and of its Recordings (SongGenre classifies the canonical Song).
- A Song reused by an Album and a Single retains the same canonical SongGenre assignments in both contexts.

**TitleGenre and SongGenre are independent classifications.** Do not copy Title genres automatically to every Song on that Title, and do not infer Title genres by aggregating its Songs. The two associations answer different questions and must remain independently editable by Administrators.

This is an owner-approved V1 domain requirement. Exact table/key/index design remains part of later persistence design.

## Genre filters in catalog queries

Genre tags are usable as search facets and ranking filters, with direct and contextual meanings kept distinct:

- **Title results:** filter directly through TitleGenre.
- **Song — direct classification:** filter through SongGenre to find Songs intrinsically tagged with the selected Genre.
- **Song — Title context:** filter through TitleFormatSong → Title → TitleGenre to find Songs appearing on Titles tagged with the selected Genre. This does not assert that the Song itself has that Genre. — **Superseded (2026-12-08):** the path is now TitleSong → Title → TitleGenre (TitleFormatSong is replaced).
- **Artist results:** filter contextually by whether the Artist has matching Titles. Return the Artist once, not once per matching Title; matching Titles can be included as drill-down context.

A Song query may expose both direct SongGenre and Title-context Genre filters. The UI and query contract must label these separately; do not silently combine them into one ambiguous Genre filter.

Selecting multiple Genres supports both modes: **OR** matches records with any selected tag, while **AND** matches records with every selected tag. **OR is the default**; users may explicitly switch to AND. With one selected Genre, both modes are equivalent. With no selected Genre, no Genre predicate is applied. The selected mode must be preserved in query/navigation state, pagination and drill-down.

The mode applies within one classification dimension. If a query activates multiple distinct Genre dimensions (for example, direct SongGenre plus contextual TitleGenre), those dimensions combine with AND: the Song must satisfy each active dimension, while each dimension applies its own OR/AND selection mode. Direct Song classification and Title-context classification remain separate. Genre filters can be combined with ranking, with selected filters preserved in drill-down.

See [Catalog search, Genre filters and rankings](catalog-search-and-rankings.md) for the query and Dashboard Top 10 proposal.

## Boundaries and future query behavior

- Do not add Artist-level Genre tagging based on this decision; that is a separate product question.
- Do not use a polymorphic `TargetType + TargetId` join for genre assignments. Explicit TitleGenre and SongGenre relationships preserve relational integrity.
- Genre tags are catalog metadata, not evidence/provenance records. If editorial confidence or conflicting classifications need to be tracked, that belongs to the separately designed Source/Evidence model.
- The OR-default/AND-alternative behavior for multiple selected Genres is owner-approved query behavior; the exact control presentation remains a UI design detail.
- V1 Song tags classify the canonical Song, not an individual recording or performance. The current studio-only model has no Recording entity. If alternate recordings, remixes, acoustic versions or other distinct performances later require different classifications, revisit the classification target alongside the deferred Recording/version model. — **Superseded (owner decision 2026-12-08):** Song and Recording now exist as separate identities (Song = canonical composition; Recording = one specific performance; RecordingVersion = variant). SongGenre still classifies the canonical Song; whether a per-Recording classification is ever needed is an open schema-design question, not decided here. Whether V1 remains studio-only is OPEN — see open question (a) in the [domain-closure-proposal.md](domain-closure-proposal.md) register.

## Reference-project lineage

Legacy Rockpedia used a `Genre` enum with broad values including Rock, HeavyMetal, Punk, Alternative, Grunge, Progressive, Classic, Hard, Blues, Jazz and Other. This confirms that genre classification existed in the earlier product, but the enum is too coarse and ambiguous for the target catalog: for example, Classic and Hard are incomplete labels, and an enum cannot be extended through catalog administration without code changes.

The target design preserves the useful classification concept while refining it into a controlled catalog with explicit many-to-many associations. RockCatalog is a musician/calendar research system, not a discography model, and does not provide a suitable Title/Song genre implementation.

## Not included

This document does not define a complete genre list, genre hierarchy, automatic classification, user-submitted tags, voting/consensus, confidence scores, ingestion agents, EF entities, migrations, API contracts, endpoints or UI. Intelligent ingestion remains deferred until the conventional CRUD application is operational.

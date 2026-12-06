# Musical genre classification

**Status:** Title tagging is owner-confirmed; Song tagging remains an open product decision. This document defines the recommended domain shape, not a database schema or implementation authorization.

## Purpose

Rockpedia should classify catalog works with optional, multiple musical-genre tags. Examples include Hard Rock, Classic Rock, Heavy Metal, Krautrock and Progressive Rock. A catalog item may have no genre assigned, one genre, or several genres.

The vocabulary is intended to cover genres, subgenres and commonly used style labels. It should not force every label into a rigid musicological hierarchy: terms such as Classic Rock are useful catalog facets even though they may describe a broad style/period rather than a narrowly defined genre.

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
- The association belongs to canonical Title, not to Release or TitleFormat. Different editions and formats of the same Title share its catalog-level genre classification.
- Genre assignment does not affect TitleType, Format, Release identity, Track membership, credits or ratings.

This relationship is the approved domain requirement. Exact table/key/index design remains part of later persistence design.

## Song tagging — open decision

A separate many-to-many `SongGenre` relationship is the recommended extension if the product owner confirms that individual canonical Songs need their own genre classification.

Song genres should be independent of Title genres:
- Do not copy Title genres automatically to every Song on that Title.
- Do not infer Title genres by aggregating its Songs.
- A Song reused by an Album and a Single retains one canonical Song classification, independent of either Title's tags.
- A Song may have no Genre or multiple Genres.

The owner has raised Song tagging as a possibility, not yet confirmed it. Therefore `SongGenre` is not an accepted V1 requirement until confirmed.

## Genre filters in catalog queries

Genre tags are intended to be usable as search facets and ranking filters:
- Title results filter directly by TitleGenre.
- Artist results may be filtered contextually by whether the Artist has matching Titles.
- Until SongGenre is approved, Song results may be filtered contextually through the Genres of Titles containing the Song. This must be understood as Title-context filtering, not a direct Song genre.
- Selecting multiple Genres can use OR (any selected tag) or AND (all selected tags); default behavior remains open.
- Genre filters can be combined with ranking, with selected filters preserved in drill-down.

See [Catalog search, Genre filters and rankings](catalog-search-and-rankings.md) for the query and Dashboard Top 10 proposal.

## Boundaries and future query behavior

- Do not add Artist-level Genre tagging based on this decision; that is a separate product question.
- Do not use a polymorphic `TargetType + TargetId` join for genre assignments. Explicit `TitleGenre` and, if approved, `SongGenre` relationships preserve relational integrity.
- Genre tags are catalog metadata, not evidence/provenance records. If editorial confidence or conflicting classifications need to be tracked, that belongs to the separately designed Source/Evidence model.
- Future catalog search and Dashboard filters may use Genres as facets. Whether multiple selected Genres use OR or AND semantics is a query/UI decision, not part of this domain approval.

## Reference-project lineage

Legacy Rockpedia used a `Genre` enum with broad values including Rock, HeavyMetal, Punk, Alternative, Grunge, Progressive, Classic, Hard, Blues, Jazz and Other. This confirms that genre classification existed in the earlier product, but the enum is too coarse and ambiguous for the target catalog: for example, Classic and Hard are incomplete labels, and an enum cannot be extended through catalog administration without code changes.

The target design preserves the useful classification concept while refining it into a controlled catalog with explicit many-to-many associations. RockCatalog is a musician/calendar research system, not a discography model, and does not provide a suitable Title/Song genre implementation.

## Not included

This document does not define a complete genre list, genre hierarchy, automatic classification, user-submitted tags, voting/consensus, confidence scores, ingestion agents, EF entities, migrations, API contracts, endpoints or UI. Intelligent ingestion remains deferred until the conventional CRUD application is operational.

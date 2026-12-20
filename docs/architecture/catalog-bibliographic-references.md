# Catalog bibliographic references

**Status:** Implementation design for RP-001.4 (#77).  
**Scope:** General bibliographic references attached to Artist, Person, Title and Song.  
**Date:** 2026-12-20

## Decision

Keep three concepts separate:

- `Source` is the reusable bibliographic record (book, website, liner notes, interview, etc.).
- `Evidence` records provenance for one specific domain fact or relationship, such as a lineup membership, credit or activity period.
- `CatalogReference` is a general bibliographic association between a `Source` and exactly one top-level catalog entity: Artist, Person, Title or Song.

A general reference is not a claim that the source proves a particular credit, date or membership. Those claims continue to use typed `Evidence` associations.

## Persistence shape

Use one `catalog_references` table with:

- UUIDv7 primary key and the standard created/updated timestamps, soft-delete flag and PostgreSQL xmin concurrency token.
- Required `source_id` FK to `sources`.
- Nullable typed FKs `artist_id`, `person_id`, `title_id`, and `song_id`.
- Optional concise editorial `note` and source `locator` (page, chapter, booklet panel, URL fragment, etc.).

A database check constraint must require exactly one of the four target FKs. Each FK uses RESTRICT deletion behavior and an index. This is the same integrity strategy already used by Evidence, without reusing the Evidence entity or its semantics.

The same Source may be referenced by multiple catalog entities, and an entity may have multiple references to the same or different Sources. Prevent duplicate active links for the same Source/target pair with partial unique indexes that exclude soft-deleted rows. Re-adding a previously soft-deleted link should restore/reuse it rather than create an active duplicate.

## Application behavior

- Public reads show references only when the Source is active and not deleted and the target entity is not deleted; non-admin reads also require the target to be Published.
- Admin reads may include unpublished targets and soft-deleted links, using the existing explicit development-admin read convention.
- Create, update and soft-delete operations are Admin-only and use the existing catalog unit-of-work audit pipeline.
- A reference can only be created for an active, non-deleted Source and a live target entity.
- References are optional and never block catalog CRUD or publication.
- No source content is copied into the reference; return a joined result with the Source bibliographic fields for display.
- Use one typed target discriminator in the API contract, but never persist a polymorphic `EntityType + EntityId` pair. Validate the discriminator and route it to one of the four real FK columns.

## API and UI

Expose a shared references API keyed by `targetType` (`artist`, `person`, `title`, `song`) and `targetId`. Writes remain Admin-only and follow the existing environment fail-closed policy until Auth-Gateway authorization is integrated.

Add a reusable MudBlazor References section to Artist, Person, Title and Song detail pages. It lists source title/type/author/year, URL, locator and note; Admin can add, edit and remove links. Keep relationship-specific Evidence sections where they already exist.

## Validation

Tests must cover all four typed targets, invalid/missing/deleted targets, inactive/deleted sources, public visibility rules, Admin authorization, duplicate active links, restore/re-add behavior, soft-delete, FK/check-constraint enforcement and audit events. PostgreSQL integration tests must exercise the real check/FK/unique constraints.

No roadmap percentage changes until the complete issue scope is implemented, tested, merged and documented.

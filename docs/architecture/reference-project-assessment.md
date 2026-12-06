# Reference project assessment

**Status:** Initial source inspection — not an adoption decision  
**Reviewed:** 2026-12-06  
**Target branch:** `foundation/architecture`

## Purpose

Rockpedia is intended to consolidate and evolve concepts already explored in the owner's reference repositories. Domain and architecture design must therefore begin with a source review of those repositories, not with a greenfield assumption.

The references are evidence of prior implementation and decisions, not automatic specifications. For each concept, distinguish:
- **Existing implementation:** code, schema, migrations or workflows that exist in a reference.
- **Documented intention:** a plan or README statement that may not have been implemented.
- **Current owner decision:** an explicit decision made for the new Rockpedia.
- **Candidate reuse:** a concept/pattern worth carrying forward after review.
- **Superseded/deferred:** an older approach that conflicts with the current target or is intentionally postponed.

Do not copy legacy technology choices or known limitations merely because a concept exists in a reference.

## Repositories inspected

| Repository | Ref inspected | Primary relevance |
|---|---|---|
| [RockLib-V1](https://github.com/marcosbrandi/RockLib-V1) | `master` | Earlier Person model and identity/account-oriented application |
| [RockLibNew](https://github.com/marcosbrandi/RockLibNew) | `master` | Shared Razor UI and Blazor/MAUI hosting experiment |
| [RockLibV2](https://github.com/marcosbrandi/RockLibV2) | `main` | Application architecture, handlers, endpoint registration, validation, Result and persistence patterns |
| [Rockpedia](https://github.com/marcosbrandi/Rockpedia) | `master` | Existing music catalog model, EF mappings/migration and historical product workflows |
| [AI-Gateway](https://github.com/marcosbrandi/AI-Gateway) | `main` | Backend, data and infrastructure reference; not a Rockpedia domain source |

The repository refs above are the exact default-branch refs inspected for this initial assessment. Recheck live refs before relying on them in later work. Rockpedia's active redesign remains `foundation/architecture`; the legacy `master` model is source material, not the active target.

## Initial findings

### 1. Rockpedia — existing music catalog concepts

The legacy Rockpedia source already implements these concepts in C# and EF Core:
- `Artist` with `Name`, `Country` and a collection of Titles.
- `Title` with one `ArtistId`, name, partial date fields and Genres.
- `Song` with title and optional duration.
- `TitleSong` as the many-to-many association between Title and Song, with `TrackNumber` and `Notes`.
- `Release` linked to Title, with release date, `ReleaseType`, `Format`, cover paths, notes and soft-delete fields.
- `Track` linked to Release and Song, with edition-specific `TrackNumber` and `Notes`.
- `Rating` linked to Release and User, with a unique Release/User index.
- `UserCollection` linked to Release and User, with Format, Condition and Notes.

The existing schema therefore already contains important foundations for the current discussion: canonical Title and Song records, a Title/Song association, concrete Releases, edition-specific Tracks, ratings and collections.

Important differences from the current owner-approved direction:
- Legacy `Release` combines the release's nature/type and physical/digital Format. The current design separates TitleType from Format and introduces TitleFormat as the Title-to-Format availability relationship.
- Legacy `TitleSong.TrackNumber` stores an ordered Title-level song list, while `Track.TrackNumber` stores placement in a concrete Release. The distinction should be preserved and clarified as canonical/default Title song sequence versus edition-specific track placement.
- Legacy `Title` has a single required Artist FK. Collaboration/multi-Artist support remains an explicit open policy in the redesign.
- Legacy model has no Person catalog, membership/Line-up model, TitleCredit or SongCredit.
- Legacy Rating and UserCollection target Release. The current collection owner clarification instead targets canonical Title; rating target remains open.
- The legacy implementation contains live-capable generic types and no clear studio-only invariant. The new V1 studio-only boundary is an explicit owner decision and takes precedence.

Source files inspected include `Artist.cs`, `Title.cs`, `TitleSong.cs`, `Song.cs`, `Release.cs`, `Track.cs`, `Rating.cs`, `UserCollection.cs`, `Format.cs`, `ReleaseType.cs`, `RockpediaDbContext.cs` and the initial EF migration.

### 2. RockLib-V1 — Person foundation

The existing `RockLib.Domain.Models.Person` contains:
- `PersonId` (Guid)
- `Name`
- `RealName`
- optional `BirthDate`
- optional `BirthPlace`
- optional `DeathPlace`

The EF mapping configures required Name and optional RealName, BirthDate, BirthPlace and DeathPlace, with explicit maximum lengths for text fields.

This is a concrete starting point for biographical Person data, but it does not yet model Artist identity, aliases, membership periods, instrument/crew Roles, credits, sources or provenance. Do not assume these absent concepts were already solved in RockLib-V1.

### 3. RockLibNew — reusable UI experiment

The repository contains a `SharedUI` Razor Class Library and Blazor Server/MAUI Blazor projects referencing it. The checked-in shared components are largely scaffold/sample components (layout, navigation, counter, weather and survey prompt), plus an example JS interop helper.

Its relevant architectural intent is reuse of Razor UI across hosting targets. It is not evidence that the music domain or a complete reusable component system was implemented there. The current Rockpedia UI direction should continue to avoid unnecessary JavaScript and keep domain/application concerns independent of Blazor.

### 4. RockLibV2 — application architecture patterns

The repository contains a concrete Minimal API / EF Core / PostgreSQL / Blazor WASM / Aspire sample, including:
- `IHandler<TRequest,TResponse>` and explicit handler implementations.
- `IApiEndpoint` endpoint registration abstraction.
- Feature-oriented user endpoints and handlers.
- Request/response contracts separated from Domain entities.
- FluentValidation validators and a handler validation decorator.
- A generic `Result` / `Result<T>` abstraction and typed error categories.
- Logging decorator around handlers.
- Repository and Unit of Work abstractions.
- An EF Core SaveChanges interceptor for audit timestamps.
- Aspire-managed PostgreSQL and a documented local development workflow.

These are relevant prior experiments for the current Clean Architecture + Vertical Slices + lightweight CQRS direction. They require critical review rather than blind copying: for example, the generic repository exposes broad operations and raw SQL, and the current Rockpedia architecture has intentionally favored focused query projections and direct handler invocation without mandatory infrastructure abstractions.

### 5. AI-Gateway — infrastructure/backend reference

AI-Gateway was supplied as a reference for backend/database/hosting approach and potential server reuse. It is not a source of Rockpedia music-domain semantics. Before making shared infrastructure decisions, inspect its current branch memory, architecture decisions, deployment topology and database ownership directly. Do not assume Rockpedia can share an application database; current direction is separate application databases, potentially on a shared PostgreSQL server/container in local development.

## Traceability rule for future domain work

Before proposing a new domain concept, inspect the relevant reference implementation, migrations, configuration and docs. Record:
1. What already exists and where.
2. What behavior/schema the implementation actually supports.
3. What was only planned or documented.
4. Whether the current owner decision preserves, refines, replaces or defers it.
5. Any migration/data-preservation implications.

The domain model, closure proposal and workflow docs should link back to this assessment where reference lineage materially informs a decision. Update this assessment as additional reference files or branches are inspected. It is an evolving inventory, not a claim that every reference repository has been exhaustively audited.

## Not yet exhaustively reviewed

This first pass inspected the principal music entities and EF mappings in legacy Rockpedia, the Person model in RockLib-V1, representative shared UI structure in RockLibNew, and representative architecture/pipeline/persistence files in RockLibV2. It did not audit every commit, every file, all branches, all MAUI platform behavior, or every historical product decision. Further focused inspection is required whenever a new concept overlaps those areas.

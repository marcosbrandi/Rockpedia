# Source repository assessment

Assessment date: 2026-12-04

The repositories were inspected as source material. The target should reuse concepts selectively, not merge their histories or copy every implementation.

## Summary

| Source | Strongest contribution | Main limitations | Disposition |
|---|---|---|---|
| RockLib-V1 | Person concept; simple domain/API/UI split; early authentication UX workflows | SQLite-oriented implementation, local Identity/JWT, large Program.cs, framework package mismatch, minimal documentation | Reuse selected domain ideas only; do not reuse auth implementation |
| RockLibNew | MAUI Blazor Hybrid host and shared Razor UI direction | Primarily template/weather demo; SharedUI targets .NET 8 while MAUI targets .NET 10 | Use as proof of host strategy, rebuild against aligned target frameworks |
| RockLibV2 | .NET 10 API + PostgreSQL + EF Core + Aspire; vertical slices, handlers, validation/logging decorators, Result pattern, endpoint modules | Over-generalized/reflection-heavy pieces, inconsistent project layout, flawed UnitOfWork rollback, docs/deployment assumptions no longer match target | Best engineering-pattern reference; selectively redesign and simplify |
| Rockpedia | Actual music catalog domain, schema, migrations, CRUD UI/API, seed data, local Supabase dev tooling | Authentication/authorization not implemented despite documentation claims; endpoints expose entities and writes are not protected; stale .NET 10/Supabase/Azure assumptions | Preserve domain concepts and data knowledge; replace application architecture and hosting assumptions |

## RockLib-V1

### Useful

- Domain/UI/API separation is a starting point.
- `Person` identifies an individual and captures real name, birth data and death place. Keep this separate from the musical-act `Artist` concept.
- The UI has registration, login, password change/recovery/reset screens that can inform future UX requirements, but not implementation.

### Do not carry forward

- Local ASP.NET Identity/password storage and hand-rolled JWT generation. Authentication belongs to the separate Credentials project.
- The large top-level `Program.cs` that combines registrations, middleware, migrations and all endpoints.
- Current package-version mix: the API targets .NET 10 but references ASP.NET/EF packages at 9.0.2.
- SQLite database artifacts committed in the repository.

## RockLibNew

### Useful

- A MAUI Blazor Hybrid host can reuse Razor UI components.
- Shared presentation components should be separated from host startup and platform-specific services.

### Do not carry forward

- Template weather/counter/survey content as application architecture.
- The current target-framework mismatch: MAUI targets .NET 10 while SharedUI and the Server app target .NET 8.
- The assumption that a Razor Class Library is platform-neutral UI. It is reusable across Blazor hosts; native MAUI screens would be a separate presentation layer.

## RockLibV2

### Useful

- PostgreSQL + EF Core with a single API persistence boundary.
- Aspire for local orchestration and service defaults.
- Feature-oriented handlers/use cases and explicit request/response contracts.
- Validation/logging decorators where they simplify consistent cross-cutting behavior.
- Result/error modeling for expected business failures.
- Endpoint modules rather than a single giant endpoint file.
- Separation of Domain, Application, Contracts, API and Infrastructure concerns.

### Cautions

- Reflection-based scanning and generic decorators should be adopted only if they remain easy to debug and test.
- Generic repository/UnitOfWork abstractions should not be introduced automatically; EF Core DbContext already provides unit-of-work behavior for many cases.
- The current `UnitOfWork.Rollback` implementation disposes the DbContext rather than rolling back an explicit database transaction. Do not reuse it.
- The repository contains an alternate application folder outside the main solution; normalize project layout if any code is reused.
- Some README hosting content refers to Azure and Supabase. The accepted target is GitHub Pages plus the planned VPS/GHCR deployment pattern.
- Verify package compatibility and version alignment during scaffold; do not copy package versions blindly.

## Rockpedia

### Preserve

- `Artist`, `Song`, `Title`, `TitleSong`, `Release`, `Track`, `Rating` and `UserCollection` as the initial vocabulary.
- The important distinction between a Title's canonical/default song list and a Release's actual tracklist.
- Multiple Releases per Title, supporting different formats/editions.
- Seed data and the existing schema/migration as domain discovery material.
- Image/covers as a catalog capability, while deferring storage implementation decisions.

### Rework

- The API endpoint implementation is concentrated in one large `ApiEndpoints.cs`; split by vertical slice.
- API endpoints currently accept/return persistence entities. Introduce explicit request/response contracts.
- The current `User` entity and authorization assumptions must be redesigned around Credentials.
- Current docs describe Supabase Auth, RLS and admin-only writes, but the inspected code does not implement that security boundary. Do not describe those protections as operational.
- Current README and project files target .NET 10 and describe Supabase/Azure-style deployment. Replace those assumptions with the accepted .NET 11/PostgreSQL/VPS/GitHub Pages target.
- The current API only registers DbContext when a connection string is present; startup should fail clearly when required configuration is absent rather than fail later during request resolution.

## Existing GitHub branch and PR audit

At the start of this foundation work, the default branch was changed to `master`, pointing at commit `59385ba709e2c174f0254b5de54997b30b2c2c23`.

- PR #3 was merged into `master`; it is the scaffold currently present in the default branch.
- PR #1 and PR #2 are closed and have no merge timestamp. Their corresponding old Copilot branches each contain only an empty planning commit with no changed files.
- `main` remains preserved at the same commit as `master`.
- No branch was deleted during this audit.

## Sources

- [RockLib-V1](https://github.com/marcosbrandi/RockLib-V1)
- [RockLibNew](https://github.com/marcosbrandi/RockLibNew)
- [RockLibV2](https://github.com/marcosbrandi/RockLibV2)
- [Rockpedia](https://github.com/marcosbrandi/Rockpedia)


## Cross-repository N+1 audit — 2026-12-22

The audit is source-level and limited to the relevant data-access paths inspected. It does not claim runtime query-count measurements.

| Repository | Paths inspected | Findings | Disposition |
|---|---|---|---|
| RockLibV2 (base engineering reference) | User handlers, generic EF repository, UserList page and code-behind | No collection-shaped N+1 found in the inspected paths. GetAllUsers performs one GetAllAsync and maps already-loaded users in memory; individual CRUD lookups are single-entity operations. The generic GetAllAsync is unpaged, which is a scalability concern but not N+1. | No N+1 correction identified in this pass; avoid copying unbounded list patterns without evaluating paging/projection. |
| RockLib-V1 | ApplicationDbContext and available UI/API/domain paths | No collection query/use-case loop was found in the inspected source. The repository is a small Identity/Person prototype. | No N+1 correction identified. |
| RockLibNew | Blazor Server/SharedUI weather sample and MAUI host | The sample materializes forecast data once and maps it in memory; no per-item I/O was found. | No N+1 correction identified. |
| RockCatalog (conceptual reference) | API Artist endpoint, active ArtistQueryService registration, ArtistQueryService, MusicianQueryService, MusicianQueryRepository and PersonDetailService | Confirmed N+1 in ArtistQueryService: it materialized all Artists, then executed Memberships.Count once per Artist inside an in-memory projection. MusicianQueryService uses a fixed number of queries and joined page projection; PersonDetailService batches artist lookup by distinct IDs. | A targeted fix was opened as RockCatalog PR #1. Keep RockCatalog a conceptual reference; do not import its implementation wholesale. |
| Rockpedia (consolidated target) | UI, API, Application and Infrastructure paths | See the active no-N+1 tracking issue #110 and tracklist fix PR #111. The current audit has confirmed UI request fan-out and several backend query-handler/store fan-outs. | The consolidated target is the authoritative implementation; apply the mandatory no-N+1 standard to every new slice and all inherited patterns. |

### RockCatalog PR #1 — targeted reference correction

PR #1 moves the membership count into the IQueryable Artist projection, so EF Core can translate it as a correlated scalar subquery and materialize the Artist list in one database command instead of one membership count per Artist. A regression test covers several Artists with different membership counts, including zero. The test uses the repository's existing EF InMemory provider, so it validates result correctness but does not itself count SQL commands. CI/runtime validation is pending; the PR remains draft and unmerged.

### Cross-repository scan limitations

- RockLibV2, RockLib-V1 and RockLibNew are legacy/reference inputs, not independently active Rockpedia implementation targets. No N+1 was confirmed in the inspected paths; this is not a claim that every file or every branch was exhaustively proven free of N+1.
- RockCatalog is used as a conceptual reference for future ingestion/domain ideas. The small targeted PR corrects a confirmed query anti-pattern but does not authorize copying its architecture or implementing deferred ingestion features in Rockpedia.
- The consolidated Rockpedia scan remains open. Every confirmed issue must be validated against the implementation branch and fixed with tests; static inspection is not a runtime benchmark.

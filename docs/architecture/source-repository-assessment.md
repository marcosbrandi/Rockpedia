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


## Mandatory query-efficiency standard — no N+1

This rule applies to every repository, branch, feature and service that contributes to RockPedia, including the consolidated repository and all source/reference repositories used during assimilation.

- Prefer collection-level/batch read contracts and set-based database queries (EF Core projections, joins, grouped aggregates, and bounded IN queries) whenever loading related collections.
- Review both HTTP/API request fan-out in UI/components and database-command fan-out in Application handlers, Infrastructure stores/repositories, and ORM queries. A single HTTP endpoint is not considered batched if its handler still performs one database read per child.
- Do not perform per-item network or database reads inside loops, LINQ projections, callbacks, or nested handlers when the same data can be loaded in a bounded number of batch queries.
- Never disguise N+1 by parallelizing per-item calls with Task.WhenAll; request/query count must remain bounded as collection size grows.
- Do not classify a legitimate single-entity lookup or processing of already-loaded in-memory data as N+1. Confirm that the repeated operation actually performs I/O.
- Preserve deterministic ordering, soft-delete/restore behavior, authorization, publication visibility, merge semantics, and all existing domain rules when introducing batch projections.
- Add tests/instrumentation showing HTTP request counts and SQL command counts remain bounded as related-row counts grow. Keep these two measures distinct; use relational/PostgreSQL-backed tests where translation or query behavior matters.
- Capture baseline and post-fix measurements for representative collection sizes when runtime measurement is feasible. Never claim runtime performance evidence from static inspection alone.
- Apply the same audit during source-repository assimilation: identify inherited N+1 patterns before copying code, fix them in maintained implementation branches, and record why reference-only code is intentionally left unchanged.
- Before closing a feature or consolidation task, perform a focused N+1 scan across its UI, API, Application, and Infrastructure paths and record confirmed cases and false positives.

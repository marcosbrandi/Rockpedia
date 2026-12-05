# Solution boundaries and vertical slices

## 1. Design objective

Use a modular monolith with vertical slices. Keep the number of projects small and let actual dependency boundaries justify project separation. The logical areas below are not a requirement to create a project for every row.

**Namespace convention:** projects use the root namespace `Rockpedia` by default. Subnamespaces should reflect the responsibility or feature (for example, `Rockpedia.Domain`, `Rockpedia.Features.Artists`, `Rockpedia.Api`). Avoid introducing a second root such as `RockLib` in the consolidated solution.

## 2. Proposed project layout

| Project | Responsibility | Depends on | Must not depend on |
|---|---|---|---|
| `Rockpedia.Domain` | Domain entities, value objects, invariants and domain policies | BCL | ASP.NET Core, EF Core, Blazor, database/provider SDKs |
| `Rockpedia.Application` | Use cases, feature handlers, validation, authorization requirements and ports | Domain | Web UI, EF Core implementation, ASP.NET hosting |
| `Rockpedia.Contracts` | HTTP/API request and response contracts, shared enums only when appropriate | BCL | EF entities, DbContext, UI components |
| `Rockpedia.Infrastructure` | EF Core mappings, PostgreSQL persistence, external adapters | Domain + Application abstractions | Web UI |
| `Rockpedia.Api` | Minimal API composition, endpoint modules, auth integration and dependency wiring | Application + Infrastructure + Contracts | UI implementation |
| `Rockpedia.Web` | Blazor WASM host, routing, pages, API client and browser-specific adapters | Contracts + reusable UI | EF Core, database, domain persistence implementation |
| `Rockpedia.Shared.UI` | Reusable Razor components/design system using MudBlazor where appropriate | UI-safe contracts and presentation abstractions | API host, DbContext, server-only services |
| `Rockpedia.AppHost` | Local Aspire orchestration | Aspire packages and project references needed to launch local services | Runtime dependency from production API |

This is the initial proposed split. If a separate project adds no meaningful boundary, keep that responsibility in the nearest existing project. In particular, do not create a separate project for every feature or every cross-cutting abstraction.

The existing `Rockpedia.Shared.Models` project should not automatically remain as the home for EF entities and browser-shared models. Split its responsibilities: domain entities belong in Domain; API DTOs belong in Contracts; view models stay close to the UI feature that owns them.

## 3. Dependency direction

- Domain is the innermost layer and has no project dependency on the others.
- Application depends on Domain and defines ports/interfaces it needs.
- Infrastructure implements Application ports and maps persistence to Domain.
- API composes Application and Infrastructure and exposes HTTP endpoints.
- Web consumes Contracts through HTTP; it does not reference Domain or Infrastructure.
- Shared UI consumes presentation-safe types and abstractions, never server persistence types.
- AppHost orchestrates local services but is not referenced by runtime projects.

Do not create circular references. Do not make Contracts a dumping ground for domain entities.

## 4. UI standards and initial home page

- MudBlazor is the standard component library for the Blazor UI. Prefer its components over custom controls when they meet the requirement.
- The home page is a Rockpedia catalog-statistics dashboard.
- Dashboard cards, charts or tables should support drill-down into the records represented by the selected statistic, preserving relevant filters/context.
- Statistics and aggregations are computed by API/database queries, not by downloading the full catalog to the browser.
- Avoid JavaScript entirely. Use Blazor/.NET and only MudBlazor components verified not to require JavaScript for the chosen usage. MudBlazor is not zero-JavaScript: some capabilities use internal interop and its standard setup includes a JavaScript asset. Do not add that asset or use an interop-dependent component by default. If a required capability has no viable Blazor/.NET alternative, document alternatives and request explicit approval before introducing the smallest isolated JavaScript dependency.
- Dashboard metrics are not frozen here; define them after the catalog domain and seed/data shape are understood.

## 5. Clean Architecture, Vertical Slices and lightweight CQRS

Clean Architecture governs dependency direction; Vertical Slices govern feature organization. They are complementary, not competing alternatives.

- Domain is independent and contains business invariants.
- Application depends on Domain and defines use cases and the ports those use cases need.
- Infrastructure implements Application ports; it is not referenced by Domain or Web.
- API composes Application and Infrastructure and maps HTTP contracts to use-case inputs/results.
- Contracts represent public HTTP boundaries; they are not internal application models or persistence entities.
- Web consumes Contracts over HTTP and does not reference Domain or Infrastructure.

Organize feature code by capability and use case rather than by global technical folders. A feature may have coordinated pieces across projects, but project boundaries remain architectural. Do not create a separate project for every feature.

Use lightweight CQRS: separate commands and queries where responsibilities differ. Query handlers may use efficient projections and database-side aggregation. Commands enforce domain invariants and application authorization. Direct handler invocation is the default; no mandatory MediatR, message bus or Event Sourcing.

A feature may contain its handler, input/output models, validator and focused tests together within its project. API endpoint modules remain grouped by feature.

Initial capability groups:

| Capability | Main responsibilities | Candidate first use cases |
|---|---|---|
| Artists | Artist identity, search, profile and related titles | Search artists; view artist details |
| People & credits | Person records and documented involvement with artists or musical works; detailed lineups are a refinement | View person; view their documented contributions |
| Songs & recordings | Song identity and recording/version catalog | Search songs; view recording versions |
| Titles | Album/EP/single catalog identity and canonical tracklist | Search titles; view title details |
| Releases | Edition/publication metadata and actual tracklist | List releases for title; view release details |
| Ratings | User rating of an eligible canonical catalog item (target identity remains a domain decision) | Read rating summary; create/update own rating |
| Collections | User-owned collection membership (target identity remains a domain decision) | List own collection; add an eligible catalog item |
| Catalog media | Cover/artwork metadata and storage abstraction | View cover; upload/replace artwork |
| Identity & access | Auth-Gateway OIDC validation and local subject mapping | Deferred until Auth-Gateway contract is validated |

The capability groups are organizational boundaries, not separate services.

## 6. First vertical slice recommendation

**Proposed first slice: read-only Artist search and Artist detail with related Titles.**

Why:
- exercises API, application, domain, contracts, EF Core and frontend boundaries;
- does not require Auth-Gateway or user-owned data;
- can be implemented against seed/catalog data;
- keeps write authorization and complex release/recording modeling out of the first delivery;
- validates whether the existing Artist-to-Title relationship is adequate before expanding credits.

Acceptance criteria:
1. Search supports a bounded query and deterministic pagination/order.
2. API returns explicit contracts, never EF entities.
3. Artist detail returns stable identity, name, country and a compact list of related Titles.
4. No database or persistence types leak into the Web project.
5. Domain/Application tests cover relevant behavior; API tests cover endpoint contract and expected not-found/validation behavior.
6. UI displays loading, empty, error and populated states without embedding business rules.
7. The feature can be tested without external credentials or production services.
8. No production authentication is claimed; public read access is a deliberate temporary development policy, not an authorization implementation.

This slice remains a proposal until the domain and project scaffold are reviewed. Do not start implementation of later capabilities as part of this first slice.

## 7. Worked example

See [Vertical slice example: Search Artists](vertical-slice-example.md) for a structural, non-implemented example of a query crossing Web, Contracts, API, Application and Infrastructure while preserving dependency direction.

## 8. Quality gates before scaffold

- All project root namespaces start with `Rockpedia`.
- Target framework and package versions are centrally aligned to .NET 11.
- No project reference cycles.
- Domain and Application do not reference ASP.NET Core, EF Core or Blazor.
- Web does not reference Infrastructure or persistence entities.
- API endpoint mappings are split by feature; Program.cs remains a small composition root.
- Tests are separated by domain/application/API concerns without overengineering test project count.
- No migrations are generated until the domain decisions in the refinement proposal are resolved enough for the first slice.

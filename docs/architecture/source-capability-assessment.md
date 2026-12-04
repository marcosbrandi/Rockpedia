# Source capability assessment

Assessment date: 2026-12-04  
Scope: the four source repositories used for the Rockpedia consolidation.

## 1. How to read this assessment

This document distinguishes:

- **Implemented in source** — code, schema, UI or endpoint exists in the inspected repository. This does not mean the feature is secure, complete, tested or production-ready.
- **Partial / prototype** — some data structures or flows exist, but important behavior is missing.
- **Documented / planned** — described in a README or design document, but not implemented in the inspected code.
- **Not found** — no supporting implementation was found in the inspected source tree.

The product baseline is defined in [product concept assessment](product-concept-assessment.md). A feature appearing in a source repository is not automatically part of the initial Rockpedia scope.

## 2. Capability matrix

| Product/domain capability | Rockpedia | RockLib-V1 | RockLibNew | RockLibV2 |
|---|---|---|---|---|
| Artists / bands catalog | **Partial** — Artist entity, list/detail and CRUD | Not found | Not found | Not found |
| Albums / singles / EPs | **Partial** — Title and Release; enum includes Album, EP, Single, Compilation, Other | Not found | Not found | Not found |
| Songs and tracklists | **Partial** — Song, TitleSong, Track and release detail tracklist | Not found | Not found | Not found |
| Concrete formats / editions | **Partial** — LP, CD, Digital, Cassette, VinylSingle; edition model is basic | Not found | Not found | Not found |
| People involved in music | Not found as a domain entity | **Partial** — basic Person record | Not found | Not found |
| Numeric rating 1–5 | **Partial** — Rating entity and validation; no trustworthy user-bound voting flow | Not found | Not found | Not found |
| Aggregate/public ranking | Not found | Not found | Not found | Not found |
| Personal album catalog / collection | **Partial** — UserCollection entity and CRUD endpoints | Not found | Not found | Not found |
| Administrator-only catalog maintenance | **Not implemented securely** — CRUD exists but inspected endpoints/UI do not enforce roles | Not found | Not found | Generic user CRUD only |
| Authentication / user identity | **Partial / mismatch** — local User and Role schema, but no effective auth boundary in inspected API | ASP.NET Core Identity foundation | Not found | Identity + external OAuth design/implementation guidance |
| Search / advanced filtering | Not found in inspected pages/endpoints | Not found | Not found | Not found |
| Artwork upload / processing | **Placeholder** — cover paths and upload endpoint placeholder | Not found | Not found | Not found |
| Offline/mobile synchronization | **Placeholder** — pull/push endpoints return placeholder responses | Not found | **Host experiment** — MAUI Blazor Hybrid app | Not found |
| Shared Razor UI | **Present** — Rockpedia.Shared.UI | RockLib.UI shared project | **Prototype** — SharedUI used by Server and MAUI hosts | Blazor WebAssembly UI; no MAUI host found |

## 3. Rockpedia — primary domain source

Repository: https://github.com/marcosbrandi/Rockpedia

### Implemented or represented in code

- **Artists:** `Artist` entity with name and country; API list, detail, create, update and delete; basic UI list and CRUD form.
- **Titles:** `Title` entity linked to one Artist, with name, date components and genre IDs; API CRUD and UI page.
- **Songs:** `Song` entity with title and optional duration; API CRUD and UI page.
- **Tracklists:** `TitleSong` stores a default sequence for a Title; `Track` stores a sequence for a concrete Release. Release detail displays tracks and durations.
- **Releases:** `Release` links to Title and has type, date, format, artwork paths and notes. Release types include Album, EP, Single, Compilation and Other. Formats include LP, CD, Digital, Cassette and VinylSingle.
- **Ratings:** `Rating` stores ReleaseId, UserId, Score (validated 1–5) and optional Review. CRUD endpoints and a basic ratings page exist. EF configuration defines a unique index on (ReleaseId, UserId), enforcing one current rating per user per concrete Release in the current schema.
- **Personal collections:** `UserCollection` stores UserId and ReleaseId, plus optional Format, Condition and Notes. CRUD endpoints exist.
- **User/role data:** local User entity has email, display name, Role (Basic/Admin) and active status.
- **Artwork fields:** Release has CoverPath and ThumbnailPath.
- **Soft deletion:** Release has IsDeleted and DeletedAt; the release list/detail excludes deleted releases.
- **Seed data:** sample Metallica, Iron Maiden and AC/DC artists, a few titles, songs, releases and tracks.

### Existing implementation constraints and migration implications

The inspected source application is not the accepted target stack and should be treated as a domain/reference prototype:

- The existing API, WebAssembly host and shared UI projects target .NET 10; the accepted consolidated target is .NET 11 / C# 15.
- The existing Razor UI uses Bootstrap-oriented markup and styling. Its shared UI project does not reference MudBlazor; MudBlazor is the accepted target component library.
- The shared UI tree contains `exampleJsInterop.js` and `js/imageResize.js`. Their presence is confirmed, but this assessment has not yet established every runtime reference or whether the image-resize helper is invoked. They must be traced before any UI code is reused. The target policy prohibits JavaScript unless a capability has no viable Blazor/.NET alternative and the owner explicitly approves a narrowly scoped exception.
- The existing API concentrates endpoint mappings in a large `ApiEndpoints.cs` file. The target architecture calls for small, feature-oriented endpoint modules and vertical slices.
- Existing EF mappings and the initial migration are useful evidence, not a schema contract. They contain relationship and deletion choices that must be reviewed against the product workflows before any new migration is designed.

These differences mean the existing UI and API should not be copied wholesale. Reuse domain insights and selected implementation patterns only after adapting them to the accepted target architecture.

### Gaps against the owner's baseline

1. **No people/personnel catalog.** The current Rockpedia domain has Artist but no Person, musician credit, membership or participation relationship.
2. **No ranking calculation or ranking endpoint/page.** The code accepts individual scores, but does not calculate aggregate rankings for albums, singles or EPs.
3. **Rating identity is not protected.** The API accepts a Rating object containing UserId; the inspected flow does not derive the user from a validated authenticated principal.
4. **One-vote uniqueness exists only at Release level.** EF configuration defines a unique index on (ReleaseId, UserId), so one current rating per user per concrete Release is enforced by the schema. The product-level identity is still unresolved: different editions of the same Title can each receive a separate vote. The API should also handle unique-constraint conflicts deliberately.
5. **Collection ownership is not protected.** UserId is accepted from the request body, and collection list/detail endpoints are not scoped to the current user.
6. **No authorization enforcement was found.** Artist/Title/Song/Release create, update and delete endpoints are exposed without visible role policies or authenticated-user checks. UI forms expose create/edit/delete controls to anyone who can reach them.
7. **The current UI is an administration-style CRUD prototype, not the intended public encyclopedia experience.** It lacks a clear visitor/registered-user/admin separation.
8. **Collection behavior is incomplete.** The model has optional physical-copy metadata, but no verified user-specific "my collection" experience or duplicate/copy rules. No unique index on (UserId, ReleaseId) was found, so duplicate entries are not prevented by the current schema.
9. **No public ranking presentation exists.**
10. **Artwork processing is incomplete.** Paths are modeled; `/api/uploads/process` is a placeholder.
11. **Offline sync is not implemented.** `/api/sync/pull` and `/api/sync/push` return placeholder messages.
12. **Search/filtering was not found** in the inspected API and pages.

### Important modeling observation

The existing `Rating` and `UserCollection` point to `Release`, not directly to `Title`. Consequently, different editions/formats of one album can have separate ratings and collection entries. A unique index prevents duplicate ratings for the same user and Release, but there is no equivalent collection uniqueness constraint. The product owner has defined ranking of albums/singles/EPs; the model must be reviewed to decide whether votes belong to the canonical catalog item or a specific release/edition. Do not silently assume one answer.

The existing `Title` / `TitleSong` / `Release` / `Track` distinction is valuable and should be preserved as discovery material while edition semantics are refined.

## 4. RockLib-V1 — people and identity foundation

Repository: https://github.com/marcosbrandi/RockLib-V1

### Found in source

- A minimal `Person` model with Name, RealName, BirthDate, BirthPlace and DeathPlace. Name/RealName are prior art for the target **BirthName** field and the separation between a person's birth identity and public musical identity; their semantics must be normalized explicitly.
- EF Core persistence for Person.
- `ApplicationDbContext` derives from ASP.NET Core Identity's `IdentityDbContext`.
- UI pages and components for registration, login, password change, password recovery and reset.

### Relevance

- The Person model is a useful starting point for the required musician/person catalog. It does not yet model instruments, credits, artist membership, dates of participation or a person's multiple musical associations. It also does not implement the target BirthName plus optional linked-Artist identity semantics as currently defined.
- Identity screens and IdentityDbContext show an earlier authentication approach. The consolidated architecture has since defined a separate Credentials service, so this code is reference material rather than the target authentication implementation.

### Not found

- Rock music catalog entities, albums, songs, ratings, rankings or personal collections.
- Explicit role-based catalog administration or rock-specific business workflows.

## 5. RockLibNew — cross-host UI experiment

Repository: https://github.com/marcosbrandi/RockLibNew

### Found in source

- Blazor Server host.
- MAUI Blazor Hybrid host.
- Shared Razor UI project referenced by both hosts.
- A small service abstraction consumed by a shared Razor page.

### Relevance

- Demonstrates an early attempt to reuse Razor presentation across a web host and MAUI Blazor Hybrid.
- It is a technical proof of concept, not a Rockpedia domain implementation.
- It does not establish that Razor components are native MAUI controls or that the future product must ship a MAUI client.

### Not found

- Music domain, authentication/authorization workflows, ratings, rankings or collections.

## 6. RockLibV2 — engineering and identity reference

Repository: https://github.com/marcosbrandi/RockLibV2

### Found in source

- ASP.NET Core Minimal API, EF Core and PostgreSQL.
- Blazor WebAssembly frontend consuming the API.
- .NET Aspire local orchestration and service defaults.
- Health checks, observability and API endpoint modularization.
- Application handlers, request/response contracts, validation/logging decorators and Result pattern.
- Generic user CRUD sample.
- Identity documentation describing ASP.NET Core Identity, Google OAuth, role/claim handling and external-login extension points.

### Relevance

- The API/application/domain/contracts separation and handler/decorator/Result patterns are engineering references to adapt selectively.
- Identity.md records a provider-extensible external-login direction, but is tied to ASP.NET Core Identity and Supabase examples. It is not the agreed Credentials architecture and must not be copied as-is.
- The user CRUD screen is a technical sample, not a Rockpedia user-facing capability.

### Not found

- Rock music catalog, people/personnel, albums, songs, ratings, rankings or collections.
- A dedicated MAUI client.

## 7. Additional ideas already present in source material

These ideas may be considered at the appropriate future stage; none expands the initial product baseline automatically.

| Idea | Source evidence | Status |
|---|---|---|
| Person biographies (real name, birth/death dates and places) | RockLib-V1 Person | Basic model only |
| User registration and password lifecycle | RockLib-V1 UI + ASP.NET Core Identity | Existing foundation, superseded direction |
| External OAuth login and role/claims | RockLibV2 Identity.md | Documented implementation guidance; not Credentials |
| Multiple login providers | RockLibV2 Identity.md | Extensibility intention |
| Shared Razor UI for web and MAUI | RockLibNew | Prototype |
| Offline catalog synchronization | Rockpedia sync endpoints and README | Placeholder/planned |
| Artwork processing and thumbnails | Rockpedia paths and upload placeholder | Partial/planned |
| Written reviews | Rockpedia Rating.Review | Field and UI only; not in current baseline |
| Physical collection details | Rockpedia UserCollection Format/Condition/Notes | Fields only; richer behavior not implemented |
| Compilation and other release types | Rockpedia ReleaseType enum | Data type exists; product/ranking treatment not yet defined |
| Health checks, telemetry and service defaults | RockLibV2 | Engineering infrastructure reference |

## 8. Recommended consolidation posture

- Treat Rockpedia as the source of truth for the music catalog domain, but do not preserve its current API security gaps or CRUD UI assumptions.
- Reuse the Person concept from RockLib-V1 only after extending it through explicit domain relationships and credits.
- Reuse RockLibV2 engineering patterns selectively; avoid copying its generic user model or Supabase-bound identity design.
- Keep RockLibNew's shared UI experiment as evidence, not as a mandate for MAUI.
- Implement the owner's baseline first: public encyclopedia reads, administrator-only catalog maintenance, authenticated 1–5 votes and authenticated personal album collection.
- Before implementation, settle the rating target (canonical album/single/EP vs concrete edition), define identity/authorization integration with Credentials, and design user-scoped data access.
- Do not treat reviews, biographies, physical-copy inventory, offline sync, or community contributions as first-release requirements unless explicitly approved.

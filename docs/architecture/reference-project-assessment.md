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
| [RockCatalog](https://github.com/marcosbrandi/RockCatalog) | `master` at `d4fbf8b98e532498581caff42cda0a959439a5cd` | Person/Artist membership, studio eligibility, research governance and controlled data workflows |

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
- Legacy Rating and UserCollection target Release. The current owner-approved redesign targets canonical Title for Title ratings and canonical Song for Song ratings; collection targets canonical Title. The legacy code has no Song rating model.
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


## 6. RockCatalog — music-person research and birthday-calendar system

**Inspected repository:** [marcosbrandi/RockCatalog](https://github.com/marcosbrandi/RockCatalog)  
**Ref inspected:** master at d4fbf8b98e532498581caff42cda0a959439a5cd (latest commit shown by GitHub; 2026-09-17).  
**Repository state:** private; GitHub returned only the master branch. The inspected source tree was complete.  
**Assessment status:** deep source inspection completed for the checked-in application, schema scripts, governance snapshots, representative runtime-agent snapshots, services, API, UI and tests. The live PostgreSQL database and its current rows were not queried; database contents described by repository docs/commit messages are not independently revalidated here.

### 6.1 What RockCatalog actually is

RockCatalog is not a general music-discography catalog. Its implemented product is a **birthday calendar and research/eligibility system for hard-rock musicians**. Its README describes a PostgreSQL Primary Master containing 351 people across 59 source Artists. The database is declared the sole source of truth for approved people, Artist memberships, calendar entries and agent knowledge. The Markdown calendar, JSON views and master governance/research documents were retired to backup as historical snapshots; runtime agent definitions and governed document chunks were migrated into PostgreSQL/pgvector.

The repository is a useful source for Person/Artist association, musician eligibility, research governance, evidence handling and controlled promotion workflows. It does not implement the RockPedia Title/Song/Release/Track catalog.

### 6.2 Implemented domain and persistence

The checked-in domain currently contains:

| RockCatalog concept | Implemented shape | Assessment for RockPedia |
|---|---|---|
| Artist | Guid, required Name, timestamps; unique name index | Confirms a separate Artist identity, but is intentionally minimal. RockPedia needs richer Artist/catalog identity and must not inherit name-only identity. |
| Person | Guid, Name, required BirthDate string, optional DeathDate, CountryCode, CauseOfDeath, timestamps, PersonRoles | Useful prior art for biography and one-person deduplication. Lacks BirthName/RealName, aliases, birthplace, date precision and structured provenance. |
| Membership | PersonId + ArtistId + CreatedAt; unique PersonId/ArtistId pair | Concrete many-to-many Person–Artist association. No membership period, classification, role, source or historical return-period semantics. |
| PersonRole | PersonId, RoleKey, DisplayName, optional Instrument/Notes; unique PersonId/RoleKey | A global role assigned to a Person, not a role in a particular Artist membership or a work credit. Do not conflate it with RockPedia membership roles, TitleCredit or SongCredit. |
| CalendarItem | PersonId + denormalized MonthDay (MM/DD) | Calendar projection/storage helper, not a music-catalog entity. Derive birthday views from canonical Person dates unless a measured requirement justifies denormalization. |
| ResearchSubject | Canonical subject + normalized unique LookupKey + L2/L3 status + notes | Useful research-workflow root and stable lookup key. |
| ResearchFinding | SubjectId, Kind, JSONB Payload, Status, timestamps | Flexible research/audit record, but weakly typed and not a normalized catalog model. Findings must not replace first-class Artist/Title/Song/Release/credit relationships. |
| AgentKnowledge, AgentOutput | DB-resident workflow definitions and asynchronous run output | Evidence of a database-driven agent system, not a requirement for RockPedia architecture. |

EF Core mappings in RockCatalogDbContext enforce primary/foreign keys, unique Artist name, unique Person/Artist membership, unique Person/RoleKey, and indexes for name, calendar date and research lookup. SQL schema is maintained in hand-authored scripts under tools/db; no EF Core migration files were present in the inspected tree.

Important limitations visible in the implementation:
- BirthDate and DeathDate are strings in DD/MM/YYYY format, with ??/??/???? as an unknown-date sentinel. This is project-specific, not a suitable general-purpose date model for RockPedia. Calendar date is separately stored as MM/DD; the checked-in schema does not show a database check validating real dates or consistency between the two values.
- CountryCode is documented as ISO 3166-1 alpha-2, but historical data/agent examples sometimes use UK; the ISO code for the United Kingdom is GB. Any data migration must normalize such values only after validation.
- CauseOfDeath is nullable and has an evidence rule in a validator, but the boolean hasEvidence is not a relational FK to a source record. ResearchFindings may hold evidence payloads, but the model does not enforce that connection.
- Membership is a timeless pair. It cannot represent leaving and rejoining, exact/partial membership dates, membership roles changing over time, or source-backed historical assertions.
- PersonRole is attached to Person globally. It cannot express that a person was guitarist in one Artist and vocalist in another, or that their role changed during a particular membership.
- The model has no aliases/name history, no separate solo Artist identity link, no lineup entity, no Title, Song, TitleSong, Release, Track, Recording, TitleCredit or SongCredit.
- ResearchFinding.Kind uses values such as recording, participant, exclusion and audit-result, but these are JSON research assertions, not normalized recording/credit entities.

### 6.3 Eligibility and research governance

The normative criteria snapshot (backup/CRITERIA.md, now described as database-resident rule chunks) requires both:
1. official membership in an Artist; and
2. participation in at least one officially released studio recording by that Artist.

It explicitly excludes touring-only, session, guest, occasional substitute, rehearsal/audition, demo-only, bootleg and exclusively live participation. It also defines one Person row across multiple Artist memberships, Level 2 research for solo/artist-centered projects and co-led collaborations, Level 3 for other independent Artists, and strict separation between research and promotion.

The governance workflow is:
**Research → Audit → Discussion/Review → Explicit approval → Promotion**.
Research findings do not automatically alter the Primary Master. The historical research snapshot for Steve Morse demonstrates recording-level candidate lists, participant lists, exclusions, unresolved cases and separate L2/L3 status. It is useful as an example of research discipline, but its findings are not automatically validated or imported into RockPedia.

**Compatibility with RockPedia:** the official-member + studio-recording boundary strongly aligns with the owner's explicit studio-only V1 scope for cataloging band membership. However, it must not be used as a blanket eligibility rule for all RockPedia People or credits: RockPedia also intends to catalog producers, engineers, composers, lyricists and other contributors who may have valid TitleCredit/SongCredit without being official Artist members. Membership and credits remain separate relationships. RockCatalog's Level 2/3 research taxonomy may inform future research features, but is not an accepted RockPedia product feature.

### 6.4 Agents and knowledge workflow

The README and current code distinguish two categories:
- runtime data-workflow agents, whose active definitions are stored in PostgreSQL agent_knowledge_base and executed asynchronously through AgentExecutionService; and
- code-development agents/prompts, stored as Markdown under .github/agents and .github/prompts, not exposed as runtime data workflows.

The documented active runtime set is rock-add-artist, rock-add-musician, rock-research-workflow and rock-calendar-audit. Historical Markdown snapshots in backup/agents are explicitly not live definitions. Some snapshots contain references to the retired lock agent and old file-based workflow; they must not be treated as current behavior.

The code implements a queue/hosted worker, LLM HTTP client, result validation and persisted run status/output. Knowledge entries are chunked and SHA-256 hashed; the C# KnowledgeTool replaced earlier Python ingestion tooling. The API exposes knowledge reads and a conditional/key-protected write path. This demonstrates useful patterns for controlled research automation, validation, explicit promotion gates and auditability. It also adds substantial operational complexity (pgvector, DB-resident agent definitions, queue/worker, LLM configuration, content hashing and governance APIs). RockPedia should adopt only a concrete user-facing workflow need, not this infrastructure wholesale.

### 6.5 Application architecture and UI

The inspected solution uses .NET 10 / C# (principal projects target net10.0), Minimal API, Blazor WebAssembly, EF Core with PostgreSQL, Aspire AppHost and separate Domain, Application, Infrastructure, Services, API, Client and MCP projects. Query request/response records are separated from EF entities. Feature-specific query services project results into DTOs. This is useful prior implementation evidence, but the target RockPedia baseline remains .NET 11 / C# 15, Clean Architecture + Vertical Slices, a modular monolith, lightweight CQRS and direct handler invocation.

Implementation caveats worth remembering:
- SearchQueryService loads all People into memory before filtering, then performs additional membership/Artist queries; this is not a pattern to copy for a growing catalog.
- ArtistQueryService materializes Artists and counts memberships per Artist; the query shape risks N+1 database round trips.
- Membership filtering uses StringComparison.OrdinalIgnoreCase in a LINQ-to-EF query; provider translation must be verified rather than assumed.
- API CORS origins are hard-coded to local ports. No consumer authentication/authorization integration is visible in the inspected API startup; the knowledge write endpoint's API-key/If-Match gate is a narrow API-specific mechanism, not a substitute for Auth-Gateway.
- The client has a manually maintained country-code-to-label dictionary, which is incomplete and contains UK rather than ISO GB in its sample values.
- Person detail uses several focused queries and DTO projection, a reasonable simple pattern; Search is less efficient.
- Tests use EF Core InMemory for service-level persistence behavior. This does not prove PostgreSQL-specific constraints, SQL translation or runtime behavior.
- The latest repository commit message reports a successful build (0 errors/0 warnings), 83 passing tests and a 149-row/zero-drift knowledge-base verification on 2026-09-17. These are commit-reported validation results, not a CI workflow result. The current repository tree contains no .github/workflows files; README still says 64 tests, so that count is stale relative to the latest commit report.
- The checked-in database is described as the source of truth, but its live PostgreSQL contents were not available to this source inspection. GitHub source snapshots and commit reports must not be presented as a fresh database audit.

### 6.6 Reuse and non-reuse decisions for RockPedia

| Area | RockCatalog contribution | RockPedia disposition |
|---|---|---|
| Artist/Person separation | Concrete distinct tables and identities | **Preserve/refine.** Already part of the RockPedia domain baseline. |
| Person ↔ Artist membership | Unique many-to-many pair | **Preserve concept, refine schema.** RockPedia needs historical periods, role context and provenance as required; do not copy timeless pair as final model. |
| Person role | Global PersonRole vocabulary | **Do not equate with membership roles or credits.** Evidence that a controlled role vocabulary was explored; refine roles by relationship/target. |
| Studio eligibility | Official member + released studio recording | **Align selectively.** Applies to official band/project membership assertions, not all contributor credits. V1 live material remains deferred. |
| One canonical Person across Artists | Explicit deduplication rule | **Preserve.** Fits the Person identity model and many-to-many membership direction. |
| L2/L3 research | Status per research subject and findings | **Candidate future capability.** No current product adoption. |
| Source evidence and audit | URL/access date and discrepancy logging in research workflow | **Preserve principle; improve structure.** Prefer explicit provenance/source records or strongly typed evidence contracts over unvalidated JSON-only payloads. |
| Approval-gated promotion | Research/audit/review/owner approval | **Candidate governance pattern.** Apply to admin catalog changes only if needed; do not import its database agent architecture. |
| CalendarEntry denormalization | Stored MM/DD calendar row | **Do not adopt by default.** Derive from Person birth date unless performance evidence says otherwise. |
| DB-resident agents/pgvector | AgentKnowledge, AgentOutput, MCP and KnowledgeTool | **Defer/reject as default architecture.** Not part of accepted RockPedia architecture; consider only after a specific agent workflow is approved. |
| .NET 10 layered solution | Minimal API, Blazor WASM, Aspire, EF Core | **Use as historical implementation reference only.** RockPedia's accepted target is .NET 11/C# 15 and its current solution boundaries. |
| Search/query implementation | EF Core query services and DTOs | **Reuse the projection concept, not inefficient query shapes.** Prefer server-side filtered/paged queries and explicit SQL/provider validation. |

### 6.7 Source inventory inspected

Principal files inspected in master:
- Repository/governance: README.md, MEMORY.MD, RULES.md, AGENTS.md, .github/copilot-instructions.md, governance/BIRTHDAY-CALENDAR-GOD.md, backup/CRITERIA.md, backup/RESEARCH-DEEP.md and backup/HISTORY.md.
- Domain/persistence: RockCatalog.Domain entities Artist, Person, PersonArtistMembership, PersonRole, CalendarEntry, Research and AgentEntities; RockCatalogDbContext, service registration, MusicianQueryRepository, and SQL scripts 001_calendar_tables.sql, 001_agent_knowledge_base.sql, 002_name_keyed_locks_pendencies_research.sql, 003_agent_name_keys.sql and person_domain_schema_migration.sql.
- Application/API/UI: representative query records and services for Artists, People, Musicians, Search and Calendar; API endpoint maps and Program.cs; Blazor Person detail, Artist member, Search and Calendar pages; Aspire AppHost.
- Workflow/validation: representative archived agent snapshots, AgentExecutionService, AgentResultValidator, KnowledgeService, ResearchMigrationService, and People/Search/Calendar service tests.
- Project files confirmed the .NET 10 target and EF Core InMemory test provider.

This is a deep review of the relevant current source surface, not an exhaustive audit of every archived plan, all 149 knowledge-base rows, every research finding or the live PostgreSQL database. Recheck the live RockCatalog ref before using these findings in a future implementation task.


### 6.8 Owner clarification — RockCatalog as the default intelligent-ingestion reference

The owner clarified that RockCatalog's most important contribution to RockPedia is **the criteria-driven way new Artists and People are researched, validated and prepared for inclusion**, not merely its Person/Artist schema. RockPedia must not treat ordinary CRUD forms as the default onboarding mechanism. The default input paradigm for canonical catalog data is intelligent, criteria-driven ingestion: the administrator defines the target and criteria; the system researches candidates, checks existing canonical data and duplicates, validates evidence and eligibility, prepares a reviewable proposal, and promotes approved changes through a controlled application workflow.

RockCatalog is therefore the principal reference for this ingestion capability. Its Artist-level orchestration, Person-level research, separate audit workflow, structured outputs, server-side schema validation, duplicate checks and explicit approval before Primary Master promotion are the key concepts to study and adapt.

This direction is not limited to Artist/Person forever. The same paradigm should be considered the default for future Title, Song, credit, membership and related catalog ingestion, with criteria appropriate to each workflow. CRUD remains useful for targeted corrections and exceptional maintenance, but is not the main path for adding catalog data.

Important boundaries:
- RockCatalog's official-member + officially released studio-recording criterion informs Artist membership eligibility in RockPedia's approved studio-only V1 scope. It does not exclude non-member contributors such as producers, engineers, composers or lyricists from Person records and TitleCredit/SongCredit.
- Research is not approval; the default governance direction separates research, validation, proposal, approval, canonical promotion and post-promotion audit.
- Criteria must be explicit, inspectable and reusable; they should not live only as opaque agent prompt text.
- Research evidence, confidence, conflicts, duplicate decisions and exact proposed changes must be reviewable and traceable.
- Agent output must be schema-validated; research execution must not write directly to canonical tables. Promotion is a separate authorized, idempotent application operation.
- This does not mean copying RockCatalog's .NET 10 implementation, DB-resident prompts, pgvector, queue/worker, JSONB research model or birthday-calendar-specific domain.

The owner-approved direction and the open technical design questions are recorded in `docs/architecture/intelligent-catalog-ingestion.md`. This is a product/architecture direction, not implementation authorization: no ingestion entities, migrations, endpoints, agent runtime, queue or UI have been created.


## 7. Domain-design consequences from the Person/Role/credit review (2026-12-06)

The focused review of RockLib-V1 and RockCatalog supports the following RockPedia refinements:

- RockLib-V1's Person is only a basic human/biography record (Name, RealName, BirthDate, BirthPlace, DeathPlace). It does not supply membership, Line-up or credit behavior. RockPedia's accepted BirthName + optional individual Artist link is a semantic refinement, not a direct field copy.
- RockCatalog's PersonArtistMembership is an atemporal PersonId/ArtistId pair. It establishes association but cannot describe historical formations or returns. Its PersonRole entity attaches roles globally to a Person, so it does not preserve the context in which a role was performed.
- RockPedia's owner-approved Line-up concept creates a better contextual boundary: LineUpMember identifies a Person in an Artist formation; LineUpMemberRole suggests that Person's role in that formation; TitleCredit and SongCredit record actual work contributions separately.
- Recommended direction is to derive official Artist membership through LineUpMember and avoid a duplicate direct ArtistMembership table, subject to owner confirmation. Guest/session contributors may receive work credits without becoming Line-up members.
- Role should be a reusable definition referenced from contextual associations, not a permanent Person attribute. This preserves the useful canonical Role vocabulary idea while refining RockCatalog's global PersonRole limitation.
- No Person, membership, Role or credit persistence was implemented in either source comparison or RockPedia as part of this review.

This is a design recommendation, not an approved schema. See [Person, Artist Membership, Line-ups, Roles and Credits](artist-membership-and-credits.md).


### 6.9 Owner clarification — intelligent ingestion sequencing (2026-12-06)

The owner subsequently clarified the delivery sequence for the intelligent-ingestion direction described in section 6.8. The strategic direction remains accepted, but implementation is deferred until the product/domain model, database and application architecture, UI and conventional CRUD operations are complete and the application is operational for CRUD.

The required order is: close the domain; define persistence, API/contracts and technical architecture; define UI/workflows; implement and validate conventional CRUD; then design and implement criteria-driven intelligent ingestion using RockCatalog as the principal conceptual reference.

This later clarification supersedes any interpretation of section 6.8 as authorization to implement ingestion before CRUD is operational. Until that future phase, no ingestion entities, migrations, endpoints, agents, queues, proposal stores or UI should be introduced, and the core schema must not be constrained by speculative ingestion mechanics. RockCatalog remains mandatory reference material for that future design, not a reason to start the capability now.


### Legacy Rockpedia — Genre enum recheck (2026-12-06)

The live legacy `master` tree at `59385ba709e2c174f0254b5de54997b30b2c2c23` contains `src/Rockpedia.Shared.Models/Enums/Genre.cs` (blob `96391dc70fce2d7dd1f233ab8c63ac2b6b8f86f6`). Its enum values are Rock, HeavyMetal, Punk, Alternative, Grunge, Progressive, Classic, Hard, Blues, Jazz and Other. This is an existing legacy classification, but the short/ambiguous values (Classic, Hard, Progressive) and compile-time enum constraint are not suitable as the target extensible catalog vocabulary. The new design preserves the concept while using canonical Genre records and explicit many-to-many associations. No corresponding Title/Song genre implementation was found in the inspected RockCatalog domain; it remains a calendar/research domain rather than a discography reference.


## 9. Source and Evidence prior art — focused recheck (2026-12-06)

RockCatalog's current `ResearchFinding` is implemented as `SubjectId + Kind + JSONB Payload + Status` (`src/RockCatalog.Domain/Entities/Research.cs`, blob `9c4cba25929d76f1577efdd08ebdf75cdc7e9afa`). Its checked-in research-result examples preserve source references, access dates, claim summaries, contradictory claims and explicit unresolved/review states. This is valuable prior art for traceability and editorial conflict handling.

However, RockCatalog's canonical research finding is not a strongly typed FK to a LineUp, LineUpMember, TitleCredit or SongCredit. Its membership remains an atemporal PersonId/ArtistId pair with no date, role or source FK. Legacy Rockpedia and RockLib-V1 do not provide a structured source/evidence model for the relevant historical and credit assertions. No inspected reference project provides a complete relational model for these RockPedia requirements.

**Disposition:** preserve RockCatalog's evidence-backed research and conflict-review principles, but do not copy its JSONB finding as canonical domain provenance or introduce its agent/queue infrastructure in the current phase. RockPedia's recommended direction is reusable Source + claim-specific Evidence + typed FK-backed assertion associations, as detailed in [Source and Evidence model](source-evidence-model.md). This remains a proposal, not an approved schema or implementation.

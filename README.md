![Rockpedia](assets/Rockpedia-logo2.png)

# Rockpedia

Rockpedia is an encyclopedia of rock — discographies of Classic Rock, Hard Rock and Heavy Metal bands — not a new-releases catalog. The current application is built on .NET 11, Blazor WebAssembly, MudBlazor and PostgreSQL; older setup guides and implementation snapshots are historical references, not the current product target.

## Start here — current state

**[Project Status](docs/project-status.md) is the single current-state entry point** for this repository: audit state, documented `master` baseline, percentages, owner priority and next step. Read it before the roadmap, project memory or any audit document. Audit documents under `docs/audit/` are closed historical snapshots (audit closed 2026-12-31), not current state.

- Audit: **closed** (2026-12-31); roadmap, code, documentation and memory synchronized.
- Snapshot date: 2027-01-02. Documented baseline: `master` at `f4d53a9` (PR #195, Home Search tab). This is a dated snapshot baseline, not the current `master` tip: it records the `master` commit observed on the snapshot date, before the change carrying this note, so it lags the live tip by at least that change's merge commit. Context recovery must fetch the live `master` SHA separately and never treat this baseline as the current tip. The consistency check verifies it is a real ancestor of `HEAD` (and, on pull requests, exactly the base `master` tip at PR time), so it can never point at a nonexistent or divergent commit.
- Overall progress: **55.3% (130 / 235)**, all Phases 0–9 included.
- Owner priority: UI skeleton with design/layout and basic navigation/forms working first; dashboard only after basic UI works.
- Latest integrated UI delivery: PR [#195](https://github.com/marcosbrandi/Rockpedia/pull/195), squash merge `f4d53a9bcf88544801641d4b66677d27a5bac8e5`; exact-SHA post-merge validation [run #53296528843](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528843), drift/consistency [run #53296528819](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296528819), and governed source-branch cleanup [run #53296983059](https://github.com/marcosbrandi/Rockpedia/actions/runs/53296983059) succeeded. Search is now the Home-level Search tab; header and legacy `/search` links preserve the query, and dashboard data/live updates remain inactive while Search is selected. UI-04 type filtering/counts remain integrated by PR #194.

## Project progress overview

Percentages were recomputed on 2027-01-02 under the adopted Repo-Governance v1.5.0 equal-weight method (Completed = 1, Partial = 0.5, Pending = 0; Parked excluded), counting each atomic criterion exactly once in exactly one phase. **All Phases 0–9 are included.** Undecided owner scope counts as Pending decision criteria. The interim 66.5% (82.5/124) and closed-denominator subtotal 71.1% (77.5/109) are superseded. See the roadmap recomputation register for every counted criterion.

| Phase | Progress |
|---|---:|
| Technical foundation and architecture | 89.3% (12.5 / 14) |
| Main catalog and administrative CRUD | 77.4% (41 / 53) |
| Sources, evidence and reference data | 45.8% (5.5 / 12) |
| Images and media | 66.7% (4 / 6) |
| Query, search and navigation | 72.5% (14.5 / 20) |
| Collection, ratings and user participation | 46.9% (7.5 / 16) |
| Dashboard and statistics | 63.2% (21.5 / 34) |
| Intelligent ingestion and agents | 60.5% (11.5 / 19) |
| External integrations | 27.5% (5.5 / 20) |
| Security, runtime and production | 18.3% (7.5 / 41) |
| **Overall (all Phases 0–9)** | **55.7% (131 / 235)** |

## Current capabilities

The following capabilities are implemented on the canonical `master` branch. Their presence does not imply that every workflow has completed browser/runtime validation or that production deployment is ready.

- Admin-managed catalog records for Artists, People, Titles, Songs, Releases, Recordings, line-ups, credits and related reference catalogs, including Artist.Type (`Band`/`SoloArtist`/`Project`), deleted Artist/Person alias recovery, and Person activity-period editing (RP-001.01–.04).
- Single tabbed wireframe: main tabs Home (Dashboard), Artist, Person, Title, Song and Search, plus an Admin-only Agents tab; Artist/Person/Title/Song detail pages use their approved detail tabs with role-based empty-tab visibility. Search now renders in the Home-level Search tab (UI-03), with query preservation from the header and legacy `/search` links; entity-type filtering and per-group counts are also available (UI-04).
- Public catalog navigation with grouped global search, entity-type filtering and per-group counts, paginated lists, Artist/Person/Line-up Discography and Songbook views.
- Catalog provenance through Sources, typed Evidence and bibliographic References.
- Catalog image upload, primary-image selection and multi-image galleries.
- Dashboard aggregates, rankings, genre filters and live invalidation through the exclusive SSE + HTTP architecture.
- Ratings, personal collection and community-interaction foundations. Auth-Gateway supplies authentication and validated OIDC identity only; Rockpedia resolves its local profiles and exclusively enforces Rockpedia roles, permissions and resource ownership. Persisted local-role and complete identity-to-authorization flows remain incomplete in Rockpedia.
- Initial agent definitions, research files and review-oriented ingestion foundations. The complete governed proposal/approval/promotion workflow and AI-Gateway runtime integration remain pending.

See the [detailed project roadmap](docs/project-roadmap.md) for acceptance criteria, verified gaps, dependencies and current execution status.

---

## Repository language policy

All code, comments, documentation, roadmaps, project memory, commit messages, issues and pull requests in this repository must be written in English. Conversation language is independent of repository language. Explicitly localized user-facing content and proper names are exceptions.

## Current architecture

The accepted target is documented in [Target architecture](docs/architecture/target-architecture.md).

- .NET 11 / C# 15.
- ASP.NET Core Minimal API.
- PostgreSQL with Entity Framework Core.
- Blazor WebAssembly.
- MudBlazor as the UI component standard.
- An expandable, filterable statistics dashboard as the Home tab in the single tabbed wireframe, with drill-down to catalog records as the approved target; current drill-down/filter/chart gaps are tracked as DASH-01–DASH-12 in the roadmap.
- Server-Sent Events (SSE) is the exclusive approved transport for server-to-browser live updates; HTTP remains authoritative for commands and reads. SignalR is rejected and has been removed from Rockpedia's dashboard implementation.
- Clean Architecture dependency boundaries and vertical slices.
- Auth-Gateway as the shared authentication and OIDC identity platform; Rockpedia owns its local roles, permissions and authorization.
- AI-Gateway as the shared AI capability service used by Rockpedia-specific intelligent agents.
- MusicHub as an independent music-provider discovery service, supplying provider availability and external links for catalog Songs.
- Sentinel as a future monitoring/integration service for selected Title and Release data; not yet integrated.
- No custom JavaScript by default.
- Docker + .NET Aspire for all local development workloads.

HML and PRD hosting, domains, reverse proxy, TLS, registry, CI/CD and deployment topology are intentionally deferred to the shared architecture across the related projects.

## Project ecosystem and integrations

Rockpedia is an independent product within a broader ecosystem of cooperating services. Each repository has its own scope, roadmap and release authority. The relationships below describe intended responsibilities; they do not imply that every integration is already implemented or that one project governs another.

| Project | Relationship to Rockpedia | Responsibility and boundary | Status |
|---|---|---|---|
| [Repo-Governance](https://github.com/marcosbrandi/Repo-Governance) | Shared process governance | Defines reusable repository-management processes such as roadmap maintenance, branch lifecycle, validation evidence and release publication. It does not own Rockpedia's product scope, architecture, technical standards, priorities or release decisions. | v1.5.0 adopted at commit [`40defd73`](https://github.com/marcosbrandi/Repo-Governance/tree/40defd73fb4fbb11e5aa0f53969fd5989dab745b). |
| [Auth-Gateway](https://github.com/marcosbrandi/Auth-Gateway) | Identity provider | Central authentication and OIDC identity platform. Rockpedia consumes validated identity (`iss`, `sub`) from Auth-Gateway; Rockpedia independently resolves its local profile and enforces its own roles, permissions and catalog rules. Auth-Gateway does not assign or authorize Rockpedia roles. | Architecture and contract defined; runtime integration pending. |
| [AI-Gateway](https://github.com/marcosbrandi/AI-Gateway) | AI infrastructure provider | Supplies AI capabilities to Rockpedia's own intelligent catalog-ingestion agents. Agent criteria, catalog governance, research workflow and approval remain Rockpedia responsibilities. AI-Gateway is not the owner of Rockpedia's domain or catalog. | Integration and runtime orchestration pending. |
| [MusicHub](https://github.com/marcosbrandi/MusicHub) | Music discovery/provider service | Deterministically discovers music providers and external destinations for Songs. Rockpedia retains its canonical catalog and presents provider links; MusicHub does not own Rockpedia records, user collections or playback. | Independent project; consumer contract, external ID mapping and Rockpedia UI integration pending. |
| [Sentinel](https://github.com/marcosbrandi/Sentinel) | Future monitoring integration | Intended to monitor selected Title and Release information and report relevant changes to Rockpedia. | Future direction only; contract and integration not implemented. |

### Shared ecosystem principles

- These projects are independently scoped and maintained. A shared ecosystem does not make one repository the governance authority for another.
- Integration contracts, versions, dependencies and operational decisions must be explicit and coordinated by the respective project owners.
- Rockpedia remains the system of record for its canonical rock catalog, catalog evidence, user collections, ratings and community interactions.
- Authentication is delegated to Auth-Gateway; Rockpedia still enforces its own Admin/User/Visitor permissions and resource ownership.
- AI-Gateway provides AI infrastructure only. Rockpedia owns agent criteria, prompts, research policy, proposal review and final approval.
- MusicHub is a deterministic discovery integration, not an AI agent, streaming player, playlist manager or personal music library.
- Sentinel is not a current dependency and must not be represented as an implemented integration.
- Shared HML/PRD hosting, domains, TLS, reverse proxy, registry, CI/CD and observability are coordinated across the relevant projects; each project's functional scope and release decisions remain independent.

### Historical reference repositories

- [RockCatalog](https://github.com/marcosbrandi/RockCatalog) is a historical reference repository, not an active Rockpedia ecosystem component, dependency, integration partner or source of governance authority. Its prior research and catalog-workflow concepts may be consulted as reference material when relevant; Rockpedia owns its implementation and domain decisions.

## Logo and brand assets

The Rockpedia logo and image assets are available under `assets/` on the canonical `master` branch:

- `assets/Rockpedia-logo2.png` — main logo (current): black Les Paul guitar with gold trim, horizontal, with metallic `ROCKPEDIA` lettering under the neck; also used by the web app (`src/Rockpedia.Web/wwwroot/logo.png`).
- `assets/Rockpedia-logo.png` — alternate logo variant.
- `assets/rockpedia-icon-1024.png` — square icon, guitar only.
- `assets/rockpedia-favicon-512.png` — favicon.

## Local development

The supported development workflow is Docker + .NET Aspire, with GitHub Actions for routine build/test validation. GitHub Codespaces is reserved for occasional runtime, integration and visual checks.

- [GitHub Codespaces setup guide](docs/development/github-codespaces.md) — deferred, on-demand shared workspace for Rockpedia, Auth-Gateway, MusicHub and AI-Gateway, with repository-scoped permissions.
- [Docker + Aspire development guide](docs/development/docker-aspire.md) — canonical Rockpedia service orchestration and runtime validation.

GitHub Codespaces remains a deferred, occasional workspace option because of free-tier compute and storage limits. The multi-repository setup is not the default development workflow and should not be treated as a validated runtime environment. Use the Docker + Aspire guide for the supported local workflow.

The Aspire AppHost and Dockerfiles are an initial development scaffold. Local development uses Aspire only; the legacy `docker-compose.local.yml` was removed. The scaffold is development-only: the AppHost currently forces the API into the Development environment, where temporary Development-only actor/test paths may allow unauthenticated mutations. Replace this scaffolding with Auth-Gateway authentication and Rockpedia-owned local role/permission enforcement; the authorization rules themselves belong to Rockpedia and must not vary by Development/Testing/Production. Do not promote this configuration to HML/PRD. GitHub Actions build and test results are evidence for the exact commits on which they ran; they do not establish a successful local Aspire/browser/API/PostgreSQL runtime cycle. Check the repository's current Actions runs for the commit being reviewed. Container startup, browser/API routing, PostgreSQL readiness and persistence after restart remain part of the local validation gate.

## Domain decision authority

The working **Document of Truth** for domain decisions is [Domain closure and owner decision register](docs/architecture/domain-closure-proposal.md). It records the owner-approved decisions (Q1–Q11, P1-A to P1-D, P2-13 to P2-18 and the step-3 domain decisions, approved 2026-12-11/2026-12-12) and takes precedence over older conflicting proposals, which are retained as marked history.

The core product rule is **Admin-only shared catalog maintenance**. `User` does not create or edit shared catalog records; authenticated users may use only the previously approved personal/community capabilities (ratings, collections and private observations, public comments, and catalog-information reports). `Visitor` is anonymous and read-only. Comment moderation and report review are separate from catalog publication/approval.

The implementation gate is partially released: construction may proceed in owner-approved vertical slices, with green CI required before each merge and without depending on the owner's local machine. Authentication/protected writes, final local validation, Auth-Gateway runtime validation, HML/PRD and delivery remain grouped into the final phase after application construction. See [`PROJECT_MEMORY.md`](PROJECT_MEMORY.md) for the detailed gates and current status.

## Repository structure

- `src/Rockpedia.AppHost`: local Aspire orchestration.
- `src/Rockpedia.Api`: ASP.NET Core Minimal API.
- `src/Rockpedia.Domain` / `src/Rockpedia.Application` / `src/Rockpedia.Infrastructure`: domain model, use cases, and EF Core/PostgreSQL persistence.
- `src/Rockpedia.Web`: Blazor WebAssembly client.
- `src/Rockpedia.Shared.Models`: shared model types.
- `src/Rockpedia.Shared.UI`: reusable Razor components.
- `docs/architecture`: target architecture, domain model and contracts.
- [Detailed project roadmap](docs/project-roadmap.md): active phases, atomic acceptance criteria, status and evidence.
- [Project history](docs/project-history.md): dated milestones, completed deliveries and validation records.
- [Architecture documentation index](docs/architecture/README.md): architecture, domain model and contracts.
- [Docker + Aspire development guide](docs/development/docker-aspire.md): canonical local development entry point.
- `docs/decisions/ADR-006-live-ui-updates-sse.md`: accepted ecosystem-wide SSE-only live-update decision.
- `docs/architecture/reference-project-assessment.md`: source inventory and assessment of the owner-supplied reference projects.
- `docs/architecture/source-evidence-model.md`: administrator-curated bibliographic Sources and typed Evidence provenance for catalog assertions; persistence/provenance design owner-approved in step 3 (3.1, 2026-12-12).
- `docs/architecture/title-format-song-model.md`: historical/superseded TitleFormat model, replaced by ReleaseFormat/ReleaseMedium/TitleSong (owner decision 2026-12-08); retained as history only.
- `docs/architecture/genre-classification.md`: optional, multi-valued controlled Genre tags for Titles and Songs; taxonomy owner-approved in step 3 (3.3, 2026-12-12).
- `docs/architecture/catalog-search-and-rankings.md`: composable Genre-filtered catalog queries and Dashboard Top 10 Artist/Title/Song ranking semantics.
- `docs/architecture/discography-and-songbook.md`: Discography and Songbook query semantics for Artists, People and Line-ups.
- `docs/architecture/intelligent-catalog-ingestion.md`: owner-approved direction for criteria-driven intelligent ingestion. The agent-definition/ingestion foundation is implemented on master (PRs #27–#28); the complete governed workflow and AI-Gateway runtime integration remain pending (roadmap Phase 7).
- `docs/decisions`: accepted and proposed architecture decisions.
- `docs/development`: development workflows.

## Important boundaries

- Rockpedia owns its catalog, local application profile, roles, permissions and user data.
- Auth-Gateway owns central authentication and OIDC identity.
- Rockpedia must not implement a parallel local password/login system.
- Each application owns its database, schema and migrations, even when development infrastructure shares one PostgreSQL server.
- Do not apply migrations to production automatically.
- Do not infer production hosting decisions from local Docker/Aspire configuration.

### Future Sentinel integration

Sentinel is planned as a future Rockpedia feature while remaining an independently developed project for now. The planned monitoring targets are exclusively catalog `Title` and `Release`; there will be no direct monitoring target for `Artist`, `Person` or `Song`. Rockpedia remains the owner of catalog records and identifiers, while Sentinel owns its monitoring domain and marketplace data. The technical contract, identifier mapping, lifecycle synchronization, UI, API scopes, rate limits and webhooks remain to be designed. No technical integration is implemented or implied by this decision.

## Legacy material

Older setup guides and code may refer to .NET 10, Supabase, GitHub Pages, Visual Studio startup profiles or Docker Compose. Those are historical artifacts, not the accepted target. Root-level files `STATUS.md`, `IMPLEMENTATION_SUMMARY.md`, `QUICKSTART.md`, `QUICK_START.md` and `Rockpedia — Complete Implementation.md` are explicitly marked as superseded historical snapshots. The original versions remain available in Git history.

## Persistent project memory

The repository-wide working memory is [`PROJECT_MEMORY.md`](PROJECT_MEMORY.md). It records the state of all relevant branches, exact heads, open PRs, verified CI evidence, unresolved product/architecture decisions and next gates. It must be updated from whichever branch is under development, not only from the default branch. The mandatory preflight, synchronization and closeout rules are in [`AGENTS.md`](AGENTS.md).

### Current catalog domain authority

The current owner-approved recording-aware model and the supersession of older TitleFormat/TitleFormatSong proposals are recorded in [the domain decision register](docs/architecture/domain-closure-proposal.md). Treat older conflicting sections in linked design documents as historical proposals, not implementation instructions.

The shared catalog uses Admin-managed Draft, Published and Archived states. Only Admin maintains shared catalog records. User comments/reports/ratings/collections are separate resources; comment moderation and report review are not editorial approval and never directly edit or publish catalog records. Exact lifecycle transitions and Draft/Archived public visibility are owner-approved (P2-13 and P2-18, 2026-12-12); see the domain decision register.


### PostgreSQL integration coverage

RP-001.7 adds real PostgreSQL coverage for Role/RoleAlias, Genre/GenreAlias and TitleSong constraints and restoration conflicts (PRs #96 and #97). Exact-head PR CI and post-merge master CI both passed; Issue #80 is closed. See the [project roadmap](docs/project-roadmap.md) and [persistent project memory](PROJECT_MEMORY.md).

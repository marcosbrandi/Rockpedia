# Rockpedia

Rockpedia is a rock-music knowledge and release catalog. This repository is undergoing a deliberate architectural redesign; legacy implementation material is retained only as reference and must not be mistaken for the current target.

## Current architecture

The accepted target is documented in [Target architecture](docs/architecture/target-architecture.md).

- .NET 11 / C# 15.
- ASP.NET Core Minimal API.
- PostgreSQL with Entity Framework Core.
- Blazor WebAssembly.
- MudBlazor as the UI component standard.
- An expandable, filterable statistics dashboard as the home page, with drill-down to catalog records.
- Clean Architecture dependency boundaries and vertical slices.
- Auth-Gateway as the external identity platform.
- No custom JavaScript by default.
- Docker + .NET Aspire for all local development workloads.

HML and PRD hosting, domains, reverse proxy, TLS, registry, CI/CD and deployment topology are intentionally deferred to the shared architecture across the related projects.

## Logo and brand assets

During the MudBlazor UI development phase, the Rockpedia logo and images are already available in the repository, on the `main` and `master` branches under `assets/`:

- `assets/rockpedia-logo-final.png` — main logo: black Les Paul guitar, horizontal, with `ROCKPEDIA` in stone-carved lettering under the neck.
- `assets/rockpedia-icon-1024.png` — square icon, guitar only.
- `assets/rockpedia-favicon-512.png` — favicon.

Note: these files are not yet on this branch (`foundation/architecture`); use the `main` branch paths, e.g. https://github.com/marcosbrandi/Rockpedia/blob/main/assets/rockpedia-logo-final.png, until they are merged here.

## Local development

See [Docker + Aspire development guide](docs/development/docker-aspire.md).

The Aspire AppHost and Dockerfiles are an initial development scaffold. GitHub Actions run [#25](https://github.com/marcosbrandi/RockPedia/actions/runs/47653062694) passed on exact commit `95914f5c2dd3e5388037103bad02433b587fb3d9`: API, Web and AppHost .NET builds and both API/Web Docker image builds succeeded. This is build-only evidence. Container startup, browser/API routing, PostgreSQL runtime readiness and persistence still require the final local validation described in the development guide.

## Domain decision authority

The working **Document of Truth** for domain decisions is [Domain closure and owner decision register](docs/architecture/domain-closure-proposal.md). It distinguishes owner-approved rules from recommendations and pending decisions. The latest owner decision register takes precedence over older conflicting proposals; unresolved document contradictions are explicitly listed as implementation blockers. Do not treat a Draft PR or a proposed relational model as implementation approval.

The core product rule is **Admin-only shared catalog maintenance**. `User` does not create or edit shared catalog records; authenticated users may use only the previously approved personal/community capabilities (ratings, collections and private observations, public comments, and catalog-information reports). `Visitor` is anonymous and read-only. Comment moderation and report review are separate from catalog publication/approval.

## Repository structure

- `src/Rockpedia.AppHost`: local Aspire orchestration.
- `src/Rockpedia.Api`: ASP.NET Core API and persistence.
- `src/Rockpedia.Web`: Blazor WebAssembly client.
- `src/Rockpedia.Shared.Models`: shared model types.
- `src/Rockpedia.Shared.UI`: reusable Razor components.
- `docs/architecture`: target architecture, domain model and contracts.
- `docs/architecture/reference-project-assessment.md`: source inventory and assessment of the owner-supplied reference projects.
- `docs/architecture/source-evidence-model.md`: administrator-curated bibliographic Sources and typed Evidence provenance for catalog assertions; exact persistence design remains open.
- `docs/architecture/intelligent-catalog-ingestion.md`: future administrator-operated, criteria-driven catalog ingestion; normative criteria are version-controlled Markdown maintained only by Administrators.
- `docs/architecture/title-format-song-model.md`: format-specific Song membership and the distinction between TitleFormatSong and edition-specific Release Tracks.
- `docs/architecture/genre-classification.md`: optional, multi-valued controlled Genre tags for Titles; Song tagging remains an open decision.
- `docs/architecture/catalog-search-and-rankings.md`: composable Genre-filtered catalog queries and Dashboard Top 10 Artist/Title/Song ranking semantics.
- `docs/architecture/discography-and-songbook.md`: Discography and Songbook query semantics for Artists, People and Line-ups.
- `docs/architecture/intelligent-catalog-ingestion.md`: owner-approved future direction for criteria-driven intelligent ingestion. Its implementation is explicitly deferred until the domain, database, UI and conventional CRUD application are complete and operational.
- `docs/decisions`: accepted and proposed architecture decisions.
- `docs/development`: development workflows.

## Important boundaries

- Rockpedia owns its catalog, local application profile, roles, permissions and user data.
- Auth-Gateway owns central authentication and OIDC identity.
- Rockpedia must not implement a parallel local password/login system.
- Each application owns its database, schema and migrations, even when development infrastructure shares one PostgreSQL server.
- Do not apply migrations to production automatically.
- Do not infer production hosting decisions from local Docker/Aspire configuration.

## Legacy material

Older setup guides and code may refer to .NET 10, Supabase, GitHub Pages, Visual Studio startup profiles or Docker Compose. Those are historical artifacts, not the accepted target. Root-level files `STATUS.md`, `IMPLEMENTATION_SUMMARY.md`, `QUICKSTART.md`, `QUICK_START.md` and `Rockpedia — Complete Implementation.md` are explicitly marked as superseded historical snapshots. The original versions remain available in Git history.

## Persistent project memory

The repository-wide working memory is [`PROJECT_MEMORY.md`](PROJECT_MEMORY.md). It records the state of all relevant branches, exact heads, open PRs, verified CI evidence, unresolved product/architecture decisions and next gates. It must be updated from whichever branch is under development, not only from the default branch. The mandatory preflight, synchronization and closeout rules are in [`AGENTS.md`](AGENTS.md).

### Current catalog domain authority

The current owner-approved recording-aware model and the supersession of older TitleFormat/TitleFormatSong proposals are recorded in [the domain decision register](docs/architecture/domain-closure-proposal.md). Treat older conflicting sections in linked design documents as historical proposals, not implementation instructions.

The shared catalog uses Admin-managed Draft, Published and Archived states. Only Admin maintains shared catalog records. User comments/reports/ratings/collections are separate resources; comment moderation and report review are not editorial approval and never directly edit or publish catalog records. Exact lifecycle transitions and Draft/Archived public visibility remain pending.

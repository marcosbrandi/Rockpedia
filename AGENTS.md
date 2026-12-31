# Rockpedia repository agent instructions

The canonical repository-wide project memory is `PROJECT_MEMORY.md`. It belongs to the repository, not to one branch. It must describe the state of all relevant branches and clearly separate branch-local work from integrated/default-branch state.

## Mandatory cross-repository memory consultation

Auth-Gateway and Rockpedia are coupled projects. Before **every task or continuation** in either repository, consult the latest repository-wide `PROJECT_MEMORY.md` in the other repository as well as the current repository's memory. Do not rely only on a prior conversation summary or an old copy.

- When working in **Rockpedia**, read the latest Auth-Gateway `PROJECT_MEMORY.md` first, then Rockpedia's. Verify live branch heads, relevant implementation branches, open PRs and exact-SHA CI evidence before making assumptions about identity, OIDC, client registration, BFF, sessions, refresh, cookies or logout.
- When working in **Auth-Gateway** on any consumer-facing contract or behavior, read the latest Rockpedia `PROJECT_MEMORY.md` too; verify its current integration needs and implementation state.
- Treat each repository's memory as the authoritative evolving handoff for that repository, but verify material claims against live GitHub branches, files, PRs and CI. Distinguish proposed/design-only, implemented, tested, integrated and production-ready states.
- If a change affects a shared contract or integration decision, update the relevant memory and documentation in **both repositories**, on their owning development branches, with explicit branch targets and current SHAs. Do not merge or consolidate branches without authorization.
- At closeout, reconcile both memories with the cross-project impact, exact branch heads, CI evidence and remaining work. If the other repository's memory or live state cannot be consulted, stop short of making integration assumptions and report the blocker.



## Mandatory reference-project consultation

The owner supplied reference repositories whose existing concepts and implementations must be consulted before designing or extending Rockpedia. Do not treat domain modeling as greenfield work.

- Review the relevant source code, EF mappings/migrations, configuration, workflows and documentation in `RockLib-V1`, `RockLibNew`, `RockLibV2`, legacy `Rockpedia`, `RockCatalog` and, for backend/infrastructure questions, `AI-Gateway`.
- Start with `docs/architecture/reference-project-assessment.md`, then inspect the actual relevant files and live refs. RockCatalog is a mandatory reference for Person/Artist membership, studio-recording eligibility, research evidence/governance and approval-gated data workflows; its deep assessment is recorded in that document. Do not mistake it for a complete music-discography implementation. The assessment is an inventory, not a substitute for source verification or an exhaustive audit.
- For catalog onboarding, the long-term owner-approved direction is criteria-driven intelligent ingestion as documented in `docs/architecture/intelligent-catalog-ingestion.md`. **Implementation is deferred** until product/domain definition, database and application architecture, UI, and conventional CRUD operations are complete and the app is operational for CRUD. Do not introduce ingestion-specific entities, migrations, endpoints, agents, queues, proposal stores or UI during the current foundation/CRUD phase. Once the future ingestion phase is authorized, use RockCatalog as the principal conceptual reference and recheck its current implementation and runtime-vs-archived agent distinction. Until then, focus on defining and delivering the core application; do not prematurely constrain its schema or architecture around speculative ingestion mechanics.
- For every overlapping concept, record what is implemented, what was only planned, what limitations exist, and whether the current owner decision preserves, refines, replaces or defers it.
- Never copy a legacy technology choice or schema limitation merely because it exists. Current explicit owner decisions and the active architecture branch take precedence over legacy source.
- Update the reference assessment and `PROJECT_MEMORY.md` when material new source findings affect domain/architecture decisions. Link relevant domain docs to the source lineage.
- Do not modify the reference repositories unless the owner explicitly asks; they are source material for Rockpedia.

## Mandatory preflight

1. Confirm the repository and task-owning branch from live GitHub refs; never assume `master` or `main` is the implementation branch.
2. Read `PROJECT_MEMORY.md`, `README.md`, applicable `docs/architecture/`, `docs/decisions/` and development guides.
3. Fetch the exact current head SHA and inspect open PRs, base/head relationships and CI runs for the exact SHA.
4. Inspect other branches whenever a task affects shared contracts, product scope, architecture, integration or project-wide status.
5. Use live GitHub remote refs/files as the source of truth; do not infer local checkout state.

## Change rules

- Every substantive architecture, implementation, test, CI, security, product-scope or documentation change updates `PROJECT_MEMORY.md` on the branch where the work occurs, in the same commit where practical or immediately afterward.
- Keep the memory repository-wide: maintain the branch map, exact heads, branch ownership, PR status, verified evidence, failures, open decisions and next gates.
- Never describe branch-only work as integrated or a Draft/open PR as merged.
- Reconcile memory deliberately when multiple branches change; do not overwrite another branch's still-relevant status.
- Every GitHub write must explicitly specify the intended branch and use the latest blob/head SHA. Never force-push or write to the default branch by omission.
- CI evidence applies only to the exact SHA tested. Running, cancelled, skipped and failed jobs are not passes.
- Do not store secrets, tokens, private keys or personal data.
- Do not merge, rebase, cherry-pick, reset, force-push, retarget, close or delete branches/PRs without explicit authorization.
- Do not introduce production migrations or deploy without explicit authorization.

## Mandatory UI standard — MudBlazor and dashboard home

- MudBlazor is the standard component library for Rockpedia pages, layouts, navigation, forms, tables, dialogs and dashboard visualizations wherever suitable components exist.
- The home page is an expandable, filterable statistics dashboard over the catalog, not a static landing page. Indicators must support drill-down to the underlying records.
- Design the dashboard for incremental extension: new indicators and supported filter dimensions should not require restructuring the page or unrelated indicators.
- Define concrete indicators, filter dimensions, expansion behavior and preference persistence only after the domain, query capabilities and UI workflows are sufficiently defined.
- Dashboard aggregation belongs in purpose-built server-side query/read models and database queries; never download the full catalog to compute statistics in the browser.
- Preserve the project-wide JavaScript restriction and use MudBlazor/Blazor capabilities without custom JavaScript unless an explicit exception is approved.

## Mandatory architecture style — Clean Architecture + Vertical Slices

All Rockpedia solution and feature work must follow **Clean Architecture + Vertical Slices** together. This is a project-wide architectural constraint, not an optional pattern.

- Clean Architecture defines dependency direction and boundaries: Domain is independent; Application owns use cases and ports; Infrastructure implements persistence/external adapters; API is the HTTP composition/transport boundary; Web owns presentation and API consumption.
- Vertical Slices organize use cases by business capability/feature across the projects that participate in that use case. Avoid global technical folders that collect every command, handler, validator or endpoint for unrelated features.
- Keep a small number of projects aligned to meaningful dependency/reuse boundaries. Do not create a project per feature, entity or slice.
- Use lightweight CQRS and direct handler invocation by default. Do not introduce mandatory MediatR, a message bus, Event Sourcing, generic repositories or Unit of Work without a demonstrated requirement and explicit design rationale.
- Domain invariants belong in Domain/Application and must be enforced server-side; UI components and endpoint mapping are not the integrity boundary.
- Persistence constraints must reinforce relational invariants. EF Core mappings remain in Infrastructure.
- Keep `Program.cs` small; use focused composition/registration and endpoint-mapping modules grouped by feature.
- Preserve UI reuse: avoid coupling business logic and application use cases to Blazor-specific components or host APIs.

Before adding a project, abstraction or cross-slice dependency, explain which Clean Architecture boundary or concrete reuse need it protects. The accepted details are documented in `docs/architecture/target-architecture.md`.

## Mandatory closeout

1. Re-fetch the branch head after the final write.
2. Verify the latest relevant CI result for that exact SHA.
3. Update `PROJECT_MEMORY.md` and the relevant README/ADR/status document before handoff.
4. Record exact branch, SHA, changed files, validation evidence and remaining gates.
5. Do not declare work complete while required memory/status updates are stale.

## Current music-catalog domain authority

Before designing, editing or implementing catalog entities/relationships, consult the owner decision register in `docs/architecture/domain-closure-proposal.md` and `PROJECT_MEMORY.md`. The 2026-12-08 recording-aware decisions supersede older conflicting V1 text: Song is composition; Recording is a captured performance; RecordingVersion is a variant of that performance; Release may contain multiple Titles and has no required Artist; ReleaseFormat and ReleaseMedium replace TitleFormat as the format/medium concepts; the only Release tracklist is ReleaseMedium → Track; each Track references source Title and RecordingVersion, has explicit Artist association(s), and has a required position unique within its own ReleaseMedium only (positions may repeat across media). Track.Title must also be associated with its containing Release. Recording.Artist and Track.Artist are independent. Song composition credits remain on Song. Do not treat historical TitleFormat/TitleFormatSong or no-Recording V1 sections as current target definitions. Q1–Q11, the P1 proposals without a Q code (P1-A to P1-D), the P2 operational/UX items (P2-13 to P2-18) and the step-3 domain decisions are owner-approved (2026-12-11/2026-12-12) and recorded in the register; do not reopen them. Domain approval is not schema or implementation authorization: the implementation gate is not released (see the gate reassessment in the register).

## Person DefaultRoles interpretation for agents

When working with Person/Role forms or domain definitions, distinguish factual contextual Roles from Person DefaultRoles. Contextual Roles describe established MembershipRole or work-credit facts. Person DefaultRoles are multiple optional template suggestions only; never treat them as evidence, factual credits/memberships, automatic links or dynamic inheritance. The user must confirm, change or remove prefilled suggestions. See the owner decision register in `docs/architecture/domain-closure-proposal.md`.

## Catalog publication and community moderation boundary

Shared catalog records use Admin-managed Draft, Published and Archived states. Only Admin may create, edit, publish or archive shared catalog records. User comments, ratings, collections/observations and reports are separate resources and must never be put into the catalog editorial workflow. Comment moderation and report review are separate processes, not editorial approval, and must not directly mutate catalog records. CatalogInformationReports alert Admin; Admin performs any warranted catalog correction separately. Exact lifecycle transitions, Draft/Archived visibility and revision/restore behavior are owner-approved (P2-13 and P2-18, 2026-12-12); see the owner decision register in `docs/architecture/domain-closure-proposal.md`.


## Default RecordingVersion invariant

For the catalog domain, every Recording must have exactly one default RecordingVersion; additional non-default versions are allowed. Track always references a specific RecordingVersion and uses the default belonging to that Recording when no distinct variant is selected. Never allow zero or multiple defaults. Treat the semantic invariant as owner-approved; the persistence and constraint strategy is also owner-approved (P1-B, 2026-12-12: `is_default` flag with a partial unique index and transactional at-least-one-default guarantee; see the register and `docs/architecture/relational-model-proposal.md` §13.3). Do not implement schema or runtime changes without the implementation gate.


## ReleaseMedium format invariant

Every ReleaseMedium must reference exactly one required ReleaseFormat. A Release may have multiple ReleaseMedium records with different formats. ReleaseFormat remains a reusable/administered catalog. Never model the format as optional or multi-valued on a ReleaseMedium. Exact persistence constraints are owner-approved (P1-A, 2026-12-12; see `docs/architecture/relational-model-proposal.md` §13.2); do not implement schema/runtime changes without the implementation gate.


## Track position within ReleaseMedium

Every Track must have a required position within its owning ReleaseMedium. Enforce uniqueness within that ReleaseMedium only; do not enforce global or Release-wide uniqueness. Different ReleaseMedium records may each contain a Track at the same position. The data type/representation and gaps are decided (Q3, owner-approved 2026-12-12: `int` positions unique within the parent, gaps permitted, DiscNumber/Side deferred). Treat the semantic rule as approved, but do not implement schema/runtime changes without the implementation gate.

## UI standard — shared across the ecosystem (owner, 2026-12-17)

All of the owner's projects follow the same MudBlazor UI pattern:

- MudBlazor is the component library for pages, layouts, navigation, forms, tables, dialogs and dashboard visualizations.
- The home page is a MudBlazor dashboard component — statistics with charts and stat cards, expandable and filterable, with drill-down — not a static landing page.
- The app bar shows the logged-in user icon/menu at the top-right (profile, settings, sign out). Before Auth-Gateway login lands, the Development-only admin-mode toggle occupies that role; afterwards the logged-in role decides what is editable.
- Same pages, routes and endpoints for Admin, regular user and Visitor — the only difference is what is editable or shown; never a separate admin area.
- All code and UI text in English, always and without exception; localization is a future stage.

- Technical reference for evaluating Blazor dashboard/component libraries: https://adminlte.io/blog/blazor-admin-dashboard-templates/ — evaluate and suggest libraries from it when dashboard work comes up. MudBlazor remains the ecosystem standard unless the owner decides otherwise. Candidates worth evaluating: Radzen (charts/data grid), ApexCharts-style charts, and TabBlazor shell/layout ideas. Premium templates are visual reference only; no adoption without an explicit owner decision.
- Visual template reference: https://mudblazorwithjwt.azurewebsites.net/personal/dashboard — dashboard shell (app bar with user avatar/menu top-right, left navigation drawer with sections, breadcrumb, stat cards/charts) and its login component (centered Sign In card) as template references. Rockpedia app bar is black instead of the template blue, matching the Rockpedia logo.

## Independent project governance

This repository owns its roadmap, priorities, architecture, acceptance and releases. Connected projects retain independent governance. Track dependencies as contracts and integration risks, not authority over another project's backlog. Verify partner delivery against evidence in the owning repository.

After each completed activity, update the detailed roadmap and tracking issue, and synchronize the compact phase/percentage summary and roadmap link in the master README via PR. Do not treat open PRs or unverified runtime work as completed.


## Mandatory query-efficiency standard — no N+1

This rule applies to every repository, branch, feature and service that contributes to Rockpedia, including the consolidated repository and all source/reference repositories used during assimilation.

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

- UI template reference: https://github.com/Maanfee/Maanfee-Dashboard — MudBlazor dashboard template to evaluate as home page when UI development resumes (owner, 2026-12-31). Login part may be reused separately in Auth-Gateway.

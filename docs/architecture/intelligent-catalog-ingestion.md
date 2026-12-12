# Intelligent catalog ingestion

**Status:** Owner-approved future product direction; implementation explicitly deferred until the core application, domain, database, UI and CRUD operations are defined and functional. Detailed design remains open  
**Date:** 2026-12-06  
**Primary reference:** [RockCatalog](https://github.com/marcosbrandi/RockCatalog), assessed in `reference-project-assessment.md`, section 6.

## 1. Owner direction

RockPedia's **future target** is to use criteria-driven intelligent catalog ingestion as the default paradigm for adding canonical catalog data, drawing on the research, orchestration, validation and controlled-promotion concepts demonstrated by RockCatalog.

However, this capability belongs to a later product phase. The immediate priority is to define and complete the product/domain structure, database model, application architecture, UI and ordinary CRUD workflows. The application should first become operational with conventional CRUD so that the underlying entities, relationships, validation rules and user workflows are understood and stable.

Only after that foundation is in place should RockPedia design and implement intelligent ingestion. At that stage, CRUD remains available for focused corrections, maintenance and exceptional cases, while criteria-driven ingestion becomes the intended default for canonical catalog onboarding.

This direction is intended to extend beyond the initial Artist/Person use cases: when the catalog later ingests Titles, Songs, credits, memberships and related data, the same governed ingestion pattern should be considered the default, with criteria appropriate to each entity/use case.

## 2. Delivery sequencing — explicitly deferred

The owner clarified that RockCatalog-inspired ingestion must be incorporated **only in a future phase**, after the complete application structure, domain model, database, UI and CRUD operations have been defined and the application is ready for normal CRUD use.

The delivery order is:

1. Complete product and domain definition, including entities, relationships and business rules.
2. Define the technical structure, persistence model, database schema, APIs and application contracts.
3. Define the UI and operational user workflows.
4. Implement and validate the application's conventional CRUD capabilities.
5. Design and implement criteria-driven intelligent ingestion, using RockCatalog as the principal workflow reference and adapting it to RockPedia's finalized domain and architecture.

This is a sequencing decision, not a rejection of intelligent ingestion. The future capability must not drive premature schema, infrastructure, agent, queue or UI decisions while the core application is still being defined. No ingestion-specific implementation should be started as part of the current foundation phase.

## 3. Core interaction model

The user supplies a target and criteria, not a complete manually populated entity form. Examples:
- Add or research an Artist, with criteria defining the Artist/project type and the applicable membership/studio-work boundary.
- Research a Person, including the identity, biographical and Artist-membership facts required by the relevant criteria.
- Expand or verify an existing Artist's known People and memberships without creating duplicates.
- In later catalog workflows, research an Artist's studio Titles, Songs, tracklists, credits and release relationships under their own validation criteria.

Criteria must be explicit, versionable and inspectable. They define eligibility, required facts, accepted evidence quality, conflict handling, duplicate resolution and review requirements. Criteria must not be hidden solely inside an opaque prompt. The normative criteria and workflow are maintained in Markdown files in the RockPedia repository. Only Administrators may refine these files; changes are version-controlled and reviewable. Ordinary users cannot edit criteria or alter shared catalog policy. This is repository-based governance, not a requirement for an in-app Markdown editor.

## 4. Criteria ownership and change governance

- Research criteria and workflow rules are maintained as Markdown documents in the repository, following the RockCatalog practice of keeping detailed rules explicit and inspectable.
- Only Administrators may author or refine these normative documents. Each change should be committed with a clear rationale and remain reviewable in version history.
- Keep one canonical Markdown source for each rule; avoid duplicating the same eligibility or audit rule across prompts, database settings and application code.
- Research executions and proposals should record the criteria document/version (or commit identity) used, so a later refinement does not silently rewrite the basis of an earlier decision.
- Ordinary users cannot change research criteria, shared catalog data or ingestion policy. Their write scope remains limited to their own ratings and personal collection entries.
- The repository is the authoring surface in this phase; an in-app criteria editor is not implied.

## 5. Default ingestion lifecycle

The default conceptual lifecycle is:

1. **Define scope and criteria** — identify the target, entity types, scope, eligibility rules and required fields.
2. **Research** — gather candidate facts from relevant sources and retain source URLs, access dates, quoted/structured evidence as permitted, and the claim each source supports.
3. **Resolve identity and duplicates** — match candidates against canonical records; distinguish same-name people, aliases, name changes, Artist variants and existing relationships. Do not create duplicate canonical entities merely because research starts from a new target.
4. **Validate** — evaluate every candidate against the applicable criteria; check required fields, evidence quality, contradictory claims, relationship consistency and catalog constraints.
5. **Prepare a proposal** — show proposed creates, updates, links, skipped duplicates, unresolved conflicts, exclusions, confidence and source evidence. Preserve partial outcomes instead of silently discarding unresolved candidates.
6. **Review and approve** — research completion is not approval. The default governed flow requires explicit review/approval before proposed canonical changes are promoted. The interface should make the proposed delta understandable.
7. **Promote transactionally** — persist the approved canonical entities and relationships, with idempotency and concurrency protection. A retry must not duplicate entities or memberships.
8. **Audit and report** — validate the resulting database state and report what was added, linked, updated, skipped, rejected or left pending, with traceability to the proposal and evidence.

Existing canonical data must be considered during research, not only at the final insert. A request to add an already existing Artist should naturally become a verification/enrichment workflow rather than a duplicate-create operation.

## 6. Artist and Person orchestration

RockCatalog's strongest reusable idea is orchestration at different scopes:
- An Artist-level workflow researches the Artist and its eligible official members, then delegates or invokes Person-level research for each candidate.
- A Person-level workflow researches identity and biography, checks existing Person identity, evaluates the relevant Artist membership criteria and prepares changes.
- An audit workflow validates the resulting canonical data independently of the research agent's own claims.

RockPedia should preserve the conceptual separation between:
- **Artist identity**;
- **Person identity**;
- **Artist membership** (historical association between a Person and an Artist);
- **TitleCredit** and **SongCredit** (contributions to works).

The RockCatalog criterion of official membership plus participation in an officially released studio recording is relevant to deciding whether someone qualifies as an official Artist member under the approved studio-only V1 scope. It is not a universal eligibility rule for every Person or credit: producers, engineers, composers, lyricists and other contributors may be cataloged through work credits without being official Artist members.

Line-up remains a historical formation and an editable template for entering a Title/Song; suggested members and roles must not be converted automatically into definitive credits.

## 7. Criteria and evidence are first-class concerns

The system should make criteria inspectable and reusable. The future design should determine whether criteria are represented as versioned structured definitions, policy/rule objects, workflow configuration or a combination. Do not assume that copying RockCatalog's DB-resident agent prompts is the right implementation.

At minimum, criteria should be able to express:
- target scope and eligible entity/relationship types;
- inclusion and exclusion rules;
- required and optional facts;
- source/evidence requirements and source precedence;
- confidence thresholds and contradiction handling;
- duplicate/identity resolution rules;
- required review/approval level;
- validation and post-promotion audit requirements.

Research assertions and source evidence should remain traceable. A model-generated claim is not itself authoritative evidence. Conflicting sources and uncertain identity matches must be surfaced for review, not silently resolved by the agent.

## 8. Automation boundaries and safeguards

- Research/agent execution may be asynchronous and report progress; the UI should show lifecycle state and allow users to inspect results.
- Agent output must conform to explicit structured contracts and be validated server-side before it can become a proposal.
- Only approved ingestion workflows should be executable; development/planning agents must not become data-write agents by accident.
- Research agents must not write directly to canonical tables. Canonical promotion is a separate, authorized application operation.
- The approval record should identify the reviewer/approver, proposal version and exact changes approved.
- Promotion should be idempotent and protect against concurrent changes since proposal creation; stale proposals require revalidation.
- Every promoted change should be auditable and attributable to its proposal and evidence.
- Authentication and business authorization remain owned by RockPedia and must integrate with Auth-Gateway according to the current cross-repository contract. No unauthenticated production mutation path is implied.
- Manual CRUD may remain for targeted edits, but edits should still pass domain validation and audit rules.

## 9. What to reuse from RockCatalog — and what not to copy

Reuse the concepts:
- criteria-first research instead of manual form-first entry;
- Artist orchestrator coordinating Person research;
- independent research and audit stages;
- explicit structured agent output and server-side schema validation;
- duplicate detection and canonical one-Person identity;
- evidence-backed findings and discrepancy reporting;
- explicit approval before canonical promotion;
- asynchronous execution with persisted status and a final report.

Do not copy blindly:
- hard-coded criteria buried in agent prompt text;
- the legacy date-string/sentinel model;
- timeless Person–Artist membership as the final RockPedia relationship;
- global PersonRole as a substitute for membership roles or work credits;
- untyped JSON research payloads as the canonical music domain;
- inefficient in-memory search/N+1 query patterns;
- DB-resident prompts, pgvector, MCP or a queue/worker architecture without a demonstrated RockPedia requirement;
- RockCatalog's birthday-calendar-specific eligibility as a global Person/credit rule.

## 10. Architecture implications and open design work

This is an approved future product direction and sequencing decision, not current implementation authorization or a completed technical design. No ingestion entities, migrations, endpoints, agents, queue infrastructure or UI should be introduced before the core application and CRUD phase is complete.

Future design work must decide:
- criteria schema/versioning and how administrators author/manage criteria;
- research-provider/source integration and source provenance model;
- agent orchestration contracts, execution isolation, retries, cancellation and observability;
- identity matching, duplicate confidence and manual resolution UX;
- proposal/diff persistence, lifecycle, expiry and revalidation;
- approval permissions and separation of duties;
- transactional/idempotent promotion and concurrency control;
- audit/history and rollback/correction strategy;
- which entity workflows are included in the first ingestion milestone (Artist and Person first; broader catalog later);
- cost/rate limits, privacy/licensing constraints and safe handling of source material.

The architecture must remain compatible with RockPedia's accepted .NET 11/C# 15, Minimal API, PostgreSQL/EF Core, Blazor WASM, Clean Architecture, Vertical Slices and lightweight CQRS direction. Prefer direct application use cases and focused services over adopting RockCatalog's full agent infrastructure.

## 11. Decision summary

| Decision | Status |
|---|---|
| Intelligent, criteria-driven ingestion is the intended future default input paradigm for canonical catalog data | **Owner-approved — future phase** |
| Complete domain/database/UI definition and functional CRUD precede ingestion implementation | **Owner-approved sequencing** |
| During the foundation and initial operational phase, conventional CRUD is the implementation priority | **Owner-approved sequencing** |
| RockCatalog is the principal reference for the ingestion workflow concepts | **Owner-approved** |
| Research, validation, proposal and canonical promotion are distinct stages | **Adopted design principle** |
| Research alone must not silently write canonical data; explicit review/approval precedes promotion | **Default governance direction** |
| Detailed criteria representation, agent/runtime architecture and ingestion data model | **Open — design required** |
| First ingestion milestone focuses on Artist and Person workflows | **Recommendation for the future phase; decide during planning** |
| Extend the same ingestion paradigm to Titles, Songs, credits and relationships | **Direction accepted; detailed workflows deferred** |

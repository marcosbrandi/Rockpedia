# Source and Evidence model

**Status:** Historical proposal dated 2026-12-06. The former statement that schema and implementation remain open is superseded by the current-state reconciliation below.  
**Original proposal date:** 2026-12-06

This document proposes the minimum provenance model for curated RockPedia facts. It covers evidence for historical Artist formations, official membership and its temporal boundaries, and Person credits on studio Titles and Songs. It is a domain proposal only: no entities, mappings, migrations, endpoints, CRUD screens or research automation are authorized by this document.

## Current implementation and remaining scope — verified 2026-12-28

This section describes the implementation integrated on the audited master source baseline. The historical proposal below is retained as design history, not as a description of the current schema.

### Source

The implemented Source catalog stores:
- required Title and a controlled Type: Book, Website, LinerNotes, Interview or Other;
- optional AuthorOrPublisher, integer Year and HTTP/HTTPS URL;
- IsActive and IsDeleted lifecycle flags, timestamps and PostgreSQL xmin concurrency;
- Admin create/update/activate/deactivate/soft-delete/restore operations and public filtering of inactive/deleted Sources.

The current shape is intentionally smaller than the historical proposal. Separate publication date, publisher, language, external identifier, accessed date and archived URL fields are not part of the implemented model and must not be assumed to exist.

Implementation references: `src/Rockpedia.Domain/Catalog/SourceEvidence.cs`, `src/Rockpedia.Application/Sources/SourceUseCases.cs`, `src/Rockpedia.Infrastructure/Catalog/SourceStore.cs`, and migration `20261213040358_SourceEvidence`.

### Evidence

The implemented Evidence record stores:
- a required SourceId;
- exactly one of five typed target FKs: LineUpMemberId, TitleCreditId, SongCreditId, RecordingCreditId or PersonActivityPeriodId;
- optional Note (maximum 1,000 characters) and Locator (maximum 200 characters);
- soft-delete and timestamps.

The domain validates one target and the migration defines the database check constraint `ck_evidence_exactly_one_target` plus real foreign keys. Evidence is optional for manual catalog CRUD; missing evidence does not block saving a catalog fact.

The API supports add, update, soft-delete, list and restore. The integrated Evidence UI is used at the relevant LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod facts, including Admin editing and restore flows. Source and Evidence reads respect public visibility and Admin include-deleted behavior.

Implementation references: `SourceEvidence.cs`, `CatalogSourceEndpoints.cs`, `SourceUseCases.cs`, `SourceStore.cs`, and `EvidenceSection` usages in Artist, Person, Title, Song and Recording detail pages.

### General bibliographic references are a separate implemented concept

`CatalogReference` links a Source to exactly one top-level Artist, Person, Title or Song through typed FKs. It supports optional Note/Locator, soft-delete, restore, optimistic concurrency, audited Admin CRUD and a shared References section on the four detail pages. It does not prove a specific membership, date, credit or biographical assertion; those require Evidence.

Implementation and validation references: `src/Rockpedia.Domain/Catalog/CatalogReference.cs`, `src/Rockpedia.Application/CatalogReferences/CatalogReferenceUseCases.cs`, `CatalogReferencePostgresTests`, and merged PR [#90](https://github.com/marcosbrandi/Rockpedia/pull/90).

### Validation evidence

- `SourceEvidenceTests` covers domain validation and lifecycle.
- `SourceHandlerTests` covers Admin-only writes, visibility, soft-deleted Source/Evidence reads and restore behavior.
- `EvidenceVisibilityBatchPostgresTests` covers bounded query behavior and visibility against PostgreSQL.
- `CatalogReferencePostgresTests` exercises typed FKs, the exactly-one-target check, active-link uniqueness and audit behavior against PostgreSQL.
- The current application-source baseline passed exact-SHA build/test/Docker validation in [run #52168399024](https://github.com/marcosbrandi/Rockpedia/actions/runs/52168399024). The later current-master documentation/workflow-only head passed build/tests in [run #52299580237](https://github.com/marcosbrandi/Rockpedia/actions/runs/52299580237); Docker was correctly skipped for documentation-only changes.

### Remaining owner decisions and verification gaps

1. The five implemented Evidence targets do not include LineUp existence/name/formation dates or direct Artist/Person/Title/Song identity and biographical assertions. The owner must decide whether those assertions are required in V1 and define their typed targets/aspects before schema or contract changes.
2. The richer proposal fields — assertion statement/excerpt, aspect, stance, categorical confidence, review status, reviewer and review timestamp — are not present in the current Evidence schema. Reconcile their exact V1 requirement against the current simpler Note/Locator model before implementation; do not silently add fields.
3. The migration contains the exactly-one-target check and five target FKs, but the current test inventory does not identify a dedicated PostgreSQL regression that deliberately violates the Evidence target check/FKs. Add one if required by the accepted validation standard.
4. Source metadata remains the smaller implemented shape above. Any need for publication/access dates, language, separate publisher, external identifiers or archive URLs requires an explicit scope decision.

The owner-approved domain decision register in `docs/architecture/domain-closure-proposal.md` remains normative for provenance policy. In particular, manual Admin CRUD is not blocked by missing Evidence; agent-ingested facts have a stricter approval gate. General CatalogReference bibliography and claim-specific Evidence must remain separate.

## Historical proposal (2026-12-06)

The sections below preserve the original conceptual proposal and candidate fields. They are historical design material; use the current implementation section and the owner decision register for present behavior.

## 1. Separate a source from the evidence extracted from it

A **Source** identifies a publication, recording package, website, interview, archive item or other reference that can be consulted again.

An **Evidence** record describes a specific piece of information taken from a Source and the exact catalog assertion it supports, contradicts or qualifies.

One Source may support many Evidence records. One Evidence record should represent one coherent claim or piece of support; do not put an entire biography or a whole album's credits into one undifferentiated evidence blob.

Recommended Source metadata (exact fields remain open):
- Stable internal identity.
- Source type/category (for example: official artist/band site, label/catalog, album liner notes/booklet, interview, book, magazine/newspaper article, specialist database, archive).
- Title/name of the source.
- Author/creator and publisher/organization, when known.
- Canonical URL or external identifier, when applicable.
- Publication/issue date, when known.
- Access/retrieval date for online material.
- Archived URL or stable archive reference, when available.
- Locator such as page, chapter, issue, track, booklet panel or section.
- Language and concise editorial notes, when useful.

A Source can be physical or digital; URL must not be mandatory. Do not equate a Source with a URL string, because a single publication can support many claims and online URLs can change.

Recommended Evidence details:
- Source reference.
- A concise statement of the claim or relevant observation.
- A short excerpt/quotation when useful and legally appropriate; otherwise a faithful paraphrase.
- Precise locator within the source (page, chapter, timestamp, booklet panel, track/credit section, URL fragment, etc.).
- Assessment of how the source relates to the assertion: supports, contradicts, qualifies or cannot establish it.
- Editorial confidence/quality assessment, kept distinct from the source's own authority.
- Review state and, when reviewed, reviewer and review date.
- Optional notes explaining interpretation, ambiguity or limitations.

Do not store full copyrighted articles, books or liner-note text as a default. Prefer a short excerpt sufficient to identify the evidence, a concise paraphrase and a precise locator.

## 2. Evidence must attach to a typed catalog assertion

Avoid a generic `EntityType + EntityId` polymorphic foreign key. It cannot enforce referential integrity and makes it easy to attach evidence to a nonexistent or wrong-kind record.

The recommended conceptual shape is:
- `Source`: reusable bibliographic/source record.
- `Evidence`: a claim-support record that references exactly one Source.
- Strongly typed evidence associations from Evidence to the domain relationship being asserted.

Candidate typed associations:
- `LineUpEvidence` → `LineUp`.
- `LineUpMemberEvidence` → `LineUpMember`.
- `TitleCreditEvidence` → `TitleCredit`.
- `SongCreditEvidence` → `SongCredit`.

These are conceptual names, not a decision to create four tables exactly as written. A later schema design may choose another normalized structure, but each target relationship must retain a real FK and must not rely on an unvalidated entity-type/id pair.

An Evidence record may be linked to more than one typed assertion only when the same specific evidence genuinely supports each assertion. Prefer separate Evidence records when the source passage or interpretation differs.

## 3. Attach evidence to the exact fact it supports

Evidence must not be attached only to a Person or Artist when the fact being claimed is a relationship or a date.

For LineUp:
- Formation existence/identity.
- Formation designation/name, if historically asserted.
- Formation StartDate.
- Formation EndDate.

For LineUpMember:
- The Person's official membership in that specific formation.
- That member's StartDate.
- That member's EndDate.
- A contextual LineUpMemberRole, if the source establishes it.

For TitleCredit and SongCredit:
- The Person's participation in the specific Title or Song.
- The credited Role.
- Relevant credit detail or credited-as wording, where captured.

The typed association should carry a small controlled **assertion aspect** indicating which part is supported (for example, `Membership`, `StartDate`, `EndDate`, `Role`, `Participation` or `CreditDetail`). This prevents one citation proving that a Person was a member from being misrepresented as proof of the exact joining and leaving dates.

A source that establishes only that a musician was in a band during a particular year must not be treated as evidence for an exact month/day. Preserve the partial-date precision already defined in the membership model.

## 4. Conflicting evidence and editorial review

Conflicting evidence is normal in historical music research. Preserve each source's claim and its relationship to the assertion; do not overwrite an earlier source or silently choose whichever source appears first or most often.

Recommended behavior:
1. Retain each distinct Evidence record, including contradictory evidence.
2. Mark whether it supports, contradicts, qualifies or cannot establish the assertion.
3. Keep the canonical domain value separate from the evidence records.
4. Flag material conflicts for editorial review.
5. Record the review outcome and who reviewed it, without deleting rejected or superseded evidence.
6. Do not infer that a source is authoritative for every fact merely because it is official or reputable in another context.

Source reliability is contextual. An album booklet may be strong evidence for printed Song credits but weak evidence for an exact membership start date. An interview may establish a musician's recollection but may conflict with contemporaneous release credits. The application should preserve that distinction rather than impose a universal source ranking.

The final policy for adjudicating conflicts, confidence scales, reviewer permissions and whether a disputed fact can be published remain open.

## 5. Source requirements by relationship

Recommended minimum policy for the curated studio catalog:

| Assertion | Recommended provenance |
|---|---|
| LineUp exists as a historical formation | At least one source reference |
| LineUp overall start/end date | Evidence attached separately to each supported endpoint |
| Person is an official LineUpMember | At least one source reference |
| LineUpMember start/end date | Evidence attached separately to each supported endpoint |
| TitleCredit | Source evidence for the Person's participation and credited Role |
| SongCredit | Source evidence for the Person's participation and credited Role |

A source that supports membership does not automatically support every LineUpMemberRole. A Title-level credit does not prove the same Person's participation in every Song. A Song-level credit does not automatically prove an Artist membership.

**Owner decision — references and evidence are optional for manual catalog maintenance.** An Administrator may create or edit an Artist, Person, Title, Song, Line-up, membership or credit without first attaching a Source or Evidence record. References may be added later through the entity's References area or the relevant assertion's evidence details. The application must not block ordinary manual CRUD merely because provenance is absent.

For future intelligent catalog ingestion, the Agent is expected to research and prepare Source and Evidence records alongside the factual information in its proposal. Each reference/evidence item should be linked to the specific assertion it supports, contradicts or qualifies. The Agent's output remains a proposal: it must pass validation and explicit Administrator review/approval before canonical catalog records or their References are changed. The Agent never writes canonical records directly.

The intelligent-ingestion capability remains deferred until the domain, database, UI and conventional CRUD application are complete and operational. This decision defines the expected provenance behavior for that later phase; it does not authorize ingestion-specific entities, queues, endpoints, agents or UI now.

Shared Source and Evidence records are part of the administrator-maintained encyclopedia: only Administrators may create, edit or delete them. Ordinary users may consult published catalog information but cannot alter bibliographic references or evidence.

## 6. What this is not

This is not the future intelligent-ingestion subsystem:
- No research subjects, agent runs, queues, prompts, proposals, approval pipeline or automated source crawling are introduced.
- No generic JSONB research finding replaces typed canonical domain relationships.
- No automatic promotion from research output into catalog data is implied.
- Conventional administrator-only CRUD remains the immediate implementation phase; bibliographic Sources and Evidence can be entered and maintained by Administrators as part of ordinary catalog curation.

The future RockCatalog-inspired ingestion phase may reuse this Source/Evidence model after the conventional application and CRUD are operational. It must not be implemented now or used to constrain the schema prematurely.

## 7. Reference-project findings

Legacy Rockpedia has no structured Source/Evidence model for membership or musical credits. RockLib-V1's Person model contains no provenance relationship. RockCatalog provides useful research-governance prior art: its checked-in research results record source references, access dates, claim summaries, conflicting claims and review status. Its canonical `ResearchFinding` implementation, however, stores `Kind` plus JSONB `Payload` under a ResearchSubject; it does not provide strongly typed relational links from each finding to a specific canonical membership or credit assertion. RockCatalog's CauseOfDeath evidence validation also uses a boolean rather than a relational Source FK.

RockPedia should preserve RockCatalog's principle of traceable evidence and explicit conflict handling, while improving the canonical domain linkage with typed FK-backed assertion associations. Do not copy the agent/queue/JSONB research infrastructure into the current foundation or CRUD phase.

## 8. Decisions still required before schema design

- Exact Source/Evidence schema and typed association shape.
- Whether the candidate typed associations should be separate join entities or another normalized FK-backed design.
- Exact Source metadata fields and supported source categories.
- Exact Evidence fields, excerpt length/retention policy, locator format and external archive strategy.
- Assertion-aspect vocabulary for each target relationship.
- Whether confidence is numeric, categorical or omitted in favor of explicit review status.
- Detailed review/presentation policy for unverified or conflicting evidence; absence of references must not block manual CRUD.
- Conflict resolution lifecycle, reviewer identity and audit/history requirements.
- Whether Person biography and Artist identity assertions are included in the first provenance scope or handled in a later slice.

No persistence schema or implementation should begin until these decisions are closed alongside the other domain questions.


## 9. Entity References views and provenance entry

Artist, Person, Title and Song detail pages should expose a **References** tab listing the bibliographic Sources associated with that entity. The list should show useful source metadata and provide a direct link when the Source has a URL. This is an entity-level bibliography, not a substitute for claim-specific Evidence.

Evidence remains associated with the exact factual assertion it supports or contradicts (for example, a particular membership period, credit or biographical date). Where appropriate, a Source listed on an entity page can also be opened from the evidence details that use it.

Manual Administrator CRUD may save catalog facts without Sources or Evidence; references can be added later. Future intelligent ingestion should populate the proposed facts and their Sources/Evidence together, then submit the complete package for Administrator review. This future Agent workflow remains deferred until conventional CRUD is complete and operational.


## 10. Implemented state — current reconciliation (2026-12-27)

**This section supersedes the historical status statements above that describe implementation as wholly open or state that no entities, mappings, migrations, endpoints or CRUD screens exist.** Sections 1–9 remain design rationale where compatible with the implemented model; they are not a complete current implementation specification.

### Implemented source and evidence model

- `Source` is a reusable bibliographic record with Title, Type (`book`, `website`, `liner_notes`, `interview`, `other`), optional AuthorOrPublisher, Year, optional HTTP(S) URL, active state and soft deletion.
- `Evidence` records a source plus optional Note and Locator and exactly one typed target FK. Current targets are `LineUpMember`, `TitleCredit`, `SongCredit`, `RecordingCredit` and `PersonActivityPeriod`.
- Domain validation and PostgreSQL constraints enforce the single-target shape. Source and Evidence have application handlers, persistence, migrations and API endpoints. Source supports create/update/activate/deactivate/soft-delete/restore. Evidence supports create/update/soft-delete/restore and target/source listing.
- `SourcesEditor` supports showing and restoring soft-deleted Sources. `EvidenceSection` supports adding, editing Note/Locator, soft-deleting and restoring Evidence, including an explicit show-deleted filter.
- PostgreSQL integration coverage includes the typed FK/check/active-uniqueness behavior for CatalogReference, and other focused PostgreSQL tests cover selected restore/uniqueness cases. The current Infrastructure test suite is run with a PostgreSQL service in GitHub Actions.

### Separate general bibliographic references

General entity-level bibliography is implemented separately from claim-specific Evidence:

- `CatalogReference` associates a Source with exactly one Artist, Person, Title or Song using typed FK columns.
- The API and MudBlazor `CatalogReferencesSection` support list, add, edit, soft-delete and restore, including showing deleted references.
- Artist, Person, Title and Song detail pages include the shared References section.
- `CatalogReferencePostgresTests` verifies the migration's typed foreign keys and active-link uniqueness.
- Design and behavior are documented in [catalog-bibliographic-references.md](catalog-bibliographic-references.md). The implementation was merged in commit `b7a281acc7a9d47e21335a6a32c427dcda8c85f0`; exact-SHA CI run [#50688320835](https://github.com/marcosbrandi/Rockpedia/actions/runs/50688320835) passed.

### Remaining scope boundaries and gaps

1. The current Evidence targets do not include a direct `LineUp` target or direct identity-level targets for Artist/Person, Title or Song. General `CatalogReference` links are bibliography, not proof of a specific fact. Whether Evidence must cover LineUp existence/dates or identity/biographical assertions remains a domain-scope decision; do not infer that the original proposal's full assertion model was implemented.
2. Evidence currently has no excerpt, stance (supports/contradicts/qualifies), confidence, assertion-aspect vocabulary or editorial review workflow. These remain proposal concepts, not implemented fields.
3. The current Source record does not include every metadata candidate from the original proposal (for example retrieval/access date, archive URL or language).
4. The future agent research/proposal/approval pipeline remains deferred. Current Source/Evidence and CatalogReference workflows are manually curated.

The historical proposal above must not be used to claim these unimplemented fields or workflows exist. Conversely, its older statements that general References, Evidence editing/restoration or deleted Source/Evidence recovery are absent are superseded by the implementation described here.

# Source and Evidence model

**Status:** Owner-approved direction for administrator-curated catalog provenance and optional manual references; exact schema and implementation remain open.  
**Date:** 2026-12-06

This document proposes the minimum provenance model for curated RockPedia facts. It covers evidence for historical Artist formations, official membership and its temporal boundaries, and Person credits on studio Titles and Songs. It is a domain proposal only: no entities, mappings, migrations, endpoints, CRUD screens or research automation are authorized by this document.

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


## 10. Implemented state — reconciliation (2026-12-20)

**This section supersedes the historical status statements above that say implementation remains open or that no entities, mappings, migrations, endpoints or CRUD screens exist.** Those statements described the pre-implementation proposal and are no longer accurate.

The current repository contains a working Source/Evidence implementation:

- Domain entities: `Source` and `Evidence` in `src/Rockpedia.Domain/Catalog/SourceEvidence.cs`.
- Source fields currently implemented: Title, Type (book, website, liner_notes, interview, other), optional AuthorOrPublisher, Year, optional HTTP(S) URL, IsActive and soft-delete timestamps.
- Evidence fields currently implemented: SourceId, optional Note and Locator, audit timestamps/soft-delete, and exactly one typed target FK.
- Typed targets currently implemented: LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod. The domain and database enforce exactly one target; evidence remains optional and does not block manual CRUD.
- API and persistence: EF configuration/migration, stores, application handlers and endpoints exist. Source supports create/update/activate/deactivate/soft-delete/restore. Evidence supports create/update/soft-delete/restore and listing by target/source.
- UI: Sources administration is available; EvidenceSection supports adding and soft-deleting evidence links in supported relationship sections. It does not yet expose Evidence update or restore actions.
- Admin reads use CatalogApiClient, which automatically appends `includeUnpublished=true` to catalog GETs when catalog-edit permission is active in Development. Do not reintroduce the previously suspected visibility bug based solely on missing query text in individual components.

**Not implemented / still open:**

1. General bibliographic References for Artist, Person, Title and Song are not the same as Evidence attached to a specific relationship assertion; those entity-level References views/links remain unimplemented.
2. EvidenceSection still needs edit (Note/Locator) and restore UI.
3. Admin recovery UI for soft-deleted Sources and Evidence is missing because current list queries omit deleted rows, although restore commands/endpoints exist.
4. The schema/UI are narrower than the original conceptual proposal: no excerpt, stance, confidence, assertion-aspect or review workflow fields are present in the current Evidence entity. Do not assume those proposal concepts were implemented.
5. This is a manually curated provenance feature, not the future agent research/proposal/approval pipeline.

Treat the implemented domain and migrations as the source of truth for current behavior. Keep the earlier sections as design rationale only where they do not contradict this implementation status; reconcile any remaining obsolete candidate table names or open questions before using this document as an implementation specification.

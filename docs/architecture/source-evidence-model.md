# Source and Evidence model

**Status:** Owner-approved direction for administrator-curated catalog provenance; exact schema and implementation remain open.  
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

Whether all of these assertions must have evidence before publication, or whether some can be saved as explicitly unverified editorial entries, remains an owner decision. The recommendation is to require evidence for official membership and work-credit assertions, and to require endpoint-specific evidence whenever a historical date is populated. The exact review workflow and exceptions belong to later product/workflow design.

This model does not require every descriptive field or every low-risk catalog attribute to have a Source in the first CRUD milestone. Define mandatory provenance by assertion type rather than imposing a generic citation on every field. Shared Source and Evidence records are part of the administrator-maintained encyclopedia: only Administrators may create, edit or delete them. Ordinary users may consult published catalog information but cannot alter bibliographic references or evidence.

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
- Required evidence policy and publication rules for unverified/conflicting assertions.
- Conflict resolution lifecycle, reviewer identity and audit/history requirements.
- Whether Person biography and Artist identity assertions are included in the first provenance scope or handled in a later slice.

No persistence schema or implementation should begin until these decisions are closed alongside the other domain questions.

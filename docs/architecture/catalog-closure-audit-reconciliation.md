# RP-001 — Current-state catalog closure reconciliation

**Reviewed:** 2026-12-27  
**Repository:** `marcosbrandi/Rockpedia`  
**Base:** `master` at `256812754aebb7d72cd7351dd43ef6ee85a4172f`  
**Validation:** [post-merge run #52145435218](https://github.com/marcosbrandi/Rockpedia/actions/runs/52145435218), exact merge SHA, all eight jobs successful.

## Scope and method

This pass reconciles the historical observations in `catalog-closure-audit.md` (through Pass 17) against the current master source, merged changes and exact-SHA CI evidence. It is a focused static audit; no local test execution, browser session or code/schema change was performed in this pass.

The reference review relevant to Person/Artist identity confirms that RockCatalog used a direct Person–Artist membership table with a unique PersonId/ArtistId pair, while Rockpedia's current owner-approved model uses LineUp occurrences and LineUpMember to preserve formation history. RockLib-V1's Person model contains basic biographical fields only. Those references are prior art, not a replacement for Rockpedia's current decisions.

## Historical findings now resolved on master

| Earlier finding | Current evidence | Status |
|---|---|---|
| Person + solo Artist creation was not atomic or absent from the editor | The current handler creates both entities and commits both audit events in one unit of work; the editor sends `soloArtistName`. PostgreSQL rollback test verifies that a failed Person insert leaves no Artist, Person or audit row. Commit `123dce72e6a624133ab64b36c3ea419b199b4fec`; issue #74 is closed; exact-SHA CI [#50675135550](https://github.com/marcosbrandi/Rockpedia/actions/runs/50675135550) passed build, tests and Docker build. | Resolved |
| Release date was not prefilled and Track editing did not retain its Song/RecordingVersion | `ReleasesEditor` now supplies `InitialDate` keyed by Release id; `EditTrack` sets the Song id, loads its RecordingVersions and selects the existing version. Commit `3b58040233e771108fda8c249fe69d815191ec5b`; PR #86; exact-SHA CI [#50675824988](https://github.com/marcosbrandi/Rockpedia/actions/runs/50675824988) passed. | Resolved in code; no dedicated browser regression test was identified in this pass |
| Admin recovery for soft-deleted catalogs and Evidence was missing | Genre, Role, TitleType, ReleaseFormat, PersonActivityType and Source editors expose deleted rows and restore actions. EvidenceSection exposes show-deleted, edit Note/Locator and restore. Commit `257d6e2d8c102ef37f55ca54692849f8e3f830a0`; PR #88; exact-SHA CI [#50678145310](https://github.com/marcosbrandi/Rockpedia/actions/runs/50678145310) passed. | Resolved for these entity types |
| General bibliography on Artist, Person, Title and Song was absent | `CatalogReference` has typed FKs for the four targets; API and shared UI support add/edit/delete/restore; all four detail pages render the References section. PR #90, merge commit `b7a281acc7a9d47e21335a6a32c427dcda8c85f0`; exact-SHA CI [#50688320835](https://github.com/marcosbrandi/Rockpedia/actions/runs/50688320835) passed. | Resolved |
| Existing LineUp and member periods could not be edited | `ArtistsEditor` exposes editing for LineUp and LineUpMember periods, role association controls, and delete/restore actions. | Resolved in current UI |
| Public catalog lists had no page navigation | Artists, Persons, Titles, Songs and Releases pages use `CatalogPagination` with server-side page state and total counts. | Resolved for public list pages |

The current CI run #52145435218 also validates the full master head after PR #144, including all eight build/test/Docker jobs. Query-count regression evidence is not a runtime latency/throughput benchmark.

## Remaining confirmed implementation and UX gaps

### 1. Artist.Type is approved but not implemented

The owner decision dated 2026-12-22 defines a code-owned enum with `Band`, `SoloArtist` and `Project`; `Duo`, `Trio` and `Group` are excluded. Current `Artist`, EF configuration, shared DTO and editor do not contain the Type property. No database column or migration exists.

Before implementation, explicitly approve the slice and a reviewed backfill/default strategy for existing Artist rows. Do not infer Type from Artist names, membership count or LineUps.

### 2. Soft-deleted Artist and Person aliases cannot be recovered through the list UI

Alias restore commands and buttons exist, but the list contracts/stores return only non-deleted aliases (`!IsDeleted`) and the editors do not expose an include-deleted switch. Consequently, a deleted alias is not returned for the visible Restore action. Add an Admin-only include-deleted read path and UI toggle, preserving public filtering.

### 3. Person activity periods lack an edit action in the editor

The Application command and API endpoint for `UpdatePersonActivityPeriod` exist. `PersonsEditor` currently offers Add, Delete and Restore for activity periods but no selection/edit form or Save action. Wire the existing update path into the UI and add coverage for editing dates, activity type, ongoing state and note.

### 4. UI/API N+1 request fan-out remains in relationship editors and detail pages

Current loops issue one HTTP request per parent record:

- `ArtistDetail` and `ArtistsEditor`: one LineUpMember list request per LineUp.
- `ReleaseDetail` and `ReleasesEditor`: one Track list request per ReleaseMedium.
- `ReleasesEditor.LoadVersionsAsync`: one RecordingVersion list request per Recording belonging to the selected Song.

Replace these loops with batch/aggregate endpoints or response projections that load the related collections in a bounded number of requests. Add tests that verify request count does not grow with the number of LineUps, media or recordings. This is separate from the already-merged database query batching for Release tracklists and ingestion duplicate detection.

### 5. Admin CRUD editors remain capped at the first 50 records

The public list pages are paginated, but the embedded admin editors for Artist, Person, Title, Song and Release still request `page=1&pageSize=50` and expose no page controls. This can hide records beyond the first page from administrators. Add server-side paging/search to the admin editors or provide a deliberate, bounded search workflow that can reach every record.

### 6. PostgreSQL coverage is still incomplete for some cross-entity invariants

Focused PostgreSQL tests now cover CatalogReference typed FKs/uniqueness, Person+solo Artist atomic rollback, Genre/Role restore conflicts, TitleSong uniqueness/restore and selected batch-query behavior. However, `PersonCreditIntegrationTests` and `ReleaseRecordingIntegrationTests` still use EF Core InMemory; no dedicated PostgreSQL test was identified for their full relational invariants. Add targeted PostgreSQL tests for constraints/transactions that InMemory cannot enforce, prioritizing Release/Recording and Person/credit relationships. Do not duplicate tests where an equivalent PostgreSQL test already exists.

## Evidence scope that still requires a domain decision

The current Evidence targets are LineUpMember, TitleCredit, SongCredit, RecordingCredit and PersonActivityPeriod. They do not include LineUp itself or direct Artist/Person/Title/Song identity/biographical assertions. CatalogReference supplies general bibliography but does not prove a particular fact. The original `source-evidence-model.md` proposal discusses LineUp existence/dates and other assertion aspects; whether those are required in V1 must be explicitly decided before expanding the schema.

## Next queue

1. Obtain explicit implementation approval for the already-decided Artist.Type slice, including its existing-row backfill/default policy.
2. Close the alias recovery and PersonActivityPeriod edit CRUD gaps.
3. Remove the identified UI/API N+1 request fan-out using batch/aggregate reads.
4. Add pagination or bounded search to the five admin editors.
5. Add focused PostgreSQL tests for the remaining relational invariants.
6. Decide the remaining Evidence target/aspect scope and keep documentation aligned with implemented behavior.

RP-001 remains **open**. This reconciliation changes no functional roadmap percentage and authorizes no schema, migration or application-code work.

# Rockpedia — official product concept

Status: **Owner-defined baseline**  
Defined: 2026-12-04

## 1. Product definition

**Rockpedia is an encyclopedia of rock music:** a structured catalog of artists and their albums, songs, and the people involved in creating and performing the music.

The encyclopedia is the central, shared body of information. Registered users can build a personal catalog by selecting eligible works associated with an Artist from the encyclopedia, including Albums, Singles and EPs. Community interaction includes numeric ratings, public user comments on Artists/Titles/Songs, and each user's private personal collection.

This definition is the product baseline. Future capabilities may be considered later, but must not be treated as current requirements without an explicit product decision.

## 2. Initial user capabilities

| Capability | Visitor | Registered user | Administrator |
|---|---:|---:|---:|
| Browse and consult the encyclopedia | Yes | Yes | Yes |
| Rate albums, singles and EPs from 1 to 5 | No | Yes | Yes |
| Add a public comment to an Artist, Title or Song | No | Yes | Yes |
| Report potentially incorrect encyclopedia information | No | Yes | Yes |
| Add an eligible Artist-associated Title (Album, Single, EP, etc.) to a personal catalog/collection | No | Yes | Yes |
| Create, edit or delete encyclopedia data | No | No | Yes |

### Important distinctions

- The **encyclopedia** is shared catalog data, administered centrally.
- A **personal catalog/collection** is a user's own selection of eligible Artist-associated Titles that already exist in the encyclopedia, including Albums, Singles and EPs. It is not a physical-copy inventory. It does not create or modify encyclopedia records.
- A **vote/rating** is a score from 1 to 5 for an eligible Title or Song. It contributes to the corresponding public ranking.
- A **community comment** is user-authored text about a specific Artist, Title or Song. It is separate from ratings and from private collection observations; it does not alter canonical encyclopedia data.
- An **information-correction report** lets a registered user alert Administrators that information in a shared encyclopedia record may be incorrect. It is a report for administrative review, not a user edit or direct change to canonical data. It is distinct from reporting an inappropriate community comment.
- Collection membership and rating are independent: adding a Title to a collection does not imply a vote, and voting does not imply collection membership.
- Administrator permissions cover all creation, editing and deletion of shared encyclopedia/catalog data, including Artist, Person, Title, Song, membership, lineup, credit, bibliographic Source and Evidence records. Ordinary users cannot perform these operations or submit edits that directly change canonical data.
- Only Administrators may maintain and refine the repository's normative Markdown research criteria and workflow documents. Criteria changes are version-controlled and reviewable; this does not imply an in-app Markdown editor or grant ordinary users access to modify research policy.
- Ordinary users may publish comments about Artists, Titles and Songs, and report potentially incorrect information in encyclopedia records. Administrators review these reports and decide whether a catalog correction is warranted; users cannot directly edit canonical data. This does not authorize public ownership inventories or user-submitted catalog edits.

## 3. Scope language

The product baseline includes a catalog of individual people involved in creating and performing the music, not only artists and releases. Each Person has a BirthName. A Person is distinct from an Artist identity: optional `Person.ArtistId` links the Person directly to their individual/solo Artist record, and the artist's public name is stored only in `Artist.Name`. Band participation is a separate membership relationship between Person and Artist. The same Person may therefore have a solo Artist identity and participate in a band. At minimum, a person must be identifiable and connected to the relevant artist or musical contribution so that the encyclopedia can explain who was involved. The exact credit vocabulary, relationship targets and minimum metadata remain domain-design questions. Rich biographies and complete historical lineup timelines are not implied.

The user explicitly identified albums, singles and EPs as items eligible for rating. The existing source model represents these as release types. The exact relationship between a canonical album/work and a specific edition/format must be resolved before ranking semantics are finalized.

## 4. Initial user experience and UI standards

- The home page is a dashboard showing statistics about the Rockpedia database/encyclopedia.
- Dashboard statistics must support drill-down: users can move from an aggregate number or breakdown to the records represented by it.
- MudBlazor is the standard UI component library.
- JavaScript is prohibited as a normal implementation choice. Blazor/.NET alternatives must be preferred; an exception can only be evaluated when no viable Blazor alternative exists and requires explicit approval.

### Person administration interaction

**Baseline behavior:**

The administrator's Person form includes a **“Solo Artist?”** checkbox. When selected, an artist/public-name field becomes required. Saving a new Person with this option creates the linked Artist automatically and assigns its generated Id to `Person.ArtistId` in the same atomic operation. **Proposed edit safeguards:** for an existing linked Person, the field should edit `Artist.Name`. Clearing the checkbox should unlink the Person without implicitly deleting the Artist record; deletion should be a separate integrity-checked operation.

## 5. Future possibilities — not baseline requirements

The source projects contain ideas or technical placeholders that may be reconsidered later:

- rich person biographies and extended biographical details;
- detailed historical lineups, time-bounded membership histories and advanced person-to-artist relationships;
- long-form editorial reviews beyond the approved user-comment capability;
- richer user profiles;
- detailed physical-copy collection metadata (format, condition, notes);
- search and advanced filtering;
- cover-art storage, resizing and thumbnail processing;
- mobile client and offline synchronization;
- broader identity-provider support.

These are **candidate future capabilities**, not commitments for the initial product.

## 6. Product decisions intentionally deferred

- How to represent people, musician credits, band membership and time-bounded lineups.
- Whether ratings attach to a canonical album/single/EP or to a concrete edition/release. This affects whether different formats of the same album share one ranking score or receive separate scores.
- Whether collection membership is simply a saved canonical Title or can later represent multiple physical copies/editions. The initial collection supports eligible Artist-associated Titles (Album, Single, EP and other approved TitleTypes), not Albums only.
- Exact rules for what qualifies as rock and which adjacent genres are included.
- The administrator-only catalog and research-policy maintenance boundary is part of the current product baseline. Any future moderated contribution process would require a separate explicit product decision.
- The required depth of biographies and discography metadata.
- Whether offline access and a MAUI client remain desirable future goals.

## 7. Relationship to source repositories

The four repositories are source material, not competing definitions of the product:

- **Rockpedia** is the primary source for the music catalog domain and the existing rating/collection concepts.
- **RockLib-V1** contributes a minimal Person concept and an ASP.NET Core Identity foundation.
- **RockLibNew** contributes an early shared Razor UI experiment across Blazor Server and MAUI Blazor Hybrid.
- **RockLibV2** contributes engineering patterns and documents a generic user/identity implementation; its user-management sample is not a Rockpedia feature definition.

See [source capability assessment](source-capability-assessment.md) for the observed implementation status, gaps and reusable ideas in each repository.


## 8. Person–Artist relationship lifecycle requirement

The accepted Person form checkbox defines the initial creation experience for a solo Artist identity. It does not settle the complete lifecycle of the relationship. The product owner explicitly requires future review of UI and business rules for unlinking a Person from an associated solo Artist and replacing that association.

Future design must distinguish associating an existing Artist, unlinking while preserving the Artist, replacing the linked Artist without transferring its other references, renaming the same Artist identity, and deleting an Artist under a separately defined dependency/history policy. The unlink-without-delete behavior is a proposed safeguard; detailed lifecycle semantics and UI remain future design work. No destructive behavior is implied by clearing the checkbox.

## 9. Domain decisions still requiring product closure

The following cannot be treated as settled merely because the source schema contains a particular FK or table:

- Rating identity: canonical Title versus concrete Release; the source currently uses Release.
- Collection identity: canonical Title versus concrete Release; owner clarification establishes any eligible Artist-associated Title (Album, Single, EP at minimum), not Albums only. The source currently uses Release.
- Ranking calculation, vote change/removal policy and any minimum-vote threshold.
- Song semantics (composition versus recorded performance) and whether Recording is required.
- Artist collaboration/co-primary rules and the scope of specific Person/Artist credits.
- Membership depth, genre taxonomy, date precision and provenance requirements.
- Catalog archival/deletion rules and preservation of historical/user references.

The architecture work should produce recommended defaults for these points, clearly labeled for owner confirmation, before generating persistence schema.

## 10. Owner-confirmed first-version catalog scope (2026-12-06)

**Status: Accepted by the product owner.** This section is authoritative where earlier exploratory wording in this document or linked proposals differs.

The first version is an encyclopedia of Artists and their works recorded in studio. The initial catalog includes studio Albums, Singles, EPs and other studio-release types explicitly supported by the catalog policy. Live recordings and live releases are out of first-version scope; they may be considered in a future extension.

For this first version:
- Do not introduce an independent `Recording` entity.
- `Song` is the canonical song identity used by the studio catalog.
- `Track` represents the appearance of a `Song` in a concrete `Release`, including edition-specific position and metadata.
- Song-level `Person`/`Role` credits describe participation in the cataloged studio song. This is a first-version simplification; it does not claim to distinguish multiple performances or alternate recordings of the same Song.
- Title-level credits remain separate and describe general participation in the Title.
- Live, alternate-take, remix, acoustic re-recording and other distinct-performance modeling is deferred with the future Recording/versioning extension.

This approval settles the first-version studio-only boundary and the non-use of Recording initially. It does not settle every credit role, collaboration policy, rating identity/formula, genre taxonomy, date precision or catalog lifecycle rule.


## User feedback and correction reports

Registered users may submit public community comments and alert Administrators about potentially incorrect encyclopedia information. These are distinct capabilities: comments are public user content, comment reports concern inappropriate comments, and catalog information reports request administrative review of a shared record. None grants ordinary users catalog-edit permissions. See [Community Comments and Catalog Reports](community-comments-and-catalog-reports.md) for the proposed relational design; it is not implementation authorization.


## 11. Owner clarification — curated studio Songbook catalog (2026-12-06)

The owner clarified that the first-version catalog is not intended to enumerate every title or edition ever made available by an Artist. Its purpose is to include the studio works that make sense to represent and complete the Artist's studio Songbook. Album, Single, EP and other supported studio TitleTypes remain within the studio-only baseline, but catalog inclusion is selective rather than an exhaustive commercial-release inventory. Compilation/Greatest Hits inclusion criteria remain open; such a Title should not be added solely to mirror every marketed collection, though it may be relevant where it contributes meaningful studio-song coverage otherwise missing.

For Line-up attribution, each Title may have zero or one Line-up. All Songs belonging to that Title are included in that Line-up's Songbook; no per-Song Line-up mapping is required. A Title without a Line-up remains valid.

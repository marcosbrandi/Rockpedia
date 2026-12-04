# Product concept assessment from source READMEs

Assessment date: 2026-12-04

## Purpose

This document captures what the four source repositories explicitly communicate about their purpose. It distinguishes product intent from technical implementation. A README that contains only a project title is not evidence of an undocumented product concept.

## 1. Rockpedia — the product definition

Source: [Rockpedia README](https://github.com/marcosbrandi/Rockpedia/blob/master/README.md)

The README gives the clearest product statement:

> A comprehensive rock music release catalog.

It describes a catalog centered on **rock music releases** — albums, EPs, singles and compilations — rather than a generic music player, social network or general-purpose artist directory.

The intended experience has two sides:

### Public catalog

- Public read access to the catalog.
- Browse/list and detail access to titles, releases, artists and songs.
- Release artwork/images.
- Multiple concrete formats for a title, including LP, CD, digital, cassette and vinyl single.
- A canonical title may have multiple releases/editions, each with its own tracklist.

### Personal and administrative capabilities

- Catalog maintenance is intended to be restricted to administrators.
- Authenticated users can rate releases and maintain personal collections.
- Ratings are on a five-star scale in the initial documented model.
- Collection entries can capture a user's relationship to a specific release.
- User identity and role are part of the application experience, although the README's described Supabase security implementation is not fully present in the inspected code.

### Planned capabilities

- MAUI client with offline synchronization.
- Pull/push synchronization endpoints.
- Search and filtering.
- User profiles and richer collection/rating experiences.
- Artwork storage and image processing.

These are documented intentions, not proof that the features are implemented or production-ready.

## 2. RockLib-V1 — a library/application foundation, not a documented product brief

Source: [RockLib-V1 README](https://github.com/marcosbrandi/RockLib-V1/blob/master/README.md)

The README contains only the heading **RockLib**. It does not define a target user, product purpose, domain, feature set or roadmap.

Therefore, no additional Rockpedia product requirements should be inferred from this README. The code may contain reusable concepts, but those belong in the technical/domain source assessment, not in a claimed README product vision.

## 3. RockLibNew — a host/UI experiment, not a documented product brief

Source: [RockLibNew README](https://github.com/marcosbrandi/RockLibNew/blob/master/README.md)

The README contains only the heading **RockLibNew**. It does not describe a business domain or product behavior.

The repository's project structure demonstrates a Blazor Server host, a MAUI Blazor Hybrid host and a shared UI project, but those are code-level architectural evidence, not README-defined product requirements.

The useful intent to carry forward is the exploration of shared Razor presentation across Blazor hosts. This does not establish that every future client must use Blazor Hybrid or that Razor UI is equivalent to native MAUI UI.

## 4. RockLibV2 — reusable technical platform, not the music product definition

Source: [RockLibV2 README](https://github.com/marcosbrandi/RockLibV2/blob/main/README.md)

The README describes a generic ASP.NET Core platform sample with:
- Minimal API;
- PostgreSQL and EF Core;
- Blazor WebAssembly;
- Aspire local orchestration;
- a user-management CRUD page;
- service defaults, health checks and observability.

Its example endpoints and user-management screen are scaffolding/sample capabilities. They should not be interpreted as the target product's core business domain.

The README's main contribution is an engineering and runtime pattern: a browser client consumes an API, the API owns persistence, PostgreSQL is orchestrated locally, and the solution has explicit project boundaries.

Its Azure/Supabase references are historical implementation context and are superseded by the accepted Rockpedia hosting decisions.

## 5. Consolidated understanding

The source READMEs support this interpretation:

**Rockpedia is a public-facing, curated catalog of rock music releases, with personal collection and rating features for registered users and controlled catalog administration.**

The core subject is the **release catalog**. Artists and songs are essential catalog dimensions, but the product is not merely a directory of bands or a list of songs. The distinction between a canonical work/title and its concrete releases/editions is central to the product.

The product should be designed around these user goals:

1. Discover and consult rock releases.
2. Understand which artist, title and songs are associated with a release.
3. Distinguish different releases/formats/editions of the same title.
4. Maintain a personal collection of releases.
5. Rate releases and potentially write reviews.
6. Contribute to or administer the catalog under explicit authorization.
7. Eventually use a mobile client with offline access/synchronization, if that remains a desired roadmap item.

The other repositories contribute implementation patterns and UI-host experiments. They do not redefine the product's music-catalog purpose.

## 6. Product questions to keep visible

These questions are not answered sufficiently by the READMEs and should remain open until product/domain design:

- Is the catalog limited strictly to rock and its subgenres, or may it include adjacent genres when relevant to an artist/release?
- Is the catalog intended to be discography-complete, curated, community-contributed, or a combination?
- Is a Title primarily an abstract album/EP/single work, while Release is a particular market/format/edition? How granular should pressing/catalog-number identity become?
- Does the catalog cover artists and people biographies, band lineups and musician histories, or only enough artist information to organize releases?
- Are ratings private by default, public, or configurable? Are written reviews part of the first release?
- Does a collection entry represent one owned physical copy, a digital ownership claim, or simply a saved release?
- Is offline MAUI synchronization still a product requirement, and which data must be available offline?
- Who may contribute catalog data, and what review/moderation workflow is required?

## 7. Evidence and implementation boundary

This assessment is based on the four root README files as they exist on their respective default branches at the time of review.

The RockLib-V1 and RockLibNew root READMEs are title-only. Their lack of product detail is explicitly recorded rather than filled with assumptions.

No source repository code, schema, migrations, user records or deployment configuration was changed by this assessment.

# Vertical slice example: Search Artists

This is a **structural example**, not implemented application code. It demonstrates how a single read use case crosses the solution boundaries while remaining organized by feature.

## User-visible behavior

A visitor enters a search term and receives a bounded, deterministically ordered page of artists. The API does not expose EF entities, and the browser does not access the database.

## Feature layout

```text
Rockpedia.Application/
└── Artists/
    └── Search/
        ├── SearchArtistsQuery.cs
        ├── SearchArtistsHandler.cs
        ├── SearchArtistsResult.cs
        └── SearchArtistsValidator.cs

Rockpedia.Api/
└── Features/
    └── Artists/
        └── SearchArtistsEndpoint.cs

Rockpedia.Contracts/
└── Artists/
    └── SearchArtistsResponse.cs

Rockpedia.Infrastructure/
└── Artists/
    └── SearchArtistsReader.cs

Rockpedia.Web/
└── Features/
    └── Artists/
        └── Search/
            ├── ArtistSearchPage.razor
            └── ArtistSearchClient.cs

tests/
├── Rockpedia.Application.Tests/
│   └── Artists/Search/
└── Rockpedia.Api.Tests/
    └── Artists/
```

Names and exact file boundaries may change during implementation. Avoid creating one-file-per-type mechanically when a smaller cohesive unit is clearer.

## Request flow

```mermaid
sequenceDiagram
    participant Browser as Blazor Web
    participant API as Minimal API
    participant Handler as Application handler
    participant Reader as Infrastructure reader
    participant DB as PostgreSQL

    Browser->>API: GET /api/artists?query=...
    API->>API: Bind and validate HTTP input
    API->>Handler: SearchArtistsQuery
    Handler->>Reader: Search with normalized criteria
    Reader->>DB: Filter, order and paginate
    DB-->>Reader: Projected rows + total count
    Reader-->>Handler: Read result
    Handler-->>API: SearchArtistsResult
    API-->>Browser: SearchArtistsResponse
```

## Responsibility by boundary

| Area | Responsibility |
|---|---|
| Web | Search input, loading/error/empty/results states and navigation |
| Contracts | Stable HTTP response shape, including pagination metadata |
| API | Route, HTTP binding, status codes and mapping |
| Application | Use-case input, validation, orchestration and result semantics |
| Infrastructure | Efficient database query and projection |
| Domain | Artist invariants and behavior; this read query need not instantiate aggregates if it does not need domain behavior |

## Illustrative application contract

The query expresses use-case intent, not HTTP-specific details:

```csharp
public sealed record SearchArtistsQuery(
    string? SearchTerm,
    int Page,
    int PageSize);
```

The handler depends on a narrow application port, for example an `IArtistSearchReader`, rather than on `DbContext` or an EF implementation. Infrastructure implements that port with an EF Core projection.

The API maps query-string parameters to the Application query and maps the result to a Contracts response. The Web client uses the Contracts response and never references Domain or Infrastructure.

## Expected behavior and tests

- Normalize and validate search criteria consistently.
- Enforce a maximum page size and deterministic ordering (including a stable tie-breaker).
- Return an empty page rather than treating no matches as an exceptional failure.
- Keep database filtering, ordering, counting and pagination server-side.
- Test query validation and handler behavior without a live database where possible.
- Test the EF query against the selected relational provider for translation and ordering behavior.
- Test API status codes and response shape.
- Test the UI's loading, empty, error and populated states without embedding business rules.

## Why this is a query slice

A read-only search does not automatically need a rich domain aggregate, repository abstraction or command pipeline. The feature still respects dependency boundaries and has an independently testable use-case contract. A future Create Artist command can use domain behavior and enforce administrator authorization without forcing the search query through the same write model.

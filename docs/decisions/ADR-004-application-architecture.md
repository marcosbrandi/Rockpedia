# ADR-004: Application architecture — Clean Architecture and Vertical Slices

- Status: Accepted
- Date: 2026-12-04

## Context

Rockpedia needs clear dependency boundaries without allowing the solution to become a collection of generic technical layers, excessive abstractions or one project per feature. The codebase is a modular monolith with a Minimal API backend, PostgreSQL/EF Core persistence and a Blazor WebAssembly client.

Clean Architecture and Vertical Slices address complementary concerns: dependency direction and feature organization.

## Decision

Adopt **Clean Architecture principles for dependency direction** and **Vertical Slices for application feature organization**.

1. **Domain** contains business concepts, invariants and domain behavior. It must not depend on ASP.NET Core, EF Core, Blazor, infrastructure providers or transport contracts.
2. **Application** contains use cases, commands, queries, validation, authorization requirements and the ports required by those use cases. It depends on Domain, not on Infrastructure implementations or hosting frameworks.
3. **Infrastructure** implements Application ports and contains EF Core/PostgreSQL persistence and external adapters. It may depend on Domain and Application abstractions.
4. **API** is the HTTP composition boundary. It maps feature endpoints, authenticates requests, invokes Application use cases and maps application outcomes to HTTP responses. It composes Application and Infrastructure.
5. **Contracts** contains explicit public API request/response models where sharing between API and Web is useful. It is not a home for EF entities or a dumping ground for internal application models.
6. **Web** consumes the API through HTTP and Contracts. It does not reference Domain or Infrastructure.
7. **Shared UI** contains reusable presentation components and abstractions, without server persistence or host-specific business logic.

### Vertical slice organization

- Organize Application and API code by business capability and use case.
- Keep each use case's handler, input/output models, validation and tests close together where practical.
- Infrastructure may group implementations by feature when that improves discoverability, while keeping persistence configuration and cross-cutting concerns coherent.
- Do not create a separate .NET project for every feature. Project boundaries exist to protect dependencies and reuse; slices are primarily folders/namespaces within those projects.

### Lightweight CQRS

- Distinguish queries from commands when their responsibilities differ.
- Queries may use purpose-built EF Core projections/read models and database-side aggregation; they do not need to load complete domain aggregates.
- Commands must enforce domain invariants and application authorization.
- Direct, explicit handler invocation is the default. MediatR, a mandatory mediator abstraction, message bus, Event Sourcing and distributed CQRS are not part of this decision.

### Contracts and mapping

- Application models describe use cases; Contracts describe the external HTTP boundary.
- API endpoints map between the two. They may be structurally similar, but should not be coupled by default.
- Never expose EF entities or tracked persistence objects as API responses.

## Consequences

- Dependency direction is testable and can be enforced through project references and architecture tests.
- Feature work is easier to locate because related use-case code is grouped by capability.
- Read and write paths can evolve independently without duplicating business rules.
- Some mapping between HTTP contracts and Application models is intentional boundary code.
- The design avoids mandatory dispatch frameworks and generic abstractions until a concrete need appears.

## Rejected defaults

- Layered architecture organized only by global technical folders such as Controllers/Services/Repositories/DTOs.
- One project per feature.
- Generic repository and Unit of Work wrappers over EF Core without a demonstrated requirement.
- Mandatory MediatR or message-bus infrastructure.
- Business rules enforced only by API endpoints or UI components.

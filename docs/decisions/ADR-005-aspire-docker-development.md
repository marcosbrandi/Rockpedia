# ADR-005: Aspire + Docker development environment

- Status: Accepted
- Date: 2026-12-04
- Scope: DEV only; shared principle for AI-Gateway, Auth-Gateway and Rockpedia.

## Context

The three projects are converging on shared infrastructure while preserving independent repositories, application boundaries and data ownership. Development must be reproducible and must not depend on host-installed application runtimes or database servers.

## Decision

- .NET Aspire is mandatory for DEV orchestration and is the source of truth for the local application model.
- Docker is mandatory for all application and infrastructure workloads.
- Aspire application resources must run as Docker/container resources. Default host-process project resources are not acceptable for application services.
- Each project remains independently runnable.
- Integrated development uses one shared local PostgreSQL container with a separate database and least-privilege user for each application.
- Projects do not share application tables, database credentials or migration ownership.
- Build, test and migration workloads must have reproducible container-based workflows.
- Ownership of the integrated Aspire AppHost and exact shared resource composition must be decided across the three repositories.
- Docker Compose may be generated or used as an auxiliary interoperability artifact, but it is not a parallel source of truth.

## Consequences

- Developers use Docker Engine/Desktop and Aspire tooling.
- Aspire is the entry point for starting and observing DEV resources.
- Container execution must be verified; a successful AppHost launch alone is insufficient.
- The integrated AppHost and shared PostgreSQL ownership are cross-repository decisions.

## Out of scope

HML and PRD topology, hosting, domains, reverse proxy, TLS, container registry, CI/CD, backups and production deployment are not decided by this ADR. They will be designed jointly across AI-Gateway, Auth-Gateway and Rockpedia.

## Related documents

- [Target architecture](../architecture/target-architecture.md)
- [Architecture documentation index](../architecture/README.md)

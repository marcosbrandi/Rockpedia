# ADR-001: Platform and hosting

- Status: Accepted
- Date: 2026-12-04

## Context

The source repositories contain different generations of .NET, hosting and persistence decisions. The consolidated project needs one coherent baseline that supports low-cost static frontend hosting, a separately hosted API, PostgreSQL and a future mobile client.

## Decision

- .NET 11 / C# 15.
- ASP.NET Core Minimal API.
- PostgreSQL with EF Core.
- Modular monolith organized by vertical slices.
- Blazor WebAssembly frontend published to GitHub Pages.
- Backend deployed as a Docker image to the planned VPS.
- GHCR for container images and GitHub Actions for CI/CD.
- Docker Compose for production container orchestration.
- .NET Aspire for local development only.
- A separate database and database user for each application on the shared PostgreSQL server.

The production pattern should align with the AI-Gateway deployment design where appropriate, without copying its application-specific configuration.

## Consequences

- The frontend and API are independently deployed and communicate over HTTPS.
- CORS, API URL configuration, TLS, secrets and version compatibility must be explicit.
- The backend container must not assume that Aspire is present in production.
- Production readiness remains unproven until VPS provisioning, deployment, TLS, backups/restore and rollback are validated.
- Supabase is not part of the planned VPS-hosted production architecture.

## Alternatives considered

- Supabase as the production database/auth/storage platform: rejected for this hosting direction.
- Azure Static Web Apps/Azure App Service: superseded by GitHub Pages plus VPS.
- Microservices: rejected; current scope is a modular monolith.

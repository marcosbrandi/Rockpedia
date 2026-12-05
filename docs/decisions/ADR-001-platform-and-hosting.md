# ADR-001: Platform and hosting

- Status: Accepted for platform and DEV; HML/PRD hosting deferred
- Date: 2026-12-04

## Context

The source repositories contain different generations of .NET, hosting and persistence decisions. The consolidated project needs one coherent platform and DEV baseline that supports Blazor WebAssembly, a separately containerized API, PostgreSQL and a future mobile client. HML and PRD hosting decisions must be coordinated with AI-Gateway and Auth-Gateway.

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

No project may independently select the shared HML/PRD infrastructure. The three projects will align those decisions together without sharing application databases, tables or release lifecycles.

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

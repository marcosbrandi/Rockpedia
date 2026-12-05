# Legacy setup guide — superseded

This file is retained to preserve a reference to the former Rockpedia setup workflow. Its instructions are obsolete and must not be followed for current development.

The old guide describes .NET 10, host-process execution, Docker Compose, direct PostgreSQL credentials and a previous application structure. Those steps conflict with the accepted .NET 11 + Docker + .NET Aspire development architecture.

Use the current guide instead:

- [Local development with Docker and .NET Aspire](docs/development/docker-aspire.md)
- [Target architecture](docs/architecture/target-architecture.md)
- [ADR-005: Aspire + Docker development](docs/decisions/ADR-005-aspire-docker-development.md)

No production hosting or deployment instructions are defined by the local development guide.

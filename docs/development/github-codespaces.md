# GitHub Codespaces

## Purpose

Codespaces is the cloud development environment for Rockpedia. It complements (and does not replace) the canonical Docker + .NET Aspire workflow described in [docker-aspire.md](docker-aspire.md). It is a development environment only; it is not HML/PRD hosting.

The repository includes `.devcontainer/devcontainer.json`, which provisions:

- .NET SDK 11 (the repository's `global.json` selects the exact SDK feature band).
- Docker CLI connected to the Codespaces host Docker engine, including Buildx and Docker Compose.
- Git and recommended C#/Blazor/Docker VS Code extensions.
- Private forwarded ports for the Aspire dashboard and Rockpedia Web.

## Create the Codespace

1. Open [marcosbrandi/Rockpedia](https://github.com/marcosbrandi/Rockpedia).
2. Select the `master` branch (or the feature branch you intend to work on).
3. Select **Code → Codespaces → Create codespace on ...**.
4. For the first run, use a 4-core machine if available; the API, Web, PostgreSQL and Aspire containers can be memory-intensive. A 2-core machine may work but can build more slowly or run short of memory.
5. Wait for the container setup to finish. The post-create command reports the selected .NET SDK and restores the pinned local Aspire CLI tool.

If the Codespace is created from a branch that does not yet contain this configuration, create it from the configuration branch or wait until this change is merged.

## Start Rockpedia

Open the integrated terminal at the repository root and run:

```bash
dotnet --version
docker version
dotnet tool list
dotnet tool run aspire -- run --apphost ./src/Rockpedia.AppHost/Rockpedia.AppHost.csproj
```

Aspire starts the existing AppHost, which builds and runs the PostgreSQL, API and Web containers. The Aspire dashboard URL is printed in the terminal. Open the forwarded **Aspire Dashboard** port (18888) from the Ports tab if needed. The Web application is exposed on the forwarded **Rockpedia Web** port (8080).

The AppHost is the source of truth for service composition. Do not start a second PostgreSQL container manually and do not use the retired Compose/Supabase workflow.

## Stop and preserve data

Press `Ctrl+C` in the terminal running Aspire. This stops the application resources; the PostgreSQL Docker volume is intended to persist across restarts of the AppHost within the Codespace.

When finished, use **Codespaces → Stop codespace**. Closing the browser tab does not necessarily stop the machine and compute usage may continue. Do not delete Docker volumes as a routine cleanup step.

## Security and operational boundaries

- Codespace ports are configured as **Private**. Keep them private; do not make the dashboard or development app public.
- Do not add credentials, tokens, connection strings with passwords or other secrets to this repository or devcontainer configuration. Use Codespaces Secrets only if a future task requires a secret.
- The current AppHost deliberately forces the API into Development mode because Auth-Gateway runtime integration is not complete. This environment is for development only and must never be promoted to production.
- Do not use production data or production credentials in the Codespace.
- Codespaces compute/storage quotas and charges depend on the account plan, machine type and usage. Check the current [GitHub Codespaces billing documentation](https://docs.github.com/en/billing/concepts/product-billing/github-codespaces) before selecting a larger machine.

## Runtime validation still required

A successful Codespace creation or image build does not prove the application runs correctly. The first runtime session must verify:

1. Codespace setup completed and `dotnet --version` reports SDK 11.
2. Docker CLI can reach the host engine.
3. Aspire dashboard shows PostgreSQL, API and Web healthy.
4. The forwarded Web port loads the Blazor application.
5. The API health endpoints and browser-to-API proxy work.
6. PostgreSQL readiness and persistence survive an AppHost restart.

Record the actual results and any screenshots after running these checks. Do not describe the runtime as validated before then.

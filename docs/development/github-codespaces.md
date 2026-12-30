# GitHub Codespaces — shared RockPedia ecosystem workspace

## Purpose and operating policy

This configuration is prepared for occasional, owner-authorized runtime, integration and visual validation. It is **not** the day-to-day development environment and does not start any project automatically.

Normal work remains on GitHub branches and pull requests; GitHub Actions remains the build/test authority. Create and use a Codespace only when an important change genuinely needs runtime validation or a real browser screenshot. Keep at most one Codespace active, stop it as soon as the validation session ends, and delete it when it is no longer needed. Set the personal default idle timeout to 15 minutes in GitHub Codespaces settings; do not enable prebuilds for this workflow. Check the current [GitHub Codespaces billing documentation](https://docs.github.com/en/billing/concepts/product-billing/github-codespaces) before use.

## Workspace model

Create the Codespace from the RockPedia repository. The Codespace is anchored to that repository, but its workspace can contain separate sibling clones:

- `/workspaces/RockPedia` — primary repository and this devcontainer.
- `/workspaces/Auth-Gateway` — central identity and OIDC service.
- `/workspaces/MusicHub` — independent provider discovery/integration service used by RockPedia's direct catalog/provider discovery path.
- `/workspaces/AI-Gateway` — independent AI capability service consumed by RockPedia's specialized catalog agents.

These remain independent Git repositories, with their own branches, commits, pull requests, project instructions, SDK pinning, Docker/Aspire topology and lifecycle. Do not combine them into a monorepo or share application databases. Their presence in one workspace does not itself implement or validate runtime integration. RockPedia consumes AI-Gateway as an integral service dependency for its AI-agent capabilities; AI-Gateway remains independently developed and versioned. MusicHub remains the direct provider discovery/integration path, not the host for RockPedia's AI agents.

The devcontainer requests only the additional GitHub permissions needed to clone, push code and open pull requests in Auth-Gateway, MusicHub and AI-Gateway: `contents: write` and `pull_requests: write`. GitHub prompts the owner to review and authorize these permissions when creating a **new** Codespace. They do not silently grant access: authorize only the listed repositories. Do not use broad `write-all` permissions or store a personal access token in the repository.

**Important:** GitHub applies changed repository permissions only to Codespaces created after the updated configuration is committed. Rebuilding an existing Codespace does not add these permissions. If a Codespace already exists, create a new one from the updated branch after this PR is merged. No Codespace needs to be created now.

## Create the Codespace later

1. Open [marcosbrandi/RockPedia](https://github.com/marcosbrandi/RockPedia).
2. Select `master` (or the intended feature branch after this configuration is merged).
3. Select **Code → Codespaces → Create codespace on ...**.
4. Review the requested Auth-Gateway, MusicHub and AI-Gateway repository permissions and authorize them only if they match this documented scope.
5. Choose the smallest machine that can run the validation being performed. Start with 2 cores; use a larger machine only if a measured memory/build constraint requires it.
6. Wait for the devcontainer setup to finish. It reports the .NET SDK and restores the Aspire CLI pinned by the RockPedia repository.

## Add the sibling repositories

From the RockPedia repository root in the integrated terminal:

```bash
git clone https://github.com/marcosbrandi/Auth-Gateway.git ../Auth-Gateway
git clone https://github.com/marcosbrandi/MusicHub.git ../MusicHub
git clone https://github.com/marcosbrandi/AI-Gateway.git ../AI-Gateway
```

GitHub's Codespaces credential integration should use the authorized Codespaces token. Do not paste tokens into terminal commands, Git remotes, files or shell history.

Then use **File → Add Folder to Workspace...** to add `../Auth-Gateway`, `../MusicHub` and `../AI-Gateway`. Save a personal multi-root workspace file outside the repository or keep it unsaved; do not commit a user-specific workspace file into RockPedia. Each folder retains its own Git source-control context. Before making changes, verify the active repository and branch in the Source Control view or with `git -C <folder> status --short --branch`.

The devcontainer installs .NET 11 as its base SDK. Before building any sibling repository, inspect its current `global.json`, required SDK/runtime versions and development guide; install or select any additional SDK required by that repository. Do not assume all repositories use the same SDK or that opening several repositories makes their services or databases one application.

## Run RockPedia

Open a terminal at `/workspaces/RockPedia` and run:

```bash
dotnet --version
docker version
dotnet tool list
dotnet tool run aspire -- run --apphost ./src/Rockpedia.AppHost/Rockpedia.AppHost.csproj
```

Aspire starts the existing RockPedia AppHost, which composes its PostgreSQL, API and Web containers. The Aspire dashboard URL is printed in the terminal. Dashboard, API and Web ports are assigned dynamically; use the URLs printed in the terminal and the VS Code **Ports** tab instead of fixed port numbers (validated in a real Codespace on 2026-12-17: Web responded 200, API and PostgreSQL healthy).

The AppHost is the source of truth for RockPedia service composition. Do not start a second PostgreSQL container manually or use the retired Compose/Supabase workflow.

## Run another repository

Stop the currently running Aspire application before starting another project's workload, unless a documented integration test explicitly requires both. Change to that repository's own root and follow its own development guide and pinned tool commands. Do not assume the RockPedia AppHost starts Auth-Gateway, MusicHub or AI-Gateway.

Keep each project's containers, ports, volumes, environment variables and migrations isolated according to its own documentation. Do not point one project's migrations at another project's database. Do not use production data or production credentials.

## Stop and preserve data

Press `Ctrl+C` in the terminal running Aspire or the relevant application. Stop the Codespace through **Codespaces → Stop codespace** when the validation session ends; closing the browser tab does not necessarily stop compute. The Codespace's disk and Docker volumes persist while the Codespace exists, so avoid keeping unnecessary clones, images and volumes. Delete the Codespace when it is no longer needed.

## Security boundaries

- Forwarded ports remain **Private**. Never expose the Aspire dashboard or development applications publicly.
- Do not commit secrets, tokens, private keys, password-bearing connection strings or personal data.
- Do not use production credentials or production data.
- The current RockPedia AppHost deliberately forces the API into Development mode because protected identity integration is not complete. The RockPedia ↔ AI-Gateway runtime contract/orchestration is also a separate integration gate; opening both repositories in one workspace does not implement or validate it.
- Repository permissions are scoped to Auth-Gateway, MusicHub and AI-Gateway, and to code push/pull-request operations. Do not broaden them without a specific approved need.

## Runtime validation evidence and remaining scope

**Rockpedia DEV was runtime-validated on 2026-12-17** in Codespace `special-halibut-579qjg55rjf9qq`: the solution built with zero errors; the Rockpedia AppHost started; Web returned HTTP 200; the API responded; and PostgreSQL plus the Aspire dashboard were healthy. The exact PR #64 head also passed GitHub Actions run [#50179916940](https://github.com/marcosbrandi/Rockpedia/actions/runs/50179916940). This is historical evidence for that Rockpedia DEV session, not a claim of current Codespaces availability, sibling-repository runtime integration, HML/PRD validation or production readiness.

For a future session or any sibling repository, validate only the project needed for that session:

1. Devcontainer setup completes and the expected .NET SDK is selected.
2. Docker CLI can reach the Codespaces host engine.
3. The selected project's documented Aspire resources become healthy; for a cross-service integration test, start only the explicitly required dependent services.
4. Its forwarded Web/API routes work in the browser.
5. Its database readiness and persistence survive an application restart.
6. Git access works only for the explicitly authorized repositories.

Codespaces use remains deferred/on-demand under the owner's quota-conscious policy. Record new outcomes and screenshots only after those checks; do not generalize the 2026-12-17 Rockpedia DEV validation to another project or environment.

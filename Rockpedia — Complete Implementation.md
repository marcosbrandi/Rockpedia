> **Historical plan — superseded.** This document describes the former .NET 10 / Supabase / GitHub Pages design from 2026-01-29. Its technology choices, setup instructions, schema decisions, authentication model, deployment assumptions and completion claims are not current. Use [README.md](README.md), [Target architecture](docs/architecture/target-architecture.md), [Domain closure proposal](docs/architecture/domain-closure-proposal.md) and [Docker + Aspire development guide](docs/development/docker-aspire.md) for the current project direction. The original plan is retained for historical context only.

---

Rockpedia — Complete Implementation Plan and Local Dev Runbook
=============================================================

Version: 1.0
Date: 2026-01-29
Author: Rockpedia Plan (prepared for marcosbrandi)

Table of contents
- Executive summary
- Final definitions & decisions
- High-level architecture
- Project layout and naming
- Database logical schema (confirmed)
- EF Core & .NET 10 considerations
- Local development: Supabase CLI + Docker (Option A)
- Step-by-step local runbook (commands)
- Dev helper scripts & docker-compose (content & purpose)
- Seeder & sample data (how to run)
- Minimal API surface (endpoints)
- RLS & security conceptual policies
- Image handling & thumbnail strategy
- MAUI offline sync design (sync protocol)
- Testing & QA
- CI/CD skeleton (GitHub Actions)
- Postman collection (how to use)
- Secrets & security checklist
- Backup & operational notes
- Migration & upgrade path
- Milestones & timeline
- Deliverables in scaffold PR
- Next actions & contact

-------------------------------------------------------------------------------
Executive summary
-------------------------------------------------------------------------------
Rockpedia is a rock releases catalog (albums/EPs/singles/compilations) with images, public read access, authenticated writes for admins, and authenticated users able to rate and maintain personal collections. The frontend is Blazor WebAssembly hosted on GitHub Pages (free-first). Supabase provides Postgres, Auth, and Storage. EF Core code-first (in Rockpedia.Api) drives schema from day one. The repo contains a minimal API (modern .NET 10 minimal endpoints) used for migrations and future hosting. Local dev runs a full Supabase stack via the supabase CLI + Docker so you can test Auth, RLS, Storage, and PostgREST locally.

-------------------------------------------------------------------------------
Final definitions & decisions
-------------------------------------------------------------------------------
- App name: Rockpedia
- Stack: Blazor WASM (GitHub Pages), Rockpedia.Api (.NET 10 + EF Core + Npgsql), Supabase (Postgres/Auth/Storage), shared UI as Razor Class Library, Shared.Models for DTOs/enums.
- Primary keys: GUID (uuid).
- Auth model: Supabase Auth. App has app_users reflecting Supabase users with Role enum (Basic = 0, Admin = 1) and IsActive boolean.
- Public reads: allowed.
- Writes to catalog: admin-only (admins in app_users).
- Authenticated users: allowed to create/update their own ratings and user collections.
- Image uploads: public Supabase Storage "covers" bucket; client-side resizing via tiny JS interop (200x200 thumbnail, 800px medium).
- EF Core: code-first migrations in Rockpedia.Api; you run migrations locally initially.
- Local dev environment: supabase CLI + Docker (Option A) to run a local Supabase stack that mirrors production.
- Schema: Entities — User, Artist, Song, Title, TitleSong, Release, Track, Rating, UserCollection; Genres stored as int[] in Title; Format is enum on Release; Release date fields fall back to Title values in app; Title includes default ordered song list.
- Seeder: included for sample data; admin seeding instructions included.
- Dev files included: docker-compose wrapper, dev start/stop scripts, GitHub Actions skeleton (disabled), Postman collection for minimal API.

-------------------------------------------------------------------------------
High-level architecture
-------------------------------------------------------------------------------
- Rockpedia.Web (Blazor WASM, static) — uses Rockpedia.Shared.UI and Rockpedia.Shared.Models. Talks directly to Supabase for reads and client-allowed writes (auth-managed).
- Rockpedia.Api (.NET 10 minimal API) — included in repo, provides EF Core DbContext and migrations; minimal endpoints for CRUD and sync placeholders; not hosted initially, later host to handle privileged ops.
- Supabase — Postgres (data), Storage (covers), Auth (users); RLS policies enforce write permissions, public read allowed.
- MAUI (future) — Blazor Hybrid reusing RCL & Shared.Models; local SQLite + EF Core for offline; sync with API later.

-------------------------------------------------------------------------------
Project layout and naming
-------------------------------------------------------------------------------
- Rockpedia.sln
  - src/Rockpedia.Web/           — Blazor WASM
  - src/Rockpedia.Shared.UI/     — Razor Class Library
  - src/Rockpedia.Shared.Models/ — DTOs and enums
  - src/Rockpedia.Api/           — .NET 10 minimal API + EF Core
  - src/Rockpedia.Maui/          — future

Migrations live under src/Rockpedia.Api/Migrations.

-------------------------------------------------------------------------------
Database logical schema (confirmed)
-------------------------------------------------------------------------------
Conventions
- PKs: Guid
- Audit fields: CreatedBy (Guid?), UpdatedBy (Guid?), CreatedAt, UpdatedAt
- Nullable fields noted explicitly
- Enums stored as integers

Entities

1) User
- Id : Guid (PK)
- Email : string (optional, unique)
- DisplayName : string (optional)
- Role : enum { Basic = 0, Admin = 1 }
- IsActive : bool (default true)
- CreatedAt : timestamp

2) Artist
- Id : Guid (PK)
- Name : string (required)
- Country : string (optional)
- CreatedBy, UpdatedBy : Guid? (FK → User)
- CreatedAt, UpdatedAt : timestamp

3) Song
- Id : Guid (PK)
- Title : string (required)
- DurationSeconds : int (optional)
- CreatedBy, UpdatedBy : Guid? (FK → User)
- CreatedAt, UpdatedAt : timestamp

4) Title
- Id : Guid (PK)
- ArtistId : Guid (FK → Artist) — primary credited artist
- Name : string (required)
- Year, Month, Day : ints (optional)
- Genres : int[] (array of Genre enum integers, optional)
- CreatedBy, UpdatedBy : Guid? (FK → User)
- CreatedAt, UpdatedAt : timestamp

4a) TitleSong (Title's default ordered songlist)
- TitleId : Guid (FK → Title)
- SongId : Guid (FK → Song)
- TrackNumber : int (required)
- Notes : string (optional)
- Composite key: (TitleId, SongId) or (TitleId, TrackNumber) as design specifics

5) Release
- Id : Guid (PK)
- TitleId : Guid (FK → Title) required
- ReleaseType : enum { Album=0, EP=1, Single=2, Compilation=3, Other=4 }
- Year, Month, Day : int? (default fallback: use Title values in app)
- Format : enum (one format per Release)
- CoverPath : string (optional)
- ThumbnailPath : string (optional)
- Notes : string (optional)
- IsDeleted : bool; DeletedAt : timestamp (optional)
- CreatedBy, UpdatedBy : Guid? (FK → User)
- CreatedAt, UpdatedAt : timestamp

6) Track
- Id : Guid (PK)
- ReleaseId : Guid (FK → Release)
- SongId : Guid (FK → Song)
- TrackNumber : int (optional)
- Notes : string (optional)
- CreatedBy, UpdatedBy : Guid? (FK → User)
- CreatedAt, UpdatedAt : timestamp

7) Rating
- Id : Guid (PK)
- ReleaseId : Guid (FK → Release)
- UserId : Guid (FK → User)
- Score : int (1..5)
- Review : string (optional)
- CreatedAt, UpdatedAt : timestamp
- Unique constraint: (ReleaseId, UserId)

8) UserCollection
- Id : Guid (PK)
- UserId : Guid (FK → User)
- ReleaseId : Guid (FK → Release)
- Format : enum (optional)
- Condition : string (optional)
- Notes : string (optional)
- CreatedAt, UpdatedAt : timestamp

Enumerations
- Role: Basic=0, Admin=1
- ReleaseType: Album=0, EP=1, Single=2, Compilation=3, Other=4
- Format: LP=0, CD=1, Digital=2, Cassette=3, VinylSingle=4
- Genre: list mapped to ints, used in Title.Genres array (e.g., Rock=0, HeavyMetal=1, Punk=2, ...)

Behavioral notes
- Release date fallback: UI/API should show Title date if Release date fields are null (app-level fallback).
- Title contains canonical default songlist (TitleSong) used to initialize Release tracks on creation.
- Multiple Formats for a Title = multiple Release rows pointing to same Title.
- No Release.ArtistId override for now.

-------------------------------------------------------------------------------
EF Core & .NET 10 considerations
-------------------------------------------------------------------------------
- All projects target .NET 10.
- Rockpedia.Api uses Npgsql.EntityFrameworkCore.PostgreSQL and Microsoft.EntityFrameworkCore.Design.
- Use top-level Program.cs minimal API style for Rockpedia.Api.
- EF Core code-first migrations: migrations live in src/Rockpedia.Api/Migrations.
- Use Guid PKs in entities; map to Postgres uuid type.
- Use user-secrets locally for ConnectionStrings:DefaultConnection, SUPABASE_URL, SUPABASE_ANON_KEY.
- Add db default gen_random_uuid() in migration for DB-side uuid defaults (for local supabase or Postgres).

-------------------------------------------------------------------------------
Local development: Supabase CLI + Docker (Option A)
-------------------------------------------------------------------------------
Why Option A
- Full local emulation of Supabase (Auth, Storage, Postgres, PostgREST)
- Test RLS/Storage/Auth flows locally without touching remote dev/prod
- Reproducible environment for contributors

Prerequisites
- Docker (Desktop or Engine)
- supabase CLI
- .NET 10 SDK
- dotnet-ef tool

Basic local workflow
1. supabase init
2. supabase start
3. set user-secrets in src/Rockpedia.Api using the local connection info supabase prints
4. dotnet ef database update (you run initial migration locally)
5. run seeder
6. dotnet run the Blazor Web (and optionally the Api)
7. supabase stop when done

-------------------------------------------------------------------------------
Step-by-step local runbook (commands)
-------------------------------------------------------------------------------
(Assume you cloned repo and are at repo root)

Install tools (if needed)
- Docker Desktop: https://www.docker.com/get-started
- supabase CLI:
  - macOS (Homebrew): brew install supabase/tap/supabase
  - or npm: npm i -g supabase
- .NET 10 SDK: https://dotnet.microsoft.com/
- dotnet-ef: dotnet tool install --global dotnet-ef

Start local Supabase
- supabase init         # first time only
- supabase start
- Note the printed values:
  - local Postgres connection string (LOCAL_DB_CONN)
  - local SUPABASE_URL (e.g., http://localhost:54321)
  - local SUPABASE_ANON_KEY

Configure user-secrets for Rockpedia.Api
- cd src/Rockpedia.Api
- dotnet user-secrets init
- dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<LOCAL_DB_CONN>"
- dotnet user-secrets set "SUPABASE_URL" "<LOCAL_SUPABASE_URL>"
- dotnet user-secrets set "SUPABASE_ANON_KEY" "<LOCAL_SUPABASE_ANON_KEY>"

Apply migrations (you will run this)
- cd src/Rockpedia.Api
- dotnet ef database update

Seed sample data
- dotnet run --project src/Rockpedia.Api -- seed
- Or run the provided seeder script (see README for exact command)

Seed admin user (example)
- Create a local Supabase auth user via Supabase Studio or CLI
- Copy its uid and then run the SQL snippet included in the README or run the seeder to insert app_users row with Role=Admin and IsActive=true

Run the Web locally
- cd src/Rockpedia.Web
- dotnet run
- Open the URL printed (e.g., https://localhost:5001 or http://localhost:5000) and verify UI

Stop local Supabase
- supabase stop

-------------------------------------------------------------------------------
Dev helper scripts & docker-compose
-------------------------------------------------------------------------------
I will include:
- dev/dev-start.sh  — supabase start wrapper
- dev/dev-stop.sh   — supabase stop wrapper
- dev/docker-compose.yml — Adminer service (optional) to browse local Postgres

Example dev/dev-start.sh:
```bash
#!/usr/bin/env bash
set -e
supabase start
echo "Local Supabase started. See supabase status for endpoints."
```

Example dev/dev-stop.sh:
```bash
#!/usr/bin/env bash
set -e
supabase stop
echo "Local Supabase stopped."
```

dev/docker-compose.yml (optional Adminer)
```yaml
version: '3.8'
services:
  adminer:
    image: adminer
    restart: unless-stopped
    ports:
      - 8080:8080
```

-------------------------------------------------------------------------------
Seeder & sample data
-------------------------------------------------------------------------------
- Dev seeder utility will populate:
  - ~3 Artists
  - ~5 Titles with TitleSong default tracklists
  - ~Songs used by Titles
  - ~Releases (multiple formats for some Titles)
  - Tracks per Release (initialized from TitleSong)
  - ~Ratings by sample users
  - ~UserCollection sample entry
- Usage:
  - dotnet run --project src/Rockpedia.Api -- seed
- Admin seeding:
  - Create local Supabase auth user, get uid, run SQL:
    - INSERT INTO app_users (id, email, display_name, role, is_active, created_at) VALUES ('<uid>'::uuid, 'devadmin@example.com', 'DevAdmin', 1, true, now());

-------------------------------------------------------------------------------
Minimal API surface (Rockpedia.Api)
-------------------------------------------------------------------------------
Public GETs (read-only)
- GET /api/titles
- GET /api/titles/{id}
- GET /api/releases
- GET /api/releases/{id}
- GET /api/artists
- GET /api/songs

Auth/Write endpoints
- POST /api/titles (admin)
- POST /api/releases (admin)
- POST /api/songs (admin)
- POST /api/ratings (authenticated user)
- POST /api/usercollection (authenticated user)

Sync placeholders
- GET /api/sync/pull?since={timestamp}
- POST /api/sync/push

Upload placeholder (future)
- POST /api/uploads/process (server-side thumbnailing when API is hosted)

-------------------------------------------------------------------------------
RLS & security conceptual policies
-------------------------------------------------------------------------------
- Enable RLS on tables requiring protection
- Public SELECT policy on Titles/Releases/Artists/Tracks (allow read)
- Admin-only policy for INSERT/UPDATE/DELETE on catalog tables:
  - Allow if auth.uid() in app_users with Role = Admin and IsActive = true
- Ratings/UserCollection:
  - Allow insert/update/delete if user_id = auth.uid()::uuid and IsActive = true
- Do not expose service_role_key to client

-------------------------------------------------------------------------------
Image handling & thumbnail strategy
-------------------------------------------------------------------------------
Phase 1 (client-side)
- JS interop canvas-based resizing:
  - Thumbnail: 200x200 (square)
  - Medium: 800px max dimension (preserve aspect)
- Upload both sizes to public Supabase Storage 'covers' bucket
- Store paths in Release.CoverPath and Release.ThumbnailPath

Phase 2 (server-side / when API hosted)
- Implement /api/uploads/process to accept image and generate server-side thumbnails with ImageSharp
- Provide a background job to process existing originals and create consistent thumbnails
- Pros: consistent quality and reprocessing; Cons: requires hosting and compute.

-------------------------------------------------------------------------------
MAUI offline sync design
-------------------------------------------------------------------------------
- Device local DB: EF Core + SQLite subset of entities (Title, Release, Song, Track, Rating, UserCollection)
- Change tracking: ChangeQueue or IsDirty flags
- Sync protocol:
  - Push: POST /api/sync/push {changes: [...]}
  - Pull: GET /api/sync/pull?since={timestamp}
- Conflict resolution: last-write-wins by UpdatedAt initially; add conflict UI later if needed

-------------------------------------------------------------------------------
Testing & QA
-------------------------------------------------------------------------------
- Unit tests for EF mappings and domain logic
- Integration tests for API (when hosted) using a disposable test DB or a dev Supabase instance
- Manual QA: run local supabase, test public reads, admin writes, ratings, collection, image upload/resizing

-------------------------------------------------------------------------------
CI/CD skeleton (GitHub Actions)
-------------------------------------------------------------------------------
- Provided skeleton workflow file (.github/workflows/ci-deploy-skeleton.yml) is disabled by default (if: false)
- Jobs:
  - Run (optional) migrations: dotnet ef database update using SUPABASE_DB_CONN secret
  - Build & publish Rockpedia.Web static files and deploy to GitHub Pages
- When enabling: add SUPABASE_DB_CONN, SUPABASE_URL, SUPABASE_ANON_KEY to GitHub Secrets

-------------------------------------------------------------------------------
Postman collection
-------------------------------------------------------------------------------
- Postman collection JSON included in postman/Rockpedia-API-collection.json
- Import into Postman and test local API endpoints (adjust host/port if needed)
- Use Authorization header 'Bearer <supabase_jwt>' for auth-protected endpoints

-------------------------------------------------------------------------------
Secrets & security checklist
-------------------------------------------------------------------------------
- Do not commit:
  - supabase service_role_key
  - full DB connection strings with passwords
- Local secrets: use dotnet user-secrets for Rockpedia.Api
- CI secrets: GitHub Actions secrets (SUPABASE_DB_CONN)
- RLS ensures unauthorized writes are blocked even if anonymous anon key exists

-------------------------------------------------------------------------------
Backup & operational notes
-------------------------------------------------------------------------------
- Use Supabase backup/export feature periodically
- For images: consider exporting or archiving storage contents periodically
- Monitor DB size, storage usage, and usage patterns; set alerts

-------------------------------------------------------------------------------
Migration & upgrade path
-------------------------------------------------------------------------------
- Phase 1: WASM + Supabase; EF migrations run locally by you
- Phase 2: Host Rockpedia.Api (provider to be chosen) to manage privileged operations and server-side processing
- Phase 3: Improve search & indexing, add CDN, scale storage, and production monitoring

-------------------------------------------------------------------------------
Milestones & timeline
-------------------------------------------------------------------------------
- Milestone 0 — Repo & dev Supabase prep (you) — create repo, create local Supabase dev project
- Milestone 1 — Scaffold PR (me) — solution + migrations + seeder + UI stubs + scripts
- Milestone 2 — Local dev & migration (you) — run local stack, apply migration, seed admin
- Milestone 3 — Basic features & public deploy (you/me) — UI flows, auth, GitHub Pages
- Milestone 4 — Host API & server tasks (future) — host, thumbnail processing, sync endpoints
- Milestone 5 — MAUI app (future) — offline sync & distribution

-------------------------------------------------------------------------------
Deliverables in scaffold PR
-------------------------------------------------------------------------------
- Rockpedia.sln and projects (Web, Shared.UI, Shared.Models, Api)
- EF Core models & InitialCreate migration
- Dev seeder + instructions
- Minimal RCL UI stubs (Releases list & detail)
- Tiny JS image resize helper
- Dev helper scripts & docker-compose wrapper
- GitHub Actions workflow skeleton (disabled)
- Postman collection
- README / runbook (this document)

-------------------------------------------------------------------------------
Next actions (what I need from you)
-------------------------------------------------------------------------------
1. Create GitHub repo named "Rockpedia" in your account (owner = marcosbrandi). Do not add other files.
2. Tell me the repo owner/repo string here (e.g., marcosbrandi/Rockpedia).
3. Confirm you’re ready for me to open the PR and I will:
   - Create a feature branch, add the scaffold, and open the PR with full instructions.
4. You will run the initial migration locally (per our agreement) after PR is open.

-------------------------------------------------------------------------------
Contact & follow-up
-------------------------------------------------------------------------------
When you are ready, tell me the repo name and “go” and I’ll prepare the branch and open the PR with everything described above.

End of plan
# Rockpedia

> **Architecture transition notice:** This README still contains setup and hosting instructions from the earlier Rockpedia implementation. The current target architecture is documented in [Target Architecture](docs/architecture/target-architecture.md). For DEV, .NET Aspire is mandatory for orchestration and Docker for all application/infrastructure workloads. HML and PRD hosting decisions are deferred to the shared architecture across AI-Gateway, Auth-Gateway and Rockpedia. Do not use the legacy Supabase/GitHub Pages/VPS instructions below as the current target.\n
A comprehensive rock music release catalog built with Blazor WebAssembly, .NET 10, and Supabase.

## Overview

Rockpedia is a rock releases catalog (albums/EPs/singles/compilations) with images, public read access, authenticated writes for admins, and authenticated users able to rate and maintain personal collections. The frontend is Blazor WebAssembly hosted on GitHub Pages (free-first). Supabase provides Postgres, Auth, and Storage. EF Core code-first (in Rockpedia.Api) drives schema from day one.

## Architecture

- **Rockpedia.Web** - Blazor WebAssembly (static) for public UI
- **Rockpedia.Shared.UI** - Razor Class Library with reusable UI components
- **Rockpedia.Shared.Models** - Shared DTOs and enums
- **Rockpedia.Api** - .NET 10 minimal API + EF Core for migrations and future hosting
- **Supabase** - PostgreSQL database, Auth, and Storage

## Features

- ✅ Public read access to rock releases catalog
- ✅ Admin-only write access for catalog management
- ✅ User ratings and personal collection management (authenticated)
- ✅ Multiple formats per release (LP, CD, Digital, Cassette, Vinyl Single)
- ✅ Client-side image resizing for thumbnails
- ✅ EF Core migrations with PostgreSQL
- ✅ Minimal API endpoints for CRUD operations
- 🚧 MAUI offline sync (planned)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Docker Desktop](https://www.docker.com/get-started) (for local Supabase)
- [Supabase CLI](https://supabase.com/docs/guides/cli)
  - macOS: `brew install supabase/tap/supabase`
  - npm: `npm i -g supabase`
- dotnet-ef tool: `dotnet tool install --global dotnet-ef`

## Local Development Setup

### 1. Clone the Repository

```bash
git clone https://github.com/marcosbrandi/Rockpedia.git
cd Rockpedia
```

### 2. Start Local Supabase

```bash
# Initialize Supabase (first time only)
supabase init

# Start local Supabase stack
supabase start
# or use the helper script
./dev/dev-start.sh
```

Take note of the printed values:
- `DB URL` - PostgreSQL connection string
- `API URL` - Local Supabase URL (e.g., http://localhost:54321)
- `anon key` - Anonymous key for client-side API calls

### 3. Configure User Secrets

```bash
cd src/Rockpedia.Api

# Initialize user secrets
dotnet user-secrets init

# Set connection string (use the DB URL from supabase start)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "postgresql://postgres:postgres@localhost:54322/postgres"

# Set Supabase credentials (optional, for future use)
dotnet user-secrets set "SUPABASE_URL" "http://localhost:54321"
dotnet user-secrets set "SUPABASE_ANON_KEY" "<your-local-anon-key>"
```

### 4. Apply Database Migrations

```bash
cd src/Rockpedia.Api
dotnet ef database update
```

### 5. Seed Sample Data

```bash
cd src/Rockpedia.Api
dotnet run -- seed
```

This will populate the database with:
- 3 sample artists (Metallica, Iron Maiden, AC/DC)
- 5 songs
- 3 titles
- 4 releases (multiple formats)
- Tracks for each release

### 6. Run the Application

**Run the API (optional):**
```bash
cd src/Rockpedia.Api
dotnet run
# API will be available at http://localhost:5000
```

**Run the Blazor Web App:**
```bash
cd src/Rockpedia.Web
dotnet run
# App will be available at https://localhost:5001
```

### 7. Stop Local Supabase

```bash
supabase stop
# or use the helper script
./dev/dev-stop.sh
```

## Project Structure

```
Rockpedia/
├── src/
│   ├── Rockpedia.Web/           # Blazor WASM frontend
│   ├── Rockpedia.Shared.UI/     # Razor Class Library (UI components)
│   ├── Rockpedia.Shared.Models/ # DTOs and enums
│   ├── Rockpedia.Api/           # .NET 10 minimal API + EF Core
│   │   ├── Data/
│   │   │   ├── RockpediaDbContext.cs
│   │   │   ├── DataSeeder.cs
│   │   │   └── RockpediaDbContextFactory.cs
│   │   ├── Endpoints/
│   │   │   └── ApiEndpoints.cs
│   │   └── Migrations/
│   └── Rockpedia.Maui/          # (Future) MAUI app
├── dev/
│   ├── dev-start.sh             # Start local Supabase
│   ├── dev-stop.sh              # Stop local Supabase
│   └── docker-compose.yml       # Adminer (optional DB browser)
├── postman/
│   └── Rockpedia-API-collection.json
└── .github/
    └── workflows/
        └── ci-deploy-skeleton.yml  # CI/CD skeleton (disabled)
```

## Database Schema

### Entities

- **User** - App users with Role (Basic/Admin) and IsActive flag
- **Artist** - Music artists with name and country
- **Song** - Individual songs with duration
- **Title** - Album/EP/Single title with default tracklist
- **TitleSong** - Default ordered song list for a Title
- **Release** - Physical/digital release of a Title (format-specific)
- **Track** - Songs in a specific Release
- **Rating** - User ratings (1-5 stars) for releases
- **UserCollection** - Personal collection entries

### Enumerations

- **Role**: Basic (0), Admin (1)
- **ReleaseType**: Album (0), EP (1), Single (2), Compilation (3), Other (4)
- **Format**: LP (0), CD (1), Digital (2), Cassette (3), VinylSingle (4)
- **Genre**: Rock (0), HeavyMetal (1), Punk (2), Alternative (3), etc.

## API Endpoints

### Public (GET)
- `GET /api/titles` - List all titles
- `GET /api/titles/{id}` - Get title by ID
- `GET /api/releases` - List all releases
- `GET /api/releases/{id}` - Get release by ID
- `GET /api/artists` - List all artists
- `GET /api/songs` - List all songs

### Admin (POST) - Auth Required
- `POST /api/titles` - Create new title
- `POST /api/releases` - Create new release
- `POST /api/songs` - Create new song

### User (POST) - Auth Required
- `POST /api/ratings` - Create/update rating
- `POST /api/usercollection` - Add to personal collection

### Sync Placeholders (Future)
- `GET /api/sync/pull?since={timestamp}` - Pull changes
- `POST /api/sync/push` - Push changes

## Postman Collection

Import the Postman collection from `postman/Rockpedia-API-collection.json` to test the API endpoints.

1. Import into Postman
2. Set the `baseUrl` variable (e.g., `http://localhost:5000`)
3. For authenticated endpoints, set the `supabaseJwt` variable with a valid JWT token

## Development Tools

### Adminer (Optional Database Browser)

```bash
cd dev
docker-compose up -d
```

Access Adminer at http://localhost:8080 to browse the local PostgreSQL database.

## Seeding Admin User

To create an admin user:

1. Create a user in Supabase Auth (via Supabase Studio or CLI)
2. Get the user's UUID
3. Run SQL in your database:

```sql
INSERT INTO app_users (id, email, display_name, role, is_active, created_at)
VALUES ('<user-uuid>'::uuid, 'admin@example.com', 'Admin', 1, true, now());
```

## CI/CD Deployment

The CI/CD workflow is disabled by default (`ci-deploy-skeleton.yml`). To enable:

1. Remove the `if: false` conditions in the workflow file
2. Add GitHub repository secrets:
   - `SUPABASE_DB_CONN` - Production PostgreSQL connection string
   - `SUPABASE_URL` - Supabase project URL
   - `SUPABASE_ANON_KEY` - Supabase anonymous key
3. Configure GitHub Pages to use the `gh-pages` branch

## Security Notes

- Never commit `service_role_key` to the repository
- Use dotnet user-secrets for local development
- Enable RLS (Row Level Security) policies in Supabase for production
- Client-side uses `anon key` only; sensitive operations require Auth

## Future Enhancements

- [ ] Supabase Auth integration
- [ ] Image upload to Supabase Storage
- [ ] Server-side image processing (when API is hosted)
- [ ] MAUI app with offline sync
- [ ] Search and filtering
- [ ] User profiles and collections
- [ ] Advanced rating system with reviews

## License

[Add your license here]

## Contributing

Contributions are welcome! Please open an issue or submit a pull request.

## Contact

For questions or feedback, please contact [marcosbrandi].

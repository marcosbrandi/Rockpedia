# Copilot Instructions for Rockpedia

## Project Overview

Rockpedia is a rock music release catalog built with:
- **Frontend**: Blazor WebAssembly (static, hosted on GitHub Pages)
- **Backend**: .NET 10 minimal API with EF Core
- **Database**: PostgreSQL via Supabase
- **Auth**: Supabase Auth for admin/user access

Four main projects: `Rockpedia.Api`, `Rockpedia.Web`, `Rockpedia.Shared.Models`, `Rockpedia.Shared.UI`

## Build and Run Commands

### Start Local Development Environment
```bash
supabase start  # or ./dev/dev-start.sh
cd src/Rockpedia.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "postgresql://postgres:postgres@localhost:54322/postgres"
dotnet ef database update
dotnet run -- seed
```

### Run Individual Projects
- **API**: `cd src/Rockpedia.Api && dotnet run` (http://localhost:5000)
- **Web UI**: `cd src/Rockpedia.Web && dotnet run` (https://localhost:5001)

### Database Migrations
```bash
cd src/Rockpedia.Api
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

### Build Solution
```bash
dotnet build
```

### Stop Development Environment
```bash
supabase stop  # or ./dev/dev-stop.sh
```

## Architecture Patterns

### Entity Organization
Database entities live in `Rockpedia.Shared.Models/Entities/`:
- **User**: App users with Role (Basic/Admin) and IsActive status
- **Artist**: Music artists with name and country
- **Title**: Album/EP/Single with default tracklist (TitleSongs)
- **Release**: Physical/digital release of a Title with specific format
- **Track**: Songs in a specific Release
- **Rating**: User ratings (1-5 stars) for releases
- **UserCollection**: User's personal collection entries

### API Endpoint Pattern
All endpoints defined in `Rockpedia.Api/Endpoints/ApiEndpoints.cs` using minimal APIs with this structure:
```csharp
app.MapGet("/api/resource", async (RockpediaDbContext db) =>
{
    // Use db.ResourceName with Include() for eager loading relationships
    return Results.Ok(resource);
}).WithName("GetResourceName");
```

### DbContext Configuration
`RockpediaDbContext` in `Rockpedia.Api/Data/` uses fluent API in `OnModelCreating()` to:
- Map tables to snake_case (e.g., "app_users", "created_at")
- Configure default values with `HasDefaultValueSql()`
- Define relationships and constraints

### UI Component Pattern
Blazor components in `Rockpedia.Shared.UI/Pages/` follow:
- Component file: `ComponentName.razor` (markup)
- Code-behind: `ComponentName.razor.cs` (logic) for anything beyond simple data binding

## Key Conventions

### Naming
- **Entities**: PascalCase (e.g., `Title`, `Release`)
- **Tables**: snake_case (e.g., `app_users`, `created_at`) via `HasColumnName()`
- **Enums**: Values are PascalCase (e.g., `Role.Admin`, `Format.CD`)
- **API routes**: `/api/resource` format (GET for read, POST for write)

### Database Identity
- All primary keys are `Guid` with `HasDefaultValueSql("gen_random_uuid()")`
- Timestamps use `DateTime` with `HasDefaultValueSql("now()")`
- Soft deletes use `IsDeleted` flag: filter with `.Where(r => !r.IsDeleted)`

### Entity Relationships
- Use explicit `Include()` in EF Core queries to load related entities
- Pattern: `.Include(e => e.RelatedEntity).ThenInclude(re => re.NestedRelation)`

### Configuration Management
- Local development: `dotnet user-secrets` for connection strings
- No secrets committed to repo
- `appsettings.Development.json` for non-sensitive dev config

### Migrations and Schema
- Always create migrations for schema changes: `dotnet ef migrations add <Name>`
- Test migrations locally before committing
- Migration names should be descriptive (e.g., `AddUserRoleColumn`, `CreateTitleSongsTable`)

## Testing the API

Use the Postman collection at `postman/Rockpedia-API-collection.json`:
1. Import into Postman
2. Set `baseUrl` variable to `http://localhost:5000`
3. For authenticated endpoints, provide a Supabase JWT in the `supabaseJwt` variable

Or test with curl:
```bash
curl http://localhost:5000/api/releases
curl http://localhost:5000/api/artists
```

## Common Tasks

### Add a New API Endpoint
1. Add entity to `RockpediaDbContext` (if new table)
2. Create migration: `dotnet ef migrations add AddFeatureName`
3. Add endpoint in `ApiEndpoints.MapEndpoints()` with proper `Include()` calls
4. Test with Postman or curl

### Modify Database Schema
1. Update entity class in `Rockpedia.Shared.Models/Entities/`
2. Create migration: `dotnet ef migrations add <Description>`
3. Review migration file for accuracy
4. Apply: `dotnet ef database update`

### Add UI Component
1. Create `.razor` file in `Rockpedia.Shared.UI/Pages/`
2. If logic is needed, add `.razor.cs` code-behind
3. Use `@inject` for services, `@page` for routes
4. Import in component's `_Imports.razor` if needed

## MCP Servers for Enhanced Development

### Recommended MCP Servers

1. **GitHub MCP Server**
   - Use to inspect issues, PRs, commits, and repository metadata
   - Example: "Show me open issues" or "Get the latest commits"

2. **Postgres MCP Server**
   - Connect to your local Supabase PostgreSQL instance
   - Configuration: Use the connection string from `dotnet user-secrets list`
   - Example commands:
     ```
     \dt                              -- List all tables
     SELECT * FROM app_users;         -- Query users
     SELECT * FROM titles LIMIT 10;   -- Query titles
     ```
   - Useful for: Inspecting schema, testing queries, validating data during development

3. **Docker MCP Server**
   - Manage Supabase local dev stack
   - Example: "Show running containers" or "Check logs"

### Setup Instructions

**Postgres MCP Server:**
1. Get your local connection string: `dotnet user-secrets list` (in `src/Rockpedia.Api/`)
2. Configure MCP with connection string: `postgresql://postgres:postgres@localhost:54322/postgres`
3. Once running, use `\dt` to list tables or query directly: `SELECT COUNT(*) FROM artists;`

**GitHub MCP Server:**
1. Already available through Copilot CLI
2. Use to search commits, check PR status, or review issues

## Important Notes

- **Connection String**: Uses PostgreSQL with Npgsql, configure via `dotnet user-secrets` for local dev
- **CORS**: Enabled for all origins in development (see `Program.cs`)
- **Blazor Hosting**: Web is WASM, static files only—no server-side rendering
- **Seeding**: `dotnet run -- seed` populates with sample data (artists, songs, releases)
- **GitHub Pages Deployment**: Web project publishes to `gh-pages` branch for hosting

# Rockpedia Quick Start Guide

This guide will help you get Rockpedia running locally in under 10 minutes.

## Prerequisites Check

Before starting, make sure you have installed:
- ✅ .NET 10 SDK
- ✅ Docker Desktop (running)
- ✅ Supabase CLI
- ✅ dotnet-ef tool

**Run this to validate your setup:**
```bash
./dev/validate-setup.sh
```

## Step-by-Step Setup

### 1. Start Supabase (2 minutes)

```bash
# Initialize (first time only)
supabase init

# Start local stack
./dev/dev-start.sh
```

**Important:** Copy these values from the output:
- `DB URL` (looks like: postgresql://postgres:...)
- `API URL` (looks like: http://localhost:54321)
- `anon key` (long string)

### 2. Configure Secrets (1 minute)

```bash
cd src/Rockpedia.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_DB_URL_HERE"
```

Replace `YOUR_DB_URL_HERE` with the DB URL from step 1.

### 3. Create Database Schema (1 minute)

```bash
# From src/Rockpedia.Api directory
dotnet ef database update
```

### 4. Seed Sample Data (1 minute)

```bash
# From src/Rockpedia.Api directory
dotnet run -- seed
```

This creates:
- 3 artists (Metallica, Iron Maiden, AC/DC)
- 5 songs
- 3 titles
- 4 releases

### 5. Run the Application (1 minute)

**Option A: Run Web Only**
```bash
cd src/Rockpedia.Web
dotnet run
```

Visit: https://localhost:5001

**Option B: Run Both API and Web**

Terminal 1 (API):
```bash
cd src/Rockpedia.Api
dotnet run
```

Terminal 2 (Web):
```bash
cd src/Rockpedia.Web
dotnet run
```

Visit: https://localhost:5001 (Web) and http://localhost:5000 (API)

## Verify It Works

1. Open https://localhost:5001
2. Click "Releases" in the menu
3. You should see an empty list (UI is a stub, API integration pending)

## Test the API

### Using curl:
```bash
# Get all releases
curl http://localhost:5000/api/releases

# Get all artists
curl http://localhost:5000/api/artists
```

### Using Postman:
1. Import `postman/Rockpedia-API-collection.json`
2. Set `baseUrl` to `http://localhost:5000`
3. Test the "Get All Releases" request

## Common Issues

### Docker not running
**Error:** "Cannot connect to Docker daemon"
**Fix:** Start Docker Desktop

### Port already in use
**Error:** "Address already in use"
**Fix:** Stop any apps using ports 5000, 5001, or 54321

### Migration fails
**Error:** "Unable to connect to database"
**Fix:** Make sure Supabase is running (`supabase status`)

### Build fails
**Error:** Various compilation errors
**Fix:** Restore packages: `dotnet restore`

## Next Steps

Now that you have Rockpedia running:

1. **Explore the code:**
   - Check out `src/Rockpedia.Api/Endpoints/ApiEndpoints.cs`
   - Look at entity models in `src/Rockpedia.Shared.Models/`
   - Browse UI components in `src/Rockpedia.Shared.UI/Pages/`

2. **Make changes:**
   - Follow the [CONTRIBUTING.md](CONTRIBUTING.md) guide
   - Test your changes locally
   - Submit a pull request

3. **Learn more:**
   - Read the full [README.md](README.md)
   - Review the [Implementation Plan](Rockpedia%20—%20Complete%20Implementation.md)

## Stopping Everything

When you're done:

```bash
# Stop Supabase
./dev/dev-stop.sh

# Or manually
supabase stop
```

## Need Help?

- Check the [README.md](README.md) for detailed docs
- Open an issue on GitHub
- Review the Implementation Plan document

Happy coding! 🎸

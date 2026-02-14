# Rockpedia - Docker Setup Guide

## ? Quick Setup - 5 Minutes

Follow these steps **in order** to get Rockpedia running locally with Docker.

---

## ?? IMPORTANT: Start Docker Desktop First!

**Before running any commands below:**

1. **Open Docker Desktop application**
2. **Wait for it to fully start** (whale icon in system tray should be steady, not animated)
3. **Verify it's running**: Bottom left corner should say "Docker Desktop is running"

**Test Docker is ready:**
```powershell
docker ps
```

If you see a table with headers (CONTAINER ID, IMAGE, etc.), Docker is ready! ?

---

## Prerequisites Check

Run these commands to verify you have everything:

```powershell
docker --version
dotnet --version
dotnet ef --version
```

**If `dotnet ef` is missing or old:**
```powershell
dotnet tool install --global dotnet-ef
dotnet tool update --global dotnet-ef

```

---

## Step 1: Start PostgreSQL with Docker

**? File already created:** `docker-compose.local.yml` exists in your repo root.

Start PostgreSQL:
```powershell
docker-compose -f docker-compose.local.yml up -d
```

Verify it's running:
```powershell
docker ps
```

You should see `rockpedia-db` container running.

**If you get "pipe/dockerDesktopLinuxEngine" error:**
- Docker Desktop is not running! Go back to the ?? IMPORTANT section above.

---

## Step 2: Configure Connection String

```powershell
cd src\Rockpedia.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=54322;Database=postgres;Username=postgres;Password=postgres"
```

Verify:
```powershell
dotnet user-secrets list
```

You should see:
```
ConnectionStrings:DefaultConnection = Host=localhost;Port=54322;Database=postgres;Username=postgres;Password=postgres
```

---

## Step 3: Create Initial Migration

```powershell
# Make sure you're in src\Rockpedia.Api
dotnet ef migrations add InitialCreate
```

Expected output:
```
Build started...
Build succeeded.
Done. To undo this action, use 'ef migrations remove'
```

---

## Step 4: Apply Migration to Database

```powershell
dotnet ef database update
```

Expected output:
```
Build started...
Build succeeded.
Applying migration '20250129_InitialCreate'.
Done.
```

---

## Step 5: Seed Sample Data

```powershell
dotnet run -- seed
```

Expected output:
```
Seeding database...
Database seeded successfully!
  - 3 artists
  - 3 songs
  - 1 titles
  - 2 releases
  - 6 tracks
```

---

## Step 6: Configure Visual Studio

1. Right-click **Solution** in Solution Explorer
2. Select **Set Startup Projects...**
3. Choose **Multiple startup projects**
4. Set **Rockpedia.Api** ? Action: **Start**
5. Set **Rockpedia.Web** ? Action: **Start**
6. Click **OK**

---

## Step 7: Run the Application

Press **F5** in Visual Studio to start both projects.

You should see:
- API running on `https://localhost:7254`
- Web running on `https://localhost:7178`

**Browser will open automatically at:** `https://localhost:7178`

---

## Step 8: Verify Everything Works

In the browser:

? Click **Artists** ? Should show Metallica, Iron Maiden, Black Sabbath  
? Click **Songs** ? Should show Battery, Master of Puppets, Welcome Home (Sanitarium)  
? Click **Titles** ? Should show "Master of Puppets"  
? Click **Releases** ? Should show CD and LP formats  
? Click **Ratings** ? Empty (no ratings yet, this is correct)

If you see all of the above: **?? SUCCESS!**

---

## ?? Stop Everything

### Stop Visual Studio Projects
Press **Shift+F5** or click **Stop** button

### Stop Docker Container
```powershell
docker-compose -f docker-compose.local.yml down
```

---

## ?? Troubleshooting

### Issue: "pipe/dockerDesktopLinuxEngine" error

**Cause:** Docker Desktop is not running.

**Fix:**
1. Open Docker Desktop application
2. Wait until it's fully started (whale icon steady in system tray)
3. Try command again:
```powershell
docker-compose -f docker-compose.local.yml up -d
```

### Issue: "No service for type 'RockpediaDbContext'"

**Fix:** Re-run Step 2 (configure connection string)
```powershell
cd src\Rockpedia.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=54322;Database=postgres;Username=postgres;Password=postgres"
```

### Issue: CORS errors in browser

**Status:** Should be fixed. If you still see them:
1. Stop debugging (Shift+F5)
2. Clean solution: `dotnet clean`
3. Rebuild: `dotnet build`
4. Start again (F5)

### Issue: Database connection fails

**Check PostgreSQL is running:**
```powershell
docker ps
```

If not running:
```powershell
docker-compose -f docker-compose.local.yml up -d
```

### Issue: Migration already exists

If you run `dotnet ef migrations add InitialCreate` again and get an error:

**Remove it:**
```powershell
dotnet ef migrations remove
```

Then re-run Step 3.

### Issue: Port 54322 already in use

Change it in `docker-compose.local.yml`:
```yaml
ports:
  - "5433:5432"  # Changed from 54322
```

Then update connection string in Step 2 with the new port.

### Issue: Can't see seeded data

Make sure you ran Step 5 (seed command) successfully.

Check the database directly:
```powershell
docker exec -it rockpedia-db psql -U postgres -d postgres -c "SELECT * FROM artists;"
```

---

## ??? Clean Up (Remove Everything)

To completely reset and start over:

```powershell
# Stop and remove containers + volumes
docker-compose -f docker-compose.local.yml down -v

# Remove migrations
cd src\Rockpedia.Api
dotnet ef migrations remove

# Clear user secrets
dotnet user-secrets clear
```

Then start over from Step 1.

---

## ?? Next Steps

Once everything is running:

1. **Explore the UI** - Browse artists, songs, titles, releases
2. **Test CRUD operations** - Try creating a new artist or song
3. **Review the code** - Check how entities, DbContext, and endpoints work
4. **Read the documentation**:
   - [README.md](./README.md) - Full documentation
   - [STATUS.md](./STATUS.md) - Implementation status
   - [Implementation Plan](./Rockpedia%20—%20Complete%20Implementation.md) - Complete spec

---

## ?? What You Now Have Running

? PostgreSQL database with full schema  
? .NET 10 Minimal API with all CRUD endpoints  
? Blazor WebAssembly frontend with all pages  
? Sample data (Metallica discography)  
? Full-stack application ready for development  

---

## ?? Future Enhancements

After you're comfortable with the basics:

- Add Supabase for authentication and storage
- Implement image upload with thumbnails
- Add Row Level Security (RLS) policies
- Deploy to production (GitHub Pages + hosted API)
- Build the MAUI offline app

---

## ?? Need Help?

**Documentation:**
- [README.md](./README.md) - Complete setup guide
- [QUICK_START.md](./QUICK_START.md) - Alternative setup methods
- [STATUS.md](./STATUS.md) - Implementation status

**Common Commands:**
```powershell
# Check Docker status
docker ps

# Check user secrets
cd src\Rockpedia.Api
dotnet user-secrets list

# Check migrations
dotnet ef migrations list

# Rebuild database
dotnet ef database update

# Re-seed data
dotnet run -- seed
```

---

**Total setup time:** ~5 minutes  
**Status:** Ready for development ??

*Last Updated: 2025-01-29*

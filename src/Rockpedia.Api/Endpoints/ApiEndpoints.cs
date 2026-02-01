using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;
using Rockpedia.Shared.Models.Entities;

namespace Rockpedia.Api.Endpoints;

public static class ApiEndpoints
{
    public static void MapEndpoints(WebApplication app)
    {
        // Public GET endpoints
        app.MapGet("/api/titles", async (RockpediaDbContext db) =>
        {
            var titles = await db.Titles
                .Include(t => t.Artist)
                .Include(t => t.TitleSongs)
                    .ThenInclude(ts => ts.Song)
                .ToListAsync();
            return Results.Ok(titles);
        })
        .WithName("GetTitles");

        app.MapGet("/api/titles/{id}", async (Guid id, RockpediaDbContext db) =>
        {
            var title = await db.Titles
                .Include(t => t.Artist)
                .Include(t => t.TitleSongs)
                    .ThenInclude(ts => ts.Song)
                .FirstOrDefaultAsync(t => t.Id == id);
            
            return title is not null ? Results.Ok(title) : Results.NotFound();
        })
        .WithName("GetTitleById");

        app.MapGet("/api/releases", async (RockpediaDbContext db) =>
        {
            var releases = await db.Releases
                .Include(r => r.Title)
                    .ThenInclude(t => t.Artist)
                .Include(r => r.Tracks)
                    .ThenInclude(t => t.Song)
                .Where(r => !r.IsDeleted)
                .ToListAsync();
            return Results.Ok(releases);
        })
        .WithName("GetReleases");

        app.MapGet("/api/releases/{id}", async (Guid id, RockpediaDbContext db) =>
        {
            var release = await db.Releases
                .Include(r => r.Title)
                    .ThenInclude(t => t.Artist)
                .Include(r => r.Tracks)
                    .ThenInclude(t => t.Song)
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);
            
            return release is not null ? Results.Ok(release) : Results.NotFound();
        })
        .WithName("GetReleaseById");

        app.MapGet("/api/artists", async (RockpediaDbContext db) =>
        {
            var artists = await db.Artists.ToListAsync();
            return Results.Ok(artists);
        })
        .WithName("GetArtists");

        app.MapGet("/api/songs", async (RockpediaDbContext db) =>
        {
            var songs = await db.Songs.ToListAsync();
            return Results.Ok(songs);
        })
        .WithName("GetSongs");

        // Admin write endpoints (placeholders - auth to be added)
        app.MapPost("/api/titles", async (Title title, RockpediaDbContext db) =>
        {
            title.Id = Guid.NewGuid();
            title.CreatedAt = DateTime.UtcNow;
            title.UpdatedAt = DateTime.UtcNow;
            
            db.Titles.Add(title);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/titles/{title.Id}", title);
        })
        .WithName("CreateTitle");

        app.MapPost("/api/releases", async (Release release, RockpediaDbContext db) =>
        {
            release.Id = Guid.NewGuid();
            release.CreatedAt = DateTime.UtcNow;
            release.UpdatedAt = DateTime.UtcNow;
            
            db.Releases.Add(release);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/releases/{release.Id}", release);
        })
        .WithName("CreateRelease");

        app.MapPost("/api/songs", async (Song song, RockpediaDbContext db) =>
        {
            song.Id = Guid.NewGuid();
            song.CreatedAt = DateTime.UtcNow;
            song.UpdatedAt = DateTime.UtcNow;
            
            db.Songs.Add(song);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/songs/{song.Id}", song);
        })
        .WithName("CreateSong");

        // User endpoints (auth to be added)
        app.MapPost("/api/ratings", async (Rating rating, RockpediaDbContext db) =>
        {
            rating.Id = Guid.NewGuid();
            rating.CreatedAt = DateTime.UtcNow;
            rating.UpdatedAt = DateTime.UtcNow;
            
            db.Ratings.Add(rating);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/ratings/{rating.Id}", rating);
        })
        .WithName("CreateRating");

        app.MapPost("/api/usercollection", async (UserCollection collection, RockpediaDbContext db) =>
        {
            collection.Id = Guid.NewGuid();
            collection.CreatedAt = DateTime.UtcNow;
            collection.UpdatedAt = DateTime.UtcNow;
            
            db.UserCollections.Add(collection);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/usercollection/{collection.Id}", collection);
        })
        .WithName("CreateUserCollection");

        // Sync placeholders
        app.MapGet("/api/sync/pull", (string? since) =>
        {
            // Placeholder for sync pull endpoint
            return Results.Ok(new { message = "Sync pull endpoint - to be implemented", since });
        })
        .WithName("SyncPull");

        app.MapPost("/api/sync/push", (object changes) =>
        {
            // Placeholder for sync push endpoint
            return Results.Ok(new { message = "Sync push endpoint - to be implemented" });
        })
        .WithName("SyncPush");

        // Upload placeholder
        app.MapPost("/api/uploads/process", () =>
        {
            // Placeholder for server-side image processing
            return Results.Ok(new { message = "Upload processing endpoint - to be implemented" });
        })
        .WithName("ProcessUpload");
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;
using Rockpedia.Shared.Models.Entities;

namespace Rockpedia.Api.Endpoints;

public static class ApiEndpoints
{
    public static void MapEndpoints(WebApplication app)
    {
        // ==================== ARTISTS ====================
        app.MapGet("/api/artists", async ([FromServices] RockpediaDbContext db) =>
        {
            var artists = await db.Artists.ToListAsync();
            return Results.Ok(artists);
        })
        .WithName("GetArtists");

        app.MapGet("/api/artists/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var artist = await db.Artists
                .Include(a => a.Titles)
                .FirstOrDefaultAsync(a => a.Id == id);
            
            return artist is not null ? Results.Ok(artist) : Results.NotFound();
        })
        .WithName("GetArtistById");

        app.MapPost("/api/artists", async (Artist artist, [FromServices] RockpediaDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(artist.Name))
                return Results.BadRequest("Artist name is required");

            artist.Id = Guid.NewGuid();
            artist.CreatedAt = DateTime.UtcNow;
            artist.UpdatedAt = DateTime.UtcNow;
            
            db.Artists.Add(artist);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/artists/{artist.Id}", artist);
        })
        .WithName("CreateArtist");

        app.MapPut("/api/artists/{id}", async (Guid id, Artist artistUpdate, [FromServices] RockpediaDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(artistUpdate.Name))
                return Results.BadRequest("Artist name is required");

            var artist = await db.Artists.FindAsync(id);
            if (artist is null)
                return Results.NotFound();

            artist.Name = artistUpdate.Name;
            artist.Country = artistUpdate.Country;
            artist.UpdatedAt = DateTime.UtcNow;

            db.Artists.Update(artist);
            await db.SaveChangesAsync();
            
            return Results.Ok(artist);
        })
        .WithName("UpdateArtist");

        app.MapDelete("/api/artists/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var artist = await db.Artists.FindAsync(id);
            if (artist is null)
                return Results.NotFound();

            db.Artists.Remove(artist);
            await db.SaveChangesAsync();
            
            return Results.NoContent();
        })
        .WithName("DeleteArtist");

        // ==================== TITLES ====================
        app.MapGet("/api/titles", async ([FromServices] RockpediaDbContext db) =>
        {
            var titles = await db.Titles
                .Include(t => t.Artist)
                .Include(t => t.TitleSongs)
                    .ThenInclude(ts => ts.Song)
                .ToListAsync();
            return Results.Ok(titles);
        })
        .WithName("GetTitles");

        app.MapGet("/api/titles/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var title = await db.Titles
                .Include(t => t.Artist)
                .Include(t => t.TitleSongs)
                    .ThenInclude(ts => ts.Song)
                .FirstOrDefaultAsync(t => t.Id == id);
            
            return title is not null ? Results.Ok(title) : Results.NotFound();
        })
        .WithName("GetTitleById");

        app.MapPost("/api/titles", async (Title title, [FromServices] RockpediaDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(title.Name))
                return Results.BadRequest("Title name is required");
            if (title.ArtistId == Guid.Empty)
                return Results.BadRequest("Artist ID is required");

            title.Id = Guid.NewGuid();
            title.CreatedAt = DateTime.UtcNow;
            title.UpdatedAt = DateTime.UtcNow;
            
            db.Titles.Add(title);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/titles/{title.Id}", title);
        })
        .WithName("CreateTitle");

        app.MapPut("/api/titles/{id}", async (Guid id, Title titleUpdate, [FromServices] RockpediaDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(titleUpdate.Name))
                return Results.BadRequest("Title name is required");
            if (titleUpdate.ArtistId == Guid.Empty)
                return Results.BadRequest("Artist ID is required");

            var title = await db.Titles.FindAsync(id);
            if (title is null)
                return Results.NotFound();

            title.Name = titleUpdate.Name;
            title.ArtistId = titleUpdate.ArtistId;
            title.Year = titleUpdate.Year;
            title.Month = titleUpdate.Month;
            title.Day = titleUpdate.Day;
            title.Genres = titleUpdate.Genres;
            title.UpdatedAt = DateTime.UtcNow;

            db.Titles.Update(title);
            await db.SaveChangesAsync();
            
            return Results.Ok(title);
        })
        .WithName("UpdateTitle");

        app.MapDelete("/api/titles/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var title = await db.Titles.FindAsync(id);
            if (title is null)
                return Results.NotFound();

            db.Titles.Remove(title);
            await db.SaveChangesAsync();
            
            return Results.NoContent();
        })
        .WithName("DeleteTitle");

        // ==================== SONGS ====================
        app.MapGet("/api/songs", async ([FromServices] RockpediaDbContext db) =>
        {
            var songs = await db.Songs.ToListAsync();
            return Results.Ok(songs);
        })
        .WithName("GetSongs");

        app.MapGet("/api/songs/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var song = await db.Songs.FindAsync(id);
            return song is not null ? Results.Ok(song) : Results.NotFound();
        })
        .WithName("GetSongById");

        app.MapPost("/api/songs", async (Song song, [FromServices] RockpediaDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(song.Title))
                return Results.BadRequest("Song title is required");

            song.Id = Guid.NewGuid();
            song.CreatedAt = DateTime.UtcNow;
            song.UpdatedAt = DateTime.UtcNow;
            
            db.Songs.Add(song);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/songs/{song.Id}", song);
        })
        .WithName("CreateSong");

        app.MapPut("/api/songs/{id}", async (Guid id, Song songUpdate, [FromServices] RockpediaDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(songUpdate.Title))
                return Results.BadRequest("Song title is required");

            var song = await db.Songs.FindAsync(id);
            if (song is null)
                return Results.NotFound();

            song.Title = songUpdate.Title;
            song.UpdatedAt = DateTime.UtcNow;

            db.Songs.Update(song);
            await db.SaveChangesAsync();
            
            return Results.Ok(song);
        })
        .WithName("UpdateSong");

        app.MapDelete("/api/songs/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var song = await db.Songs.FindAsync(id);
            if (song is null)
                return Results.NotFound();

            db.Songs.Remove(song);
            await db.SaveChangesAsync();
            
            return Results.NoContent();
        })
        .WithName("DeleteSong");

        // ==================== RELEASES ====================
        app.MapGet("/api/releases", async ([FromServices] RockpediaDbContext db) =>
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

        app.MapGet("/api/releases/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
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

        app.MapPost("/api/releases", async (Release release, [FromServices] RockpediaDbContext db) =>
        {
            if (release.TitleId == Guid.Empty)
                return Results.BadRequest("Title ID is required");

            release.Id = Guid.NewGuid();
            release.CreatedAt = DateTime.UtcNow;
            release.UpdatedAt = DateTime.UtcNow;
            release.IsDeleted = false;
            
            db.Releases.Add(release);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/releases/{release.Id}", release);
        })
        .WithName("CreateRelease");

        app.MapPut("/api/releases/{id}", async (Guid id, Release releaseUpdate, [FromServices] RockpediaDbContext db) =>
        {
            if (releaseUpdate.TitleId == Guid.Empty)
                return Results.BadRequest("Title ID is required");

            var release = await db.Releases.FindAsync(id);
            if (release is null || release.IsDeleted)
                return Results.NotFound();

            release.TitleId = releaseUpdate.TitleId;
            release.ReleaseType = releaseUpdate.ReleaseType;
            release.Year = releaseUpdate.Year;
            release.Month = releaseUpdate.Month;
            release.Day = releaseUpdate.Day;
            release.Format = releaseUpdate.Format;
            release.CoverPath = releaseUpdate.CoverPath;
            release.ThumbnailPath = releaseUpdate.ThumbnailPath;
            release.Notes = releaseUpdate.Notes;
            release.UpdatedAt = DateTime.UtcNow;

            db.Releases.Update(release);
            await db.SaveChangesAsync();
            
            return Results.Ok(release);
        })
        .WithName("UpdateRelease");

        app.MapDelete("/api/releases/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var release = await db.Releases.FindAsync(id);
            if (release is null)
                return Results.NotFound();

            release.IsDeleted = true;
            release.DeletedAt = DateTime.UtcNow;
            release.UpdatedAt = DateTime.UtcNow;

            db.Releases.Update(release);
            await db.SaveChangesAsync();
            
            return Results.NoContent();
        })
        .WithName("DeleteRelease");

        // ==================== RATINGS ====================
        app.MapGet("/api/ratings", async ([FromServices] RockpediaDbContext db) =>
        {
            var ratings = await db.Ratings
                .Include(r => r.Release)
                .ToListAsync();
            return Results.Ok(ratings);
        })
        .WithName("GetRatings");

        app.MapGet("/api/ratings/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var rating = await db.Ratings
                .Include(r => r.Release)
                .FirstOrDefaultAsync(r => r.Id == id);
            
            return rating is not null ? Results.Ok(rating) : Results.NotFound();
        })
        .WithName("GetRatingById");

        app.MapPost("/api/ratings", async (Rating rating, [FromServices] RockpediaDbContext db) =>
        {
            if (rating.ReleaseId == Guid.Empty)
                return Results.BadRequest("Release ID is required");
            if (rating.Score < 1 || rating.Score > 5)
                return Results.BadRequest("Score must be between 1 and 5");

            rating.Id = Guid.NewGuid();
            rating.CreatedAt = DateTime.UtcNow;
            rating.UpdatedAt = DateTime.UtcNow;
            
            db.Ratings.Add(rating);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/ratings/{rating.Id}", rating);
        })
        .WithName("CreateRating");

        app.MapPut("/api/ratings/{id}", async (Guid id, Rating ratingUpdate, [FromServices] RockpediaDbContext db) =>
        {
            if (ratingUpdate.Score < 1 || ratingUpdate.Score > 5)
                return Results.BadRequest("Score must be between 1 and 5");

            var rating = await db.Ratings.FindAsync(id);
            if (rating is null)
                return Results.NotFound();

            rating.Score = ratingUpdate.Score;
            rating.Review = ratingUpdate.Review;
            rating.UpdatedAt = DateTime.UtcNow;

            db.Ratings.Update(rating);
            await db.SaveChangesAsync();
            
            return Results.Ok(rating);
        })
        .WithName("UpdateRating");

        app.MapDelete("/api/ratings/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var rating = await db.Ratings.FindAsync(id);
            if (rating is null)
                return Results.NotFound();

            db.Ratings.Remove(rating);
            await db.SaveChangesAsync();
            
            return Results.NoContent();
        })
        .WithName("DeleteRating");

        // ==================== USER COLLECTIONS ====================
        app.MapGet("/api/usercollection", async ([FromServices] RockpediaDbContext db) =>
        {
            var collections = await db.UserCollections
                .Include(uc => uc.Release)
                .ToListAsync();
            return Results.Ok(collections);
        })
        .WithName("GetUserCollections");

        app.MapGet("/api/usercollection/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var collection = await db.UserCollections
                .Include(uc => uc.Release)
                .FirstOrDefaultAsync(uc => uc.Id == id);
            
            return collection is not null ? Results.Ok(collection) : Results.NotFound();
        })
        .WithName("GetUserCollectionById");

        app.MapPost("/api/usercollection", async (UserCollection collection, [FromServices] RockpediaDbContext db) =>
        {
            if (collection.ReleaseId == Guid.Empty)
                return Results.BadRequest("Release ID is required");

            collection.Id = Guid.NewGuid();
            collection.CreatedAt = DateTime.UtcNow;
            collection.UpdatedAt = DateTime.UtcNow;
            
            db.UserCollections.Add(collection);
            await db.SaveChangesAsync();
            
            return Results.Created($"/api/usercollection/{collection.Id}", collection);
        })
        .WithName("CreateUserCollection");

        app.MapPut("/api/usercollection/{id}", async (Guid id, UserCollection collectionUpdate, [FromServices] RockpediaDbContext db) =>
        {
            if (collectionUpdate.ReleaseId == Guid.Empty)
                return Results.BadRequest("Release ID is required");

            var collection = await db.UserCollections.FindAsync(id);
            if (collection is null)
                return Results.NotFound();

            collection.ReleaseId = collectionUpdate.ReleaseId;
            collection.UserId = collectionUpdate.UserId;
            collection.UpdatedAt = DateTime.UtcNow;

            db.UserCollections.Update(collection);
            await db.SaveChangesAsync();
            
            return Results.Ok(collection);
        })
        .WithName("UpdateUserCollection");

        app.MapDelete("/api/usercollection/{id}", async (Guid id, [FromServices] RockpediaDbContext db) =>
        {
            var collection = await db.UserCollections.FindAsync(id);
            if (collection is null)
                return Results.NotFound();

            db.UserCollections.Remove(collection);
            await db.SaveChangesAsync();
            
            return Results.NoContent();
        })
        .WithName("DeleteUserCollection");

        // ==================== SYNC & UPLOAD PLACEHOLDERS ====================
        app.MapGet("/api/sync/pull", (string? since) =>
        {
            return Results.Ok(new { message = "Sync pull endpoint - to be implemented", since });
        })
        .WithName("SyncPull");

        app.MapPost("/api/sync/push", (object changes) =>
        {
            return Results.Ok(new { message = "Sync push endpoint - to be implemented" });
        })
        .WithName("SyncPush");

        app.MapPost("/api/uploads/process", () =>
        {
            return Results.Ok(new { message = "Upload processing endpoint - to be implemented" });
        })
        .WithName("ProcessUpload");
    }
}



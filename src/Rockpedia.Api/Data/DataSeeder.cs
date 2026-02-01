using Microsoft.EntityFrameworkCore;
using Rockpedia.Shared.Models.Entities;
using Rockpedia.Shared.Models.Enums;

namespace Rockpedia.Api.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(RockpediaDbContext context)
    {
        // Check if database has data
        if (await context.Artists.AnyAsync())
        {
            Console.WriteLine("Database already contains data. Skipping seed.");
            return;
        }

        // Seed Artists
        var metallica = new Artist
        {
            Id = Guid.NewGuid(),
            Name = "Metallica",
            Country = "USA",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var ironMaiden = new Artist
        {
            Id = Guid.NewGuid(),
            Name = "Iron Maiden",
            Country = "UK",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var acdc = new Artist
        {
            Id = Guid.NewGuid(),
            Name = "AC/DC",
            Country = "Australia",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Artists.AddRange(metallica, ironMaiden, acdc);
        await context.SaveChangesAsync();

        // Seed Songs
        var enterSandman = new Song
        {
            Id = Guid.NewGuid(),
            Title = "Enter Sandman",
            DurationSeconds = 331,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var sadButTrue = new Song
        {
            Id = Guid.NewGuid(),
            Title = "Sad But True",
            DurationSeconds = 324,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var unforgiven = new Song
        {
            Id = Guid.NewGuid(),
            Title = "The Unforgiven",
            DurationSeconds = 387,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var fearOfTheDark = new Song
        {
            Id = Guid.NewGuid(),
            Title = "Fear of the Dark",
            DurationSeconds = 438,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var backInBlack = new Song
        {
            Id = Guid.NewGuid(),
            Title = "Back in Black",
            DurationSeconds = 255,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Songs.AddRange(enterSandman, sadButTrue, unforgiven, fearOfTheDark, backInBlack);
        await context.SaveChangesAsync();

        // Seed Titles
        var blackAlbum = new Title
        {
            Id = Guid.NewGuid(),
            ArtistId = metallica.Id,
            Name = "Metallica (Black Album)",
            Year = 1991,
            Month = 8,
            Day = 12,
            Genres = new[] { (int)Genre.HeavyMetal, (int)Genre.Hard },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var fotdTitle = new Title
        {
            Id = Guid.NewGuid(),
            ArtistId = ironMaiden.Id,
            Name = "Fear of the Dark",
            Year = 1992,
            Month = 5,
            Day = 11,
            Genres = new[] { (int)Genre.HeavyMetal },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var bibTitle = new Title
        {
            Id = Guid.NewGuid(),
            ArtistId = acdc.Id,
            Name = "Back in Black",
            Year = 1980,
            Month = 7,
            Day = 25,
            Genres = new[] { (int)Genre.Hard, (int)Genre.Rock },
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Titles.AddRange(blackAlbum, fotdTitle, bibTitle);
        await context.SaveChangesAsync();

        // Seed TitleSongs
        var titleSongs = new[]
        {
            new TitleSong
            {
                TitleId = blackAlbum.Id,
                SongId = enterSandman.Id,
                TrackNumber = 1,
                Notes = "Opening track"
            },
            new TitleSong
            {
                TitleId = blackAlbum.Id,
                SongId = sadButTrue.Id,
                TrackNumber = 2
            },
            new TitleSong
            {
                TitleId = blackAlbum.Id,
                SongId = unforgiven.Id,
                TrackNumber = 3
            },
            new TitleSong
            {
                TitleId = fotdTitle.Id,
                SongId = fearOfTheDark.Id,
                TrackNumber = 1,
                Notes = "Title track"
            },
            new TitleSong
            {
                TitleId = bibTitle.Id,
                SongId = backInBlack.Id,
                TrackNumber = 1,
                Notes = "Title track"
            }
        };

        context.TitleSongs.AddRange(titleSongs);
        await context.SaveChangesAsync();

        // Seed Releases
        var blackAlbumCD = new Release
        {
            Id = Guid.NewGuid(),
            TitleId = blackAlbum.Id,
            ReleaseType = ReleaseType.Album,
            Year = 1991,
            Month = 8,
            Day = 12,
            Format = Format.CD,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var blackAlbumLP = new Release
        {
            Id = Guid.NewGuid(),
            TitleId = blackAlbum.Id,
            ReleaseType = ReleaseType.Album,
            Year = 1991,
            Month = 8,
            Day = 12,
            Format = Format.LP,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var fotdCD = new Release
        {
            Id = Guid.NewGuid(),
            TitleId = fotdTitle.Id,
            ReleaseType = ReleaseType.Album,
            Year = 1992,
            Month = 5,
            Day = 11,
            Format = Format.CD,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var bibCD = new Release
        {
            Id = Guid.NewGuid(),
            TitleId = bibTitle.Id,
            ReleaseType = ReleaseType.Album,
            Year = 1980,
            Month = 7,
            Day = 25,
            Format = Format.CD,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.Releases.AddRange(blackAlbumCD, blackAlbumLP, fotdCD, bibCD);
        await context.SaveChangesAsync();

        // Seed Tracks (based on TitleSongs)
        var tracks = new[]
        {
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = blackAlbumCD.Id,
                SongId = enterSandman.Id,
                TrackNumber = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = blackAlbumCD.Id,
                SongId = sadButTrue.Id,
                TrackNumber = 2,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = blackAlbumCD.Id,
                SongId = unforgiven.Id,
                TrackNumber = 3,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = blackAlbumLP.Id,
                SongId = enterSandman.Id,
                TrackNumber = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = blackAlbumLP.Id,
                SongId = sadButTrue.Id,
                TrackNumber = 2,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = blackAlbumLP.Id,
                SongId = unforgiven.Id,
                TrackNumber = 3,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = fotdCD.Id,
                SongId = fearOfTheDark.Id,
                TrackNumber = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Track
            {
                Id = Guid.NewGuid(),
                ReleaseId = bibCD.Id,
                SongId = backInBlack.Id,
                TrackNumber = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        context.Tracks.AddRange(tracks);
        await context.SaveChangesAsync();

        Console.WriteLine($"Seeded {context.Artists.Count()} artists");
        Console.WriteLine($"Seeded {context.Songs.Count()} songs");
        Console.WriteLine($"Seeded {context.Titles.Count()} titles");
        Console.WriteLine($"Seeded {context.Releases.Count()} releases");
        Console.WriteLine($"Seeded {context.Tracks.Count()} tracks");
    }
}

using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Artists;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.Common;
using Rockpedia.Application.Genres;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Genre slice against the real EF stores and unit of work: seeded
/// taxonomy, depth-two validation, Q7-style alias collisions, independent
/// Title/Song tagging, and OR/AND genre search filtering with subgenre
/// inclusion.
/// </summary>
public sealed class GenreIntegrationTests
{
    private static readonly ActorContext Admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task AdminCanListDeletedGenresAndRestoreRejectsCanonicalCollisions()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var store = new GenreStore(dbContext);
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var commands = new GenreCommandHandlers(
            store, new TitleStore(dbContext), new SongStore(dbContext),
            unitOfWork, TimeProvider.System);
        var queries = new GenreQueryHandlers(
            store, new TitleStore(dbContext), new SongStore(dbContext));

        var deleted = await commands.HandleAsync(
            new CreateGenreCommand(Admin, "Restorable Genre", null, null, 900),
            CancellationToken.None);
        Assert.True(deleted.IsSuccess);
        await commands.HandleAsync(
            new SoftDeleteGenreCommand(Admin, deleted.Value!.Id), CancellationToken.None);

        var adminDefault = await queries.HandleAsync(
            new ListGenresQuery(Admin), CancellationToken.None);
        Assert.DoesNotContain(adminDefault.Value!, item => item.Id == deleted.Value.Id);

        var adminIncludingDeleted = await queries.HandleAsync(
            new ListGenresQuery(Admin, IncludeDeleted: true), CancellationToken.None);
        Assert.Contains(adminIncludingDeleted.Value!, item =>
            item.Id == deleted.Value.Id && item.IsDeleted);

        var visitorIncludingDeleted = await queries.HandleAsync(
            new ListGenresQuery(null, IncludeDeleted: true), CancellationToken.None);
        Assert.DoesNotContain(visitorIncludingDeleted.Value!, item =>
            item.Id == deleted.Value.Id);

        var replacement = await commands.HandleAsync(
            new CreateGenreCommand(Admin, "Restorable Genre", null, null, 901),
            CancellationToken.None);
        Assert.True(replacement.IsSuccess);

        var restoreConflict = await commands.HandleAsync(
            new RestoreGenreCommand(Admin, deleted.Value.Id), CancellationToken.None);
        Assert.Equal(Rockpedia.Application.Common.UseCaseStatus.Conflict,
            restoreConflict.Status);
    }

    [Fact]
    public async Task DeletedGenreAliasesCanBeListedAndRestoreRejectsDuplicateAlias()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var store = new GenreStore(dbContext);
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var commands = new GenreCommandHandlers(
            store, new TitleStore(dbContext), new SongStore(dbContext),
            unitOfWork, TimeProvider.System);
        var queries = new GenreQueryHandlers(
            store, new TitleStore(dbContext), new SongStore(dbContext));

        var genre = await commands.HandleAsync(
            new CreateGenreCommand(Admin, "Alias Parent", null, null, 910),
            CancellationToken.None);
        Assert.True(genre.IsSuccess);

        var oldAlias = await commands.HandleAsync(
            new AddGenreAliasCommand(
                Admin, genre.Value!.Id, "Alt Name", "synonym", null),
            CancellationToken.None);
        Assert.True(oldAlias.IsSuccess);
        await commands.HandleAsync(
            new SoftDeleteGenreAliasCommand(Admin, oldAlias.Value!.Id),
            CancellationToken.None);

        var replacementAlias = await commands.HandleAsync(
            new AddGenreAliasCommand(
                Admin, genre.Value.Id, "Alt Name", "synonym", null),
            CancellationToken.None);
        Assert.True(replacementAlias.IsSuccess);

        var defaultAliases = await queries.HandleAsync(
            new ListGenreAliasesQuery(Admin, genre.Value.Id), CancellationToken.None);
        Assert.DoesNotContain(defaultAliases.Value!, item => item.Id == oldAlias.Value.Id);

        var includingDeleted = await queries.HandleAsync(
            new ListGenreAliasesQuery(Admin, genre.Value.Id, IncludeDeleted: true),
            CancellationToken.None);
        Assert.Contains(includingDeleted.Value!, item =>
            item.Id == oldAlias.Value.Id && item.IsDeleted);

        var restoreConflict = await commands.HandleAsync(
            new RestoreGenreAliasCommand(Admin, oldAlias.Value.Id), CancellationToken.None);
        Assert.Equal(Rockpedia.Application.Common.UseCaseStatus.Conflict,
            restoreConflict.Status);
    }

    [Fact]
    public async Task GenreTaxonomy_TaggingAndSearchFiltering()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var genreCommands = new GenreCommandHandlers(
            new GenreStore(dbContext), new TitleStore(dbContext),
            new SongStore(dbContext), unitOfWork, TimeProvider.System);
        var genreQueries = new GenreQueryHandlers(
            new GenreStore(dbContext), new TitleStore(dbContext),
            new SongStore(dbContext));
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var titleCommands = new TitleCommandHandlers(
            new TitleStore(dbContext), new ArtistStore(dbContext),
            new TitleTypeStore(dbContext), new LineUpStore(dbContext), unitOfWork, TimeProvider.System);
        var titleQueries = new TitleQueryHandlers(
            new TitleStore(dbContext), new GenreStore(dbContext));
        var songCommands = new SongCommandHandlers(
            new SongStore(dbContext), unitOfWork, TimeProvider.System);
        var songQueries = new SongQueryHandlers(
            new SongStore(dbContext), new GenreStore(dbContext));
        var titleTypeQueries = new TitleTypeQueryHandlers(new TitleTypeStore(dbContext));

        var genres = await genreQueries.HandleAsync(
            new ListGenresQuery(null), CancellationToken.None);
        Assert.Equal(36, genres.Value!.Count);
        var heavyMetal = genres.Value.Single(genre => genre.CanonicalName == "Heavy Metal");
        var doomMetal = genres.Value.Single(genre => genre.CanonicalName == "Doom Metal");
        Assert.Equal(heavyMetal.Id, doomMetal.ParentGenreId);
        var classicRock = genres.Value.Single(genre => genre.CanonicalName == "Classic Rock");
        Assert.Null(classicRock.ParentGenreId);

        // Depth three is rejected: a subgenre cannot be a parent.
        var tooDeep = await genreCommands.HandleAsync(
            new CreateGenreCommand(Admin, "Funeral Doom", doomMetal.Id, null, 99),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, tooDeep.Status);

        // A genre with subgenres cannot become a subgenre or be deleted.
        var reparent = await genreCommands.HandleAsync(
            new SetGenreParentCommand(Admin, heavyMetal.Id, classicRock.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, reparent.Status);
        var deleteParent = await genreCommands.HandleAsync(
            new SoftDeleteGenreCommand(Admin, heavyMetal.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, deleteParent.Status);

        // Alias equal to another genre's canonical name needs override+note.
        var glamMetal = genres.Value.Single(genre => genre.CanonicalName == "Glam Metal");
        var blockedAlias = await genreCommands.HandleAsync(
            new AddGenreAliasCommand(Admin, glamMetal.Id, "Classic Rock", "synonym", null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, blockedAlias.Status);
        var hairMetal = await genreCommands.HandleAsync(
            new AddGenreAliasCommand(Admin, glamMetal.Id, "Hair Metal", "synonym", null),
            CancellationToken.None);
        Assert.True(hairMetal.IsSuccess);
        Assert.False(hairMetal.Value!.IsAmbiguous);

        // Catalog records to tag.
        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Black Sabbath"), CancellationToken.None);
        await artistCommands.HandleAsync(
            new PublishArtistCommand(Admin, artist.Value!.Id), CancellationToken.None);
        var titleTypes = await titleTypeQueries.HandleAsync(
            new ListTitleTypesQuery(null), CancellationToken.None);
        var album = titleTypes.Value!.Single(type => type.Code == "album");
        var title = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value.Id, album.Id, "Paranoid"),
            CancellationToken.None);
        await titleCommands.HandleAsync(
            new PublishTitleCommand(Admin, title.Value!.Id), CancellationToken.None);
        var song = await songCommands.HandleAsync(
            new CreateSongCommand(Admin, "War Pigs"), CancellationToken.None);
        await songCommands.HandleAsync(
            new PublishSongCommand(Admin, song.Value!.Id), CancellationToken.None);

        // Tag the Title with the subgenre only; the Song independently.
        var titleGenre = await genreCommands.HandleAsync(
            new AddTitleGenreCommand(Admin, title.Value.Id, doomMetal.Id),
            CancellationToken.None);
        Assert.True(titleGenre.IsSuccess);
        var duplicate = await genreCommands.HandleAsync(
            new AddTitleGenreCommand(Admin, title.Value.Id, doomMetal.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, duplicate.Status);
        var songGenre = await genreCommands.HandleAsync(
            new AddSongGenreCommand(Admin, song.Value.Id, classicRock.Id),
            CancellationToken.None);
        Assert.True(songGenre.IsSuccess);

        // Public genre lists follow target visibility.
        var publicTitleGenres = await genreQueries.HandleAsync(
            new ListTitleGenresQuery(null, title.Value.Id), CancellationToken.None);
        Assert.Single(publicTitleGenres.Value!);
        Assert.Equal("Doom Metal", publicTitleGenres.Value![0].GenreName);

        // Parent selection includes subgenres by default.
        var byParent = await titleQueries.HandleAsync(
            new SearchTitlesQuery(null, null, null, 1, 10, [heavyMetal.Id]),
            CancellationToken.None);
        Assert.Equal(1, byParent.Value!.TotalCount);
        var byParentExact = await titleQueries.HandleAsync(
            new SearchTitlesQuery(
                null, null, null, 1, 10, [heavyMetal.Id], IncludeSubgenres: false),
            CancellationToken.None);
        Assert.Equal(0, byParentExact.Value!.TotalCount);

        // OR matches any selected genre; AND requires every one.
        var orSearch = await titleQueries.HandleAsync(
            new SearchTitlesQuery(null, null, null, 1, 10, [doomMetal.Id, classicRock.Id]),
            CancellationToken.None);
        Assert.Equal(1, orSearch.Value!.TotalCount);
        var andSearch = await titleQueries.HandleAsync(
            new SearchTitlesQuery(
                null, null, null, 1, 10, [doomMetal.Id, classicRock.Id],
                MatchAllGenres: true),
            CancellationToken.None);
        Assert.Equal(0, andSearch.Value!.TotalCount);

        // Song filtering is the direct SongGenre classification only:
        // the Title's Doom Metal tag does not classify the Song.
        var songByClassic = await songQueries.HandleAsync(
            new SearchSongsQuery(null, null, 1, 10, [classicRock.Id]),
            CancellationToken.None);
        Assert.Equal(1, songByClassic.Value!.TotalCount);
        var songByDoom = await songQueries.HandleAsync(
            new SearchSongsQuery(null, null, 1, 10, [doomMetal.Id]),
            CancellationToken.None);
        Assert.Equal(0, songByDoom.Value!.TotalCount);

        // Inactive genres cannot be newly assigned and leave public lists.
        await genreCommands.HandleAsync(
            new DeactivateGenreCommand(Admin, doomMetal.Id), CancellationToken.None);
        var inactiveAssign = await genreCommands.HandleAsync(
            new AddSongGenreCommand(Admin, song.Value.Id, doomMetal.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, inactiveAssign.Status);
        var publicAfterDeactivate = await genreQueries.HandleAsync(
            new ListTitleGenresQuery(null, title.Value.Id), CancellationToken.None);
        Assert.Empty(publicAfterDeactivate.Value!);
        var publicGenres = await genreQueries.HandleAsync(
            new ListGenresQuery(null), CancellationToken.None);
        Assert.Equal(35, publicGenres.Value!.Count);
    }
    [Fact]
    public async Task GenreAliasList_BatchesAmbiguityAcrossOwners()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var store = new GenreStore(dbContext);
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var commands = new GenreCommandHandlers(
            store, new TitleStore(dbContext), new SongStore(dbContext),
            unitOfWork, TimeProvider.System);
        var queries = new GenreQueryHandlers(
            store, new TitleStore(dbContext), new SongStore(dbContext));

        var genreA = await commands.HandleAsync(
            new CreateGenreCommand(Admin, "Alias Genre A", null, null, 920),
            CancellationToken.None);
        var genreB = await commands.HandleAsync(
            new CreateGenreCommand(Admin, "Alias Genre B", null, null, 921),
            CancellationToken.None);
        Assert.True(genreA.IsSuccess);
        Assert.True(genreB.IsSuccess);
        var aliasA = await commands.HandleAsync(
            new AddGenreAliasCommand(
                Admin, genreA.Value!.Id, "Shared Genre Alias", "synonym", null),
            CancellationToken.None);
        var aliasB = await commands.HandleAsync(
            new AddGenreAliasCommand(
                Admin, genreB.Value!.Id, "Shared Genre Alias", "synonym", null),
            CancellationToken.None);
        Assert.True(aliasA.IsSuccess);
        Assert.True(aliasB.IsSuccess);

        var listed = await queries.HandleAsync(
            new ListGenreAliasesQuery(Admin, genreA.Value.Id), CancellationToken.None);
        Assert.True(listed.IsSuccess);
        Assert.Contains(listed.Value!, item =>
            item.Id == aliasA.Value!.Id && item.IsAmbiguous);
    }

}

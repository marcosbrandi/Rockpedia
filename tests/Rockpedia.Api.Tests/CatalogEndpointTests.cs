using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rockpedia.Api.Data;
using Rockpedia.Domain.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Api.Tests;

/// <summary>
/// Catalog endpoint behavior: public reads only see Published records,
/// writes work in Development with the development Admin actor, and
/// writes fail closed with 404 outside Development until Auth-Gateway
/// authentication lands.
/// </summary>
public sealed class CatalogEndpointTests
{
    private static string TamperCursor(string cursor) => cursor + "x";

    private static string CursorAtEnd(
        IDataProtectionProvider provider, string purpose, string cursor, int timestampPart)
    {
        var protector = provider.CreateProtector(purpose);
        var parts = protector.Unprotect(cursor).Split('|');
        parts[timestampPart] = DateTimeOffset.MaxValue.UtcTicks.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return protector.Protect(string.Join('|', parts));
    }

    private sealed class CatalogApiFactory(string environment) : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = Guid.CreateVersion7().ToString();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // Environment variables are read by the minimal-hosting builder
            // before ConfigureAppConfiguration callbacks apply.
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__rockpedia",
                "Host=localhost;Database=rockpedia;Username=test;Password=test");
            Environment.SetEnvironmentVariable(
                "DataProtection__KeysPath",
                Path.Combine(Path.GetTempPath(), _databaseName + "-keys"));
            Environment.SetEnvironmentVariable(
                "Images__StoragePath",
                Path.Combine(Path.GetTempPath(), _databaseName + "-images"));
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__rockpedia-db",
                "Host=localhost;Database=rockpedia-db;Username=test;Password=test");
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:rockpedia"] =
                        "Host=localhost;Database=rockpedia;Username=test;Password=test",
                    ["ConnectionStrings:rockpedia-db"] =
                        "Host=localhost;Database=rockpedia-db;Username=test;Password=test",
                });
            });
            builder.ConfigureServices(services =>
            {
                // Both contexts move to the in-memory provider: EF allows a
                // single database provider per service provider. Removing
                // only the context and options types is not enough, because
                // AddDbContext also registers options-configuration
                // services that still reference the Npgsql provider.
                var contextDescriptors = services
                    .Where(descriptor =>
                        descriptor.ServiceType.FullName is not null &&
                        (descriptor.ServiceType.FullName.Contains(nameof(CatalogDbContext)) ||
                         descriptor.ServiceType.FullName.Contains(nameof(RockpediaDbContext))))
                    .ToList();
                foreach (var descriptor in contextDescriptors)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<CatalogDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName));
                services.AddDbContext<RockpediaDbContext>(options =>
                    options.UseInMemoryDatabase(_databaseName + "-legacy"));
            });
        }

        public async Task EnsureCatalogCreatedAsync()
        {
            using var scope = Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        public async Task<Guid> SeedDraftArtistAsync(string name)
        {
            using var scope = Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            var artist = Artist.Create(name, DateTimeOffset.UtcNow);
            dbContext.Artists.Add(artist);
            await dbContext.SaveChangesAsync();
            return artist.Id;
        }
    }

    [Fact]
    public async Task DevelopmentWrite_ThenPublicRead_SeesOnlyPublished()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Black Sabbath" });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var artistId = created.GetProperty("id").GetGuid();
        Assert.Equal("draft", created.GetProperty("status").GetString());

        var draftRead = await client.GetAsync($"/api/catalog/artists/{artistId}");
        Assert.Equal(HttpStatusCode.NotFound, draftRead.StatusCode);

        var publishResponse = await client.PostAsync(
            $"/api/catalog/artists/{artistId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);

        var publicRead = await client.GetAsync($"/api/catalog/artists/{artistId}");
        Assert.Equal(HttpStatusCode.OK, publicRead.StatusCode);
        var published = await publicRead.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("published", published.GetProperty("status").GetString());

        var search = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/artists?searchTerm=sabbath&page=1&pageSize=10");
        Assert.Equal(1, search.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task DescriptiveFields_DevelopmentWriteThenPublicRead()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var artistResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists",
            new
            {
                name = "Black Sabbath",
                originCountryCode = "gb",
                originCity = "Birmingham",
                formedDate = new { value = "1968" },
                biography = "Formed in Birmingham in 1968.",
            });
        Assert.Equal(HttpStatusCode.Created, artistResponse.StatusCode);
        var artist = await artistResponse.Content.ReadFromJsonAsync<JsonElement>();
        var artistId = artist.GetProperty("id").GetGuid();
        Assert.Equal("GB", artist.GetProperty("originCountryCode").GetString());
        Assert.Equal(
            "1968", artist.GetProperty("formedDate").GetProperty("value").GetString());
        await client.PostAsync($"/api/catalog/artists/{artistId}/publish", content: null);

        var detailsResponse = await client.PutAsJsonAsync(
            $"/api/catalog/artists/{artistId}/details",
            new
            {
                originCountryCode = "GB",
                originCity = "Birmingham",
                formedDate = new { value = "1975" },
                endedDate = new { value = "1968" },
                biography = (string?)null,
            });
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        var updated = await detailsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(updated.GetProperty("hasChronologyWarning").GetBoolean());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("biography").ValueKind);

        var personResponse = await client.PostAsJsonAsync(
            "/api/catalog/persons",
            new
            {
                birthName = "John Michael Osbourne",
                birthDate = new { value = "1948-12-03" },
                birthPlace = "Birmingham",
            });
        Assert.Equal(HttpStatusCode.Created, personResponse.StatusCode);
        var person = await personResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Birmingham", person.GetProperty("birthPlace").GetString());

        var releaseResponse = await client.PostAsJsonAsync(
            "/api/catalog/releases",
            new
            {
                editionName = "Original UK pressing",
                recordLabel = "Vertigo",
                catalogNumber = "VO 6",
                barcode = "042282633625",
            });
        Assert.Equal(HttpStatusCode.Created, releaseResponse.StatusCode);
        var release = await releaseResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Vertigo", release.GetProperty("recordLabel").GetString());
        Assert.Equal("VO 6", release.GetProperty("catalogNumber").GetString());
        Assert.Equal("042282633625", release.GetProperty("barcode").GetString());
    }

    [Fact]
    public async Task ProductionWrite_FailsClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Black Sabbath" });
        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);

        var publicSearch = await client.GetAsync("/api/catalog/artists");
        Assert.Equal(HttpStatusCode.OK, publicSearch.StatusCode);
    }

    [Fact]
    public async Task TitleTypes_PublicListShowsSeededActiveTypes()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var titleTypes = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/title-types");
        var codes = titleTypes.EnumerateArray()
            .Select(titleType => titleType.GetProperty("code").GetString())
            .ToList();
        Assert.Contains("album", codes);
        Assert.Contains("other", codes);
        Assert.Equal(9, codes.Count);
    }
    [Fact]
    public async Task PersonAndRoleEndpoints_DevelopmentWriteThenPublicRead()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var roles = await client.GetFromJsonAsync<JsonElement>("/api/catalog/roles");
        Assert.Equal(30, roles.GetArrayLength());
        var leadVocals = roles.EnumerateArray().Single(role =>
            role.GetProperty("canonicalName").GetString() == "lead vocals");
        Assert.Contains(
            "line_up_member",
            leadVocals.GetProperty("contexts").EnumerateArray()
                .Select(context => context.GetString()));

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/persons", new { birthName = "John Michael Osbourne" });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var personId = created.GetProperty("id").GetGuid();
        Assert.Equal("draft", created.GetProperty("status").GetString());

        var draftRead = await client.GetAsync($"/api/catalog/persons/{personId}");
        Assert.Equal(HttpStatusCode.NotFound, draftRead.StatusCode);

        var publishResponse = await client.PostAsync(
            $"/api/catalog/persons/{personId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);

        var publicRead = await client.GetAsync($"/api/catalog/persons/{personId}");
        Assert.Equal(HttpStatusCode.OK, publicRead.StatusCode);

        var aliasResponse = await client.PostAsJsonAsync(
            $"/api/catalog/persons/{personId}/aliases",
            new { alias = "Ozzy", aliasType = "stage_name" });
        Assert.Equal(HttpStatusCode.Created, aliasResponse.StatusCode);

        var aliases = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/persons/{personId}/aliases");
        Assert.Equal(1, aliases.GetArrayLength());
        Assert.Equal("Ozzy", aliases[0].GetProperty("alias").GetString());

        var activityTypes = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/person-activity-types");
        Assert.Equal(5, activityTypes.GetArrayLength());
    }

    [Fact]
    public async Task GenreEndpoints_SeededListAndDevelopmentTagging()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var genres = await client.GetFromJsonAsync<JsonElement>("/api/catalog/genres");
        Assert.Equal(36, genres.GetArrayLength());
        var heavyMetal = genres.EnumerateArray().Single(genre =>
            genre.GetProperty("canonicalName").GetString() == "Heavy Metal");
        var doomMetal = genres.EnumerateArray().Single(genre =>
            genre.GetProperty("canonicalName").GetString() == "Doom Metal");
        Assert.Equal(
            heavyMetal.GetProperty("id").GetGuid(),
            doomMetal.GetProperty("parentGenreId").GetGuid());

        var aliasResponse = await client.PostAsJsonAsync(
            $"/api/catalog/genres/{doomMetal.GetProperty("id").GetGuid()}/aliases",
            new { alias = "Doom", aliasType = "synonym" });
        Assert.Equal(HttpStatusCode.Created, aliasResponse.StatusCode);

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/genres",
            new { canonicalName = "Funeral Doom", parentGenreId = doomMetal.GetProperty("id").GetGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, createResponse.StatusCode);
    }

    [Fact]
    public async Task GenreWrite_InProduction_FailsClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/genres", new { canonicalName = "Doom Metal" });
        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);

        var publicGenres = await client.GetAsync("/api/catalog/genres");
        Assert.Equal(HttpStatusCode.OK, publicGenres.StatusCode);
    }

    [Fact]
    public async Task PersonWrite_InProduction_FailsClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/persons", new { birthName = "John Michael Osbourne" });
        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);

        var publicRoles = await client.GetAsync("/api/catalog/roles");
        Assert.Equal(HttpStatusCode.OK, publicRoles.StatusCode);
    }

    [Fact]
    public async Task ReleaseRecordingEndpoints_DevelopmentWriteThenPublicRead()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var formats = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/release-formats");
        Assert.Equal(6, formats.GetArrayLength());
        Assert.Contains(
            formats.EnumerateArray(),
            format => format.GetProperty("code").GetString() == "lp");

        var artistResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Black Sabbath" });
        var artist = await artistResponse.Content.ReadFromJsonAsync<JsonElement>();
        var artistId = artist.GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/artists/{artistId}/publish", content: null);

        var songResponse = await client.PostAsJsonAsync(
            "/api/catalog/songs", new { name = "War Pigs" });
        var song = await songResponse.Content.ReadFromJsonAsync<JsonElement>();
        var songId = song.GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/songs/{songId}/publish", content: null);

        var songRatingResponse = await client.PutAsJsonAsync(
            $"/api/community/songs/{songId}/rating", new { score = 4m });
        Assert.Equal(HttpStatusCode.OK, songRatingResponse.StatusCode);
        var songRatingSummary = await client.GetFromJsonAsync<JsonElement>(
            $"/api/community/songs/{songId}/rating-summary");
        Assert.Equal(4m, songRatingSummary.GetProperty("averageScore").GetDecimal());
        Assert.Equal(1, songRatingSummary.GetProperty("ratingCount").GetInt32());
        Assert.Equal(4m, songRatingSummary.GetProperty("myScore").GetDecimal());

        // Recording created with its default version; publish needs an artist.
        var recordingResponse = await client.PostAsJsonAsync(
            "/api/catalog/recordings", new { songId });
        Assert.Equal(HttpStatusCode.Created, recordingResponse.StatusCode);
        var recording = await recordingResponse.Content.ReadFromJsonAsync<JsonElement>();
        var recordingId = recording.GetProperty("id").GetGuid();
        var blockedPublish = await client.PostAsync(
            $"/api/catalog/recordings/{recordingId}/publish", content: null);
        Assert.Equal(HttpStatusCode.BadRequest, blockedPublish.StatusCode);

        var artistAdd = await client.PostAsJsonAsync(
            $"/api/catalog/recordings/{recordingId}/artists", new { artistId });
        Assert.Equal(HttpStatusCode.Created, artistAdd.StatusCode);
        var publish = await client.PostAsync(
            $"/api/catalog/recordings/{recordingId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);

        var versions = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/recordings/{recordingId}/versions");
        Assert.Equal(1, versions.GetArrayLength());
        Assert.True(versions[0].GetProperty("isDefault").GetBoolean());

        var titleTypes = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/title-types");
        var album = titleTypes.EnumerateArray().Single(
            type => type.GetProperty("code").GetString() == "album");
        var titleResponse = await client.PostAsJsonAsync(
            "/api/catalog/titles",
            new
            {
                artistId,
                titleTypeId = album.GetProperty("id").GetGuid(),
                name = "Paranoid",
            });
        var title = await titleResponse.Content.ReadFromJsonAsync<JsonElement>();
        var titleId = title.GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/titles/{titleId}/publish", content: null);

        var releaseResponse = await client.PostAsJsonAsync(
            "/api/catalog/releases",
            new
            {
                editionName = "Original UK pressing",
                releaseDate = new { value = "1970" },
                countryCode = "gb",
                titleIds = new[] { titleId },
            });
        Assert.Equal(HttpStatusCode.Created, releaseResponse.StatusCode);
        var release = await releaseResponse.Content.ReadFromJsonAsync<JsonElement>();
        var releaseId = release.GetProperty("id").GetGuid();
        Assert.Equal("GB", release.GetProperty("countryCode").GetString());

        var lp = formats.EnumerateArray().Single(
            format => format.GetProperty("code").GetString() == "lp");
        var mediumResponse = await client.PostAsJsonAsync(
            $"/api/catalog/releases/{releaseId}/media",
            new { releaseFormatId = lp.GetProperty("id").GetGuid(), position = 1 });
        Assert.Equal(HttpStatusCode.Created, mediumResponse.StatusCode);
        var medium = await mediumResponse.Content.ReadFromJsonAsync<JsonElement>();
        var mediumId = medium.GetProperty("id").GetGuid();

        var trackResponse = await client.PostAsJsonAsync(
            $"/api/catalog/release-media/{mediumId}/tracks",
            new
            {
                titleId,
                recordingVersionId = versions[0].GetProperty("id").GetGuid(),
                position = 1,
                artistIds = new[] { artistId },
            });
        Assert.Equal(HttpStatusCode.Created, trackResponse.StatusCode);

        var releasePublish = await client.PostAsync(
            $"/api/catalog/releases/{releaseId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, releasePublish.StatusCode);

        var tracks = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/release-media/{mediumId}/tracks");
        Assert.Equal(1, tracks.GetArrayLength());
        Assert.Equal(1, tracks[0].GetProperty("artists").GetArrayLength());
    }

    [Fact]
    public async Task ReleaseWrite_InProduction_FailsClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/releases", new { editionName = "Original UK pressing" });
        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);

        var publicFormats = await client.GetAsync("/api/catalog/release-formats");
        Assert.Equal(HttpStatusCode.OK, publicFormats.StatusCode);
    }

    [Fact]
    public async Task CommunityReportAdminQueues_ExposeIndependentHttpCursorsBoundToFilters()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        async Task<Guid> CreateArtistAsync(string name)
        {
            var response = await client.PostAsJsonAsync("/api/catalog/artists", new { name });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var artist = await response.Content.ReadFromJsonAsync<JsonElement>();
            return artist.GetProperty("id").GetGuid();
        }

        async Task<Guid> SubmitCatalogReportAsync(Guid artistId, string explanation)
        {
            var response = await client.PostAsJsonAsync("/api/community/catalog-reports", new
            {
                targetType = "Artist", targetId = artistId, reason = "IncorrectInformation",
                fieldKey = "originCountryCode", explanation, suggestedCorrection = "United Kingdom", details = (string?)null,
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var report = await response.Content.ReadFromJsonAsync<JsonElement>();
            return report.GetProperty("id").GetGuid();
        }

        var artistId = await CreateArtistAsync("Queue pagination artist A");
        var secondArtistId = await CreateArtistAsync("Queue pagination artist B");
        var publishFirstArtist = await client.PostAsync($"/api/catalog/artists/{artistId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, publishFirstArtist.StatusCode);
        var publishSecondArtist = await client.PostAsync($"/api/catalog/artists/{secondArtistId}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, publishSecondArtist.StatusCode);

        var catalogReportIds = new[]
        {
            await SubmitCatalogReportAsync(artistId, "First catalog queue item."),
            await SubmitCatalogReportAsync(secondArtistId, "Second catalog queue item."),
        };

        var titleTypes = await client.GetFromJsonAsync<JsonElement>("/api/catalog/title-types");
        var albumTypeId = titleTypes.EnumerateArray().Single(x => x.GetProperty("code").GetString() == "album").GetProperty("id").GetGuid();
        var titleResponse = await client.PostAsJsonAsync("/api/catalog/titles", new
        {
            artistId, titleTypeId = albumTypeId, name = "Queue pagination title",
        });
        Assert.Equal(HttpStatusCode.Created, titleResponse.StatusCode);
        var titleId = (await titleResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/titles/{titleId}/publish", content: null);

        var commentReportIds = new List<Guid>();
        for (var index = 0; index < 2; index++)
        {
            var commentResponse = await client.PostAsJsonAsync("/api/community/comments", new
            {
                targetType = "title", targetId = titleId, body = $"Queue comment {index}",
            });
            Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
            var commentId = (await commentResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            var reportResponse = await client.PostAsJsonAsync($"/api/community/comments/{commentId}/reports", new
            {
                reason = "Other", explanation = $"Comment queue item {index}.",
            });
            Assert.Equal(HttpStatusCode.Created, reportResponse.StatusCode);
            commentReportIds.Add((await reportResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        }

        var firstResponse = await client.GetAsync("/api/community/reports/admin?limit=1");
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var first = await firstResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(first.GetProperty("commentReports").EnumerateArray());
        Assert.Single(first.GetProperty("catalogReports").EnumerateArray());
        Assert.True(first.GetProperty("hasMoreCommentReports").GetBoolean());
        Assert.True(first.GetProperty("hasMoreCatalogReports").GetBoolean());
        var commentCursor = first.GetProperty("nextCommentCursor").GetString();
        var catalogCursor = first.GetProperty("nextCatalogCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(commentCursor));
        Assert.False(string.IsNullOrWhiteSpace(catalogCursor));

        var dataProtection = factory.Services.GetRequiredService<IDataProtectionProvider>();
        var emptyCommentQueueCursor = CursorAtStart(dataProtection, "community-admin-queue-v1", commentCursor!, 4);
        var emptyCommentQueueResponse = await client.GetAsync(
            $"/api/community/reports/admin?limit=1&commentCursor={Uri.EscapeDataString(emptyCommentQueueCursor)}");
        Assert.Equal(HttpStatusCode.OK, emptyCommentQueueResponse.StatusCode);
        var emptyCommentQueue = await emptyCommentQueueResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(emptyCommentQueue.GetProperty("commentReports").EnumerateArray());
        Assert.False(emptyCommentQueue.GetProperty("hasMoreCommentReports").GetBoolean());
        Assert.Null(emptyCommentQueue.GetProperty("nextCommentCursor").GetString());

        var emptyCatalogQueueCursor = CursorAtStart(dataProtection, "community-admin-queue-v1", catalogCursor!, 4);
        var emptyCatalogQueueResponse = await client.GetAsync(
            $"/api/community/reports/admin?limit=1&catalogCursor={Uri.EscapeDataString(emptyCatalogQueueCursor)}");
        Assert.Equal(HttpStatusCode.OK, emptyCatalogQueueResponse.StatusCode);
        var emptyCatalogQueue = await emptyCatalogQueueResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(emptyCatalogQueue.GetProperty("catalogReports").EnumerateArray());
        Assert.False(emptyCatalogQueue.GetProperty("hasMoreCatalogReports").GetBoolean());
        Assert.Null(emptyCatalogQueue.GetProperty("nextCatalogCursor").GetString());

        var tamperedCommentQueueCursor = await client.GetAsync($"/api/community/reports/admin?limit=1&commentCursor={Uri.EscapeDataString(TamperCursor(commentCursor!))}");
        Assert.Equal(HttpStatusCode.BadRequest, tamperedCommentQueueCursor.StatusCode);
        var tamperedCatalogQueueCursor = await client.GetAsync($"/api/community/reports/admin?limit=1&catalogCursor={Uri.EscapeDataString(TamperCursor(catalogCursor!))}");
        Assert.Equal(HttpStatusCode.BadRequest, tamperedCatalogQueueCursor.StatusCode);

        var secondResponse = await client.GetAsync($"/api/community/reports/admin?limit=1&commentCursor={Uri.EscapeDataString(commentCursor!)}&catalogCursor={Uri.EscapeDataString(catalogCursor!)}");
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var second = await secondResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(second.GetProperty("commentReports").EnumerateArray());
        Assert.Single(second.GetProperty("catalogReports").EnumerateArray());
        Assert.False(second.GetProperty("hasMoreCommentReports").GetBoolean());
        Assert.False(second.GetProperty("hasMoreCatalogReports").GetBoolean());
        Assert.NotEqual(first.GetProperty("commentReports")[0].GetProperty("id").GetGuid(), second.GetProperty("commentReports")[0].GetProperty("id").GetGuid());
        Assert.NotEqual(first.GetProperty("catalogReports")[0].GetProperty("id").GetGuid(), second.GetProperty("catalogReports")[0].GetProperty("id").GetGuid());

        var wrongFilter = await client.GetAsync($"/api/community/reports/admin?limit=1&catalogStatus=UnderReview&catalogCursor={Uri.EscapeDataString(catalogCursor!)}");
        Assert.Equal(HttpStatusCode.BadRequest, wrongFilter.StatusCode);
        var wrongQueue = await client.GetAsync($"/api/community/reports/admin?limit=1&catalogCursor={Uri.EscapeDataString(commentCursor!)}");
        Assert.Equal(HttpStatusCode.BadRequest, wrongQueue.StatusCode);
        var malformedCursor = await client.GetAsync("/api/community/reports/admin?limit=1&commentCursor=not-a-valid-cursor");
        Assert.Equal(HttpStatusCode.BadRequest, malformedCursor.StatusCode);
        var malformedCatalogCursor = await client.GetAsync("/api/community/reports/admin?limit=1&catalogCursor=%%%");
        Assert.Equal(HttpStatusCode.BadRequest, malformedCatalogCursor.StatusCode);
    }

    [Fact]
    public async Task Community_DevelopmentUserRatesCollectsAndComments()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();
        var dataProtection = factory.Services.GetRequiredService<IDataProtectionProvider>();

        var artistResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Black Sabbath" });
        var artist = await artistResponse.Content.ReadFromJsonAsync<JsonElement>();
        var artistId = artist.GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/artists/{artistId}/publish", content: null);

        var titleTypes = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/title-types");
        var album = titleTypes.EnumerateArray().Single(
            type => type.GetProperty("code").GetString() == "album");
        var titleResponse = await client.PostAsJsonAsync(
            "/api/catalog/titles",
            new
            {
                artistId,
                titleTypeId = album.GetProperty("id").GetGuid(),
                name = "Paranoid",
            });
        var title = await titleResponse.Content.ReadFromJsonAsync<JsonElement>();
        var titleId = title.GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/titles/{titleId}/publish", content: null);

        var ratingResponse = await client.PutAsJsonAsync(
            $"/api/community/titles/{titleId}/rating", new { score = 5m });
        Assert.Equal(HttpStatusCode.OK, ratingResponse.StatusCode);

        var summary = await client.GetFromJsonAsync<JsonElement>(
            $"/api/community/titles/{titleId}/rating-summary");
        Assert.Equal(5m, summary.GetProperty("averageScore").GetDecimal());
        Assert.Equal(1, summary.GetProperty("ratingCount").GetInt32());
        Assert.Equal(5m, summary.GetProperty("myScore").GetDecimal());

        var ranking = await client.GetFromJsonAsync<JsonElement>(
            "/api/community/ranking?minVotes=1");
        Assert.Equal(1, ranking.GetArrayLength());
        Assert.Equal("Paranoid", ranking[0].GetProperty("titleName").GetString());

        var collectionResponse = await client.PutAsJsonAsync(
            $"/api/community/collection/titles/{titleId}",
            new { status = "owned", personalNote = "UK pressing" });
        Assert.Equal(HttpStatusCode.OK, collectionResponse.StatusCode);

        var collection = await client.GetFromJsonAsync<JsonElement>(
            "/api/community/collection");
        Assert.Equal(1, collection.GetArrayLength());
        Assert.Equal("owned", collection[0].GetProperty("status").GetString());

        var commentResponse = await client.PostAsJsonAsync(
            "/api/community/comments",
            new { targetType = "title", targetId = titleId, body = "Essential." });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<JsonElement>();
        var commentId = comment.GetProperty("id").GetGuid();
        Assert.True(comment.GetProperty("isMine").GetBoolean());

        var reportResponse = await client.PostAsJsonAsync(
            $"/api/community/comments/{commentId}/reports",
            new { reason = "HarassmentOrAbuse", explanation = "Lifecycle integration report." });
        Assert.Equal(HttpStatusCode.Created, reportResponse.StatusCode);
        var report = await reportResponse.Content.ReadFromJsonAsync<JsonElement>();
        var reportId = report.GetProperty("id").GetGuid();

        var reporterReportsBeforeReview = await client.GetAsync("/api/community/reports/mine");
        Assert.Equal(HttpStatusCode.OK, reporterReportsBeforeReview.StatusCode);
        var reporterReportsBeforeReviewBody = await reporterReportsBeforeReview.Content.ReadFromJsonAsync<JsonElement>();
        var ownCommentReports = reporterReportsBeforeReviewBody.GetProperty("commentReports");
        Assert.Contains(ownCommentReports.EnumerateArray(), item => item.GetProperty("id").GetGuid() == reportId);
        Assert.Empty(reporterReportsBeforeReviewBody.GetProperty("catalogReports").EnumerateArray());

        // Exercise the public comment-list cursor through HTTP, including its
        // target, ordering and visibility context binding.
        for (var index = 0; index < 20; index++)
        {
            var additionalComment = await client.PostAsJsonAsync("/api/community/comments",
                new { targetType = "title", targetId = titleId, body = $"Pagination comment {index}." });
            Assert.Equal(HttpStatusCode.Created, additionalComment.StatusCode);
        }

        var firstCommentPageResponse = await client.GetAsync(
            $"/api/community/comments?targetType=title&targetId={titleId}");
        Assert.Equal(HttpStatusCode.OK, firstCommentPageResponse.StatusCode);
        var firstCommentPage = await firstCommentPageResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(20, firstCommentPage.GetProperty("items").GetArrayLength());
        Assert.True(firstCommentPage.GetProperty("hasMore").GetBoolean());
        var publicCommentCursor = firstCommentPage.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(publicCommentCursor));
        var tamperedPublicCommentCursor = await client.GetAsync($"/api/community/comments?targetType=title&targetId={titleId}&cursor={Uri.EscapeDataString(TamperCursor(publicCommentCursor!))}");
        Assert.Equal(HttpStatusCode.BadRequest, tamperedPublicCommentCursor.StatusCode);

        var secondCommentPageResponse = await client.GetAsync(
            $"/api/community/comments?targetType=title&targetId={titleId}&cursor={Uri.EscapeDataString(publicCommentCursor!)}");
        Assert.Equal(HttpStatusCode.OK, secondCommentPageResponse.StatusCode);
        var secondCommentPage = await secondCommentPageResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, secondCommentPage.GetProperty("items").GetArrayLength());
        Assert.False(secondCommentPage.GetProperty("hasMore").GetBoolean());

        // A correctly protected cursor positioned before every stored comment
        // must return an empty terminal page, not a validation error.
        var dataProtection = factory.Services.GetRequiredService<IDataProtectionProvider>();
        var commentProtector = dataProtection.CreateProtector("community-comment-list-v2");
        var decodedCursor = commentProtector.Unprotect(publicCommentCursor!);
        var cursorParts = decodedCursor.Split('|');
        Assert.Equal(8, cursorParts.Length);
        cursorParts[6] = "0";
        var validEmptyPageCursor = commentProtector.Protect(string.Join('|', cursorParts));
        var emptyCommentPageResponse = await client.GetAsync(
            $"/api/community/comments?targetType=title&targetId={titleId}&cursor={Uri.EscapeDataString(validEmptyPageCursor)}");
        Assert.Equal(HttpStatusCode.OK, emptyCommentPageResponse.StatusCode);
        var emptyCommentPage = await emptyCommentPageResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(emptyCommentPage.GetProperty("items").EnumerateArray());
        Assert.False(emptyCommentPage.GetProperty("hasMore").GetBoolean());
        Assert.Null(emptyCommentPage.GetProperty("nextCursor").GetString());

        var wrongCommentOrder = await client.GetAsync(
            $"/api/community/comments?targetType=title&targetId={titleId}&oldestFirst=true&cursor={Uri.EscapeDataString(publicCommentCursor!)}");
        Assert.Equal(HttpStatusCode.BadRequest, wrongCommentOrder.StatusCode);
        var wrongCommentVisibility = await client.GetAsync(
            $"/api/community/comments?targetType=title&targetId={titleId}&includeHidden=true&cursor={Uri.EscapeDataString(publicCommentCursor!)}");
        Assert.Equal(HttpStatusCode.BadRequest, wrongCommentVisibility.StatusCode);

        var startReview = await client.PostAsJsonAsync(
            $"/api/community/reports/admin/comments/{reportId}/review",
            new
            {
                outcome = "UnderReview",
                duplicateOfReportId = (Guid?)null,
                moderationAction = (string?)null,
                moderationReason = (string?)null,
                moderationDetails = (string?)null,
                resolutionSummary = (string?)null,
                internalNote = "Internal review started.",
            });
        Assert.Equal(HttpStatusCode.OK, startReview.StatusCode);

        var resolveReport = await client.PostAsJsonAsync(
            $"/api/community/reports/admin/comments/{reportId}/review",
            new
            {
                outcome = "NoAction",
                duplicateOfReportId = (Guid?)null,
                moderationAction = (string?)null,
                moderationReason = (string?)null,
                moderationDetails = (string?)null,
                resolutionSummary = "No policy violation was found.",
                internalNote = "Reviewed the context.",
            });
        Assert.Equal(HttpStatusCode.OK, resolveReport.StatusCode);

        var firstHistoryResponse = await client.GetAsync(
            $"/api/community/reports/admin/comments/{reportId}/history?limit=1");
        Assert.Equal(HttpStatusCode.OK, firstHistoryResponse.StatusCode);
        var firstHistory = await firstHistoryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(firstHistory.GetProperty("items").EnumerateArray());
        Assert.True(firstHistory.GetProperty("hasMore").GetBoolean());
        var historyCursor = firstHistory.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(historyCursor));
        var emptyHistoryCursor = CursorAtStart(
            dataProtection, "community-admin-review-history-v1", historyCursor!, 4);
        var emptyHistoryResponse = await client.GetAsync(
            $"/api/community/reports/admin/comments/{reportId}/history?limit=1&cursor={Uri.EscapeDataString(emptyHistoryCursor)}");
        Assert.Equal(HttpStatusCode.OK, emptyHistoryResponse.StatusCode);
        var emptyHistory = await emptyHistoryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(emptyHistory.GetProperty("items").EnumerateArray());
        Assert.False(emptyHistory.GetProperty("hasMore").GetBoolean());
        Assert.Null(emptyHistory.GetProperty("nextCursor").GetString());

        var tamperedHistoryCursor = await client.GetAsync($"/api/community/reports/admin/comments/{reportId}/history?limit=1&cursor={Uri.EscapeDataString(TamperCursor(historyCursor!))}");
        Assert.Equal(HttpStatusCode.BadRequest, tamperedHistoryCursor.StatusCode);

        var reconsiderationResponse = await client.PostAsJsonAsync(
            $"/api/community/reports/comments/{reportId}/reconsideration",
            new { newEvidence = "Additional context for reconsideration." });
        Assert.Equal(HttpStatusCode.OK, reconsiderationResponse.StatusCode);

        // Reconsideration is a reporter-side audit event, not an administrator
        // review action. Record the administrator's reopened review separately.
        var reopenedReviewResponse = await client.PostAsJsonAsync(
            $"/api/community/reports/admin/comments/{reportId}/review",
            new
            {
                outcome = "UnderReview",
                duplicateOfReportId = (Guid?)null,
                moderationAction = (string?)null,
                moderationReason = (string?)null,
                moderationDetails = (string?)null,
                resolutionSummary = (string?)null,
                internalNote = "Reopened after new evidence was submitted.",
            });
        Assert.Equal(HttpStatusCode.OK, reopenedReviewResponse.StatusCode);

        var reporterReportsAfterReconsideration = await client.GetFromJsonAsync<JsonElement>("/api/community/reports/mine");
        var reconsideredCommentReport = reporterReportsAfterReconsideration.GetProperty("commentReports")
            .EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == reportId);
        Assert.Equal("Additional context for reconsideration.",
            reconsideredCommentReport.GetProperty("reconsiderationEvidence").GetString());

        var secondHistoryResponse = await client.GetAsync(
            $"/api/community/reports/admin/comments/{reportId}/history?limit=1&cursor={Uri.EscapeDataString(historyCursor!)}");
        Assert.Equal(HttpStatusCode.OK, secondHistoryResponse.StatusCode);
        var secondHistory = await secondHistoryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(secondHistory.GetProperty("items").EnumerateArray());
        Assert.True(secondHistory.GetProperty("hasMore").GetBoolean());
        var secondCursor = secondHistory.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(secondCursor));

        var thirdHistoryResponse = await client.GetAsync(
            $"/api/community/reports/admin/comments/{reportId}/history?limit=1&cursor={Uri.EscapeDataString(secondCursor!)}");
        Assert.Equal(HttpStatusCode.OK, thirdHistoryResponse.StatusCode);
        var thirdHistory = await thirdHistoryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(thirdHistory.GetProperty("items").EnumerateArray());
        Assert.False(thirdHistory.GetProperty("hasMore").GetBoolean());

        var catalogReportResponse = await client.PostAsJsonAsync(
            "/api/community/catalog-reports",
            new
            {
                targetType = "Artist",
                targetId = artistId,
                reason = "IncorrectInformation",
                fieldKey = "originCountryCode",
                explanation = "The origin country is incorrect.",
                suggestedCorrection = "United Kingdom",
                details = (string?)null,
            });
        var catalogReportResponseBody = await catalogReportResponse.Content.ReadAsStringAsync();
        Assert.True(
            catalogReportResponse.StatusCode == HttpStatusCode.Created,
            $"Expected catalog report submission to return 201 Created, but got {(int)catalogReportResponse.StatusCode} {catalogReportResponse.StatusCode}. Response: {catalogReportResponseBody}");
        var catalogReport = await catalogReportResponse.Content.ReadFromJsonAsync<JsonElement>();
        var catalogReportId = catalogReport.GetProperty("id").GetGuid();

        var reporterCatalogReports = await client.GetFromJsonAsync<JsonElement>("/api/community/reports/mine");
        var ownCatalogReport = reporterCatalogReports.GetProperty("catalogReports")
            .EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == catalogReportId);
        Assert.Equal("The origin country is incorrect.", ownCatalogReport.GetProperty("explanation").GetString());
        Assert.Equal("United Kingdom", ownCatalogReport.GetProperty("suggestedCorrection").GetString());

        var catalogStartReview = await client.PostAsJsonAsync(
            $"/api/community/reports/admin/catalog/{catalogReportId}/review",
            new
            {
                outcome = "UnderReview",
                duplicateOfReportId = (Guid?)null,
                resolutionSummary = (string?)null,
                internalNote = "Catalog review started.",
            });
        Assert.Equal(HttpStatusCode.OK, catalogStartReview.StatusCode);

        var catalogAccept = await client.PostAsJsonAsync(
            $"/api/community/reports/admin/catalog/{catalogReportId}/review",
            new
            {
                outcome = "AcceptedForCorrection",
                duplicateOfReportId = (Guid?)null,
                resolutionSummary = "Evidence confirms the correction is needed.",
                internalNote = "Verified against source evidence.",
            });
        Assert.Equal(HttpStatusCode.OK, catalogAccept.StatusCode);

        var catalogHistoryFirstResponse = await client.GetAsync(
            $"/api/community/reports/admin/catalog/{catalogReportId}/history?limit=1");
        Assert.Equal(HttpStatusCode.OK, catalogHistoryFirstResponse.StatusCode);
        var catalogHistoryFirst = await catalogHistoryFirstResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(catalogHistoryFirst.GetProperty("items").EnumerateArray());
        Assert.True(catalogHistoryFirst.GetProperty("hasMore").GetBoolean());
        var catalogHistoryCursor = catalogHistoryFirst.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(catalogHistoryCursor));
        var emptyCatalogHistoryCursor = CursorAtStart(
            dataProtection, "community-admin-review-history-v1", catalogHistoryCursor!, 4);
        var emptyCatalogHistoryResponse = await client.GetAsync(
            $"/api/community/reports/admin/catalog/{catalogReportId}/history?limit=1&cursor={Uri.EscapeDataString(emptyCatalogHistoryCursor)}");
        Assert.Equal(HttpStatusCode.OK, emptyCatalogHistoryResponse.StatusCode);
        var emptyCatalogHistory = await emptyCatalogHistoryResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(emptyCatalogHistory.GetProperty("items").EnumerateArray());
        Assert.False(emptyCatalogHistory.GetProperty("hasMore").GetBoolean());
        Assert.Null(emptyCatalogHistory.GetProperty("nextCursor").GetString());

        var tamperedCatalogHistoryCursor = await client.GetAsync($"/api/community/reports/admin/catalog/{catalogReportId}/history?limit=1&cursor={Uri.EscapeDataString(TamperCursor(catalogHistoryCursor!))}");
        Assert.Equal(HttpStatusCode.BadRequest, tamperedCatalogHistoryCursor.StatusCode);

        var catalogHistorySecondResponse = await client.GetAsync(
            $"/api/community/reports/admin/catalog/{catalogReportId}/history?limit=1&cursor={Uri.EscapeDataString(catalogHistoryCursor!)}");
        Assert.Equal(HttpStatusCode.OK, catalogHistorySecondResponse.StatusCode);
        var catalogHistorySecond = await catalogHistorySecondResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(catalogHistorySecond.GetProperty("items").EnumerateArray());
        Assert.False(catalogHistorySecond.GetProperty("hasMore").GetBoolean());

        var hideResponse = await client.PostAsJsonAsync(
            $"/api/community/comments/{commentId}/hide",
            new { reason = "Other", reasonDetails = "Development moderation test." });
        Assert.Equal(HttpStatusCode.OK, hideResponse.StatusCode);

        var comments = await client.GetFromJsonAsync<JsonElement>(
            $"/api/community/comments?targetType=title&targetId={titleId}&cursor={Uri.EscapeDataString(publicCommentCursor!)}");
        // The author still sees their own hidden comment on the continuation page.
        var commentPage = comments.GetProperty("items");
        Assert.Single(commentPage.EnumerateArray());
        Assert.Equal(commentId, commentPage[0].GetProperty("id").GetGuid());
        Assert.Equal("hidden", commentPage[0].GetProperty("moderationState").GetString());
        Assert.False(comments.GetProperty("hasMore").GetBoolean());
    }

    [Fact]
    public async Task CommunityWrite_InProduction_FailsClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var ratingResponse = await client.PutAsJsonAsync(
            $"/api/community/titles/{Guid.CreateVersion7()}/rating",
            new { score = 4m });
        Assert.Equal(HttpStatusCode.NotFound, ratingResponse.StatusCode);

        var collectionResponse = await client.GetAsync("/api/community/collection");
        Assert.Equal(HttpStatusCode.NotFound, collectionResponse.StatusCode);

        var commentReport = await client.PostAsJsonAsync(
            $"/api/community/comments/{Guid.CreateVersion7()}/reports",
            new { reason = "other", explanation = "production must stay closed" });
        Assert.Equal(HttpStatusCode.NotFound, commentReport.StatusCode);

        var catalogReport = await client.PostAsJsonAsync(
            "/api/community/catalog-reports",
            new
            {
                targetType = "artist", targetId = Guid.CreateVersion7(),
                reason = "other", fieldKey = (string?)null,
                explanation = "production must stay closed",
                suggestedCorrection = (string?)null, details = (string?)null,
            });
        Assert.Equal(HttpStatusCode.NotFound, catalogReport.StatusCode);

        var myReports = await client.GetAsync("/api/community/reports/mine");
        Assert.Equal(HttpStatusCode.NotFound, myReports.StatusCode);

        var reconsideration = await client.PostAsJsonAsync(
            $"/api/community/reports/comments/{Guid.CreateVersion7()}/reconsideration",
            new { newEvidence = "evidence" });
        Assert.Equal(HttpStatusCode.NotFound, reconsideration.StatusCode);

        var adminQueue = await client.GetAsync("/api/community/reports/admin");
        Assert.Equal(HttpStatusCode.NotFound, adminQueue.StatusCode);

        var commentHistory = await client.GetAsync(
            $"/api/community/reports/admin/comments/{Guid.CreateVersion7()}/history");
        Assert.Equal(HttpStatusCode.NotFound, commentHistory.StatusCode);

        var catalogHistory = await client.GetAsync(
            $"/api/community/reports/admin/catalog/{Guid.CreateVersion7()}/history");
        Assert.Equal(HttpStatusCode.NotFound, catalogHistory.StatusCode);

        var adminReview = await client.PostAsJsonAsync(
            $"/api/community/reports/admin/catalog/{Guid.CreateVersion7()}/review",
            new { outcome = "closed", duplicateOfReportId = (Guid?)null,
                resolutionSummary = "closed", internalNote = (string?)null });
        Assert.Equal(HttpStatusCode.NotFound, adminReview.StatusCode);

        var ranking = await client.GetAsync("/api/community/ranking");
        Assert.Equal(HttpStatusCode.OK, ranking.StatusCode);
    }

    [Fact]
    public async Task IncludeUnpublished_InDevelopment_SeesDraftDetailAndSearch()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Draft Band" });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var artistId = created.GetProperty("id").GetGuid();

        var visitorRead = await client.GetAsync($"/api/catalog/artists/{artistId}");
        Assert.Equal(HttpStatusCode.NotFound, visitorRead.StatusCode);

        var adminRead = await client.GetAsync(
            $"/api/catalog/artists/{artistId}?includeUnpublished=true");
        Assert.Equal(HttpStatusCode.OK, adminRead.StatusCode);
        var draft = await adminRead.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("draft", draft.GetProperty("status").GetString());

        var visitorSearch = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/artists?searchTerm=Draft&page=1&pageSize=10");
        Assert.Equal(0, visitorSearch.GetProperty("totalCount").GetInt32());

        var adminSearch = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/artists?searchTerm=Draft&page=1&pageSize=10" +
            "&includeUnpublished=true");
        Assert.Equal(1, adminSearch.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task IncludeUnpublished_InProduction_IsIgnoredAndDraftStaysHidden()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var artistId = await factory.SeedDraftArtistAsync("Hidden Draft Band");
        var client = factory.CreateClient();

        var detail = await client.GetAsync(
            $"/api/catalog/artists/{artistId}?includeUnpublished=true");
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);

        var search = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/artists?searchTerm=Hidden&page=1&pageSize=10" +
            "&includeUnpublished=true");
        Assert.Equal(0, search.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task SourceAndEvidence_DevelopmentWriteThenPublicRead()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var sourceResponse = await client.PostAsJsonAsync(
            "/api/catalog/sources",
            new
            {
                title = "Paranoid liner notes",
                type = "liner_notes",
                authorOrPublisher = "Warner Bros.",
                year = 1970,
                url = (string?)null,
            });
        Assert.Equal(HttpStatusCode.Created, sourceResponse.StatusCode);
        var source = await sourceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var sourceId = source.GetProperty("id").GetGuid();

        var publicSources = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/sources");
        Assert.Equal(1, publicSources.GetArrayLength());

        // Published title with a producer credit to cite evidence for.
        var artistResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Black Sabbath" });
        var artistId = (await artistResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/artists/{artistId}/publish", content: null);
        var titleTypes = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/title-types");
        var albumId = titleTypes.EnumerateArray()
            .Single(type => type.GetProperty("code").GetString() == "album")
            .GetProperty("id").GetGuid();
        var titleResponse = await client.PostAsJsonAsync(
            "/api/catalog/titles",
            new { artistId, titleTypeId = albumId, name = "Paranoid" });
        var titleId = (await titleResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/titles/{titleId}/publish", content: null);
        var personResponse = await client.PostAsJsonAsync(
            "/api/catalog/persons", new { birthName = "Rodger Bain" });
        var personId = (await personResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        await client.PostAsync($"/api/catalog/persons/{personId}/publish", content: null);
        var roles = await client.GetFromJsonAsync<JsonElement>("/api/catalog/roles");
        var producerId = roles.EnumerateArray()
            .Single(role => role.GetProperty("canonicalName").GetString() == "producer")
            .GetProperty("id").GetGuid();
        var creditResponse = await client.PostAsJsonAsync(
            $"/api/catalog/titles/{titleId}/credits",
            new { personId, roleId = producerId });
        Assert.Equal(HttpStatusCode.Created, creditResponse.StatusCode);
        var creditId = (await creditResponse.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        var evidenceResponse = await client.PostAsJsonAsync(
            "/api/catalog/evidence",
            new
            {
                sourceId,
                targetType = "title_credit",
                targetId = creditId,
                note = "Producer credited on the back cover.",
                locator = "back cover",
            });
        Assert.Equal(HttpStatusCode.Created, evidenceResponse.StatusCode);

        var publicEvidence = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/evidence?targetType=title_credit&targetId={creditId}");
        Assert.Equal(1, publicEvidence.GetArrayLength());
        Assert.Equal(
            "Paranoid liner notes",
            publicEvidence[0].GetProperty("sourceTitle").GetString());
        Assert.Equal(
            "back cover", publicEvidence[0].GetProperty("locator").GetString());

        var bySource = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/sources/{sourceId}/evidence");
        Assert.Equal(1, bySource.GetArrayLength());

        var unknownTarget = await client.GetAsync(
            $"/api/catalog/evidence?targetType=title_credit&targetId={Guid.CreateVersion7()}");
        Assert.Equal(HttpStatusCode.NotFound, unknownTarget.StatusCode);
    }

    [Fact]
    public async Task SourceWrite_InProduction_FailsClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/catalog/sources",
            new { title = "Some book", type = "book" });
        Assert.Equal(HttpStatusCode.NotFound, createResponse.StatusCode);

        var evidenceResponse = await client.PostAsJsonAsync(
            "/api/catalog/evidence",
            new
            {
                sourceId = Guid.CreateVersion7(),
                targetType = "title_credit",
                targetId = Guid.CreateVersion7(),
            });
        Assert.Equal(HttpStatusCode.NotFound, evidenceResponse.StatusCode);

        var publicSources = await client.GetAsync("/api/catalog/sources");
        Assert.Equal(HttpStatusCode.OK, publicSources.StatusCode);
    }

    [Fact]
    public async Task Dashboard_PublicRead_ReturnsPublishedTotalsOnly()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        await factory.SeedDraftArtistAsync("Draft Artist");
        var client = factory.CreateClient();

        var dashboard = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/dashboard?limit=10");
        Assert.Equal(
            0, dashboard.GetProperty("totals").GetProperty("artists").GetInt32());
        Assert.Equal(
            1, dashboard.GetProperty("effectiveMinVotes").GetInt32());
        Assert.Equal(
            5, dashboard.GetProperty("ratingDistribution").GetArrayLength());
    }

    [Fact]
    public async Task Image_DevelopmentUploadThenPublicReadWithETag()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var artistResponse = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Black Sabbath" });
        var artist = await artistResponse.Content.ReadFromJsonAsync<JsonElement>();
        var artistId = artist.GetProperty("id").GetGuid();

        // 1x1 transparent PNG.
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8Xw8AAwMCAO+ip1sAAAAASUVORK5CYII=");
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(png);
        fileContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "photo.png");
        form.Add(new StringContent("Owner scan"), "creditNote");
        var upload = await client.PostAsync(
            $"/api/catalog/images/artist/{artistId}", form);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var metadata = await upload.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("image/png", metadata.GetProperty("contentType").GetString());
        Assert.Equal("Owner scan", metadata.GetProperty("creditNote").GetString());

        // Draft owner: public read hides the image, admin read sees it.
        var draftRead = await client.GetAsync(
            $"/api/catalog/images/artist/{artistId}");
        Assert.Equal(HttpStatusCode.NotFound, draftRead.StatusCode);
        var adminRead = await client.GetAsync(
            $"/api/catalog/images/artist/{artistId}?includeUnpublished=true");
        Assert.Equal(HttpStatusCode.OK, adminRead.StatusCode);

        await client.PostAsync(
            $"/api/catalog/artists/{artistId}/publish", content: null);
        var publicRead = await client.GetAsync(
            $"/api/catalog/images/artist/{artistId}");
        Assert.Equal(HttpStatusCode.OK, publicRead.StatusCode);
        Assert.Equal(
            "image/png", publicRead.Content.Headers.ContentType?.MediaType);
        var etag = publicRead.Headers.ETag?.Tag;
        Assert.False(string.IsNullOrEmpty(etag));
        Assert.Equal(png, await publicRead.Content.ReadAsByteArrayAsync());

        using var conditional = new HttpRequestMessage(
            HttpMethod.Get, $"/api/catalog/images/artist/{artistId}");
        conditional.Headers.TryAddWithoutValidation("If-None-Match", etag);
        var notModified = await client.SendAsync(conditional);
        Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);

        var credit = await client.PutAsJsonAsync(
            $"/api/catalog/images/artist/{artistId}/credit",
            new { creditNote = "Archive photo" });
        Assert.Equal(HttpStatusCode.OK, credit.StatusCode);

        var delete = await client.DeleteAsync(
            $"/api/catalog/images/artist/{artistId}");
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        var afterDelete = await client.GetAsync(
            $"/api/catalog/images/artist/{artistId}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Gallery_AddListReorderPrimaryAndRemove_InDevelopment()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();
        var artistId = await factory.SeedDraftArtistAsync("Gallery Artist");
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8Xw8AAwMCAO+ip1sAAAAASUVORK5CYII=");

        async Task<JsonElement> AddImageAsync(string caption)
        {
            using var form = new MultipartFormDataContent();
            using var fileContent = new ByteArrayContent(png);
            fileContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            form.Add(fileContent, "file", "photo.png");
            form.Add(new StringContent(caption), "caption");
            var response = await client.PostAsync(
                $"/api/catalog/images/artist/{artistId}/gallery", form);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        var first = await AddImageAsync("First");
        Assert.True(first.GetProperty("isPrimary").GetBoolean());
        var second = await AddImageAsync("Second");
        Assert.False(second.GetProperty("isPrimary").GetBoolean());
        var firstId = first.GetProperty("id").GetGuid();
        var secondId = second.GetProperty("id").GetGuid();

        // Draft owner: visitor gallery is empty, admin sees both.
        var hidden = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/images/artist/{artistId}/gallery");
        Assert.Equal(0, hidden.GetArrayLength());
        var adminList = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/images/artist/{artistId}/gallery" +
            "?includeUnpublished=true");
        Assert.Equal(2, adminList.GetArrayLength());

        var reorder = await client.PutAsJsonAsync(
            $"/api/catalog/images/artist/{artistId}/gallery/order",
            new { imageIds = new[] { secondId, firstId } });
        Assert.Equal(HttpStatusCode.OK, reorder.StatusCode);

        var setPrimary = await client.PostAsync(
            $"/api/catalog/images/artist/{artistId}/gallery/{secondId}/primary",
            content: null);
        Assert.Equal(HttpStatusCode.OK, setPrimary.StatusCode);

        await client.PostAsync(
            $"/api/catalog/artists/{artistId}/publish", content: null);
        var publicList = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/images/artist/{artistId}/gallery");
        Assert.Equal(2, publicList.GetArrayLength());
        Assert.Equal(
            secondId, publicList[0].GetProperty("id").GetGuid());
        var content = await client.GetAsync(
            $"/api/catalog/images/artist/{artistId}/gallery/{firstId}/content");
        Assert.Equal(HttpStatusCode.OK, content.StatusCode);
        Assert.Equal(png, await content.Content.ReadAsByteArrayAsync());

        var remove = await client.DeleteAsync(
            $"/api/catalog/images/artist/{artistId}/gallery/{secondId}");
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);
        var afterRemove = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/images/artist/{artistId}/gallery");
        Assert.Equal(1, afterRemove.GetArrayLength());
        Assert.True(afterRemove[0].GetProperty("isPrimary").GetBoolean());

        await using var production = new CatalogApiFactory("Production");
        await production.EnsureCatalogCreatedAsync();
        var productionClient = production.CreateClient();
        var closed = await productionClient.DeleteAsync(
            $"/api/catalog/images/artist/{artistId}/gallery/{firstId}");
        Assert.Equal(HttpStatusCode.NotFound, closed.StatusCode);
    }

    [Fact]
    public async Task ImageUpload_RejectsNonImage_AndProductionFailsClosed()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();
        var artistId = await factory.SeedDraftArtistAsync("Draft Artist");

        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent("not an image"u8.ToArray());
        fileContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "fake.png");
        var rejected = await client.PostAsync(
            $"/api/catalog/images/artist/{artistId}", form);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        await using var production = new CatalogApiFactory("Production");
        await production.EnsureCatalogCreatedAsync();
        var productionClient = production.CreateClient();
        using var productionForm = new MultipartFormDataContent();
        using var productionFile = new ByteArrayContent(
            Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8Xw8AAwMCAO+ip1sAAAAASUVORK5CYII="));
        productionFile.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        productionForm.Add(productionFile, "file", "photo.png");
        var closed = await productionClient.PostAsync(
            $"/api/catalog/images/artist/{Guid.CreateVersion7()}",
            productionForm);
        Assert.Equal(HttpStatusCode.NotFound, closed.StatusCode);
    }

    [Fact]
    public async Task Merge_PreviewExecuteAndRedirect_InDevelopment()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        async Task<Guid> CreatePublishedArtistAsync(string name)
        {
            var create = await client.PostAsJsonAsync(
                "/api/catalog/artists", new { name });
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var id = (await create.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("id").GetGuid();
            var publish = await client.PostAsync(
                $"/api/catalog/artists/{id}/publish", content: null);
            Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
            return id;
        }

        var survivorId = await CreatePublishedArtistAsync("The Band");
        var loserId = await CreatePublishedArtistAsync("The Band (duplicate)");

        var preview = await client.PostAsJsonAsync(
            "/api/catalog/merge/preview",
            new { entityType = "artist", survivorId, loserId });
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        var previewBody = await preview.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(previewBody.GetProperty("canMerge").GetBoolean());

        var execute = await client.PostAsJsonAsync(
            "/api/catalog/merge/execute",
            new { entityType = "artist", survivorId, loserId });
        Assert.Equal(HttpStatusCode.OK, execute.StatusCode);

        // The old id redirects via mergedIntoId in the detail payload.
        var redirect = await client.GetAsync($"/api/catalog/artists/{loserId}");
        Assert.Equal(HttpStatusCode.OK, redirect.StatusCode);
        var redirectBody = await redirect.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            survivorId, redirectBody.GetProperty("mergedIntoId").GetGuid());
        Assert.True(redirectBody.GetProperty("isDeleted").GetBoolean());

        // Search no longer lists the merged duplicate.
        var search = await client.GetAsync(
            "/api/catalog/artists?searchTerm=The%20Band&page=1&pageSize=20");
        var searchBody = await search.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, searchBody.GetProperty("totalCount").GetInt32());

        // A merged record cannot be restored.
        var restore = await client.PostAsync(
            $"/api/catalog/artists/{loserId}/restore", content: null);
        Assert.NotEqual(HttpStatusCode.OK, restore.StatusCode);
    }

    [Fact]
    public async Task Merge_InProduction_FailsClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();
        var body = new
        {
            entityType = "artist",
            survivorId = Guid.CreateVersion7(),
            loserId = Guid.CreateVersion7(),
        };

        var preview = await client.PostAsJsonAsync(
            "/api/catalog/merge/preview", body);
        Assert.Equal(HttpStatusCode.NotFound, preview.StatusCode);
        var execute = await client.PostAsJsonAsync(
            "/api/catalog/merge/execute", body);
        Assert.Equal(HttpStatusCode.NotFound, execute.StatusCode);
    }

    [Fact]
    public async Task AuditExplorer_DevelopmentFlow_WithExportAndIntegrity()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("AuditTestAgent/1.0");

        var create = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Black Sabbath" });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var artistId = (await create.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        // Explorer search + per-record history see the create event.
        var events = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/audit/events?entityType=Artist&entityId={artistId}");
        Assert.Equal(1, events.GetProperty("totalCount").GetInt32());
        var eventId = events.GetProperty("items")[0].GetProperty("id").GetGuid();

        var history = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/audit/history/Artist/{artistId}");
        Assert.Equal(1, history.GetProperty("totalCount").GetInt32());

        var detail = await client.GetFromJsonAsync<JsonElement>(
            $"/api/catalog/audit/events/{eventId}");
        Assert.Equal(
            "create",
            detail.GetProperty("event").GetProperty("operation").GetString());
        Assert.True(detail.GetProperty("diff").GetArrayLength() > 0);

        var integrity = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/audit/integrity");
        Assert.True(integrity.GetProperty("isValid").GetBoolean());
        Assert.True(integrity.GetProperty("eventCount").GetInt64() >= 1);

        // Export is filter-bound and itself audit-logged.
        var export = await client.GetAsync(
            "/api/catalog/audit/export?format=csv&entityType=Artist");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var csv = await export.Content.ReadAsStringAsync();
        Assert.Contains("sequence,occurred_at_utc", csv);
        Assert.Contains("create", csv);

        var exportEvents = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/audit/events?entityType=AuditExport");
        Assert.Equal(1, exportEvents.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task AccessLog_DevelopmentFlow_StatisticsMaskingAndReveal()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (X11; Linux x86_64) AuditTestBrowser/2.0");
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.23");

        var create = await client.PostAsJsonAsync(
            "/api/catalog/artists", new { name = "Deep Purple" });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var read = await client.GetAsync("/api/catalog/artists?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        // The middleware recorded both API requests with route templates.
        var logs = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/access/logs?pathContains=/api/catalog/artists");
        Assert.True(logs.GetProperty("totalCount").GetInt32() >= 2);
        var first = logs.GetProperty("items")[0];
        Assert.Equal(
            "/api/catalog/artists",
            first.GetProperty("pathTemplate").GetString());
        // User-Agent is masked in the raw explorer.
        var masked = first.GetProperty("maskedUserAgent").GetString();
        Assert.NotNull(masked);
        Assert.DoesNotContain("AuditTestBrowser", masked);

        var statistics = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/access/statistics");
        Assert.True(statistics.GetProperty("totalRequests").GetInt32() >= 2);
        Assert.True(statistics.GetProperty("topPaths").GetArrayLength() > 0);

        // Reveal returns the full values and is audit-logged.
        var logId = first.GetProperty("id").GetGuid();
        var reveal = await client.PostAsync(
            $"/api/catalog/access/logs/{logId}/reveal", content: null);
        Assert.Equal(HttpStatusCode.OK, reveal.StatusCode);
        var revealed = await reveal.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(
            "AuditTestBrowser",
            revealed.GetProperty("userAgent").GetString());
        Assert.Equal(
            "198.51.100.23",
            revealed.GetProperty("forwardedForRaw").GetString());

        var revealEvents = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/audit/events?entityType=AccessLog&operation=reveal");
        Assert.Equal(1, revealEvents.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task AuditAndAccess_InProduction_FailClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        foreach (var url in new[]
        {
            "/api/catalog/audit/events",
            "/api/catalog/audit/integrity",
            "/api/catalog/audit/export?format=csv",
            $"/api/catalog/audit/history/Artist/{Guid.CreateVersion7()}",
            "/api/catalog/access/statistics",
            "/api/catalog/access/logs",
        })
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        var reveal = await client.PostAsync(
            $"/api/catalog/access/logs/{Guid.CreateVersion7()}/reveal",
            content: null);
        Assert.Equal(HttpStatusCode.NotFound, reveal.StatusCode);
    }

    [Fact]
    public async Task Agents_DevelopmentFlow_ListOpenSaveVersionAndDeactivate()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var agents = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/agents");
        Assert.Equal(4, agents.GetArrayLength());
        Assert.Contains(agents.EnumerateArray(), agent =>
            agent.GetProperty("key").GetString() == "artist-research" &&
            agent.GetProperty("currentVersion").GetInt32() == 1);

        var detail = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/agents/artist-research");
        var markdown = detail.GetProperty("current")
            .GetProperty("markdownContent").GetString();
        Assert.Contains("official member", markdown);

        var refined = markdown + "\n\n## Refinement\n\nPrefer liner notes.\n";
        var save = await client.PutAsJsonAsync(
            "/api/catalog/agents/artist-research",
            new
            {
                expectedVersion = 1,
                markdownContent = refined,
                changeNote = "Prefer liner notes.",
            });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        var saved = await save.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, saved.GetProperty("current")
            .GetProperty("versionNumber").GetInt32());
        Assert.Equal(2, saved.GetProperty("history").GetArrayLength());

        // Stale editor conflicts instead of overwriting the refinement.
        var stale = await client.PutAsJsonAsync(
            "/api/catalog/agents/artist-research",
            new
            {
                expectedVersion = 1,
                markdownContent = refined + "More.\n",
                changeNote = (string?)null,
            });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var versionOne = await client.GetFromJsonAsync<JsonElement>(
            "/api/catalog/agents/artist-research/versions/1");
        Assert.DoesNotContain(
            "Prefer liner notes",
            versionOne.GetProperty("markdownContent").GetString());

        var deactivate = await client.PostAsync(
            "/api/catalog/agents/artist-research/deactivate", content: null);
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        var deactivated = await deactivate.Content
            .ReadFromJsonAsync<JsonElement>();
        Assert.False(deactivated.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Agents_InProduction_FailClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        foreach (var url in new[]
        {
            "/api/catalog/agents",
            "/api/catalog/agents/artist-research",
            "/api/catalog/agents/artist-research/versions/1",
        })
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        var save = await client.PutAsJsonAsync(
            "/api/catalog/agents/artist-research",
            new
            {
                expectedVersion = 1,
                markdownContent = "# Refined",
                changeNote = (string?)null,
            });
        Assert.Equal(HttpStatusCode.NotFound, save.StatusCode);
    }

    [Fact]
    public async Task Ingestion_UnconfiguredLlm_DevelopmentReturns503()
    {
        Environment.SetEnvironmentVariable("Ingestion__LlmBaseUrl", null);
        Environment.SetEnvironmentVariable("Ingestion__LlmApiKey", null);
        Environment.SetEnvironmentVariable("Ingestion__LlmModel", null);
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/catalog/ingestion/runs",
            new
            {
                agentKey = "artist-research",
                targetType = "artist",
                targetId = Guid.CreateVersion7(),
                targetName = "Rush",
            });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(
            "Ingestion:LlmBaseUrl", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Ingestion_InProduction_FailClosedWithNotFound()
    {
        await using var factory = new CatalogApiFactory("Production");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();
        var runId = Guid.CreateVersion7();

        var start = await client.PostAsJsonAsync(
            "/api/catalog/ingestion/runs",
            new
            {
                agentKey = "artist-research",
                targetType = "artist",
                targetId = Guid.CreateVersion7(),
                targetName = "Rush",
            });
        Assert.Equal(HttpStatusCode.NotFound, start.StatusCode);

        var get = await client.GetAsync($"/api/catalog/ingestion/runs/{runId}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task CommunityReportSubmission_IsRateLimitedByRemoteAddress()
    {
        await using var factory = new CatalogApiFactory("Development");
        await factory.EnsureCatalogCreatedAsync();
        var client = factory.CreateClient();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/community/catalog-reports",
                new
                {
                    targetType = "invalid",
                    targetId = Guid.CreateVersion7(),
                    reason = "invalid",
                    explanation = "Rate-limit test",
                });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var limited = await client.PostAsJsonAsync(
            "/api/community/catalog-reports",
            new
            {
                targetType = "invalid",
                targetId = Guid.CreateVersion7(),
                reason = "invalid",
                explanation = "Rate-limit test",
            });

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }
}

using System.Text.Json;
using Microsoft.Playwright;
using Xunit;

namespace Rockpedia.Browser.Tests;

public sealed class ExpandableRecordListBrowserTests
{
    private static readonly Guid FirstId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SecondId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task CatalogLists_ExpandOneReadOnlyPreviewAndKeepEntityNavigationSeparate()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.RouteAsync("**/api/catalog/**", async route =>
        {
            var path = new Uri(route.Request.Url).AbsolutePath;
            var body = path switch
            {
                "/api/catalog/artists" => Paged(
                    new[] { Artist(FirstId, "Artist One", "First artist preview"), Artist(SecondId, "Artist Two", "Second artist preview") }),
                "/api/catalog/persons" => Paged(
                    new[] { Person(FirstId, "Person One", "First person preview"), Person(SecondId, "Person Two", "Second person preview") }),
                "/api/catalog/titles" => Paged(
                    new[] { Title(FirstId, "Title One", "First title preview"), Title(SecondId, "Title Two", "Second title preview") }),
                "/api/catalog/songs" => Paged(
                    new[] { Song(FirstId, "Song One", "First song preview"), Song(SecondId, "Song Two", "Second song preview") }),
                _ => "[]"
            };

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "application/json",
                Body = body
            });
        });

        foreach (var scenario in new[]
        {
            (Route: "artists", SearchLabel: "Search artists", FirstName: "Artist One", SecondName: "Artist Two", FirstPreview: "First artist preview", SecondPreview: "Second artist preview"),
            (Route: "persons", SearchLabel: "Search people", FirstName: "Person One", SecondName: "Person Two", FirstPreview: "First person preview", SecondPreview: "Second person preview"),
            (Route: "titles", SearchLabel: "Search titles", FirstName: "Title One", SecondName: "Title Two", FirstPreview: "First title preview", SecondPreview: "Second title preview"),
            (Route: "songs", SearchLabel: "Search songs", FirstName: "Song One", SecondName: "Song Two", FirstPreview: "First song preview", SecondPreview: "Second song preview")
        })
        {
            await page.GotoAsync(new Uri(new Uri(baseUrl!), scenario.Route).ToString(),
                new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });
            await page.GetByLabel(scenario.SearchLabel, new PageGetByLabelOptions { Exact = true })
                .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 60_000 });

            var originalUrl = page.Url;
            var expandButtons = page.GetByRole(AriaRole.Button,
                new PageGetByRoleOptions { Name = "Expand preview", Exact = true });
            Assert.Equal(2, await expandButtons.CountAsync());

            await expandButtons.Nth(0).ClickAsync();
            await page.GetByText(scenario.FirstPreview, new PageGetByTextOptions { Exact = true })
                .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
            Assert.Equal(originalUrl, page.Url);
            var preview = page.Locator(".rockpedia-expand-preview");
            Assert.Equal(0, await preview.GetByRole(AriaRole.Textbox).CountAsync());

            await page.GetByRole(AriaRole.Button,
                new PageGetByRoleOptions { Name = "Expand preview", Exact = true }).Nth(0).ClickAsync();
            await page.GetByText(scenario.SecondPreview, new PageGetByTextOptions { Exact = true })
                .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
            Assert.Equal(0, await page.GetByText(scenario.FirstPreview,
                new PageGetByTextOptions { Exact = true }).CountAsync());

            var navigation = page.WaitForURLAsync($"**/{scenario.Route}/{FirstId}");
            await page.GetByRole(AriaRole.Link,
                new PageGetByRoleOptions { Name = scenario.FirstName, Exact = true }).ClickAsync();
            await navigation;
        }
    }

    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task GlobalSearch_ExpansionIsExclusiveAcrossEntityGroups()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.RouteAsync("**/api/catalog/search**", async route =>
        {
            var uri = new Uri(route.Request.Url);
            var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
            var type = query["type"] ?? "artist";
            var (label, name) = type switch
            {
                "artist" => ("Artists", "Search Artist"),
                "person" => ("People", "Search Person"),
                "title" => ("Titles", "Search Title"),
                _ => ("Songs", "Search Song")
            };
            var id = type == "artist" ? FirstId : SecondId;
            var response = new
            {
                Query = "rock",
                Page = 1,
                PageSize = 20,
                TotalCount = 1,
                Groups = new[]
                {
                    new
                    {
                        Type = type,
                        Label = label,
                        TotalCount = 1,
                        Items = new[]
                        {
                            new { Id = id, Name = name, Type = type, Href = type == "artist" ? $"/artists/{id}" : $"/{type}s/{id}", Context = $"{type} preview context", MatchedByAlias = false }
                        }
                    }
                }
            };

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "application/json",
                Body = JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            });
        });

        await page.GotoAsync(new Uri(new Uri(baseUrl!), "?tab=search&q=rock").ToString(),
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });
        await page.GetByRole(AriaRole.Heading,
            new PageGetByRoleOptions { Name = "Catalog search", Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 60_000 });

        var buttons = page.GetByRole(AriaRole.Button,
            new PageGetByRoleOptions { Name = "Expand preview", Exact = true });
        await buttons.Nth(0).ClickAsync();
        await page.GetByText("artist preview context", new PageGetByTextOptions { Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

        await page.GetByRole(AriaRole.Button,
            new PageGetByRoleOptions { Name = "Expand preview", Exact = true }).Nth(1).ClickAsync();
        await page.GetByText("title preview context", new PageGetByTextOptions { Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        Assert.Equal(0, await page.GetByText("artist preview context",
            new PageGetByTextOptions { Exact = true }).CountAsync());

        var navigation = page.WaitForURLAsync($"**/artists/{FirstId}");
        await page.GetByRole(AriaRole.Link,
            new PageGetByRoleOptions { Name = "Search Artist", Exact = true }).ClickAsync();
        await navigation;
    }

    private static string Paged<T>(T[] items) => JsonSerializer.Serialize(
        new { Items = items, Page = 1, PageSize = 50, TotalCount = items.Length },
        new JsonSerializerOptions(JsonSerializerDefaults.Web));

    private static object Artist(Guid id, string name, string biography) => new
    {
        Id = id, Name = name, Type = "band", OriginCountryCode = "GB", OriginCity = "London",
        FormedDate = new { Value = "1960", Precision = "year" }, EndedDate = (object?)null,
        Biography = biography, HasChronologyWarning = false, Status = "published", IsDeleted = false,
        CreatedAt = "2026-01-01T00:00:00Z", UpdatedAt = "2026-01-01T00:00:00Z",
        FirstPublishedAt = (object?)null, PublishedAt = (object?)null, MergedIntoId = (object?)null
    };

    private static object Person(Guid id, string name, string biography) => new
    {
        Id = id, BirthName = name, ArtistId = (object?)null,
        BirthDate = new { Value = "1960", Precision = "year" }, BirthPlace = "London",
        DeathDate = (object?)null, DeathPlace = (object?)null, Biography = biography,
        HasChronologyWarning = false, Status = "published", IsDeleted = false,
        CreatedAt = "2026-01-01T00:00:00Z", UpdatedAt = "2026-01-01T00:00:00Z",
        FirstPublishedAt = (object?)null, PublishedAt = (object?)null, MergedIntoId = (object?)null
    };

    private static object Title(Guid id, string name, string description) => new
    {
        Id = id, ArtistId = FirstId, TitleTypeId = SecondId, Name = name,
        OriginalReleaseDate = new { Value = "1970", Precision = "year" },
        Description = description, Status = "published", IsDeleted = false,
        CreatedAt = "2026-01-01T00:00:00Z", UpdatedAt = "2026-01-01T00:00:00Z",
        FirstPublishedAt = (object?)null, PublishedAt = (object?)null, MergedIntoId = (object?)null, LineUpId = (object?)null
    };

    private static object Song(Guid id, string name, string description) => new
    {
        Id = id, Name = name, Description = description, Status = "published", IsDeleted = false,
        CreatedAt = "2026-01-01T00:00:00Z", UpdatedAt = "2026-01-01T00:00:00Z",
        FirstPublishedAt = (object?)null, PublishedAt = (object?)null, MergedIntoId = (object?)null
    };
}

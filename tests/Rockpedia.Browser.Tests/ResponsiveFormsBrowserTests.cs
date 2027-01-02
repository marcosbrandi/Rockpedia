using System.Text.Json;
using Microsoft.Playwright;
using Xunit;

namespace Rockpedia.Browser.Tests;

public sealed class ResponsiveFormsBrowserTests
{
    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task CatalogForms_RemainUsableAtMobileWidths()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        // This browser smoke test uses the existing Development-only Admin-mode
        // scaffold only to render editor forms for responsive-layout checks. It
        // does not assert or substitute for production Admin role authorization.
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        foreach (var width in new[] { 320, 375, 600 })
        {
            await page.SetViewportSizeAsync(width, 800);
            foreach (var (route, searchLabel, editor) in new[]
            {
                ("artists", "Search artists", "New artist"),
                ("persons", "Search people", "New person"),
                ("titles", "Search titles", "New title"),
                ("songs", "Search songs", "New song")
            })
            {
                await page.GotoAsync(new Uri(new Uri(baseUrl!), route).ToString(),
                    new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });

                var search = page.GetByLabel(searchLabel, new PageGetByLabelOptions { Exact = true });
                await search.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 60_000 });
                await AssertWithinViewportAsync(search, width, route + " user search");

                var admin = page.GetByRole(AriaRole.Switch, new PageGetByRoleOptions { Name = "Admin mode", Exact = true });
                await admin.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
                await admin.ClickAsync();
                var heading = page.GetByText(editor, new PageGetByTextOptions { Exact = true });
                await heading.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });
                var paper = heading.Locator("..");
                await AssertWithinViewportAsync(paper, width, route + " admin form");

                var controls = paper.Locator(".mud-input-control, .mud-button-root, .mud-switch");
                var controlCount = await controls.CountAsync();
                Assert.True(controlCount > 0, route + " form should expose interactive controls.");
                for (var controlIndex = 0; controlIndex < controlCount; controlIndex++)
                {
                    await AssertWithinViewportAsync(controls.Nth(controlIndex), width,
                        $"{route} form control {controlIndex + 1}/{controlCount}");
                }

                var create = paper.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Create draft" });
                await create.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
                await AssertWithinViewportAsync(create, width, route + " create button");

                if (route == "persons")
                {
                    var solo = paper.GetByText("Solo artist?", new LocatorGetByTextOptions { Exact = true });
                    await solo.ClickAsync();
                    var stageName = paper.GetByLabel("Artist / stage name", new LocatorGetByLabelOptions { Exact = true });
                    await stageName.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
                    await AssertWithinViewportAsync(stageName, width, "person stage name");
                }
            }
        }
    }

    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task CatalogSearch_FiltersGroupsAndResetsWhenQueryChanges()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        // The smoke-test PostgreSQL instance is intentionally schema-free. Stub
        // only the search API so this test validates the real Blazor UI without
        // depending on catalog migrations, seed data, or external services.
        await page.RouteAsync("**/api/catalog/search**", async route =>
        {
            var uri = new Uri(route.Request.Url);
            var parameters = uri.Query.TrimStart('?')
                .Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(segment => segment.Split('=', 2))
                .ToDictionary(
                    pair => Uri.UnescapeDataString(pair[0]),
                    pair => pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : "",
                    StringComparer.OrdinalIgnoreCase);

            var query = parameters.GetValueOrDefault("q", "rock");
            var type = parameters.GetValueOrDefault("type", "artist");
            var pageNumber = int.TryParse(parameters.GetValueOrDefault("page"), out var parsedPage)
                ? parsedPage
                : 1;

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "application/json",
                Body = BuildSearchResponse(query, type, pageNumber)
            });
        });

        await page.GotoAsync(new Uri(new Uri(baseUrl!), "").ToString(),
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });

        var globalSearch = page.GetByPlaceholder("Search catalog", new PageGetByPlaceholderOptions { Exact = true });
        await globalSearch.FillAsync("rock");
        var headerNavigation = page.WaitForURLAsync("**/?tab=search&q=rock");
        await globalSearch.PressAsync("Enter");
        await headerNavigation;

        var filter = page.GetByLabel("Entity type", new PageGetByLabelOptions { Exact = true });
        await filter.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 60_000 });

        var searchQueryInput = page.GetByLabel("Search Artists, People, Titles and Songs",
            new PageGetByLabelOptions { Exact = true });
        Assert.Equal("rock", await searchQueryInput.InputValueAsync());

        var searchTab = page.GetByRole(AriaRole.Tab, new PageGetByRoleOptions { Name = "Search", Exact = true });
        Assert.Equal("true", await searchTab.GetAttributeAsync("aria-selected"));

        foreach (var (label, count) in new[]
        {
            ("Artists", 25),
            ("People", 0),
            ("Titles", 25),
            ("Songs", 0)
        })
        {
            await filter.ClickAsync();
            await page.GetByText($"{label} ({count})", new PageGetByTextOptions { Exact = true }).ClickAsync();
            await page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = label, Exact = true })
                .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
            Assert.Equal(1, await page.GetByRole(AriaRole.Heading,
                new PageGetByRoleOptions { Name = label, Exact = true }).CountAsync());

            foreach (var otherLabel in new[] { "Artists", "People", "Titles", "Songs" }.Where(value => value != label))
            {
                Assert.Equal(0, await page.GetByRole(AriaRole.Heading,
                    new PageGetByRoleOptions { Name = otherLabel, Exact = true }).CountAsync());
            }
        }

        // Empty result groups remain selectable and explain that they have no matches.
        await filter.ClickAsync();
        await page.GetByText("All types", new PageGetByTextOptions { Exact = true }).ClickAsync();
        Assert.Equal(2, await page.GetByText("No matches in this group.",
            new PageGetByTextOptions { Exact = true }).CountAsync());

        // Pagination state is independent for each group and survives switching filters.
        await filter.ClickAsync();
        await page.GetByText("Artists (25)", new PageGetByTextOptions { Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Next", Exact = true }).ClickAsync();
        await page.GetByText("Artist page 2", new PageGetByTextOptions { Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

        await filter.ClickAsync();
        await page.GetByText("Titles (25)", new PageGetByTextOptions { Exact = true }).ClickAsync();
        Assert.Equal(1, await page.GetByText("Page 1", new PageGetByTextOptions { Exact = true }).CountAsync());
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Next", Exact = true }).ClickAsync();
        await page.GetByText("Title page 2", new PageGetByTextOptions { Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

        await filter.ClickAsync();
        await page.GetByText("Artists (25)", new PageGetByTextOptions { Exact = true }).ClickAsync();
        Assert.Equal(1, await page.GetByText("Page 2", new PageGetByTextOptions { Exact = true }).CountAsync());
        await page.GetByText("Artist page 2", new PageGetByTextOptions { Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

        await filter.ClickAsync();
        await page.GetByText("Titles (25)", new PageGetByTextOptions { Exact = true }).ClickAsync();
        Assert.Equal(1, await page.GetByText("Page 2", new PageGetByTextOptions { Exact = true }).CountAsync());
        await page.GetByText("Title page 2", new PageGetByTextOptions { Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });

        // A new query must clear the selected type and display every returned group again.
        var queryInput = page.GetByLabel("Search Artists, People, Titles and Songs",
            new PageGetByLabelOptions { Exact = true });
        await queryInput.FillAsync("metal");
        var queryNavigation = page.WaitForURLAsync("**/?tab=search&q=metal");
        await queryInput.PressAsync("Enter");
        await queryNavigation;
        await page.GetByText("1 result(s) for “metal”.",
            new PageGetByTextOptions { Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        Assert.Equal("metal", await queryInput.InputValueAsync());
        Assert.Equal(3, await page.GetByText("No matches in this group.",
            new PageGetByTextOptions { Exact = true }).CountAsync());

        // Legacy deep links must land on the Home Search tab without losing the query.
        var legacyNavigation = page.WaitForURLAsync("**/?tab=search&q=legacy%20metal");
        await page.GotoAsync(new Uri(new Uri(baseUrl!), "search?q=legacy%20metal").ToString(),
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });
        await legacyNavigation;
        await page.GetByRole(AriaRole.Heading,
            new PageGetByRoleOptions { Name = "Catalog search", Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        var legacyQueryInput = page.GetByLabel(
            "Search Artists, People, Titles and Songs",
            new PageGetByLabelOptions { Exact = true });
        await legacyQueryInput.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        Assert.Equal("legacy metal", await legacyQueryInput.InputValueAsync());

        // Loading the Home Search tab directly must not initialize dashboard
        // aggregates or the dashboard event stream.
        var searchPage = await context.NewPageAsync();
        var dashboardRequests = 0;
        var dashboardEventRequests = 0;
        await searchPage.RouteAsync("**/api/catalog/dashboard**", async route =>
        {
            dashboardRequests++;
            await route.ContinueAsync();
        });
        await searchPage.RouteAsync("**/api/events/dashboard**", async route =>
        {
            dashboardEventRequests++;
            await route.ContinueAsync();
        });
        await searchPage.GotoAsync(new Uri(new Uri(baseUrl!), "?tab=search").ToString(),
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });
        await searchPage.GetByRole(AriaRole.Heading,
            new PageGetByRoleOptions { Name = "Catalog search", Exact = true })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible });
        Assert.Equal(0, dashboardRequests);
        Assert.Equal(0, dashboardEventRequests);
    }

    private static string BuildSearchResponse(string query, string type, int page)
    {
        var label = type switch
        {
            "artist" => "Artists",
            "person" => "People",
            "title" => "Titles",
            "song" => "Songs",
            _ => type
        };

        var totalCount = query == "metal"
            ? type == "artist" ? 1 : 0
            : type switch
            {
                "artist" => 25,
                "title" => 25,
                _ => 0
            };

        object[] items = totalCount == 0
            ? []
            : [
                new
                {
                    Id = Guid.Parse(type == "artist"
                        ? "11111111-1111-1111-1111-111111111111"
                        : "22222222-2222-2222-2222-222222222222"),
                    Name = page > 1 ? $"{(type == "artist" ? "Artist" : "Title")} page 2" : $"{label} result",
                    Type = type,
                    Href = type == "artist" ? "/artists/11111111-1111-1111-1111-111111111111" : "/titles/22222222-2222-2222-2222-222222222222",
                    Context = (string?)null,
                    MatchedByAlias = false
                }
            ];

        var response = new
        {
            Query = query,
            Page = page,
            PageSize = 20,
            TotalCount = totalCount,
            Groups = new[]
            {
                new { Type = type, Label = label, TotalCount = totalCount, Items = items }
            }
        };

        return JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    private static async Task AssertWithinViewportAsync(ILocator element, int width, string description)
    {
        var bounds = await element.BoundingBoxAsync();
        Assert.NotNull(bounds);
        Assert.True(bounds!.X >= -1 && bounds.X + bounds.Width <= width + 1,
            $"{description} exceeds the {width}px viewport: x={bounds.X}, width={bounds.Width}.");
    }
}

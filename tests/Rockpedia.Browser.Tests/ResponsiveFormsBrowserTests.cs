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
    public async Task CatalogSearch_OffersEntityTypeFilter()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl));

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.GotoAsync(new Uri(new Uri(baseUrl!), "search?q=rock").ToString(),
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 60_000 });

        var filter = page.GetByLabel("Entity type", new PageGetByLabelOptions { Exact = true });
        await filter.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 60_000 });
        await filter.ClickAsync();
        var artist = page.GetByText(new System.Text.RegularExpressions.Regex(@"^Artists? \(\d+\)$"));
        await artist.ClickAsync();
        await filter.ClickAsync();
        var all = page.GetByText("All types", new PageGetByTextOptions { Exact = true });
        await all.ClickAsync();
    }

    private static async Task AssertWithinViewportAsync(ILocator element, int width, string description)
    {
        var bounds = await element.BoundingBoxAsync();
        Assert.NotNull(bounds);
        Assert.True(bounds!.X >= -1 && bounds.X + bounds.Width <= width + 1,
            $"{description} exceeds the {width}px viewport: x={bounds.X}, width={bounds.Width}.");
    }
}

using System.Collections.Concurrent;
using Microsoft.Playwright;
using Xunit;

namespace Rockpedia.Browser.Tests;

public sealed class DashboardSseBrowserTests
{
    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task Dashboard_ReconnectsAfterBrowserNetworkInterruption()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });

        var browserErrors = new ConcurrentQueue<string>();
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => browserErrors.Enqueue(error);

        await page.GotoAsync(baseUrl!, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 60_000
        });

        await page.GetByText("Catalog dashboard", new PageGetByTextOptions
        {
            Exact = true
        }).WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 60_000
        });

        var liveIndicator = page.GetByText("Live", new PageGetByTextOptions
        {
            Exact = true
        });

        await liveIndicator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 30_000
        });

        // Existing HTTP streams may not fail immediately when the browser is
        // taken offline. The client must detect missing SSE heartbeats and
        // transition out of Live before attempting its normal reconnect loop.
        await context.SetOfflineAsync(true);
        await liveIndicator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Hidden,
            Timeout = 60_000
        });

        await context.SetOfflineAsync(false);
        await liveIndicator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 30_000
        });

        Assert.Empty(browserErrors);
    }
}

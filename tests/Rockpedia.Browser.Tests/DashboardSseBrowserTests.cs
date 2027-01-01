using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Playwright;
using Xunit;

namespace Rockpedia.Browser.Tests;

public sealed class DashboardSseBrowserTests
{
    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task Dashboard_ReconnectsAfterApiStreamInterruption()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        var apiContainer = Environment.GetEnvironmentVariable("ROCKPEDIA_API_CONTAINER")
            ?? "rockpedia-smoke-api";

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

        // Pausing the API freezes the established TCP stream, preventing
        // heartbeat delivery while leaving the browser and Web app running.
        await RunDockerCommandAsync("pause", apiContainer);
        try
        {
            await liveIndicator.WaitForAsync(new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Hidden,
                Timeout = 60_000
            });
        }
        finally
        {
            // Always restore the API, even when the inactivity assertion fails.
            await RunDockerCommandAsync("unpause", apiContainer);
        }

        await liveIndicator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 30_000
        });

        Assert.Empty(browserErrors);
    }

    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task Dashboard_ReopensSseStreamAfterNavigatingAwayAndBack()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });

        var browserErrors = new ConcurrentQueue<string>();
        var secondStreamRequested = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var streamRequestCount = 0;

        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => browserErrors.Enqueue(error);
        page.Request += (_, request) =>
        {
            if (string.Equals(
                new Uri(request.Url).AbsolutePath,
                "/api/events/dashboard",
                StringComparison.Ordinal))
            {
                if (Interlocked.Increment(ref streamRequestCount) == 2)
                {
                    secondStreamRequested.TrySetResult();
                }
            }
        };

        await page.GotoAsync(baseUrl!, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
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
        Assert.Equal(1, Volatile.Read(ref streamRequestCount));

        // Leaving the dashboard must dispose its page-owned lifecycle and
        // stop the active SSE request before a new dashboard instance starts.
        var artistsUrl = new Uri(new Uri(baseUrl!), "artists").ToString();
        await page.GotoAsync(artistsUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 60_000
        });
        await page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions
        {
            Name = "Artists",
            Exact = true
        }).WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 30_000
        });

        await page.GotoAsync(baseUrl!, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 60_000
        });

        // A second request proves the disposed dashboard did not leave the
        // scoped service running and prevent the next page from reconnecting.
        await secondStreamRequested.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await liveIndicator.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 30_000
        });

        Assert.Equal(2, Volatile.Read(ref streamRequestCount));
        Assert.Empty(browserErrors);
    }

    [Fact]
    [Trait("Category", "BrowserSmoke")]
    public async Task Shell_RemainsWithinViewportAtMobileWidths()
    {
        var baseUrl = Environment.GetEnvironmentVariable("ROCKPEDIA_BROWSER_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl),
            "ROCKPEDIA_BROWSER_BASE_URL must point to the running Web container.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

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

        var appBar = page.Locator(".rockpedia-appbar");
        var mainTabs = page.Locator(".rockpedia-main-tabs");

        foreach (var width in new[] { 320, 375, 600 })
        {
            await page.SetViewportSizeAsync(width, 800);

            var appBarOverflows = await appBar.EvaluateAsync<bool>(
                "element => element.scrollWidth > element.clientWidth + 1");
            var tabsOverflow = await mainTabs.EvaluateAsync<bool>(
                "element => element.scrollWidth > element.clientWidth + 1");

            var overflowDetails = await appBar.EvaluateAsync<string>(
                "element => { const root = element.getBoundingClientRect(); return Array.from(element.querySelectorAll('*')).filter(node => node.getBoundingClientRect().right > root.right + 1).map(node => node.tagName.toLowerCase() + '.' + (typeof node.className === 'string' ? node.className : '') + ':' + Math.round(node.getBoundingClientRect().right - root.right) + 'px').join(' | '); }");

            Assert.False(appBarOverflows,
                $"The application header overflows at {width}px (scrollWidth={await appBar.EvaluateAsync<int>("element => element.scrollWidth")}, clientWidth={await appBar.EvaluateAsync<int>("element => element.clientWidth")}). Descendants: {overflowDetails}");
            Assert.False(tabsOverflow,
                $"The primary tab container overflows at a viewport width of {width}px.");
        }
    }

    private static async Task RunDockerCommandAsync(string command, string containerName)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "docker",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            }
        };
        process.StartInfo.ArgumentList.Add(command);
        process.StartInfo.ArgumentList.Add(containerName);

        process.Start();
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        var output = await standardOutput;
        var error = await standardError;
        Assert.True(process.ExitCode == 0,
            $"docker {command} {containerName} failed. Output: {output} Error: {error}");
    }
}

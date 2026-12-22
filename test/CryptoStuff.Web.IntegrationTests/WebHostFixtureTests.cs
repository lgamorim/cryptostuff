using CryptoStuff.Web.IntegrationTests.TestSupport;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>What the browser tests rely on when they measure a page they opened.</summary>
public class WebHostFixtureTests(WebHostFixture host)
{
    [Fact]
    public async Task Should_HaveLoadedTheFont_When_ThePageLoadsBeforeIt()
    {
        // Until its font arrives a page shows a fallback, whose widths differ.
        var page = await host.NewPageAsync(Widths.Phone);
        await page.RouteAsync("**/*.woff2", async route =>
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            await route.ContinueAsync();
        });

        await WebHostFixture.GoToAsync(page, "/");
        var statuses = await page.EvaluateAsync<string[]>("[...document.fonts].map(font => font.status)");

        statuses.Should().Equal("loaded");
    }
}

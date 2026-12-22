using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.Playwright;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>The Today screen, which holds only an empty state until it has something to show.</summary>
public class TodayTests(WebHostFixture host)
{
    [Fact]
    public async Task Should_NameTheScreenAndTheApp_When_ItsTitleIsRead()
    {
        var page = await host.OpenAsync("/", Widths.Desktop);

        var title = await page.TitleAsync();

        title.Should().Be("Today, cryptostuff");
    }

    [Fact]
    public async Task Should_SayWhatWillShowAndWhereToFindItMeanwhile_When_ThereIsNothingToShowYet()
    {
        var page = await host.OpenAsync("/", Widths.Desktop);

        // Found by the name its heading gives it, as a screen reader would.
        var emptyState = page.GetByRole(AriaRole.Region, new() { Name = "Nothing to show here yet" });
        var texts = await emptyState.AllInnerTextsAsync();

        texts.Should().ContainSingle().Which.Should()
            .ContainAll("alerts", "portfolio", "watchlist", "the command line and the REST API");
    }
}

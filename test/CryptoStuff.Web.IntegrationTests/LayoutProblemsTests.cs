using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.Playwright;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>
/// The layout check's own rules, against pages that break them on purpose, so
/// that a check which finds nothing means there was nothing to find.
/// </summary>
public class LayoutProblemsTests(WebHostFixture host)
{
    [Fact]
    public async Task Should_ReportThePage_When_ItsContentIsWiderThanTheViewport()
    {
        var page = await ShowAsync("""<div style="width: 400px">wide</div>""");

        var problems = await LayoutProblems.FindSidewaysOverflowAsync(page, Widths.Phone);

        // Emulating a phone can round the width of a page that overflows up by a pixel.
        problems.Should().ContainSingle().Which.Should().MatchRegex("^the page is 40[01]px wide$");
    }

    [Fact]
    public async Task Should_ReportTheControl_When_AFixedBarCutsItOff()
    {
        var page = await ShowAsync("""
            <nav style="position: fixed; bottom: 0; left: 0; right: 0; display: flex">
              <a href="/one" style="flex: 0 0 300px">One</a><a href="/two" style="flex: 0 0 100px">Two</a>
            </nav>
            """);

        var problems = await LayoutProblems.FindSidewaysOverflowAsync(page, Widths.Phone);

        problems.Should().Contain("""a "Two" spans 300px to 400px""");
    }

    [Theory]
    [InlineData("""<button style="width: 43px; height: 44px">Go</button>""", "button \"Go\" is 43 x 44px")]
    [InlineData("""<button style="width: 44px; height: 43px">Go</button>""", "button \"Go\" is 44 x 43px")]
    [InlineData("""<a href="/" style="display: block; width: 44px; height: 20px">Go</a>""", "a \"Go\" is 44 x 20px")]
    public async Task Should_ReportTheControl_When_ItIsUnderTheSmallestSize(string markup, string expected)
    {
        var page = await ShowAsync(markup);

        var problems = await LayoutProblems.FindSmallControlsAsync(page);

        problems.Should().Equal(expected);
    }

    [Theory]
    [InlineData("""<button style="width: 44px; height: 44px">Go</button>""")]
    [InlineData("""<p>Read <a href="/">the ledger</a> first.</p>""")]
    [InlineData("""<p><strong>New: <a href="/">bitcoin</a></strong> went above.</p>""")]
    [InlineData("""<button style="display: none">Go</button>""")]
    public async Task Should_ReportNothing_When_TheControlIsLargeEnoughExemptOrHidden(string markup)
    {
        var page = await ShowAsync(markup);

        var problems = await LayoutProblems.FindSmallControlsAsync(page);

        problems.Should().BeEmpty();
    }

    [Theory]
    [InlineData("""<p><a href="/">the ledger</a></p>""")]
    [InlineData("""<p><a href="/">one</a> <a href="/">two</a></p>""")]
    [InlineData("""<section><h2>Alerts</h2><a href="/">All</a></section>""")]
    [InlineData("""<div><a href="/">All</a><span style="display: none">hidden</span></div>""")]
    [InlineData("""<div><a href="/">All</a><script>const text = "script";</script></div>""")]
    public async Task Should_ReportTheLink_When_NoVisibleTextRunsOnItsLines(string markup)
    {
        var page = await ShowAsync(markup);

        var problems = await LayoutProblems.FindSmallControlsAsync(page);

        problems.Should().NotBeEmpty();
    }

    private async Task<IPage> ShowAsync(string body)
    {
        var page = await host.NewPageAsync(Widths.Phone);
        await page.SetContentAsync($"""
            <!DOCTYPE html>
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <style>button, a {"{ box-sizing: border-box; padding: 0 }"}</style>
            <body style="margin: 0">{body}</body>
            """);
        return page;
    }
}

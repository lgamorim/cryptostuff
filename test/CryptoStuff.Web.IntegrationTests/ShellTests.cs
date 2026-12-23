using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.Playwright;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>The shell around every page, as a browser lays it out and draws it.</summary>
public class ShellTests(WebHostFixture host)
{
    private const string Ink = "rgb(30, 43, 69)";
    private const string Transparent = "rgba(0, 0, 0, 0)";

    public static TheoryData<string> Pages { get; } = new(CheckedPage.All.Select(page => page.Path));

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Should_MarkOneNavigationLinkAsCurrent_When_PageOpened(string path)
    {
        // Every page names its screen; one that forgets marks no link at all.
        var page = await host.OpenAsync(path, Widths.Desktop);

        var marked = await page.Locator("nav a[aria-current=page]").CountAsync();

        marked.Should().Be(1);
    }

    [Theory]
    [InlineData(Widths.Phone, "borderTopColor")]
    [InlineData(Widths.Tablet, "borderLeftColor")]
    [InlineData(Widths.Desktop, "borderLeftColor")]
    public async Task Should_DrawTheMarkByWeightAndRule_When_ALinkIsCurrent(int width, string rule)
    {
        var page = await host.OpenAsync("/", width);
        var link = page.GetByRole(AriaRole.Link, new() { Name = "Today" });

        var current = await ReadStyleAsync(link, "fontWeight", rule);
        await link.EvaluateAsync("link => link.removeAttribute('aria-current')");
        var other = await ReadStyleAsync(link, "fontWeight", rule);

        current.Should().Equal("800", Ink);
        other.Should().Equal("500", Transparent);
    }

    [Fact]
    public async Task Should_FixTheNavigationToTheBottomEdge_When_OpenedOnAPhone()
    {
        var page = await host.OpenAsync("/", Widths.Phone);

        var navigation = await MeasureAsync(page.GetByRole(AriaRole.Navigation));
        await page.EvaluateAsync("document.querySelector('main').style.minHeight = '2000px'; scrollTo(0, 9999)");
        var scrolled = await MeasureAsync(page.GetByRole(AriaRole.Navigation));
        var main = await MeasureAsync(page.GetByRole(AriaRole.Main));

        (navigation.X, navigation.Width).Should().Be((0, Widths.Phone));
        (navigation.Y + navigation.Height).Should().Be(WebHostFixture.ViewportHeight);
        scrolled.Should().BeEquivalentTo(navigation);
        (main.Y + main.Height).Should().BeLessThanOrEqualTo(navigation.Y + 2, "the bar must not cover the end of the page");
    }

    [Theory]
    [InlineData(Widths.Tablet, 168)]
    [InlineData(Widths.Desktop, 208)]
    public async Task Should_StandTheNavigationInARailBesideThePage_When_TheViewportIsWide(int width, int railWidth)
    {
        var page = await host.OpenAsync("/", width);

        var rail = await MeasureAsync(page.Locator(".rail"));
        var navigation = await MeasureAsync(page.GetByRole(AriaRole.Navigation));
        var main = await MeasureAsync(page.GetByRole(AriaRole.Main));

        (rail.X, rail.Y, rail.Width, rail.Height).Should().Be((0, 0, railWidth, WebHostFixture.ViewportHeight));
        (navigation.X + navigation.Width).Should().BeLessThanOrEqualTo(railWidth);
        main.X.Should().Be(railWidth);
    }

    [Theory]
    [InlineData(ApiReadiness.Ready, "API ready")]
    [InlineData(ApiReadiness.DatabaseNotReady, "Database not ready")]
    [InlineData(ApiReadiness.Unreachable, "API unreachable")]
    public async Task Should_SayTheApisStateBesideTheName_When_OpenedOnAPhone(ApiReadiness readiness, string words)
    {
        var page = await host.OpenAsync("/", Widths.Phone, readiness);
        var status = page.GetByRole(AriaRole.Status);

        var shown = await status.InnerTextAsync();
        var line = await MeasureAsync(status);
        var name = await MeasureAsync(page.Locator(".wordmark"));

        shown.Trim().Should().Be(words);
        line.X.Should().BeGreaterThanOrEqualTo(name.X + name.Width);
        line.Height.Should().BeLessThan(name.Height, "the words stay on one line");
        (line.X + line.Width).Should().Be(Widths.Phone - 16, "the line ends where the page's text does");
    }

    [Theory]
    [InlineData(Widths.Tablet, ApiReadiness.Ready, "The API is reachable and its database is ready")]
    [InlineData(Widths.Tablet, ApiReadiness.DatabaseNotReady, "The API is reachable, but its database is not ready")]
    [InlineData(Widths.Desktop, ApiReadiness.Ready, "The API is reachable and its database is ready")]
    [InlineData(Widths.Desktop, ApiReadiness.Unreachable, "The API cannot be reached")]
    public async Task Should_SayTheApisStateAtTheFootOfTheRail_When_TheViewportIsWide(int width, ApiReadiness readiness, string words)
    {
        var page = await host.OpenAsync("/", width, readiness);
        var status = page.GetByRole(AriaRole.Status);

        var shown = await status.InnerTextAsync();
        var line = await MeasureAsync(status);

        shown.Trim().Should().Be(words);
        (line.Y + line.Height).Should().Be(WebHostFixture.ViewportHeight - 20);
    }

    [Fact]
    public async Task Should_DrawADifferentMark_When_TheApisStateDiffers()
    {
        var marks = new List<string>();
        foreach (var readiness in Enum.GetValues<ApiReadiness>())
        {
            var page = await host.OpenAsync("/", Widths.Desktop, readiness);
            var fill = await ReadStyleAsync(page.Locator(".status__mark"), "backgroundImage", "backgroundColor");
            marks.Add(string.Join(" ", fill));
        }

        marks.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task Should_SetTextInRecursiveFromTheAppItself_When_PageOpened()
    {
        var page = await host.NewPageAsync(Widths.Desktop);
        var requested = new List<Uri>();
        page.Request += (_, request) => requested.Add(new Uri(request.Url));

        await page.GotoAsync("/");
        var loaded = await page.EvaluateAsync<string[]>(
            "document.fonts.ready.then(fonts => [...fonts].filter(font => font.status === 'loaded').map(font => font.family))");
        var family = await ReadStyleAsync(page.GetByRole(AriaRole.Heading, new() { Level = 1 }), "fontFamily");

        loaded.Should().ContainSingle().Which.Trim('"').Should().Be("Recursive");
        family.Should().ContainSingle().Which.Trim('"').Should().StartWith("Recursive");
        requested.Select(uri => uri.Authority).Distinct().Should().Equal(new Uri(page.Url).Authority);
    }

    [Fact]
    public async Task Should_ShowWhereTheFocusIs_When_MovingByKeyboard()
    {
        var page = await host.OpenAsync("/", Widths.Desktop);
        var skipLink = page.GetByRole(AriaRole.Link, new() { Name = "Skip to the content" });
        var hidden = await MeasureAsync(skipLink);

        await page.Keyboard.PressAsync("Tab");
        var shown = await MeasureAsync(skipLink);
        await page.Keyboard.PressAsync("Tab");
        var outline = await ReadStyleAsync(page.Locator(":focus"), "outlineStyle", "outlineWidth", "outlineColor", "outlineOffset");

        (hidden.Y + hidden.Height).Should().BeLessThanOrEqualTo(0);
        shown.Y.Should().BeGreaterThanOrEqualTo(0);
        outline.Should().Equal("solid", "3px", Ink, "2px");
    }

    private static async Task<string[]> ReadStyleAsync(ILocator element, params string[] properties) =>
        await element.EvaluateAsync<string[]>(
            "(element, properties) => properties.map(property => getComputedStyle(element)[property])", properties);

    private static async Task<LocatorBoundingBoxResult> MeasureAsync(ILocator element) =>
        await element.BoundingBoxAsync() ?? throw new InvalidOperationException($"{element} is not visible.");
}

using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.IntegrationTests.TestSupport;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>
/// Opens every page of the app in a real browser, in each state of its status
/// line, and holds it to the responsive layout rules.
/// <see cref="PageCoverageTests"/> fails if a page is missing from the list.
/// </summary>
public class LayoutTests(WebHostFixture host)
{
    public static TheoryData<string, int, ApiReadiness> PagesAtEveryWidth { get; } = new(
        from page in CheckedPage.All
        from width in new[] { Widths.Phone, Widths.Tablet, Widths.Desktop }
        from readiness in Enum.GetValues<ApiReadiness>()
        select (page.Path, width, readiness));

    public static TheoryData<string, ApiReadiness> Pages { get; } = new(
        from page in CheckedPage.All
        from readiness in Enum.GetValues<ApiReadiness>()
        select (page.Path, readiness));

    [Theory]
    [MemberData(nameof(PagesAtEveryWidth))]
    public async Task Should_NotScrollSideways_When_PageOpened(string path, int width, ApiReadiness readiness)
    {
        var page = await host.OpenAsync(path, width, readiness);

        var problems = await LayoutProblems.FindSidewaysOverflowAsync(page, width);

        problems.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Should_GiveEveryControlRoomForAFinger_When_PageOpenedOnAPhone(string path, ApiReadiness readiness)
    {
        var page = await host.OpenAsync(path, Widths.Phone, readiness);

        var problems = await LayoutProblems.FindSmallControlsAsync(page);

        problems.Should().BeEmpty();
    }
}

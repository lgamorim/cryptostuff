using CryptoStuff.Web.IntegrationTests.TestSupport;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>
/// Opens every page of the app in a real browser and holds it to the
/// responsive layout rules. <see cref="PageCoverageTests"/> fails if a page is
/// missing from the list.
/// </summary>
public class LayoutTests(WebHostFixture host)
{
    public static TheoryData<string, int> PagesAtEveryWidth { get; } = new(
        from page in CheckedPage.All
        from width in new[] { Widths.Phone, Widths.Tablet, Widths.Desktop }
        select (page.Path, width));

    public static TheoryData<string> Pages { get; } = new(CheckedPage.All.Select(page => page.Path));

    [Theory]
    [MemberData(nameof(PagesAtEveryWidth))]
    public async Task Should_NotScrollSideways_When_PageOpened(string path, int width)
    {
        var page = await host.OpenAsync(path, width);

        var problems = await LayoutProblems.FindSidewaysOverflowAsync(page, width);

        problems.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Should_GiveEveryControlRoomForAFinger_When_PageOpenedOnAPhone(string path)
    {
        var page = await host.OpenAsync(path, Widths.Phone);

        var problems = await LayoutProblems.FindSmallControlsAsync(page);

        problems.Should().BeEmpty();
    }
}

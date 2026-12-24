using CryptoStuff.Web.Presentation;

namespace CryptoStuff.Web.UnitTests.Presentation;

public class UtcTimeTagHelperTests
{
    private static readonly DateTimeOffset Time = new(2026, 12, 3, 9, 10, 30, TimeSpan.FromHours(2));

    [Fact]
    public async Task Should_LabelTheTimeAsUtc_When_ThePageSaysNothingElse()
    {
        var markup = await new UtcTimeTagHelper { Value = Time }.RenderAsync("utc-time");

        markup.Should().Be("""<time datetime="2026-12-03T07:10:30Z">3 Dec 2026, 07:10 UTC</time>""");
    }

    [Fact]
    public async Task Should_LeaveTheLabelOut_When_TheColumnHeadingGivesIt()
    {
        var markup = await new UtcTimeTagHelper { Value = Time, Labelled = false }.RenderAsync("utc-time");

        markup.Should().Be("""<time datetime="2026-12-03T07:10:30Z">3 Dec 2026, 07:10</time>""");
    }
}

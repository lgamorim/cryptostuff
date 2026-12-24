using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.Playwright;

namespace CryptoStuff.Web.IntegrationTests.Presentation;

/// <summary>The style every table shares, on a table put into a page of the app, since no page has one yet.</summary>
public class LedgerTableTests(WebHostFixture host)
{
    // 34rem, from which a container holds a full table.
    private const int FullTable = 544;

    private const string Table = """
        <div class="table-wrap">
          <table class="ledger" role="table" aria-label="Prices">
            <thead role="rowgroup">
              <tr role="row">
                <th role="columnheader" scope="col">Coin</th>
                <th role="columnheader" scope="col" class="num">Price</th>
                <th role="columnheader" scope="col" class="num">Unrealized</th>
              </tr>
            </thead>
            <tbody role="rowgroup">
              <tr role="row">
                <th role="rowheader" scope="row" class="grow lead">bitcoin</th>
                <td role="cell" class="num"><span class="amount"><span class="fig">95,812.44</span> <span class="cur">usd</span></span></td>
                <td role="cell" class="l2 num" data-label="unrealized"><span class="amount"><span class="fig">910.45</span></span></td>
              </tr>
              <tr role="row">
                <th role="rowheader" scope="row" class="grow lead">coinbase-wrapped-staked-eth-with-a-very-long-id-indeed</th>
                <td role="cell" class="num"><span class="absent">no price</span></td>
                <td role="cell" class="l2 num" data-label="unrealized"><span class="amount amount--loss"><span class="fig">(290,685,729,416,560.13)</span></span></td>
              </tr>
            </tbody>
          </table>
        </div>
        """;

    // The window is wide each time: only the container differs.
    [Theory]
    [InlineData(FullTable - 1, true)]
    [InlineData(FullTable, false)]
    public async Task Should_GiveEachRowTwoLinesOnlyInANarrowContainer_When_TheWindowIsWide(int container, bool takesTwoLines)
    {
        var table = await ShowAsync(Widths.Desktop, container);

        var row = table.GetByRole(AriaRole.Row).Filter(new() { HasText = "95,812.44" });
        var coin = await MeasureAsync(row.GetByRole(AriaRole.Rowheader));
        var price = await MeasureAsync(row.GetByRole(AriaRole.Cell).First);
        var unrealized = await MeasureAsync(row.GetByRole(AriaRole.Cell).Last);

        price.Y.Should().BeLessThan(coin.Y + coin.Height, "the price shares the coin's line");
        price.X.Should().BeGreaterThan(coin.X);
        (unrealized.Y >= coin.Y + coin.Height).Should().Be(takesTwoLines);
    }

    [Theory]
    [InlineData(Widths.Phone)]
    [InlineData(Widths.Tablet)]
    [InlineData(Widths.Desktop)]
    public async Task Should_StayInsideThePageAndStayATable_When_IdsAndFiguresAreLong(int width)
    {
        var table = await ShowAsync(width);

        (await LayoutProblems.FindSidewaysOverflowAsync(table.Page, width)).Should().BeEmpty();
        (await table.GetByRole(AriaRole.Row).CountAsync()).Should().Be(3);
        (await table.GetByRole(AriaRole.Columnheader).CountAsync()).Should().Be(3);
        (await table.GetByRole(AriaRole.Cell).CountAsync()).Should().Be(4);
    }

    [Fact]
    public async Task Should_GiveTheFigureItsOwnLineAtTheRightEdge_When_ItWouldSqueezeTheIdOnAPhone()
    {
        var table = await ShowAsync(Widths.Phone);
        var row = table.GetByRole(AriaRole.Row).Nth(1);
        var id = row.GetByRole(AriaRole.Rowheader);
        var figure = row.GetByRole(AriaRole.Cell).First;
        var besideTheId = (await MeasureAsync(figure)).Y;

        // The smallest amount a decimal holds, beside a token's contract address.
        await id.EvaluateAsync("id => { id.textContent = '0x6982508145454ce325ddbe47a25d4ec3d2311933'; }");
        await figure.Locator(".fig").EvaluateAsync("figure => { figure.textContent = '0.0000000000000000000000000001'; }");
        var idBox = await MeasureAsync(id);
        var figureBox = await MeasureAsync(figure);
        var tableBox = await MeasureAsync(table);

        besideTheId.Should().BeLessThan(idBox.Y + idBox.Height);
        figureBox.Y.Should().BeGreaterThanOrEqualTo(idBox.Y + idBox.Height);
        (figureBox.X + figureBox.Width).Should().BeApproximately(tableBox.X + tableBox.Width, 0.1f);
    }

    [Theory]
    [InlineData(Widths.Phone, "\"unrealized \"")]
    [InlineData(Widths.Desktop, "none")]
    public async Task Should_CaptionAFigureOnItsLineOnlyWithoutColumnHeadings_When_Shown(int width, string caption)
    {
        var table = await ShowAsync(width);

        var shown = await table.Locator("[data-label]").First.EvaluateAsync<string>("cell => getComputedStyle(cell, '::before').content");
        var heading = await MeasureAsync(table.GetByRole(AriaRole.Columnheader).First);

        shown.Should().Be(caption);
        (heading.Width > 1).Should().Be(caption == "none", "the headings show where the captions do not");
    }

    [Fact]
    public async Task Should_LineUpTheDigits_When_AColumnHoldsALossAndAGain()
    {
        var table = await ShowAsync(Widths.Desktop);

        var edges = await table.Locator("[data-label] .fig").EvaluateAllAsync<double[]>("""
            figures => figures.map(figure => {
              const text = figure.firstChild;
              const lastDigit = document.createRange();
              const at = text.data.search(/\d\)?$/);
              lastDigit.setStart(text, at);
              lastDigit.setEnd(text, at + 1);
              return lastDigit.getBoundingClientRect().right;
            })
            """);

        edges.Should().HaveCount(2);
        edges[0].Should().BeApproximately(edges[1], 0.1);
    }

    [Fact]
    public async Task Should_ColourALossRedAndAMissingFigurePencil_When_Shown()
    {
        var table = await ShowAsync(Widths.Desktop);

        (await ColourAsync(table.Locator(".amount--loss"))).Should().Be("rgb(168, 38, 27)");
        (await ColourAsync(table.Locator(".absent"))).Should().Be("rgb(80, 92, 82)");
        (await ColourAsync(table.Locator(".cur"))).Should().Be("rgb(80, 92, 82)");
    }

    private async Task<ILocator> ShowAsync(int width, int? container = null)
    {
        var page = await host.OpenAsync("/", width);
        await page.GetByRole(AriaRole.Main).EvaluateAsync("(main, markup) => { main.innerHTML = markup; }", Table);
        if (container is { } pixels)
        {
            await page.Locator(".table-wrap").EvaluateAsync("(wrap, pixels) => { wrap.style.inlineSize = `${pixels}px`; }", pixels);
        }

        return page.GetByRole(AriaRole.Table);
    }

    private static Task<string> ColourAsync(ILocator element) =>
        element.EvaluateAsync<string>("element => getComputedStyle(element).color");

    private static async Task<LocatorBoundingBoxResult> MeasureAsync(ILocator element) =>
        await element.BoundingBoxAsync() ?? throw new InvalidOperationException($"{element} is not visible.");
}

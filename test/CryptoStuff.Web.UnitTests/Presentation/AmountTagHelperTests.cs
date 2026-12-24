using CryptoStuff.Web.Presentation;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web.UnitTests.Presentation;

public class AmountTagHelperTests
{
    [Fact]
    public async Task Should_WriteTheFigureAlone_When_NoCurrencyIsGiven()
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = 82150m });

        markup.Should().Be("""<span class="amount"><span class="fig">82,150.00</span></span>""");
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("USD")]
    public async Task Should_WriteTheCurrencyLowerCaseAfterTheFigure_When_OneIsGiven(string currency)
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = 95000m, Currency = currency });

        markup.Should().Be("""<span class="amount"><span class="fig">95,000.00</span> <span class="cur">usd</span></span>""");
    }

    [Fact]
    public async Task Should_WriteALossInParentheses_When_AFigureThatCanBeALossIsNegative()
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = -1005.69m, Currency = "eur", CanBeLoss = true });

        markup.Should().Be(
            """<span class="amount amount--loss"><span class="fig">(1,005.69)</span> <span class="cur">eur</span></span>""");
    }

    [Fact]
    public async Task Should_KeepASmallLossVisible_When_TwoDecimalsWouldShowZero()
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = -0.004m, CanBeLoss = true });

        markup.Should().Be("""<span class="amount amount--loss"><span class="fig">(0.004)</span></span>""");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    public async Task Should_WriteAPlainFigure_When_AFigureThatCanBeALossIsNot(int value)
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = value, CanBeLoss = true });

        markup.Should().Be($"""<span class="amount"><span class="fig">{value}.00</span></span>""");
    }

    [Fact]
    public async Task Should_KeepTheMinusSign_When_ANegativeFigureCannotBeALoss()
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = -5m });

        markup.Should().Be("""<span class="amount"><span class="fig">-5.00</span></span>""");
    }

    [Theory]
    [InlineData("unpriced")]
    [InlineData("no price")]
    public async Task Should_SayWhatIsMissing_When_ThereIsNoAmount(string missing)
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = null, Currency = "usd", CanBeLoss = true, Missing = missing });

        markup.Should().Be($"""<span class="absent">{missing}</span>""");
    }

    [Fact]
    public async Task Should_SayItIsNotReported_When_ThePageNamesNoWords()
    {
        var markup = await RenderAsync(new AmountTagHelper { Value = null });

        markup.Should().Be("""<span class="absent">not reported</span>""");
    }

    [Fact]
    public async Task Should_EncodeTheCurrencyAndTheWords_When_TheyHoldMarkup()
    {
        var priced = await RenderAsync(new AmountTagHelper { Value = 1m, Currency = "<b>x</b>" });
        var missing = await RenderAsync(new AmountTagHelper { Value = null, Missing = "<b>x</b>" });

        priced.Should().Contain("&lt;b&gt;x&lt;/b&gt;").And.NotContain("<b>");
        missing.Should().Contain("&lt;b&gt;x&lt;/b&gt;").And.NotContain("<b>");
    }

    [Fact]
    public async Task Should_KeepThePagesOwnClass_When_ItSetsOne()
    {
        var markup = await new AmountTagHelper { Value = 1m }.RenderAsync("amount", new TagHelperAttribute("class", "own"));

        markup.Should().StartWith("""<span class="own amount">""");
    }

    private static Task<string> RenderAsync(AmountTagHelper tagHelper) => tagHelper.RenderAsync("amount");
}

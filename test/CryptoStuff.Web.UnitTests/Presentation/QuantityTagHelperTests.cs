using CryptoStuff.Web.Presentation;

namespace CryptoStuff.Web.UnitTests.Presentation;

public class QuantityTagHelperTests
{
    [Theory]
    [InlineData(4000, "4,000")]
    [InlineData(0, "0")]
    public async Task Should_WriteTheQuantity_When_ThereIsOne(int value, string written)
    {
        var markup = await new QuantityTagHelper { Value = value }.RenderAsync("quantity");

        markup.Should().Be($"<span>{written}</span>");
    }

    [Fact]
    public async Task Should_SayItIsNotReported_When_ThereIsNone()
    {
        var markup = await new QuantityTagHelper { Value = null }.RenderAsync("quantity");

        markup.Should().Be("""<span class="absent">not reported</span>""");
    }

    [Fact]
    public async Task Should_SayThePagesWordsEncoded_When_ThereIsNoneAndThePageNamesThem()
    {
        var markup = await new QuantityTagHelper { Value = null, Missing = "none <held>" }.RenderAsync("quantity");

        markup.Should().Be("""<span class="absent">none &lt;held&gt;</span>""");
    }
}

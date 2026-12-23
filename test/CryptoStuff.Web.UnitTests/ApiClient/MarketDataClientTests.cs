using System.Globalization;
using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.MarketData;
using CryptoStuff.Web.UnitTests.TestSupport;

namespace CryptoStuff.Web.UnitTests.ApiClient;

public class MarketDataClientTests
{
    private readonly FakeApi _api = FakeApi.Answering(HttpStatusCode.OK);

    [Fact]
    public async Task Should_AskForTheCoinsAndCurrenciesAsTyped_When_GettingPrices()
    {
        await NewClient().GetPricesAsync("bitcoin, usd coin&x=1", "usd,eur", TestContext.Current.CancellationToken);

        AssertSent("GET", "prices?coins=bitcoin%2C%20usd%20coin%26x%3D1&currencies=usd%2Ceur");
    }

    [Fact]
    public async Task Should_AskForThePlatformAddressesAndCurrencies_When_GettingTokenPrices()
    {
        await NewClient().GetTokenPricesAsync("ethereum", "0xAAA,0xbbb", "usd", TestContext.Current.CancellationToken);

        AssertSent("GET", "token-prices?platform=ethereum&addresses=0xAAA%2C0xbbb&currencies=usd");
    }

    [Fact]
    public async Task Should_AskForTheCoinCurrencyAndDays_When_GettingHistoricalMarketData()
    {
        await NewClient().GetHistoricalMarketDataAsync("bitcoin", "usd", 30, TestContext.Current.CancellationToken);

        AssertSent("GET", "historical-market-data?coin=bitcoin&currency=usd&days=30");
    }

    [Theory]
    [InlineData("bitcoin", "bitcoin")]
    [InlineData("a/b?c#d", "a%2Fb%3Fc%23d")]
    [InlineData("été 100%", "%C3%A9t%C3%A9%20100%25")]
    [InlineData("%2E%2E", "%252E%252E")]
    [InlineData("...", "...")]
    public async Task Should_KeepTheCoinInOneSegmentOfThePath_When_GettingACoin(string coin, string segment)
    {
        await NewClient().GetCoinAsync(coin, TestContext.Current.CancellationToken);

        AssertSent("GET", $"coins/{segment}");
    }

    [Theory]
    [InlineData("")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public async Task Should_WriteTheDateAsTheApiReadsIt_When_GettingDeveloperDataUnderAnyCulture(string culture)
    {
        // Thai and Saudi cultures count years in another calendar.
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

        await NewClient().GetDeveloperDataAsync("a/b", new DateOnly(2024, 2, 29), TestContext.Current.CancellationToken);

        AssertSent("GET", "coins/a%2Fb/developer-data?date=29-02-2024");
    }

    [Theory]
    [InlineData("", "coin is required.")]
    [InlineData(" ", "coin is required.")]
    [InlineData(".", "coin must be a coin id, such as bitcoin.")]
    [InlineData("..", "coin must be a coin id, such as bitcoin.")]
    public async Task Should_RefuseTheCoinAndSendNothing_When_APathCannotCarryIt(string coin, string message)
    {
        var client = NewClient();

        var detail = await client.GetCoinAsync(coin, TestContext.Current.CancellationToken);
        var developerData = await client.GetDeveloperDataAsync(coin, new DateOnly(2024, 2, 29), TestContext.Current.CancellationToken);

        var refusal = ApiFailure.Refused("coin", message);
        detail.Failure.Should().BeEquivalentTo(refusal);
        developerData.Failure.Should().BeEquivalentTo(refusal);
        _api.Requests.Should().BeEmpty();
    }

    private MarketDataClient NewClient() => new(new ApiConnection(_api.CreateClient()));

    private void AssertSent(string method, string route) =>
        _api.Requests.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new { Method = method, Address = $"http://api.test/{route}", Body = (string?)null });
}

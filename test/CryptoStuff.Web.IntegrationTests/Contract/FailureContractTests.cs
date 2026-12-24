using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.ApiClient.MarketData;
using CryptoStuff.Web.ApiClient.Portfolios;
using CryptoStuff.Web.ApiClient.Watchlists;
using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Web.IntegrationTests.Contract;

/// <summary>The API's real refusals and failures, read by the web project's client.</summary>
public class FailureContractTests(ApiContract contract) : IClassFixture<ApiContract>
{
    [Fact]
    public async Task Should_CarryTheFieldsError_When_TheApiFindsTheRequestInvalid()
    {
        var result = await contract.Alerts.CreateAsync(
            new CreateAlertRequest { CoinId = "bitcoin", VsCurrency = "usd", Direction = null, Threshold = 1m },
            TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(
            ApiFailure.Refused("direction", "direction must be 'above' or 'below'.") with { IsWrite = true });
    }

    [Theory]
    [InlineData("", "usd", "coins", "coins is required.")]
    [InlineData("bitcoin,,ethereum", "usd", "coins", "coins contains a blank entry.")]
    [InlineData("bitcoin", "", "currencies", "currencies is required.")]
    public async Task Should_CarryTheFieldsError_When_PricesAreAskedForWithABlankValue(
        string coins, string currencies, string field, string message)
    {
        var result = await contract.MarketData.GetPricesAsync(coins, currencies, TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(ApiFailure.Refused(field, message));
    }

    [Theory]
    [InlineData("", "0xaaa", "usd", "platform")]
    [InlineData("ethereum", "", "usd", "addresses")]
    [InlineData("ethereum", "0xaaa", "", "currencies")]
    public async Task Should_CarryTheFieldsError_When_TokenPricesAreAskedForWithAnEmptyValue(
        string platform, string addresses, string currencies, string field)
    {
        var result = await contract.MarketData.GetTokenPricesAsync(
            platform, addresses, currencies, TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(ApiFailure.Refused(field, $"{field} is required."));
    }

    [Theory]
    [InlineData("", "usd", "coin")]
    [InlineData("bitcoin", "", "currency")]
    public async Task Should_CarryTheFieldsError_When_HistoricalMarketDataIsAskedForWithAnEmptyValue(
        string coin, string currency, string field)
    {
        var result = await contract.MarketData.GetHistoricalMarketDataAsync(
            coin, currency, 30, TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(ApiFailure.Refused(field, $"{field} is required."));
    }

    [Fact]
    public async Task Should_CarryTheFieldsError_When_AWatchlistsPricesAreAskedForInAnEmptyCurrency()
    {
        // The currency is checked before the watchlist is looked for.
        var result = await contract.Watchlists.GetPricesAsync(1, "", TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(ApiFailure.Refused("currency", "currency is required."));
    }

    [Fact]
    public async Task Should_CarryTheDetail_When_ThePortfolioChangedSinceItsTagWasRead()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var created = await contract.Portfolios.CreateAsync(
            new CreatePortfolioRequest { Name = "stale", VsCurrency = "usd", CostBasisMethod = CostBasisMethod.Fifo }, cancellationToken);

        // `!` is safe: a portfolio with a new name is created.
        var (portfolio, staleTag) = created.Value!;
        var update = new UpdatePortfolioRequest { Name = "stale", CostBasisMethod = CostBasisMethod.Lifo };
        await contract.Portfolios.UpdateAsync(portfolio.Id, update, staleTag, cancellationToken);

        var result = await contract.Portfolios.UpdateAsync(portfolio.Id, update, staleTag, cancellationToken);

        // `!` is safe: the first update changed the tag, so the second one fails.
        result.Failure!.Code.Should().Be(ApiErrorCode.PreconditionFailed);
        result.Failure.Detail.Should().Contain("version 2");
    }

    [Fact]
    public async Task Should_SayHowLongToWait_When_AlertsAreCheckedTooOften()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await contract.Alerts.CheckAsync(cancellationToken);

        var result = await contract.Alerts.CheckAsync(cancellationToken);

        // `!` is safe: a second check within the minute is refused.
        result.Failure!.Code.Should().Be(ApiErrorCode.RateLimited);
        result.Failure.RetryAfter.Should().Be(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Should_ReturnKeyRejected_When_TheApiHasAnotherKey()
    {
        await using var web = contract.CreateWebHostWithKey("another-made-up-key");

        var result = await web.Services.GetRequiredService<WatchlistClient>().ListAsync(TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(
            new ApiFailure { Code = ApiErrorCode.KeyRejected, Detail = "Send a valid API key in the X-Api-Key header." });
    }

    [Fact]
    public async Task Should_NotReadAsAnUnknownCoin_When_TheBaseAddressIsWrong()
    {
        await using var web = contract.CreateWebHostAt("http://localhost/elsewhere");

        var result = await web.Services.GetRequiredService<MarketDataClient>().GetCoinAsync("bitcoin", TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(new ApiFailure { Code = ApiErrorCode.Unexpected });
    }

    [Fact]
    public async Task Should_KeepNothingOfTheAnswer_When_TheApiFailsInDevelopment()
    {
        // The API runs in Development here, as on the user's machine, so its
        // 500 describes the exception and repeats the request's headers.
        var result = await contract.MarketData.GetCoinAsync(CannedCoinGeckoClient.BrokenCoin, TestContext.Current.CancellationToken);

        result.Failure.Should().BeEquivalentTo(new ApiFailure { Code = ApiErrorCode.Unexpected });
        result.ToString().Should().NotContainAny(CryptoStuffWebFactory.ApiKey, "A bug's message");
    }

    [Fact]
    public async Task Should_SayTheDatabaseIsNotReady_When_TheApiHasLostIt()
    {
        await using var api = new CryptoStuffApiFactory();
        await using var web = api.CreateWebHost();
        var probe = web.Services.GetRequiredService<ApiReadinessProbe>();
        await probe.CheckAsync(TestContext.Current.CancellationToken);
        File.Delete(api.DatabaseFile);

        var readiness = await probe.CheckAsync(TestContext.Current.CancellationToken);

        readiness.Should().Be(ApiReadiness.DatabaseNotReady);
    }
}

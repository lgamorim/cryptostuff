using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.ApiClient.MarketData;
using CryptoStuff.Web.ApiClient.Portfolios;
using CryptoStuff.Web.ApiClient.Watchlists;

namespace CryptoStuff.Web.IntegrationTests.Contract;

/// <summary>
/// One call to each of the API's routes, against the API itself, reading its
/// real answer into the web project's own types. This is what catches the two
/// projects' types drifting apart, since neither references the other's.
/// </summary>
public class RouteContractTests(ApiContract contract) : IClassFixture<ApiContract>
{
    private static readonly DateTimeOffset OccurredAt = new(2024, 1, 31, 14, 30, 0, TimeSpan.Zero);

    // Each call arranges what it needs, calls its route last, and checks the answer.
    private static readonly Dictionary<string, Func<ApiContract, CancellationToken, Task>> Calls = new()
    {
        ["GET /health/ready"] = async (api, cancellationToken) =>
        {
            var readiness = await api.Readiness.CheckAsync(cancellationToken);

            readiness.Should().Be(ApiReadiness.Ready);
        },
        ["GET /prices"] = async (api, cancellationToken) =>
        {
            var result = await api.MarketData.GetPricesAsync("bitcoin", "usd", cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(BitcoinPrice);
        },
        ["GET /token-prices"] = async (api, cancellationToken) =>
        {
            var result = await api.MarketData.GetTokenPricesAsync("ethereum", "0xabc", "usd", cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(new TokenPriceView
            {
                Tokens = [new TokenPrice { ContractAddress = "0xabc", Amounts = [new CurrencyAmount { Currency = "usd", Amount = 1.23m }] }],
            });
        },
        ["GET /historical-market-data"] = async (api, cancellationToken) =>
        {
            var result = await api.MarketData.GetHistoricalMarketDataAsync("bitcoin", "usd", 30, cancellationToken);

            var date = new DateOnly(2023, 11, 15);
            ValueOf(result).Should().BeEquivalentTo(new CoinMarketChartView
            {
                Prices = [new CoinMarketChartPoint { Date = date, Value = 42000m }],
                MarketCaps = [new CoinMarketChartPoint { Date = date, Value = 800000000000m }],
                TotalVolumes = [new CoinMarketChartPoint { Date = date, Value = 25000000000m }],
            });
        },
        ["GET /coins/{coin}"] = async (api, cancellationToken) =>
        {
            var result = await api.MarketData.GetCoinAsync("bitcoin", cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(new CoinView
            {
                Id = "bitcoin",
                Symbol = "btc",
                Name = "Bitcoin",
                Description = "The first.",
                ImageUrl = "https://images.invalid/bitcoin.png",
                MarketData =
                [
                    new CoinCurrencySnapshot
                    {
                        Currency = "usd",
                        Price = CannedCoinGeckoClient.BitcoinPrice,
                        MarketCap = 800000000000m,
                        Volume = 25000000000m,
                    },
                ],
            });
        },
        ["GET /coins/{coin}/developer-data"] = async (api, cancellationToken) =>
        {
            var result = await api.MarketData.GetDeveloperDataAsync("bitcoin", new DateOnly(2024, 2, 29), cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(new CoinDeveloperDataView
            {
                Id = "bitcoin",
                Symbol = "btc",
                Name = "Bitcoin",
                Forks = 1,
                Stars = 2,
                Subscribers = 3,
                TotalIssues = 4,
                ClosedIssues = 5,
                PullRequestsMerged = 6,
                PullRequestContributors = 7,
                CommitCount4Weeks = 8,
                CodeAdditionsLast4Weeks = 9,
                CodeDeletionsLast4Weeks = -10,
            });
        },
        ["GET /watchlists"] = async (api, cancellationToken) =>
        {
            var watchlist = await CreateWatchlistAsync(api, cancellationToken);

            var result = await api.Watchlists.ListAsync(cancellationToken);

            ValueOf(result).Should().ContainEquivalentOf(watchlist);
        },
        ["POST /watchlists"] = async (api, cancellationToken) =>
        {
            var name = NewName();

            var result = await api.Watchlists.CreateAsync(new WatchlistRequest { Name = name }, cancellationToken);

            var watchlist = ValueOf(result);
            watchlist.Id.Should().BePositive();
            watchlist.Name.Should().Be(name);
            watchlist.CoinIds.Should().BeEmpty();
        },
        ["GET /watchlists/{id:int}"] = async (api, cancellationToken) =>
        {
            var watchlist = await CreateWatchlistAsync(api, cancellationToken);

            var result = await api.Watchlists.GetAsync(watchlist.Id, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(watchlist);
        },
        ["PUT /watchlists/{id:int}"] = async (api, cancellationToken) =>
        {
            var watchlist = await CreateWatchlistAsync(api, cancellationToken);
            var name = NewName();

            var result = await api.Watchlists.RenameAsync(watchlist.Id, new WatchlistRequest { Name = name }, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(watchlist with { Name = name });
        },
        ["DELETE /watchlists/{id:int}"] = async (api, cancellationToken) =>
        {
            var watchlist = await CreateWatchlistAsync(api, cancellationToken);

            var result = await api.Watchlists.DeleteAsync(watchlist.Id, cancellationToken);

            result.Failure.Should().BeNull();
        },
        ["PUT /watchlists/{id:int}/coins/{coin}"] = async (api, cancellationToken) =>
        {
            var watchlist = await CreateWatchlistAsync(api, cancellationToken);

            var result = await api.Watchlists.AddCoinAsync(watchlist.Id, "bitcoin", cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(watchlist with { CoinIds = ["bitcoin"] });
        },
        ["DELETE /watchlists/{id:int}/coins/{coin}"] = async (api, cancellationToken) =>
        {
            var watchlist = await CreateWatchlistAsync(api, cancellationToken);
            ValueOf(await api.Watchlists.AddCoinAsync(watchlist.Id, "bitcoin", cancellationToken));

            var result = await api.Watchlists.RemoveCoinAsync(watchlist.Id, "bitcoin", cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(watchlist);
        },
        ["GET /watchlists/{id:int}/prices"] = async (api, cancellationToken) =>
        {
            var watchlist = await CreateWatchlistAsync(api, cancellationToken);
            ValueOf(await api.Watchlists.AddCoinAsync(watchlist.Id, "bitcoin", cancellationToken));

            var result = await api.Watchlists.GetPricesAsync(watchlist.Id, "usd", cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(BitcoinPrice);
        },
        ["GET /portfolios"] = async (api, cancellationToken) =>
        {
            var portfolio = await CreatePortfolioWithBuyAsync(api, cancellationToken);

            var result = await api.Portfolios.ListAsync(cancellationToken);

            ValueOf(result).Should().ContainEquivalentOf(portfolio.Value);
        },
        ["POST /portfolios"] = async (api, cancellationToken) =>
        {
            var name = NewName();

            var result = await api.Portfolios.CreateAsync(
                new CreatePortfolioRequest { Name = name, VsCurrency = "usd", CostBasisMethod = CostBasisMethod.AverageCost }, cancellationToken);

            var (portfolio, etag) = ValueOf(result);
            portfolio.Should().BeEquivalentTo(new PortfolioView
            {
                Id = portfolio.Id,
                Name = name,
                VsCurrency = "usd",
                CostBasisMethod = CostBasisMethod.AverageCost,
                Version = 1,
                Transactions = [],
            });
            etag.Should().Be("\"1\"");
        },
        ["GET /portfolios/{id:int}"] = async (api, cancellationToken) =>
        {
            var portfolio = await CreatePortfolioWithBuyAsync(api, cancellationToken);

            var result = await api.Portfolios.GetAsync(portfolio.Value.Id, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(portfolio);
        },
        ["PUT /portfolios/{id:int}"] = async (api, cancellationToken) =>
        {
            var (portfolio, etag) = await CreatePortfolioWithBuyAsync(api, cancellationToken);
            var name = NewName();

            var result = await api.Portfolios.UpdateAsync(
                portfolio.Id, new UpdatePortfolioRequest { Name = name, CostBasisMethod = CostBasisMethod.Hifo }, etag, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(
                new Tagged<PortfolioView>(portfolio with { Name = name, CostBasisMethod = CostBasisMethod.Hifo, Version = 3 }, "\"3\""));
        },
        ["DELETE /portfolios/{id:int}"] = async (api, cancellationToken) =>
        {
            var (portfolio, etag) = await CreatePortfolioWithBuyAsync(api, cancellationToken);

            var result = await api.Portfolios.DeleteAsync(portfolio.Id, etag, cancellationToken);

            result.Failure.Should().BeNull();
        },
        ["POST /portfolios/{id:int}/transactions"] = async (api, cancellationToken) =>
        {
            var (portfolio, etag) = await CreatePortfolioWithBuyAsync(api, cancellationToken);

            var result = await api.Portfolios.AddTransactionAsync(
                portfolio.Id, Buy with { Kind = TransactionKind.Sell, OccurredAt = OccurredAt.AddHours(1), Fee = null }, etag, cancellationToken);

            var (changed, changedEtag) = ValueOf(result);
            changed.Transactions.Should().HaveCount(2).And.ContainEquivalentOf(new PortfolioTransactionView
            {
                Id = changed.Transactions[1].Id,
                Sequence = 2,
                Kind = TransactionKind.Sell,
                CoinId = "bitcoin",
                Quantity = 0.5m,
                UnitPrice = 42000m,
                Fee = 0m,
                OccurredAt = OccurredAt.AddHours(1),
            });
            changedEtag.Should().Be("\"3\"");
        },
        ["GET /portfolios/{id:int}/transactions/{txId:int}"] = async (api, cancellationToken) =>
        {
            var (portfolio, etag) = await CreatePortfolioWithBuyAsync(api, cancellationToken);
            var transaction = portfolio.Transactions.Single();

            var result = await api.Portfolios.GetTransactionAsync(portfolio.Id, transaction.Id, cancellationToken);

            ValueOf(result).Should().Be(new Tagged<PortfolioTransactionView>(transaction, etag));
        },
        ["PUT /portfolios/{id:int}/transactions/{txId:int}"] = async (api, cancellationToken) =>
        {
            var (portfolio, etag) = await CreatePortfolioWithBuyAsync(api, cancellationToken);
            var transaction = portfolio.Transactions.Single();

            var result = await api.Portfolios.ReplaceTransactionAsync(
                portfolio.Id, transaction.Id, Buy with { Quantity = 0.00000001m }, etag, cancellationToken);

            ValueOf(result).Value.Transactions.Should().Equal(transaction with { Quantity = 0.00000001m });
        },
        ["DELETE /portfolios/{id:int}/transactions/{txId:int}"] = async (api, cancellationToken) =>
        {
            var (portfolio, etag) = await CreatePortfolioWithBuyAsync(api, cancellationToken);

            var result = await api.Portfolios.RemoveTransactionAsync(
                portfolio.Id, portfolio.Transactions.Single().Id, etag, cancellationToken);

            ValueOf(result).Value.Transactions.Should().BeEmpty();
        },
        ["GET /portfolios/{id:int}/valuation"] = async (api, cancellationToken) =>
        {
            var (portfolio, _) = await CreatePortfolioWithBuyAsync(api, cancellationToken);

            var result = await api.Portfolios.GetValuationAsync(portfolio.Id, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(new PortfolioValuationView
            {
                PortfolioId = portfolio.Id,
                VsCurrency = "usd",
                CostBasisMethod = CostBasisMethod.Fifo,
                Coins =
                [
                    new CoinValuationView
                    {
                        CoinId = "bitcoin",
                        Quantity = 0.5m,
                        MarketValue = 21500.25m,
                        AllocationPercent = 100m,
                        CostBasis = 21002.5m,
                        UnrealizedProfitAndLoss = 497.75m,
                        RealizedProfitAndLoss = 0m,
                    },
                ],
                UnpricedCoins = [],
                Totals = new PortfolioValuationTotals
                {
                    MarketValue = 21500.25m,
                    CostBasis = 21002.5m,
                    UnrealizedProfitAndLoss = 497.75m,
                    RealizedProfitAndLoss = 0m,
                },
            });
        },
        ["GET /alerts"] = async (api, cancellationToken) =>
        {
            var alert = await CreateAlertAsync(api, cancellationToken);

            var result = await api.Alerts.ListAsync(cancellationToken);

            ValueOf(result).Should().ContainEquivalentOf(alert);
        },
        ["POST /alerts"] = async (api, cancellationToken) =>
        {
            var result = await api.Alerts.CreateAsync(UnmetAlert, cancellationToken);

            var alert = ValueOf(result);
            alert.Should().BeEquivalentTo(new AlertView
            {
                Id = alert.Id,
                CoinId = "bitcoin",
                VsCurrency = "usd",
                Direction = AlertDirection.Above,
                Threshold = 1000000m,
                State = AlertState.Armed,
                AwaitingReset = false,
                TriggeredAt = null,
                TriggeredPrice = null,
                Version = 1,
            });
        },
        ["GET /alerts/{id:int}"] = async (api, cancellationToken) =>
        {
            var alert = await CreateAlertAsync(api, cancellationToken);

            var result = await api.Alerts.GetAsync(alert.Id, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(alert);
        },
        ["PUT /alerts/{id:int}"] = async (api, cancellationToken) =>
        {
            var alert = await CreateAlertAsync(api, cancellationToken);

            var result = await api.Alerts.UpdateAsync(
                alert.Id, new UpdateAlertRequest { Direction = AlertDirection.Below, Threshold = 1.5m }, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(alert with { Direction = AlertDirection.Below, Threshold = 1.5m, Version = 2 });
        },
        ["DELETE /alerts/{id:int}"] = async (api, cancellationToken) =>
        {
            var alert = await CreateAlertAsync(api, cancellationToken);

            var result = await api.Alerts.DeleteAsync(alert.Id, cancellationToken);

            result.Failure.Should().BeNull();
        },
        ["POST /alerts/{id:int}/rearm"] = async (api, cancellationToken) =>
        {
            var alert = await CreateAlertAsync(api, cancellationToken);

            var result = await api.Alerts.RearmAsync(alert.Id, cancellationToken);

            ValueOf(result).Should().BeEquivalentTo(alert);
        },
        ["POST /alerts/check"] = async (api, cancellationToken) =>
        {
            var met = ValueOf(await api.Alerts.CreateAsync(UnmetAlert with { Threshold = 40000m }, cancellationToken));

            var result = await api.Alerts.CheckAsync(cancellationToken);

            var evaluation = ValueOf(result);
            var triggered = evaluation.Triggered.Should().ContainSingle(alert => alert.Id == met.Id).Subject;
            triggered.Should().Be(new TriggeredAlertView
            {
                Id = met.Id,
                CoinId = "bitcoin",
                VsCurrency = "usd",
                Direction = AlertDirection.Above,
                Threshold = 40000m,
                Price = CannedCoinGeckoClient.BitcoinPrice,
                TriggeredAt = triggered.TriggeredAt,
            });
            triggered.TriggeredAt.Offset.Should().Be(TimeSpan.Zero);
            evaluation.Unpriced.Should().BeEmpty();
        },
    };

    public static TheoryData<string> Routes { get; } = [.. Calls.Keys];

    private static TransactionRequest Buy => new()
    {
        Kind = TransactionKind.Buy,
        CoinId = "bitcoin",
        Quantity = 0.5m,
        UnitPrice = 42000m,
        Fee = 2.5m,
        OccurredAt = OccurredAt,
    };

    private static CreateAlertRequest UnmetAlert =>
        new() { CoinId = "bitcoin", VsCurrency = "usd", Direction = AlertDirection.Above, Threshold = 1000000m };

    private static CoinPriceView BitcoinPrice => new()
    {
        Coins =
        [
            new CoinPrice
            {
                CoinId = "bitcoin",
                Amounts = [new CurrencyAmount { Currency = "usd", Amount = CannedCoinGeckoClient.BitcoinPrice }],
            },
        ],
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Should_ReadTheApisAnswer_When_TheRouteIsCalled(string route)
    {
        await Calls[route](contract, TestContext.Current.CancellationToken);

        contract.RoutesRun.Last().Should().Be(route);
    }

    [Fact]
    public void Should_CallEveryRoute_When_ComparedWithTheOnesTheApiMaps()
    {
        var called = contract.RoutesMapped.Where(route => !IsForNoScreen(route)).ToArray();

        called.Except(Calls.Keys).Should().BeEmpty("each of the API's routes has a call here");
        Calls.Keys.Except(called).Should().BeEmpty("each route here is one the API has");
    }

    // Liveness, and the API's description of itself for developers with the
    // several routes that serve its viewer.
    private static bool IsForNoScreen(string route) =>
        route == "GET /health" || route.StartsWith("GET /openapi/") || route.StartsWith("GET /scalar");

    private static TValue ValueOf<TValue>(ApiResult<TValue> result)
        where TValue : class
    {
        result.Failure.Should().BeNull();

        // `!` is safe: a result without a failure has a value.
        return result.Value!;
    }

    private static string NewName() => $"contract {Guid.NewGuid():N}";

    private static async Task<WatchlistView> CreateWatchlistAsync(ApiContract api, CancellationToken cancellationToken) =>
        ValueOf(await api.Watchlists.CreateAsync(new WatchlistRequest { Name = NewName() }, cancellationToken));

    private static async Task<Tagged<PortfolioView>> CreatePortfolioWithBuyAsync(ApiContract api, CancellationToken cancellationToken)
    {
        var request = new CreatePortfolioRequest { Name = NewName(), VsCurrency = "usd", CostBasisMethod = CostBasisMethod.Fifo };
        var (portfolio, etag) = ValueOf(await api.Portfolios.CreateAsync(request, cancellationToken));
        return ValueOf(await api.Portfolios.AddTransactionAsync(portfolio.Id, Buy, etag, cancellationToken));
    }

    private static async Task<AlertView> CreateAlertAsync(ApiContract api, CancellationToken cancellationToken) =>
        ValueOf(await api.Alerts.CreateAsync(UnmetAlert, cancellationToken));
}

using System.Net;
using CryptoStuff.CoinGecko;

namespace CryptoStuff.Web.IntegrationTests.Contract;

/// <summary>
/// The market data provider the API is run with: it knows one coin, bitcoin,
/// and one token, and fails for a coin named <see cref="BrokenCoin"/> as a bug
/// in the API would.
/// </summary>
internal sealed class CannedCoinGeckoClient : ICoinGeckoClient
{
    /// <summary>A coin whose lookup throws, which the API answers with a <c>500</c>.</summary>
    public const string BrokenCoin = "broken";

    /// <summary>Bitcoin's price in usd.</summary>
    public const decimal BitcoinPrice = 43000.5m;

    /// <inheritdoc />
    public Task<CoinGeckoResponse<TValue>> GetAsync<TValue>(string requestUri, CancellationToken cancellationToken)
    {
        if (requestUri.Contains(BrokenCoin))
        {
            throw new InvalidOperationException("A bug's message, which no client should see.");
        }

        object value = requestUri switch
        {
            _ when requestUri.StartsWith("simple/price?") => Prices("bitcoin", BitcoinPrice),
            _ when requestUri.StartsWith("simple/token_price/") => Prices("0xabc", 1.23m),
            _ when requestUri.Contains("/market_chart?") => new CoinGeckoMarketChart
            {
                Prices = [new CoinGeckoMarketChartPoint(1700006400000, 42000m)],
                MarketCaps = [new CoinGeckoMarketChartPoint(1700006400000, 800000000000m)],
                TotalVolumes = [new CoinGeckoMarketChartPoint(1700006400000, 25000000000m)],
            },
            _ when requestUri.Contains("/history?") => new CoinGeckoCoinHistory
            {
                Id = "bitcoin",
                Symbol = "btc",
                Name = "Bitcoin",
                DeveloperData = new CoinGeckoDeveloperData
                {
                    Forks = 1,
                    Stars = 2,
                    Subscribers = 3,
                    TotalIssues = 4,
                    ClosedIssues = 5,
                    PullRequestsMerged = 6,
                    PullRequestContributors = 7,
                    CommitCount4Weeks = 8,
                    CodeChurnLast4Weeks = new CoinGeckoCodeChurn { Additions = 9, Deletions = -10 },
                },
            },
            _ => new CoinGeckoCoin
            {
                Id = "bitcoin",
                Symbol = "btc",
                Name = "Bitcoin",
                Description = new Dictionary<string, string> { ["en"] = "The first." },
                Image = new CoinGeckoImage { Large = "https://images.invalid/bitcoin.png" },
                MarketData = new CoinGeckoCoinMarketData
                {
                    CurrentPrice = new Dictionary<string, decimal> { ["usd"] = BitcoinPrice },
                    MarketCap = new Dictionary<string, decimal> { ["usd"] = 800000000000m },
                    TotalVolume = new Dictionary<string, decimal> { ["usd"] = 25000000000m },
                },
            },
        };
        return Task.FromResult(CoinGeckoResponse<TValue>.Success((TValue)value, HttpStatusCode.OK));
    }

    private static Dictionary<string, Dictionary<string, decimal>> Prices(string id, decimal price) =>
        new() { [id] = new Dictionary<string, decimal> { ["usd"] = price } };
}

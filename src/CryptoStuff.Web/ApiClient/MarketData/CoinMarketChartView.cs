namespace CryptoStuff.Web.ApiClient.MarketData;

/// <summary>What <c>GET /historical-market-data</c> answers: three series of one point a day.</summary>
public sealed record CoinMarketChartView
{
    /// <summary>The coin's price on each day.</summary>
    public required IReadOnlyList<CoinMarketChartPoint> Prices { get; init; }

    /// <summary>The coin's market capitalization on each day.</summary>
    public required IReadOnlyList<CoinMarketChartPoint> MarketCaps { get; init; }

    /// <summary>The coin's trading volume on each day.</summary>
    public required IReadOnlyList<CoinMarketChartPoint> TotalVolumes { get; init; }
}

/// <summary>One day of a market chart series.</summary>
public sealed record CoinMarketChartPoint
{
    /// <summary>The day, in UTC.</summary>
    public required DateOnly Date { get; init; }

    /// <summary>The price, market capitalization or volume, as the series has it.</summary>
    public required decimal Value { get; init; }
}

namespace CryptoStuff.Web.ApiClient.MarketData;

/// <summary>What <c>GET /prices</c> and <c>GET /watchlists/{id}/prices</c> answer.</summary>
public sealed record CoinPriceView
{
    /// <summary>One entry per coin asked for, in the order asked.</summary>
    public required IReadOnlyList<CoinPrice> Coins { get; init; }
}

/// <summary>One coin's prices.</summary>
public sealed record CoinPrice
{
    /// <summary>The coin's id.</summary>
    public required string CoinId { get; init; }

    /// <summary>The coin's price in each currency asked for that has one; empty when none has.</summary>
    public required IReadOnlyList<CurrencyAmount> Amounts { get; init; }
}

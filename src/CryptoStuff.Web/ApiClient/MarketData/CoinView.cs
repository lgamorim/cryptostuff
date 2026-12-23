namespace CryptoStuff.Web.ApiClient.MarketData;

/// <summary>What <c>GET /coins/{coin}</c> answers.</summary>
public sealed record CoinView
{
    /// <summary>The coin's id.</summary>
    public required string Id { get; init; }

    /// <summary>The coin's ticker symbol.</summary>
    public required string Symbol { get; init; }

    /// <summary>The coin's display name.</summary>
    public required string Name { get; init; }

    /// <summary>The provider's description, which may hold HTML; null when there is none.</summary>
    public required string? Description { get; init; }

    /// <summary>The address of the coin's image; null when there is none.</summary>
    public required string? ImageUrl { get; init; }

    /// <summary>The coin's market data in each currency; null when it has none.</summary>
    public required IReadOnlyList<CoinCurrencySnapshot>? MarketData { get; init; }
}

/// <summary>A coin's market data in one currency.</summary>
public sealed record CoinCurrencySnapshot
{
    /// <summary>The lowercase currency code, such as <c>usd</c>.</summary>
    public required string Currency { get; init; }

    /// <summary>The coin's price.</summary>
    public required decimal Price { get; init; }

    /// <summary>The coin's market capitalization.</summary>
    public required decimal MarketCap { get; init; }

    /// <summary>The coin's trading volume.</summary>
    public required decimal Volume { get; init; }
}

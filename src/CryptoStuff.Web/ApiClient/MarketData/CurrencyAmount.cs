namespace CryptoStuff.Web.ApiClient.MarketData;

/// <summary>An amount in one currency.</summary>
public sealed record CurrencyAmount
{
    /// <summary>The lowercase currency code, such as <c>usd</c>.</summary>
    public required string Currency { get; init; }

    /// <summary>The amount, in <see cref="Currency"/>.</summary>
    public required decimal Amount { get; init; }
}

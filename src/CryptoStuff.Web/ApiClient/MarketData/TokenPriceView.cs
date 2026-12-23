namespace CryptoStuff.Web.ApiClient.MarketData;

/// <summary>What <c>GET /token-prices</c> answers.</summary>
public sealed record TokenPriceView
{
    /// <summary>One entry per contract address asked for, in the order asked.</summary>
    public required IReadOnlyList<TokenPrice> Tokens { get; init; }
}

/// <summary>One token's prices.</summary>
public sealed record TokenPrice
{
    /// <summary>The token's contract address.</summary>
    public required string ContractAddress { get; init; }

    /// <summary>The token's price in each currency asked for that has one; empty when none has.</summary>
    public required IReadOnlyList<CurrencyAmount> Amounts { get; init; }
}

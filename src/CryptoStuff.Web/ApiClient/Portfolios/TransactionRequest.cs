namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>What recording or replacing a transaction is sent. The API reports a missing value as a field error, but for the fee.</summary>
public sealed record TransactionRequest
{
    /// <summary>Whether it buys or sells.</summary>
    public required TransactionKind? Kind { get; init; }

    /// <summary>The coin's id, in any case.</summary>
    public required string? CoinId { get; init; }

    /// <summary>The units bought or sold; greater than zero.</summary>
    public required decimal? Quantity { get; init; }

    /// <summary>The price of one unit; zero or greater.</summary>
    public required decimal? UnitPrice { get; init; }

    /// <summary>The fee paid; zero or greater, and zero when null.</summary>
    public required decimal? Fee { get; init; }

    /// <summary>When it happened.</summary>
    public required DateTimeOffset? OccurredAt { get; init; }
}

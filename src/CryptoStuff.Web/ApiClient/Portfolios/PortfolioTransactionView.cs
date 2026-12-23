namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>One transaction, in a <see cref="PortfolioView"/> or on its own.</summary>
public sealed record PortfolioTransactionView
{
    /// <summary>The transaction's id.</summary>
    public required int Id { get; init; }

    /// <summary>Its place, counting from 1, in the order the portfolio recorded its transactions.</summary>
    public required int Sequence { get; init; }

    /// <summary>Whether it buys or sells.</summary>
    public required TransactionKind Kind { get; init; }

    /// <summary>The coin's id.</summary>
    public required string CoinId { get; init; }

    /// <summary>The units bought or sold.</summary>
    public required decimal Quantity { get; init; }

    /// <summary>The price of one unit.</summary>
    public required decimal UnitPrice { get; init; }

    /// <summary>The fee paid.</summary>
    public required decimal Fee { get; init; }

    /// <summary>When it happened, in UTC.</summary>
    public required DateTimeOffset OccurredAt { get; init; }
}

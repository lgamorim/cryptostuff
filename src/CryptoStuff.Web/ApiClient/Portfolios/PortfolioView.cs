namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>A portfolio, as the <c>/portfolios</c> routes answer it.</summary>
public sealed record PortfolioView
{
    /// <summary>The portfolio's id.</summary>
    public required int Id { get; init; }

    /// <summary>The portfolio's name.</summary>
    public required string Name { get; init; }

    /// <summary>The lowercase code of the currency every amount is in.</summary>
    public required string VsCurrency { get; init; }

    /// <summary>How the portfolio attributes cost to the coins it sells.</summary>
    public required CostBasisMethod CostBasisMethod { get; init; }

    /// <summary>The portfolio's version, one higher after every change. A write sends the <c>ETag</c> back instead.</summary>
    public required int Version { get; init; }

    /// <summary>The portfolio's transactions, in ledger order.</summary>
    public required IReadOnlyList<PortfolioTransactionView> Transactions { get; init; }
}

namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>What <c>GET /portfolios/{id}/valuation</c> answers: the holdings at live prices.</summary>
public sealed record PortfolioValuationView
{
    /// <summary>The portfolio's id.</summary>
    public required int PortfolioId { get; init; }

    /// <summary>The lowercase code of the currency every figure is in.</summary>
    public required string VsCurrency { get; init; }

    /// <summary>The method the cost bases and realized figures follow.</summary>
    public required CostBasisMethod CostBasisMethod { get; init; }

    /// <summary>One entry per coin ever traded; one sold out has a quantity of zero.</summary>
    public required IReadOnlyList<CoinValuationView> Coins { get; init; }

    /// <summary>The ids of the coins held that have no price, which the totals leave out.</summary>
    public required IReadOnlyList<string> UnpricedCoins { get; init; }

    /// <summary>The priced coins' figures, summed.</summary>
    public required PortfolioValuationTotals Totals { get; init; }
}

/// <summary>One coin's holding in a <see cref="PortfolioValuationView"/>.</summary>
public sealed record CoinValuationView
{
    /// <summary>The coin's id.</summary>
    public required string CoinId { get; init; }

    /// <summary>The units still held.</summary>
    public required decimal Quantity { get; init; }

    /// <summary>What they are worth; null when the coin has no price.</summary>
    public required decimal? MarketValue { get; init; }

    /// <summary>Their share of the priced coins' market value, from 0 to 100; null when the coin has no price.</summary>
    public required decimal? AllocationPercent { get; init; }

    /// <summary>What they cost.</summary>
    public required decimal CostBasis { get; init; }

    /// <summary>The market value less the cost basis; null when the coin has no price.</summary>
    public required decimal? UnrealizedProfitAndLoss { get; init; }

    /// <summary>What the coin's sells have made.</summary>
    public required decimal RealizedProfitAndLoss { get; init; }
}

/// <summary>The figures a valuation sums across its priced coins.</summary>
public sealed record PortfolioValuationTotals
{
    /// <summary>What the units held are worth.</summary>
    public required decimal MarketValue { get; init; }

    /// <summary>What they cost.</summary>
    public required decimal CostBasis { get; init; }

    /// <summary>The market value less the cost basis.</summary>
    public required decimal UnrealizedProfitAndLoss { get; init; }

    /// <summary>What the sells have made.</summary>
    public required decimal RealizedProfitAndLoss { get; init; }
}

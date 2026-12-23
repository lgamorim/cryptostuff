namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>What <c>PUT /portfolios/{id}</c> is sent. The API reports a missing value as a field error.</summary>
public sealed record UpdatePortfolioRequest
{
    /// <summary>The portfolio's new name.</summary>
    public required string? Name { get; init; }

    /// <summary>The new cost-basis method.</summary>
    public required CostBasisMethod? CostBasisMethod { get; init; }
}

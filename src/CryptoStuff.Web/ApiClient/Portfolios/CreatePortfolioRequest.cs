namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>What <c>POST /portfolios</c> is sent. The API reports a missing value as a field error.</summary>
public sealed record CreatePortfolioRequest
{
    /// <summary>The portfolio's name.</summary>
    public required string? Name { get; init; }

    /// <summary>The currency every amount will be in; it never changes.</summary>
    public required string? VsCurrency { get; init; }

    /// <summary>How the portfolio attributes cost to the coins it sells.</summary>
    public required CostBasisMethod? CostBasisMethod { get; init; }
}

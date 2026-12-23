namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>How a portfolio attributes cost to the coins it sells.</summary>
public enum CostBasisMethod
{
    /// <summary>Every unit held costs the running average (<c>average-cost</c>).</summary>
    AverageCost,

    /// <summary>A sale uses up the oldest units first (<c>fifo</c>).</summary>
    Fifo,

    /// <summary>A sale uses up the newest units first (<c>lifo</c>).</summary>
    Lifo,

    /// <summary>A sale uses up the dearest units first (<c>hifo</c>).</summary>
    Hifo,
}

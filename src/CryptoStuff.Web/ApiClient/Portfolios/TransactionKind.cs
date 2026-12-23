namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>Whether a transaction adds to a coin's holding or takes from it.</summary>
public enum TransactionKind
{
    /// <summary>Adds the quantity (<c>buy</c>).</summary>
    Buy,

    /// <summary>Takes the quantity (<c>sell</c>).</summary>
    Sell,
}

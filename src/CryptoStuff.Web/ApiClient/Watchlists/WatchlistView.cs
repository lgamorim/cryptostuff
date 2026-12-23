namespace CryptoStuff.Web.ApiClient.Watchlists;

/// <summary>A watchlist, as the <c>/watchlists</c> routes answer it.</summary>
public sealed record WatchlistView
{
    /// <summary>The watchlist's id.</summary>
    public required int Id { get; init; }

    /// <summary>The watchlist's name.</summary>
    public required string Name { get; init; }

    /// <summary>The ids of its coins, in the order they were added.</summary>
    public required IReadOnlyList<string> CoinIds { get; init; }
}

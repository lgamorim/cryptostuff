namespace CryptoStuff.Web.ApiClient.Watchlists;

/// <summary>What <c>POST /watchlists</c> and <c>PUT /watchlists/{id}</c> are sent. The API reports a missing name as a field error.</summary>
public sealed record WatchlistRequest
{
    /// <summary>The watchlist's name.</summary>
    public required string? Name { get; init; }
}

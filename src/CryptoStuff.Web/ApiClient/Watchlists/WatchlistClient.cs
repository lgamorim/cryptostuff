using CryptoStuff.Web.ApiClient.MarketData;

namespace CryptoStuff.Web.ApiClient.Watchlists;

/// <summary>The API's <c>/watchlists</c> routes.</summary>
public sealed class WatchlistClient(ApiConnection connection)
{
    /// <summary><c>GET /watchlists</c>: every watchlist, ordered by id.</summary>
    public Task<ApiResult<IReadOnlyList<WatchlistView>>> ListAsync(CancellationToken cancellationToken) =>
        connection.SendAsync<IReadOnlyList<WatchlistView>>(ApiRequest.To(HttpMethod.Get, $"watchlists"), cancellationToken);

    /// <summary><c>POST /watchlists</c>: creates an empty watchlist.</summary>
    public Task<ApiResult<WatchlistView>> CreateAsync(WatchlistRequest watchlist, CancellationToken cancellationToken) =>
        connection.SendAsync<WatchlistView>(ApiRequest.To(HttpMethod.Post, $"watchlists", watchlist), cancellationToken);

    /// <summary><c>GET /watchlists/{id}</c>: one watchlist.</summary>
    public Task<ApiResult<WatchlistView>> GetAsync(int id, CancellationToken cancellationToken) =>
        connection.SendAsync<WatchlistView>(ApiRequest.To(HttpMethod.Get, $"watchlists/{id}"), cancellationToken);

    /// <summary><c>PUT /watchlists/{id}</c>: replaces a watchlist's name.</summary>
    public Task<ApiResult<WatchlistView>> RenameAsync(int id, WatchlistRequest watchlist, CancellationToken cancellationToken) =>
        connection.SendAsync<WatchlistView>(ApiRequest.To(HttpMethod.Put, $"watchlists/{id}", watchlist), cancellationToken);

    /// <summary><c>DELETE /watchlists/{id}</c>: deletes a watchlist.</summary>
    public Task<ApiResult> DeleteAsync(int id, CancellationToken cancellationToken) =>
        connection.SendForNothingAsync(ApiRequest.To(HttpMethod.Delete, $"watchlists/{id}"), cancellationToken);

    /// <summary><c>PUT /watchlists/{id}/coins/{coin}</c>: adds a coin; one already there changes nothing.</summary>
    public Task<ApiResult<WatchlistView>> AddCoinAsync(int id, string coin, CancellationToken cancellationToken) =>
        ChangeCoinAsync(HttpMethod.Put, id, coin, cancellationToken);

    /// <summary><c>DELETE /watchlists/{id}/coins/{coin}</c>: removes a coin; one not there changes nothing.</summary>
    public Task<ApiResult<WatchlistView>> RemoveCoinAsync(int id, string coin, CancellationToken cancellationToken) =>
        ChangeCoinAsync(HttpMethod.Delete, id, coin, cancellationToken);

    /// <summary><c>GET /watchlists/{id}/prices</c>: live prices of a watchlist's coins in one currency.</summary>
    public Task<ApiResult<CoinPriceView>> GetPricesAsync(int id, string currency, CancellationToken cancellationToken) =>
        connection.SendAsync<CoinPriceView>(
            ApiRequest.To(HttpMethod.Get, $"watchlists/{id}/prices?currency={Uri.EscapeDataString(currency)}"), cancellationToken);

    private Task<ApiResult<WatchlistView>> ChangeCoinAsync(HttpMethod method, int id, string coin, CancellationToken cancellationToken) =>
        CoinSegment.Refuse(coin) is { } refusal
            ? Task.FromResult(ApiResult<WatchlistView>.Failed(refusal))
            : connection.SendAsync<WatchlistView>(
                ApiRequest.To(method, $"watchlists/{id}/coins/{CoinSegment.Escape(coin)}"), cancellationToken);
}

namespace CryptoStuff.Web.ApiClient.MarketData;

/// <summary>
/// The API's market data routes. Each list is passed as it was typed, comma
/// separated: the API splits and checks it, and reports a blank entry as a
/// field error.
/// </summary>
public sealed class MarketDataClient(ApiConnection connection)
{
    /// <summary><c>GET /prices</c>: live prices of coins in several currencies.</summary>
    public Task<ApiResult<CoinPriceView>> GetPricesAsync(string coins, string currencies, CancellationToken cancellationToken) =>
        GetAsync<CoinPriceView>($"prices?coins={Escape(coins)}&currencies={Escape(currencies)}", cancellationToken);

    /// <summary><c>GET /token-prices</c>: live prices of tokens, by their contract addresses on one platform.</summary>
    public Task<ApiResult<TokenPriceView>> GetTokenPricesAsync(
        string platform, string addresses, string currencies, CancellationToken cancellationToken) =>
        GetAsync<TokenPriceView>(
            $"token-prices?platform={Escape(platform)}&addresses={Escape(addresses)}&currencies={Escape(currencies)}", cancellationToken);

    /// <summary><c>GET /historical-market-data</c>: a coin's price, market capitalization and volume on each of the last days.</summary>
    public Task<ApiResult<CoinMarketChartView>> GetHistoricalMarketDataAsync(
        string coin, string currency, int days, CancellationToken cancellationToken) =>
        GetAsync<CoinMarketChartView>(
            $"historical-market-data?coin={Escape(coin)}&currency={Escape(currency)}&days={days}", cancellationToken);

    /// <summary><c>GET /coins/{coin}</c>: a coin's detail.</summary>
    public Task<ApiResult<CoinView>> GetCoinAsync(string coin, CancellationToken cancellationToken) =>
        CoinSegment.Refuse(coin) is { } refusal
            ? Task.FromResult(ApiResult<CoinView>.Failed(refusal))
            : GetAsync<CoinView>($"coins/{CoinSegment.Escape(coin)}", cancellationToken);

    /// <summary><c>GET /coins/{coin}/developer-data</c>: a coin's repository activity as of a date.</summary>
    public Task<ApiResult<CoinDeveloperDataView>> GetDeveloperDataAsync(string coin, DateOnly date, CancellationToken cancellationToken) =>
        CoinSegment.Refuse(coin) is { } refusal
            ? Task.FromResult(ApiResult<CoinDeveloperDataView>.Failed(refusal))
            : GetAsync<CoinDeveloperDataView>(
                $"coins/{CoinSegment.Escape(coin)}/developer-data?date={date:dd-MM-yyyy}", cancellationToken);

    private static string Escape(string value) => Uri.EscapeDataString(value);

    private Task<ApiResult<TView>> GetAsync<TView>(FormattableString route, CancellationToken cancellationToken)
        where TView : class =>
        connection.SendAsync<TView>(ApiRequest.To(HttpMethod.Get, route), cancellationToken);
}

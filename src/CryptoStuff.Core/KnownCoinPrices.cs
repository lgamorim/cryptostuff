namespace CryptoStuff.Core;

/// <summary>
/// Price lookups for coins the app already holds, watches or alerts on, where
/// the market data provider delisting one of them must not hide the prices of the rest.
/// </summary>
public static class KnownCoinPrices
{
    /// <summary>
    /// Gets the prices <paramref name="query"/> asks for, as
    /// <see cref="ICryptocurrencyService.GetPricesAsync"/> does, except that a
    /// coin the market data provider does not know comes back with no amounts, as a coin not
    /// quoted in a requested currency already does, instead of failing the
    /// whole lookup. Every requested coin is in the result, in query order.
    /// </summary>
    /// <remarks>
    /// One price lookup covers the whole query, with
    /// <see cref="CoinPriceQuery.SkipUnknownCoins"/> set, so the provider's
    /// adapter tells the known coins from the unknown ones in whatever way its
    /// API allows. A provider's adapter may still report a failure of the price
    /// endpoint itself as <see cref="ServiceErrorCode.NotFound"/>, as
    /// CoinGecko's does an HTTP <c>404</c>, which says nothing about any one
    /// coin, so that leaves every coin without amounts. Any other failure is
    /// passed on unchanged.
    /// </remarks>
    public static async Task<ServiceResult<CoinPriceView>> GetKnownCoinPricesAsync(
        this ICryptocurrencyService cryptocurrencyService, CoinPriceQuery query, CancellationToken cancellationToken)
    {
        var all = await cryptocurrencyService.GetPricesAsync(query with { SkipUnknownCoins = true }, cancellationToken);
        return all.ErrorCode == ServiceErrorCode.NotFound
            ? ServiceResult<CoinPriceView>.Success(new CoinPriceView { Coins = [.. query.CoinIds.Select(NoAmounts)] })
            : all;
    }

    private static CoinPrice NoAmounts(string coinId) => new() { CoinId = coinId, Amounts = [] };
}

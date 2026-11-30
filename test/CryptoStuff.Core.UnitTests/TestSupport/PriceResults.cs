namespace CryptoStuff.Core.UnitTests.TestSupport;

/// <summary>What <see cref="ICryptocurrencyService.GetPricesAsync"/> returns, for a spy to hand back.</summary>
internal static class PriceResults
{
    /// <summary>Success with each coin priced at the given amounts, grouped by coin in first-seen order.</summary>
    public static ServiceResult<CoinPriceView> Prices(params (string CoinId, string Currency, decimal Amount)[] prices) =>
        ServiceResult<CoinPriceView>.Success(new CoinPriceView
        {
            Coins =
            [
                .. prices.GroupBy(p => p.CoinId).Select(g => new CoinPrice
                {
                    CoinId = g.Key,
                    Amounts = [.. g.Select(p => new CurrencyAmount { Currency = p.Currency, Amount = p.Amount })],
                }),
            ],
        });

    /// <summary>
    /// What upstream returns when the market data provider knows only the coins
    /// priced here: a query naming any other coin is NotFound for the whole
    /// query, as the adapter reports it, unless it skips unknown coins, when
    /// every coin comes back in query order, an unknown one without amounts;
    /// a known coin gets its prices in the currencies the query asked for.
    /// </summary>
    public static Func<CoinPriceQuery, ServiceResult<CoinPriceView>> KnowsOnly(params (string CoinId, string Currency, decimal Amount)[] prices) =>
        query => query.SkipUnknownCoins || query.CoinIds.All(id => prices.Any(p => p.CoinId == id))
            ? ServiceResult<CoinPriceView>.Success(new CoinPriceView
            {
                Coins =
                [
                    .. query.CoinIds.Select(id => new CoinPrice
                    {
                        CoinId = id,
                        Amounts =
                        [
                            .. prices
                                .Where(p => p.CoinId == id && query.VsCurrencies.Contains(p.Currency))
                                .Select(p => new CurrencyAmount { Currency = p.Currency, Amount = p.Amount }),
                        ],
                    }),
                ],
            })
            : ServiceResult<CoinPriceView>.Failure(ServiceErrorCode.NotFound);
}

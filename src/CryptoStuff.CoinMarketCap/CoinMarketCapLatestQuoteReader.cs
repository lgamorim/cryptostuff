using CryptoStuff.Core;

namespace CryptoStuff.CoinMarketCap;

/// <summary>
/// Reads coins' latest quotes from <c>quotes/latest</c> the way CoinMarketCap's
/// Basic plan allows, one call per currency with every coin in each, and
/// settles which coins exist.
/// </summary>
internal static class CoinMarketCapLatestQuoteReader
{
    private const string SettlingCurrency = "USD";

    /// <summary>
    /// Reads every slug in <paramref name="slugs"/>, which holds each slug once,
    /// in every currency in <paramref name="currencies"/>, keyed by slug, each
    /// coin's quotes keyed by lower-case currency. With
    /// <paramref name="skipUnknownCoins"/> set, a coin CoinMarketCap does not
    /// know is left out of the result instead of failing the read.
    /// </summary>
    /// <remarks>
    /// Currencies go out upper case, each once whatever its case. A coin
    /// missing from any answer fails the read with
    /// <see cref="ServiceErrorCode.NotFound"/>, and no further call is made. A
    /// currency CoinMarketCap rejects leaves every coin without a quote in it.
    /// When no currency call is answered, because each was rejected or none was
    /// asked for, nothing has said whether the coins exist, so one more call,
    /// in USD, settles it; its quotes are not kept. An answer rejecting the
    /// <c>slug</c> parameter, which CoinMarketCap sends when any slug is
    /// unknown, <c>skip_invalid=true</c> notwithstanding, fails the read as a
    /// missing coin does. With <paramref name="skipUnknownCoins"/> set, the
    /// slug that rejection names is dropped and the call made again with the
    /// rest, so k unknown coins cost k more calls, all in the first currency,
    /// and a coin missing from an answer is dropped too; once no slug is
    /// left, no further call is made. A rejection naming no slug that was
    /// asked for still fails the read. Any other failure fails the read. No
    /// slugs make no call. Upstream JSON's explicit nulls, which
    /// <c>required</c> lets through, are skipped: a null coin, or one with a
    /// null slug, counts as missing, and a null quote list, quote or symbol as
    /// no quote.
    /// </remarks>
    public static async Task<ServiceResult<IReadOnlyDictionary<string, CoinMarketCapLatestCoin>>> ReadAsync(
        ICoinMarketCapClient client,
        IReadOnlyCollection<string> slugs,
        IEnumerable<string> currencies,
        bool skipUnknownCoins,
        CancellationToken cancellationToken)
    {
        // The slugs still taken to exist, in the order they were given.
        var known = slugs.ToList();
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        var quotes = slugs.ToDictionary(slug => slug, _ => new Dictionary<string, CoinMarketCapCurrencyQuote>(StringComparer.Ordinal), StringComparer.Ordinal);
        var answered = false;
        foreach (var currency in currencies.Select(currency => currency.ToUpperInvariant()).Distinct(StringComparer.Ordinal))
        {
            if (known.Count == 0)
            {
                break;
            }

            var response = await AskAsync(client, known, currency, skipUnknownCoins, cancellationToken);
            if (response is null || CoinMarketCapErrorMapper.RejectsParameter(response, "convert"))
            {
                continue;
            }

            if (Record(response, currency, known, skipUnknownCoins, ids, quotes) is { } failure)
            {
                return ServiceResult<IReadOnlyDictionary<string, CoinMarketCapLatestCoin>>.Failure(failure);
            }

            answered = true;
        }

        if (!answered && known.Count > 0
            && await AskAsync(client, known, SettlingCurrency, skipUnknownCoins, cancellationToken) is { } settling
            && Record(settling, currency: null, known, skipUnknownCoins, ids, quotes) is { } settlingFailure)
        {
            return ServiceResult<IReadOnlyDictionary<string, CoinMarketCapLatestCoin>>.Failure(settlingFailure);
        }

        return ServiceResult<IReadOnlyDictionary<string, CoinMarketCapLatestCoin>>.Success(
            known.ToDictionary(slug => slug, slug => new CoinMarketCapLatestCoin(ids[slug], quotes[slug]), StringComparer.Ordinal));
    }

    /// <summary>
    /// Asks for <paramref name="known"/> in <paramref name="currency"/>. With
    /// <paramref name="skipUnknownCoins"/> set, each slug an answer rejects is
    /// removed from <paramref name="known"/> and the rest asked for again;
    /// null means none was left to ask for.
    /// </summary>
    private static async Task<CoinMarketCapResponse<IReadOnlyList<CoinMarketCapLatestQuote>>?> AskAsync(
        ICoinMarketCapClient client,
        List<string> known,
        string currency,
        bool skipUnknownCoins,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var response = await client.GetLatestQuotesAsync(known, [currency], cancellationToken);
            if (!skipUnknownCoins
                || CoinMarketCapErrorMapper.RejectedValue(response, "slug") is not { } rejected
                || !known.Remove(rejected))
            {
                return response;
            }

            if (known.Count == 0)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Records each coin in <paramref name="known"/>'s id from
    /// <paramref name="response"/>, and its quote in <paramref name="currency"/>
    /// unless that is null, and returns the error the read fails with, or
    /// null. With <paramref name="skipUnknownCoins"/> set, a coin missing from
    /// the answer is removed from <paramref name="known"/> instead.
    /// </summary>
    private static ServiceErrorCode? Record(
        CoinMarketCapResponse<IReadOnlyList<CoinMarketCapLatestQuote>> response,
        string? currency,
        List<string> known,
        bool skipUnknownCoins,
        Dictionary<string, int> ids,
        Dictionary<string, Dictionary<string, CoinMarketCapCurrencyQuote>> quotes)
    {
        if (CoinMarketCapErrorMapper.RejectsParameter(response, "slug"))
        {
            return ServiceErrorCode.NotFound;
        }

        if (!response.IsSuccess)
        {
            return CoinMarketCapErrorMapper.Map(response);
        }

        var answer = new Dictionary<string, CoinMarketCapLatestQuote>(StringComparer.Ordinal);
        foreach (var coin in response.Value ?? [])
        {
            if (coin?.Slug is { } slug)
            {
                answer.TryAdd(slug, coin);
            }
        }

        if (known.Any(slug => !answer.ContainsKey(slug)))
        {
            if (!skipUnknownCoins)
            {
                return ServiceErrorCode.NotFound;
            }

            known.RemoveAll(slug => !answer.ContainsKey(slug));
        }

        foreach (var slug in known)
        {
            var coin = answer[slug];
            var coinQuotes = quotes[slug];
            ids[slug] = coin.Id;
            if (currency is not null
                && (coin.Quote ?? []).FirstOrDefault(quote => string.Equals(quote?.Symbol, currency, StringComparison.OrdinalIgnoreCase)) is { } quote)
            {
                coinQuotes[currency.ToLowerInvariant()] = quote;
            }
        }

        return null;
    }
}

/// <summary>A coin read by <see cref="CoinMarketCapLatestQuoteReader"/>: its numeric id and its quotes by lower-case currency.</summary>
internal sealed record CoinMarketCapLatestCoin(int Id, IReadOnlyDictionary<string, CoinMarketCapCurrencyQuote> QuotesByCurrency);

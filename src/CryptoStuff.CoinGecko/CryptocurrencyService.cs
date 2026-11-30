using CryptoStuff.Core;

namespace CryptoStuff.CoinGecko;

/// <summary>The default <see cref="ICryptocurrencyService"/>, backed by an <see cref="ICoinGeckoClient"/>.</summary>
public sealed class CryptocurrencyService(ICoinGeckoClient client) : ICryptocurrencyService
{
    private const int DemoPlanHistoryDays = 365;

    /// <inheritdoc />
    public async Task<ServiceResult<CoinPriceView>> GetPricesAsync(CoinPriceQuery query, CancellationToken cancellationToken)
    {
        var response = await client.GetSimplePriceAsync(query.CoinIds, query.VsCurrencies, cancellationToken);
        if (!response.IsSuccess)
        {
            return ServiceResult<CoinPriceView>.Failure(ServiceErrorCodeMapper.Map(response));
        }

        // simple/price leaves out a coin CoinGecko does not know, which the
        // mapper lists without amounts.
        return query.SkipUnknownCoins
            ? ServiceResult<CoinPriceView>.Success(CoinPriceMapper.ToView(response.Value ?? [], query.CoinIds, query.VsCurrencies))
            : ToCollectionResult(response.Value, query.CoinIds, matrix => CoinPriceMapper.ToView(matrix, query.CoinIds, query.VsCurrencies));
    }

    /// <inheritdoc />
    public async Task<ServiceResult<TokenPriceView>> GetTokenPricesAsync(TokenPriceQuery query, CancellationToken cancellationToken)
    {
        var response = await client.GetSimpleTokenPriceAsync(query.Platform, query.ContractAddresses, query.VsCurrencies, cancellationToken);
        if (!response.IsSuccess)
        {
            return ServiceResult<TokenPriceView>.Failure(ServiceErrorCodeMapper.Map(response));
        }

        return ToCollectionResult(
            KeyedAsRequested(response.Value, query.ContractAddresses),
            query.ContractAddresses,
            matrix => TokenPriceMapper.ToView(matrix, query.ContractAddresses, query.VsCurrencies));
    }

    /// <inheritdoc />
    /// <remarks>
    /// <see cref="CoinGeckoClientOptions"/> always sends a demo key, and the
    /// demo plan serves at most 365 days of history, refusing more with `401`,
    /// so a longer query fails with
    /// <see cref="ServiceErrorCode.UpstreamUnavailable"/>, as that refusal
    /// would, but with a detail saying why, and no call is made.
    /// </remarks>
    public async Task<ServiceResult<CoinMarketChartView>> GetMarketChartAsync(CoinMarketChartQuery query, CancellationToken cancellationToken)
    {
        if (query.Days > DemoPlanHistoryDays)
        {
            return ServiceResult<CoinMarketChartView>.Failure(
                ServiceErrorCode.UpstreamUnavailable,
                $"CoinGecko's demo plan serves at most {DemoPlanHistoryDays} days of history.");
        }

        var response = await client.GetMarketChartAsync(query.CoinId, query.VsCurrency, query.Days, cancellationToken);
        return ToServiceResult(response, CoinMarketChartMapper.ToView);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<CoinView>> GetCoinAsync(CoinQuery query, CancellationToken cancellationToken)
    {
        var response = await client.GetCoinAsync(query.CoinId, cancellationToken);
        return ToServiceResult(response, CoinMapper.ToView);
    }

    /// <inheritdoc />
    public async Task<ServiceResult<CoinDeveloperDataView>> GetDeveloperDataAsync(CoinDeveloperDataQuery query, CancellationToken cancellationToken)
    {
        var response = await client.GetCoinHistoryAsync(query.CoinId, query.Date, cancellationToken);

        // A history without developer data, or with every field of it null,
        // would map to a view whose every activity field is null, which reads
        // as a coin with no repository activity. CoinGecko's answers stopped
        // carrying it, as the live run after Phase `8` found, so say the
        // provider gave none instead.
        if (response is { IsSuccess: true, Value: { } history } && !HasDeveloperData(history.DeveloperData))
        {
            return ServiceResult<CoinDeveloperDataView>.Failure(ServiceErrorCode.Unsupported, "CoinGecko returned no developer data.");
        }

        return ToServiceResult(response, CoinDeveloperDataMapper.ToView);
    }

    private static bool HasDeveloperData(CoinGeckoDeveloperData? developerData) =>
        developerData is { Forks: not null }
            or { Stars: not null }
            or { Subscribers: not null }
            or { TotalIssues: not null }
            or { ClosedIssues: not null }
            or { PullRequestsMerged: not null }
            or { PullRequestContributors: not null }
            or { CommitCount4Weeks: not null }
            or { CodeChurnLast4Weeks.Additions: not null }
            or { CodeChurnLast4Weeks.Deletions: not null };

    /// <summary>
    /// Maps a single-resource response to a result: a failed response maps
    /// through <see cref="ServiceErrorCodeMapper"/>; a successful response
    /// with a null body — CoinGecko said success but had nothing to say — is
    /// treated as <see cref="ServiceErrorCode.NotFound"/>; otherwise the body
    /// is mapped to its view.
    /// </summary>
    private static ServiceResult<TView> ToServiceResult<TValue, TView>(CoinGeckoResponse<TValue> response, Func<TValue, TView> map)
    {
        if (!response.IsSuccess)
        {
            return ServiceResult<TView>.Failure(ServiceErrorCodeMapper.Map(response));
        }

        return response.Value is null
            ? ServiceResult<TView>.Failure(ServiceErrorCode.NotFound)
            : ServiceResult<TView>.Success(map(response.Value));
    }

    /// <summary>
    /// Re-keys a <c>simple/token_price</c> matrix by each address in
    /// <paramref name="contractAddresses"/> as it was requested, leaving out
    /// any the matrix has no entry for. CoinGecko keys its answer by each EVM
    /// address lower-cased, however it was asked for, as the live run after
    /// Phase `8` found, so an EVM address, one starting <c>0x</c>, matches a
    /// key in any case, the exactly matching key first. Any other address,
    /// such as Solana's case-sensitive base58, must match exactly, since in
    /// another case it names another address. A null matrix stays null.
    /// </summary>
    private static Dictionary<string, Dictionary<string, decimal>>? KeyedAsRequested(
        Dictionary<string, Dictionary<string, decimal>>? matrix,
        IEnumerable<string> contractAddresses)
    {
        if (matrix is null)
        {
            return null;
        }

        var keyed = new Dictionary<string, Dictionary<string, decimal>>(StringComparer.Ordinal);
        foreach (var address in contractAddresses)
        {
            if (matrix.TryGetValue(address, out var amounts))
            {
                keyed[address] = amounts;
                continue;
            }

            if (!address.StartsWith("0x", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var (key, value) in matrix)
            {
                if (string.Equals(key, address, StringComparison.OrdinalIgnoreCase))
                {
                    keyed[address] = value;
                    break;
                }
            }
        }

        return keyed;
    }

    /// <summary>
    /// Maps a price-matrix response to a result: a null matrix is treated as
    /// empty, then any requested identifier absent from the (possibly empty)
    /// matrix is a <see cref="ServiceErrorCode.NotFound"/> failure for the
    /// whole request — CoinGecko silently omits unknown identifiers rather
    /// than erroring. An empty identifier request always succeeds with an
    /// empty view, even against a null matrix.
    /// </summary>
    private static ServiceResult<TView> ToCollectionResult<TView>(
        Dictionary<string, Dictionary<string, decimal>>? matrix,
        IReadOnlyList<string> identifiers,
        Func<IReadOnlyDictionary<string, Dictionary<string, decimal>>, TView> map)
    {
        var resolvedMatrix = matrix ?? new Dictionary<string, Dictionary<string, decimal>>();
        return identifiers.Any(id => !resolvedMatrix.ContainsKey(id))
            ? ServiceResult<TView>.Failure(ServiceErrorCode.NotFound)
            : ServiceResult<TView>.Success(map(resolvedMatrix));
    }
}

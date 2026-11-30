using CryptoStuff.Core;

namespace CryptoStuff.CoinMarketCap;

/// <summary>Resolves token contract addresses to the CoinMarketCap coins they belong to.</summary>
internal static class CoinMarketCapContractResolver
{
    /// <summary>
    /// Resolves each address in <paramref name="contractAddresses"/>, which
    /// holds each address once, through <c>info?address=</c>, to the slug of
    /// the coin whose contract list holds that address, in any case, on the
    /// platform CoinMarketCap names <paramref name="platformName"/>.
    /// </summary>
    /// <remarks>
    /// One call per address, in order. CoinMarketCap matches an address only
    /// in the case it stored it in, lower case for most EVM tokens, so a
    /// rejected <c>0x</c> address holding upper-case letters, such as a
    /// checksummed one, is asked for once more lower-cased; an address in any
    /// other form, such as Solana's case-sensitive base58, is not. An address
    /// CoinMarketCap still rejects, or
    /// one whose answer holds no coin listing it on that platform, fails the
    /// resolution with <see cref="ServiceErrorCode.NotFound"/>, and no further
    /// call is made; any other failure fails it too. Upstream JSON's explicit nulls,
    /// which <c>required</c> lets through, count as no match.
    /// </remarks>
    public static async Task<ServiceResult<IReadOnlyDictionary<string, string>>> ResolveAsync(
        ICoinMarketCapClient client,
        IEnumerable<string> contractAddresses,
        string platformName,
        CancellationToken cancellationToken)
    {
        var slugByAddress = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var address in contractAddresses)
        {
            var response = await client.GetInfoByAddressAsync(address, cancellationToken);
            if (RejectsAddress(response) && IsEvmAddressWithUpperCase(address))
            {
                response = await client.GetInfoByAddressAsync(address.ToLowerInvariant(), cancellationToken);
            }

            if (RejectsAddress(response))
            {
                return ServiceResult<IReadOnlyDictionary<string, string>>.Failure(ServiceErrorCode.NotFound);
            }

            if (!response.IsSuccess)
            {
                return ServiceResult<IReadOnlyDictionary<string, string>>.Failure(CoinMarketCapErrorMapper.Map(response));
            }

            var slug = (response.Value?.Values ?? [])
                .FirstOrDefault(coin => coin?.Slug is not null && ListsAddress(coin, address, platformName))
                ?.Slug;
            if (slug is null)
            {
                return ServiceResult<IReadOnlyDictionary<string, string>>.Failure(ServiceErrorCode.NotFound);
            }

            slugByAddress[address] = slug;
        }

        return ServiceResult<IReadOnlyDictionary<string, string>>.Success(slugByAddress);
    }

    // CoinMarketCap rejects an address it does not know as an invalid slug,
    // worded "Invalid value for 'slug': 'null'", though the request names no
    // slug.
    private static bool RejectsAddress(CoinMarketCapResponse<IReadOnlyDictionary<string, CoinMarketCapCoinInfo>> response) =>
        CoinMarketCapErrorMapper.RejectsParameter(response, "slug");

    // Base58 has no 0, so no Solana address starts 0x, and Tron's start T.
    private static bool IsEvmAddressWithUpperCase(string address) =>
        address.StartsWith("0x", StringComparison.Ordinal) && address.Any(char.IsAsciiLetterUpper);

    private static bool ListsAddress(CoinMarketCapCoinInfo coin, string address, string platformName) =>
        (coin.ContractAddresses ?? []).Any(contract =>
            string.Equals(contract?.Address, address, StringComparison.OrdinalIgnoreCase)
            && string.Equals(contract?.Platform?.Name, platformName, StringComparison.Ordinal));
}

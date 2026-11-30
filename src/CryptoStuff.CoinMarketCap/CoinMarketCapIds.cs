using System.Collections.Frozen;
using CryptoStuff.Core;

namespace CryptoStuff.CoinMarketCap;

/// <summary>
/// Translates the application's coin and platform ids, which are CoinGecko's,
/// to CoinMarketCap's slugs. Ids compare ordinally, as CoinGecko's own adapter
/// matches them.
/// </summary>
internal static class CoinMarketCapIds
{
    /// <summary>
    /// The coins whose CoinMarketCap slug differs from their CoinGecko id. Any
    /// other id is its own slug.
    /// </summary>
    /// <remarks>
    /// Seeded on 2026-11-27 from CoinGecko's top 100 coins by market cap, matched
    /// by name and symbol, and by contract address where a name was ambiguous,
    /// against the slugs coinmarketcap.com uses. None of these slugs was then a
    /// CoinGecko id of another coin. A coin CoinMarketCap does not list keeps
    /// its id and comes back missing. CoinMarketCap renames a slug when a coin
    /// rebrands, as Toncoin's became <c>gram</c>.
    /// </remarks>
    public static readonly IReadOnlyDictionary<string, string> CoinSlugOverrides = new Dictionary<string, string>
    {
        ["binancecoin"] = "bnb",
        ["ripple"] = "xrp",
        ["leo-token"] = "unus-sed-leo",
        ["whitebit"] = "whitebit-token",
        ["dai"] = "multi-collateral-dai",
        ["near"] = "near-protocol",
        ["avalanche-2"] = "avalanche",
        ["usd1-wlfi"] = "usd1",
        ["the-open-network"] = "gram",
        ["global-dollar"] = "global-dollar-usdg",
        ["hedera-hashgraph"] = "hedera",
        ["quant-network"] = "quant",
        ["crypto-com-chain"] = "cronos",
        // CoinMarketCap's own "bitway" is a different coin, BITWAY (WAY).
        ["bitway"] = "bitway-btw",
        ["htx-dao"] = "htx",
        ["aster-2"] = "aster",
        ["world-liberty-financial"] = "world-liberty-financial-wlfi",
        ["polkadot"] = "polkadot-new",
        ["bitget-token"] = "bitget-token-new",
        ["worldcoin-wld"] = "worldcoin-org",
        ["kucoin-shares"] = "kucoin-token",
        ["jupiter-exchange-solana"] = "jupiter-ag",
        ["midnight-3"] = "midnight-network",
        ["render-token"] = "render",
        ["gatechain-token"] = "gatetoken",
        ["injective-protocol"] = "injective",
        ["pi-network"] = "pi",
        ["pancakeswap-token"] = "pancakeswap",
        ["xdce-crowd-sale"] = "xdc-network",
        ["true-usd"] = "trueusd",
        ["stable-2"] = "stable",
        ["blockstack"] = "stacks",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    // Declared after CoinSlugOverrides, which static initialization reads first.
    private static readonly FrozenSet<string> OverrideSlugs = CoinSlugOverrides.Values.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>
    /// The CoinGecko platform ids that token queries accept, each with the name
    /// CoinMarketCap gives that platform in a contract address's
    /// <c>platform.name</c>. Checked on 2026-11-30 against the platforms
    /// CoinMarketCap's <c>info</c> answer lists for USDT and USDC.
    /// </summary>
    /// <remarks>
    /// The name, not the platform's coin, identifies a platform: CoinMarketCap
    /// gives BNB Smart Chain and opBNB the same coin, <c>bnb</c>. A platform
    /// CoinMarketCap renames stops matching until its name is updated here.
    /// </remarks>
    public static readonly IReadOnlyDictionary<string, string> PlatformNames = new Dictionary<string, string>
    {
        ["ethereum"] = "Ethereum",
        ["binance-smart-chain"] = "BNB Smart Chain (BEP20)",
        ["polygon-pos"] = "Polygon",
        ["arbitrum-one"] = "Arbitrum",
        ["optimistic-ethereum"] = "Optimism",
        ["base"] = "Base",
        ["avalanche"] = "Avalanche C-Chain",
        ["solana"] = "Solana",
        ["tron"] = "Tron20",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// Gets the slug to ask CoinMarketCap for <paramref name="coinId"/>, or
    /// <see langword="null"/> when the id is another coin's override slug: the
    /// table shows that slug is the coin of a different CoinGecko id, so this
    /// id is no coin CoinGecko knows, and asking for it would price it as that
    /// other coin.
    /// </summary>
    public static string? SlugOf(string coinId) =>
        CoinSlugOverrides.TryGetValue(coinId, out var slug) ? slug
        : OverrideSlugs.Contains(coinId) ? null
        : coinId;

    /// <summary>
    /// Groups the requested coin ids by the slug each is asked for as, keyed in
    /// request order, so a slug in a response resolves to the ids that were
    /// requested. An id with no slug is in no group, as a coin CoinMarketCap
    /// left out of its answer is; each id appears once however often it was
    /// requested.
    /// </summary>
    public static ILookup<string, string> RequestedCoinIdsBySlug(IEnumerable<string> coinIds) =>
        coinIds.Distinct(StringComparer.Ordinal)
            .SelectMany(id => SlugOf(id) is { } slug ? new[] { (Slug: slug, Id: id) } : [])
            .ToLookup(pair => pair.Slug, pair => pair.Id, StringComparer.Ordinal);

    /// <summary>
    /// Gets CoinMarketCap's name for <paramref name="platformId"/>, or
    /// <see cref="ServiceErrorCode.NotFound"/> when the table does not list it.
    /// </summary>
    public static ServiceResult<string> PlatformNameOf(string platformId) =>
        PlatformNames.TryGetValue(platformId, out var name)
            ? ServiceResult<string>.Success(name)
            : ServiceResult<string>.Failure(ServiceErrorCode.NotFound);
}

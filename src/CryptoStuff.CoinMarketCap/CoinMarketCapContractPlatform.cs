using System.Text.Json.Serialization;

namespace CryptoStuff.CoinMarketCap;

/// <summary>The platform a <see cref="CoinMarketCapContractAddress"/> is deployed on.</summary>
public sealed record CoinMarketCapContractPlatform
{
    /// <summary>
    /// The platform's name (e.g. "BNB Smart Chain (BEP20)"), which identifies
    /// it. The platform's coin, which CoinMarketCap also gives, does not:
    /// BNB Smart Chain and opBNB share <c>bnb</c>.
    /// </summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }
}

using System.Net;
using CryptoStuff.CoinMarketCap.UnitTests.TestSupport;
using CryptoStuff.Core;
using Microsoft.Extensions.Time.Testing;
using static CryptoStuff.CoinMarketCap.UnitTests.TestSupport.CoinMarketCapScript;

namespace CryptoStuff.CoinMarketCap.UnitTests;

/// <summary>
/// <see cref="CoinMarketCapCryptocurrencyService.GetPricesAsync"/> with
/// <see cref="CoinPriceQuery.SkipUnknownCoins"/> set, against an upstream that
/// answers as Milestone `8.7`'s live run saw CoinMarketCap answer: any unknown
/// slug fails the call with a `400` naming the first one alone.
/// </summary>
public class CoinMarketCapCryptocurrencyServiceSkipUnknownCoinsTests
{
    private static readonly Dictionary<string, int> KnownIds = new(StringComparer.Ordinal)
    {
        ["bitcoin"] = 1,
        ["ethereum"] = 1027,
        ["bnb"] = 1839,
    };

    private static CoinMarketCapCryptocurrencyService CreateService(ICoinMarketCapClient client) =>
        new(client, new FakeTimeProvider(), new CoinMarketCapServiceOptions());

    private static CoinPriceQuery Query(string[] coinIds, string[] currencies) =>
        new() { CoinIds = coinIds, VsCurrencies = currencies, SkipUnknownCoins = true };

    private static CoinPriceView ValueOf(ServiceResult<CoinPriceView> result)
    {
        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        return result.Value!;
    }

    private static string[] SlugsOf(string requestUri) => Uri.UnescapeDataString(QueryValue(requestUri, "slug")).Split(',');

    // Each known coin is priced at its numeric id in every currency.
    private static object Upstream(string requestUri)
    {
        var slugs = SlugsOf(requestUri);
        var currency = QueryValue(requestUri, "convert");
        return slugs.FirstOrDefault(slug => !KnownIds.ContainsKey(slug)) is { } unknown
            ? RejectedSlug(unknown)
            : Latest([.. slugs.Select(slug => Coin(slug, KnownIds[slug], Quote(currency, KnownIds[slug])))]);
    }

    private static CoinMarketCapResponse<IReadOnlyList<CoinMarketCapLatestQuote>> RejectedSlug(string slug) =>
        LatestFailure(HttpStatusCode.BadRequest, $"Invalid value for 'slug': '{slug}'");

    private static string Request(string currency, params string[] slugs) =>
        $"v3/cryptocurrency/quotes/latest?slug={string.Join(",", slugs)}&convert={currency}&skip_invalid=true";

    private static CurrencyAmount Amount(string currency, decimal amount) => new() { Currency = currency, Amount = amount };

    [Fact]
    public async Task Should_PriceKnownCoinsAndListUnknownOnesWithoutAmountsInQueryOrder_When_UnknownCoinsAreSkipped()
    {
        var client = new FakeCoinMarketCapClient(Upstream);

        var result = await CreateService(client).GetPricesAsync(Query(["bitcoin", "gone-1", "ethereum", "gone-2"], ["usd", "eur"]), CancellationToken.None);

        ValueOf(result).Coins.Should().BeEquivalentTo(
            [
                new CoinPrice { CoinId = "bitcoin", Amounts = [Amount("usd", 1), Amount("eur", 1)] },
                new CoinPrice { CoinId = "gone-1", Amounts = [] },
                new CoinPrice { CoinId = "ethereum", Amounts = [Amount("usd", 1027), Amount("eur", 1027)] },
                new CoinPrice { CoinId = "gone-2", Amounts = [] },
            ],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Should_DropEachRejectedSlugAndAskAgainThenAskOnlyForKnownCoins_When_UnknownCoinsAreSkipped()
    {
        var client = new FakeCoinMarketCapClient(Upstream);

        await CreateService(client).GetPricesAsync(Query(["bitcoin", "gone-1", "ethereum", "gone-2"], ["usd", "eur"]), CancellationToken.None);

        client.RequestUris.Should().Equal(
            Request("USD", "bitcoin", "gone-1", "ethereum", "gone-2"),
            Request("USD", "bitcoin", "ethereum", "gone-2"),
            Request("USD", "bitcoin", "ethereum"),
            Request("EUR", "bitcoin", "ethereum"));
    }

    [Fact]
    public async Task Should_ListEveryCoinWithoutAmountsAndStopCalling_When_NoCoinIsKnown()
    {
        var client = new FakeCoinMarketCapClient(Upstream);

        var result = await CreateService(client).GetPricesAsync(Query(["gone-1", "gone-2"], ["usd", "eur"]), CancellationToken.None);

        ValueOf(result).Coins.Should().BeEquivalentTo(
            [new CoinPrice { CoinId = "gone-1", Amounts = [] }, new CoinPrice { CoinId = "gone-2", Amounts = [] }],
            options => options.WithStrictOrdering());
        client.RequestUris.Should().Equal(Request("USD", "gone-1", "gone-2"), Request("USD", "gone-2"));
    }

    [Fact]
    public async Task Should_ListAnOverrideSlugIdWithoutAmountsAndAskOnlyForTheOthers_When_UnknownCoinsAreSkipped()
    {
        // `xrp` is the override slug of CoinGecko's `ripple`, so as an id it names no coin.
        var client = new FakeCoinMarketCapClient(Upstream);

        var result = await CreateService(client).GetPricesAsync(Query(["xrp", "bitcoin"], ["usd"]), CancellationToken.None);

        ValueOf(result).Coins.Should().BeEquivalentTo(
            [new CoinPrice { CoinId = "xrp", Amounts = [] }, new CoinPrice { CoinId = "bitcoin", Amounts = [Amount("usd", 1)] }],
            options => options.WithStrictOrdering());
        client.RequestUris.Should().Equal(Request("USD", "bitcoin"));
    }

    [Fact]
    public async Task Should_ListACoinMissingFromAnAnswerWithoutAmounts_When_UnknownCoinsAreSkipped()
    {
        var client = new FakeCoinMarketCapClient(_ => Latest(Coin("bitcoin", 1, Quote("USD", 1m))));

        var result = await CreateService(client).GetPricesAsync(Query(["bitcoin", "ethereum"], ["usd"]), CancellationToken.None);

        ValueOf(result).Coins.Should().BeEquivalentTo(
            [new CoinPrice { CoinId = "bitcoin", Amounts = [Amount("usd", 1)] }, new CoinPrice { CoinId = "ethereum", Amounts = [] }],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Should_DropRejectedSlugsFromTheSettlingCall_When_EveryCurrencyIsRejected()
    {
        var client = new FakeCoinMarketCapClient(requestUri =>
            QueryValue(requestUri, "convert") == "XYZ" ? RejectedCurrency("XYZ") : Upstream(requestUri));

        var result = await CreateService(client).GetPricesAsync(Query(["bitcoin", "gone-1"], ["xyz"]), CancellationToken.None);

        ValueOf(result).Coins.Should().BeEquivalentTo(
            [new CoinPrice { CoinId = "bitcoin", Amounts = [] }, new CoinPrice { CoinId = "gone-1", Amounts = [] }],
            options => options.WithStrictOrdering());
        client.RequestUris.Should().Equal(
            Request("XYZ", "bitcoin", "gone-1"),
            Request("USD", "bitcoin", "gone-1"),
            Request("USD", "bitcoin"));
    }

    [Theory]
    [InlineData("Invalid value for 'slug': 'not-asked-for'")]
    [InlineData("Invalid value for 'slug'")]
    public async Task Should_ReturnNotFoundAndStopCalling_When_ASlugRejectionNamesNoSlugThatWasAskedFor(string errorMessage)
    {
        var client = new FakeCoinMarketCapClient(_ => LatestFailure(HttpStatusCode.BadRequest, errorMessage));

        var result = await CreateService(client).GetPricesAsync(Query(["bitcoin", "ethereum"], ["usd"]), CancellationToken.None);

        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
        client.RequestUris.Should().ContainSingle();
    }

    [Fact]
    public async Task Should_PassTheCallersCancellationTokenToEveryRetriedCall_When_UnknownCoinsAreSkipped()
    {
        using var cancellationSource = new CancellationTokenSource();
        var client = new FakeCoinMarketCapClient(Upstream);

        await CreateService(client).GetPricesAsync(Query(["bitcoin", "gone-1"], ["usd"]), cancellationSource.Token);

        client.CancellationTokens.Should().Equal(cancellationSource.Token, cancellationSource.Token);
    }

    [Fact]
    public async Task Should_StillFailWithNotFound_When_UnknownCoinsAreNotSkipped()
    {
        var client = new FakeCoinMarketCapClient(Upstream);

        var result = await CreateService(client).GetPricesAsync(
            new CoinPriceQuery { CoinIds = ["bitcoin", "gone-1"], VsCurrencies = ["usd"] }, CancellationToken.None);

        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
        client.RequestUris.Should().ContainSingle();
    }
}

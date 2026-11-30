using System.Net;
using CryptoStuff.CoinGecko.UnitTests.TestSupport;
using CryptoStuff.Core;

namespace CryptoStuff.CoinGecko.UnitTests;

public class CryptocurrencyServiceTests
{
    [Fact]
    public async Task Should_ReturnMappedCoinPriceView_When_GetPricesAsyncSucceeds()
    {
        var matrix = new Dictionary<string, Dictionary<string, decimal>>
        {
            ["bitcoin"] = new() { ["usd"] = 50000m },
        };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin"], VsCurrencies = ["usd"] };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Coins.Should().ContainSingle(c => c.CoinId == "bitcoin");
    }

    [Fact]
    public async Task Should_ReturnMappedFailure_When_GetPricesAsyncResponseIsUnsuccessful()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Failure(HttpStatusCode.TooManyRequests));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin"], VsCurrencies = ["usd"] };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.RateLimited);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetPricesAsyncOmitsARequestedCoinId()
    {
        var matrix = new Dictionary<string, Dictionary<string, decimal>>();
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin"], VsCurrencies = ["usd"] };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ListAnOmittedCoinWithoutAmountsInQueryOrder_When_UnknownCoinsAreSkipped()
    {
        var matrix = new Dictionary<string, Dictionary<string, decimal>>
        {
            ["bitcoin"] = new() { ["usd"] = 50000m },
        };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["gone-coin", "bitcoin"], VsCurrencies = ["usd"], SkipUnknownCoins = true };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Coins.Should().BeEquivalentTo(
            [
                new CoinPrice { CoinId = "gone-coin", Amounts = [] },
                new CoinPrice { CoinId = "bitcoin", Amounts = [new CurrencyAmount { Currency = "usd", Amount = 50000m }] },
            ],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Should_ListEveryCoinWithoutAmounts_When_UnknownCoinsAreSkippedAndTheMatrixIsNull()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin", "ethereum"], VsCurrencies = ["usd"], SkipUnknownCoins = true };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Coins.Should().BeEquivalentTo(
            [new CoinPrice { CoinId = "bitcoin", Amounts = [] }, new CoinPrice { CoinId = "ethereum", Amounts = [] }],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetPricesAsyncAllRequestedCoinIdsAreMissing()
    {
        var matrix = new Dictionary<string, Dictionary<string, decimal>>();
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin", "ethereum"], VsCurrencies = ["usd"] };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetPricesAsyncSucceedsWithNullMatrixAndCoinIdsWereRequested()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin"], VsCurrencies = ["usd"] };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ReturnSuccessWithEmptyCoinsList_When_GetPricesAsyncCalledWithNoCoinIdsAndNullMatrix()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = [], VsCurrencies = ["usd"] };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Coins.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetPricesAsyncMatrixKeyCasingDiffersFromRequest()
    {
        var matrix = new Dictionary<string, Dictionary<string, decimal>>
        {
            ["Bitcoin"] = new() { ["usd"] = 50000m },
        };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin"], VsCurrencies = ["usd"] };

        var result = await service.GetPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ForwardCancellationToken_When_GetPricesAsyncCalled()
    {
        using var cts = new CancellationTokenSource();
        var matrix = new Dictionary<string, Dictionary<string, decimal>> { ["bitcoin"] = new() { ["usd"] = 1m } };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinPriceQuery { CoinIds = ["bitcoin"], VsCurrencies = ["usd"] };

        await service.GetPricesAsync(query, cts.Token);

        client.CapturedCancellationToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Should_ReturnMappedTokenPriceView_When_GetTokenPricesAsyncSucceeds()
    {
        var matrix = new Dictionary<string, Dictionary<string, decimal>>
        {
            ["0xaaa"] = new() { ["usd"] = 1m },
        };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new TokenPriceQuery { Platform = "ethereum", ContractAddresses = ["0xaaa"], VsCurrencies = ["usd"] };

        var result = await service.GetTokenPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Tokens.Should().ContainSingle(t => t.ContractAddress == "0xaaa");
    }

    [Fact]
    public async Task Should_ReturnMappedFailure_When_GetTokenPricesAsyncResponseIsUnsuccessful()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Failure(HttpStatusCode.NotFound));
        var service = new CryptocurrencyService(client);
        var query = new TokenPriceQuery { Platform = "ethereum", ContractAddresses = ["0xaaa"], VsCurrencies = ["usd"] };

        var result = await service.GetTokenPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetTokenPricesAsyncOmitsARequestedAddress()
    {
        var matrix = new Dictionary<string, Dictionary<string, decimal>>();
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new TokenPriceQuery { Platform = "ethereum", ContractAddresses = ["0xaaa"], VsCurrencies = ["usd"] };

        var result = await service.GetTokenPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetTokenPricesAsyncSucceedsWithNullMatrixAndAddressesWereRequested()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new TokenPriceQuery { Platform = "ethereum", ContractAddresses = ["0xaaa"], VsCurrencies = ["usd"] };

        var result = await service.GetTokenPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ReturnSuccessWithEmptyTokensList_When_GetTokenPricesAsyncCalledWithNoAddressesAndNullMatrix()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new TokenPriceQuery { Platform = "ethereum", ContractAddresses = [], VsCurrencies = ["usd"] };

        var result = await service.GetTokenPricesAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Tokens.Should().BeEmpty();
    }

    // The live run after Phase `8` found CoinGecko answering
    // `simple/token_price` with every EVM address lower-cased, however it was
    // asked for.
    private const string UsdcChecksummed = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48";
    private const string UsdcLowerCase = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48";

    private static Task<ServiceResult<TokenPriceView>> TokenPricesFromAsync(Dictionary<string, Dictionary<string, decimal>> matrix, params string[] contractAddresses)
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var query = new TokenPriceQuery { Platform = "ethereum", ContractAddresses = contractAddresses, VsCurrencies = ["usd"] };
        return new CryptocurrencyService(client).GetTokenPricesAsync(query, CancellationToken.None);
    }

    private static TokenPrice PricedToken(string contractAddress, decimal amount) =>
        new() { ContractAddress = contractAddress, Amounts = [new CurrencyAmount { Currency = "usd", Amount = amount }] };

    [Theory]
    [InlineData(UsdcChecksummed, UsdcLowerCase)]
    [InlineData("0xaaa", "0xAAA")]
    public async Task Should_PriceAnEvmAddressUnderTheAddressAsRequested_When_TheAnswerKeysItInAnotherCase(string requested, string answered)
    {
        var result = await TokenPricesFromAsync(new() { [answered] = new() { ["usd"] = 0.999m } }, requested);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Tokens.Should().BeEquivalentTo([PricedToken(requested, 0.999m)]);
    }

    [Fact]
    public async Task Should_PriceEachRequestedFormInQueryOrder_When_AnEvmAddressIsRequestedInTwoCases()
    {
        var result = await TokenPricesFromAsync(new() { [UsdcLowerCase] = new() { ["usd"] = 0.999m } }, UsdcChecksummed, UsdcLowerCase);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Tokens.Should().BeEquivalentTo(
            [PricedToken(UsdcChecksummed, 0.999m), PricedToken(UsdcLowerCase, 0.999m)],
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Should_UseTheExactlyMatchingKey_When_TheAnswerKeysAnEvmAddressInTwoCases()
    {
        var result = await TokenPricesFromAsync(
            new() { [UsdcLowerCase] = new() { ["usd"] = 1m }, [UsdcChecksummed] = new() { ["usd"] = 2m } },
            UsdcChecksummed);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Tokens.Should().BeEquivalentTo([PricedToken(UsdcChecksummed, 2m)]);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_ANonEvmAddressIsAnsweredInAnotherCase()
    {
        // Solana's base58 addresses are case-sensitive: in another case it is another address.
        const string SolanaUsdcMint = "EPjFWdd5AufqSSqeM2qN1xzybapC8G4wEGGkZwyTDt1v";

        var result = await TokenPricesFromAsync(new() { [SolanaUsdcMint.ToLowerInvariant()] = new() { ["usd"] = 1m } }, SolanaUsdcMint);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_AnAddressStartingWithUpperCase0XIsAnsweredInAnotherCase()
    {
        // An EVM address is written with a lower-case `0x`; one starting `0X`
        // is not taken for one, so it must match exactly, as
        // CoinMarketCap's contract resolver also requires.
        var result = await TokenPricesFromAsync(new() { [UsdcLowerCase] = new() { ["usd"] = 1m } }, "0X" + UsdcChecksummed[2..]);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ListTheTokenWithoutAmounts_When_TheAnswerKeysAnEvmAddressInAnotherCaseWithANullEntry()
    {
        // `!` is deliberate: upstream JSON can carry an explicit null entry
        // despite the matrix's non-nullable value type.
        var result = await TokenPricesFromAsync(new() { [UsdcLowerCase] = null! }, UsdcChecksummed);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Tokens.Should().BeEquivalentTo([new TokenPrice { ContractAddress = UsdcChecksummed, Amounts = [] }]);
    }

    [Fact]
    public async Task Should_ForwardCancellationToken_When_GetTokenPricesAsyncCalled()
    {
        using var cts = new CancellationTokenSource();
        var matrix = new Dictionary<string, Dictionary<string, decimal>> { ["0xaaa"] = new() { ["usd"] = 1m } };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<Dictionary<string, Dictionary<string, decimal>>>.Success(matrix, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new TokenPriceQuery { Platform = "ethereum", ContractAddresses = ["0xaaa"], VsCurrencies = ["usd"] };

        await service.GetTokenPricesAsync(query, cts.Token);

        client.CapturedCancellationToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Should_ReturnMappedCoinMarketChartView_When_GetMarketChartAsyncSucceeds()
    {
        var chart = new CoinGeckoMarketChart
        {
            Prices = [new CoinGeckoMarketChartPoint(1704067200000, 1m)],
            MarketCaps = [],
            TotalVolumes = [],
        };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoMarketChart>.Success(chart, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinMarketChartQuery { CoinId = "bitcoin", VsCurrency = "usd", Days = 1 };

        var result = await service.GetMarketChartAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Prices.Should().ContainSingle();
    }

    [Fact]
    public async Task Should_AskForAFullYear_When_DaysAreExactlyTheDemoPlansLimit()
    {
        var chart = new CoinGeckoMarketChart { Prices = [], MarketCaps = [], TotalVolumes = [] };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoMarketChart>.Success(chart, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinMarketChartQuery { CoinId = "bitcoin", VsCurrency = "usd", Days = 365 };

        var result = await service.GetMarketChartAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        client.CapturedRequestUri.Should().Contain("days=365");
    }

    [Fact]
    public async Task Should_FailAsAPlanRefusalWithNoCall_When_DaysExceedTheDemoPlansYearOfHistory()
    {
        var chart = new CoinGeckoMarketChart { Prices = [], MarketCaps = [], TotalVolumes = [] };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoMarketChart>.Success(chart, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinMarketChartQuery { CoinId = "bitcoin", VsCurrency = "usd", Days = 366 };

        var result = await service.GetMarketChartAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.UpstreamUnavailable);
        result.ErrorDetail.Should().Be("CoinGecko's demo plan serves at most 365 days of history.");
        client.CapturedRequestUri.Should().BeNull();
    }

    [Fact]
    public async Task Should_ReturnMappedFailure_When_GetMarketChartAsyncResponseIsUnsuccessful()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoMarketChart>.Timeout());
        var service = new CryptocurrencyService(client);
        var query = new CoinMarketChartQuery { CoinId = "bitcoin", VsCurrency = "usd", Days = 1 };

        var result = await service.GetMarketChartAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.RequestTimedOut);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetMarketChartAsyncSucceedsWithNullBody()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoMarketChart>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinMarketChartQuery { CoinId = "bitcoin", VsCurrency = "usd", Days = 1 };

        var result = await service.GetMarketChartAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ForwardCancellationToken_When_GetMarketChartAsyncCalled()
    {
        using var cts = new CancellationTokenSource();
        var chart = new CoinGeckoMarketChart { Prices = [], MarketCaps = [], TotalVolumes = [] };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoMarketChart>.Success(chart, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinMarketChartQuery { CoinId = "bitcoin", VsCurrency = "usd", Days = 1 };

        await service.GetMarketChartAsync(query, cts.Token);

        client.CapturedCancellationToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Should_ReturnMappedCoinView_When_GetCoinAsyncSucceeds()
    {
        var coin = new CoinGeckoCoin { Id = "bitcoin", Symbol = "btc", Name = "Bitcoin", Image = new CoinGeckoImage() };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoin>.Success(coin, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinQuery { CoinId = "bitcoin" };

        var result = await service.GetCoinAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Id.Should().Be("bitcoin");
    }

    [Fact]
    public async Task Should_ReturnMappedFailure_When_GetCoinAsyncResponseIsUnsuccessful()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoin>.Failure(HttpStatusCode.InternalServerError));
        var service = new CryptocurrencyService(client);
        var query = new CoinQuery { CoinId = "bitcoin" };

        var result = await service.GetCoinAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.UpstreamUnavailable);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetCoinAsyncSucceedsWithNullBody()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoin>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinQuery { CoinId = "bitcoin" };

        var result = await service.GetCoinAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ForwardCancellationToken_When_GetCoinAsyncCalled()
    {
        using var cts = new CancellationTokenSource();
        var coin = new CoinGeckoCoin { Id = "bitcoin", Symbol = "btc", Name = "Bitcoin", Image = new CoinGeckoImage() };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoin>.Success(coin, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinQuery { CoinId = "bitcoin" };

        await service.GetCoinAsync(query, cts.Token);

        client.CapturedCancellationToken.Should().Be(cts.Token);
    }

    [Fact]
    public async Task Should_ReturnMappedCoinDeveloperDataView_When_GetDeveloperDataAsyncSucceeds()
    {
        var history = new CoinGeckoCoinHistory
        {
            Id = "bitcoin",
            Symbol = "btc",
            Name = "Bitcoin",
            DeveloperData = new CoinGeckoDeveloperData { Stars = 70000 },
        };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Success(history, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        var result = await service.GetDeveloperDataAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // `!` is safe: the assertion above fails the test unless the result
        // succeeded, and a successful result always carries its value.
        result.Value!.Id.Should().Be("bitcoin");
        result.Value.Stars.Should().Be(70000);
    }

    [Fact]
    public async Task Should_ReturnFailureWithUnsupportedNamingCoinGecko_When_TheHistoryHasNoDeveloperData()
    {
        var history = new CoinGeckoCoinHistory { Id = "bitcoin", Symbol = "btc", Name = "Bitcoin", DeveloperData = null };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Success(history, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        var result = await service.GetDeveloperDataAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.Unsupported);
        result.ErrorDetail.Should().Be("CoinGecko returned no developer data.");
    }

    public static TheoryData<CoinGeckoDeveloperData> EmptyDeveloperData =>
    [
        new CoinGeckoDeveloperData(),
        new CoinGeckoDeveloperData { CodeChurnLast4Weeks = new CoinGeckoCodeChurn() },
    ];

    [Theory]
    [MemberData(nameof(EmptyDeveloperData))]
    public async Task Should_ReturnFailureWithUnsupportedNamingCoinGecko_When_TheHistoryHasEmptyDeveloperData(CoinGeckoDeveloperData developerData)
    {
        var history = new CoinGeckoCoinHistory { Id = "bitcoin", Symbol = "btc", Name = "Bitcoin", DeveloperData = developerData };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Success(history, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        var result = await service.GetDeveloperDataAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.Unsupported);
        result.ErrorDetail.Should().Be("CoinGecko returned no developer data.");
    }

    public static TheoryData<CoinGeckoDeveloperData> DeveloperDataWithOneField =>
    [
        new CoinGeckoDeveloperData { Forks = 0 },
        new CoinGeckoDeveloperData { Stars = 1 },
        new CoinGeckoDeveloperData { Subscribers = 2 },
        new CoinGeckoDeveloperData { TotalIssues = 3 },
        new CoinGeckoDeveloperData { ClosedIssues = 4 },
        new CoinGeckoDeveloperData { PullRequestsMerged = 5 },
        new CoinGeckoDeveloperData { PullRequestContributors = 6 },
        new CoinGeckoDeveloperData { CommitCount4Weeks = 12 },
        new CoinGeckoDeveloperData { CodeChurnLast4Weeks = new CoinGeckoCodeChurn { Additions = 30 } },
        new CoinGeckoDeveloperData { CodeChurnLast4Weeks = new CoinGeckoCodeChurn { Deletions = 4 } },
    ];

    [Theory]
    [MemberData(nameof(DeveloperDataWithOneField))]
    public async Task Should_ReturnTheDeveloperData_When_AnyOneOfItsFieldsIsPresent(CoinGeckoDeveloperData developerData)
    {
        var history = new CoinGeckoCoinHistory { Id = "bitcoin", Symbol = "btc", Name = "Bitcoin", DeveloperData = developerData };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Success(history, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        var result = await service.GetDeveloperDataAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Should_ReturnMappedFailure_When_GetDeveloperDataAsyncResponseIsUnsuccessful()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Failure(HttpStatusCode.NotFound));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        var result = await service.GetDeveloperDataAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_ReturnFailureWithNotFound_When_GetDeveloperDataAsyncSucceedsWithNullBody()
    {
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Success(null, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        var result = await service.GetDeveloperDataAsync(query, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be(ServiceErrorCode.NotFound);
    }

    [Fact]
    public async Task Should_PassDateVerbatimToClient_When_GetDeveloperDataAsyncCalled()
    {
        var history = new CoinGeckoCoinHistory { Id = "bitcoin", Symbol = "btc", Name = "Bitcoin" };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Success(history, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        await service.GetDeveloperDataAsync(query, CancellationToken.None);

        client.CapturedRequestUri.Should().Contain("date=01-01-2024");
    }

    [Fact]
    public async Task Should_ForwardCancellationToken_When_GetDeveloperDataAsyncCalled()
    {
        using var cts = new CancellationTokenSource();
        var history = new CoinGeckoCoinHistory { Id = "bitcoin", Symbol = "btc", Name = "Bitcoin" };
        var client = new FakeCoinGeckoClient(CoinGeckoResponse<CoinGeckoCoinHistory>.Success(history, HttpStatusCode.OK));
        var service = new CryptocurrencyService(client);
        var query = new CoinDeveloperDataQuery { CoinId = "bitcoin", Date = "01-01-2024" };

        await service.GetDeveloperDataAsync(query, cts.Token);

        client.CapturedCancellationToken.Should().Be(cts.Token);
    }
}

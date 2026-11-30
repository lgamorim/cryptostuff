using System.Net;
using System.Text;
using CryptoStuff.CoinGecko;
using CryptoStuff.CoinMarketCap;
using CryptoStuff.Composition.UnitTests.TestSupport;
using CryptoStuff.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Composition.UnitTests;

/// <summary>
/// Checks how <see cref="CryptoStuffServiceCollectionExtensions.AddCryptoStuff"/>
/// picks the market data provider from <c>MarketData:Provider</c>: which
/// undecorated service and typed client it registers, which provider's key it
/// demands, and how it reads CoinMarketCap's detail currencies.
/// </summary>
public sealed class MarketDataProviderRegistrationTests
{
    private const string CoinGeckoApiKey = "coingecko-test-key";
    private const string CoinMarketCapApiKey = "coinmarketcap-test-key";

    private static IConfiguration BuildConfiguration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static IConfiguration CoinMarketCapConfiguration(string? detailCurrencies = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["MarketData:Provider"] = "coinmarketcap",
            ["CoinMarketCap:ApiKey"] = CoinMarketCapApiKey,
        };
        if (detailCurrencies is not null)
        {
            values["CoinMarketCap:DetailCurrencies"] = detailCurrencies;
        }

        return BuildConfiguration(values);
    }

    [Theory]
    [InlineData("coingecko")]
    [InlineData("CoinGecko")]
    [InlineData(" coingecko ")]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_RegisterCoinGeckoServiceBehindTheDecorators_When_ProviderIsCoinGeckoOrBlank(string provider)
    {
        var services = new ServiceCollection();
        services.AddCryptoStuff(BuildConfiguration(new()
        {
            ["MarketData:Provider"] = provider,
            ["CoinGecko:ApiKey"] = CoinGeckoApiKey,
        }));
        using var serviceProvider = services.BuildServiceProvider();

        var undecorated = serviceProvider.GetRequiredKeyedService<ICryptocurrencyService>(
            CryptoStuffServiceCollectionExtensions.CryptocurrencyServiceKey);
        var decorated = serviceProvider.GetRequiredService<ICryptocurrencyService>();

        undecorated.Should().BeOfType<CryptocurrencyService>();
        decorated.Should().BeOfType<CachingCryptocurrencyService>();
    }

    [Theory]
    [InlineData("coinmarketcap")]
    [InlineData("CoinMarketCap")]
    [InlineData(" coinmarketcap ")]
    public void Should_RegisterCoinMarketCapServiceBehindTheDecorators_When_ProviderIsCoinMarketCap(string provider)
    {
        var services = new ServiceCollection();
        services.AddCryptoStuff(BuildConfiguration(new()
        {
            ["MarketData:Provider"] = provider,
            ["CoinMarketCap:ApiKey"] = CoinMarketCapApiKey,
        }));
        using var serviceProvider = services.BuildServiceProvider();

        var undecorated = serviceProvider.GetRequiredKeyedService<ICryptocurrencyService>(
            CryptoStuffServiceCollectionExtensions.CryptocurrencyServiceKey);
        var decorated = serviceProvider.GetRequiredService<ICryptocurrencyService>();

        undecorated.Should().BeOfType<CoinMarketCapCryptocurrencyService>();
        decorated.Should().BeOfType<CachingCryptocurrencyService>();
    }

    [Theory]
    [InlineData("binance")]
    [InlineData("coin gecko")]
    public void Should_ThrowListingTheAcceptedValuesBeforeRegisteringAnything_When_ProviderIsUnknown(string provider)
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(new()
        {
            ["MarketData:Provider"] = provider,
            ["CoinGecko:ApiKey"] = CoinGeckoApiKey,
            ["CoinMarketCap:ApiKey"] = CoinMarketCapApiKey,
        });

        var act = () => services.AddCryptoStuff(configuration);

        act.Should().Throw<InvalidOperationException>().WithMessage(
            $"MarketData:Provider is set to '{provider}', which is not a supported market data provider. "
            + "Set it to one of: coingecko, coinmarketcap, or remove it to use coingecko.");
        services.Should().BeEmpty();
    }

    [Fact]
    public void Should_NotDemandTheCoinGeckoKey_When_CoinMarketCapIsSelected()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCryptoStuff(CoinMarketCapConfiguration());

        act.Should().NotThrow();
    }

    [Fact]
    public void Should_NotDemandTheCoinMarketCapKey_When_CoinGeckoIsSelected()
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(new()
        {
            ["MarketData:Provider"] = "coingecko",
            ["CoinGecko:ApiKey"] = CoinGeckoApiKey,
        });

        var act = () => services.AddCryptoStuff(configuration);

        act.Should().NotThrow();
    }

    [Fact]
    public void Should_DemandTheCoinGeckoKey_When_CoinGeckoIsSelectedAndOnlyTheCoinMarketCapKeyIsSet()
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(new() { ["CoinMarketCap:ApiKey"] = CoinMarketCapApiKey });

        var act = () => services.AddCryptoStuff(configuration);

        act.Should().Throw<InvalidOperationException>().WithMessage("CoinGecko API key is missing.*");
        services.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Should_ThrowExactMessageBeforeRegisteringAnything_When_CoinMarketCapIsSelectedAndItsKeyIsMissing(string? apiKey)
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(new()
        {
            ["MarketData:Provider"] = "coinmarketcap",
            ["CoinGecko:ApiKey"] = CoinGeckoApiKey,
            ["CoinMarketCap:ApiKey"] = apiKey,
        });

        var act = () => services.AddCryptoStuff(configuration);

        act.Should().Throw<InvalidOperationException>().WithMessage(
            "CoinMarketCap API key is missing. Set it locally by running "
            + "'dotnet user-secrets set CoinMarketCap:ApiKey <your-api-key>' from the host "
            + "project directory, or set the CoinMarketCap__ApiKey environment variable in "
            + "deployment.");
        services.Should().BeEmpty();
    }

    [Fact]
    public void Should_ResolveICoinMarketCapClientAsCoinMarketCapClient_When_CoinMarketCapIsSelected()
    {
        var services = new ServiceCollection();
        services.AddCryptoStuff(CoinMarketCapConfiguration());
        using var serviceProvider = services.BuildServiceProvider();

        var client = serviceProvider.GetRequiredService<ICoinMarketCapClient>();

        client.Should().BeOfType<CoinMarketCapClient>();
    }

    [Fact]
    public void Should_NotRegisterTheCoinGeckoClient_When_CoinMarketCapIsSelected()
    {
        var services = new ServiceCollection();
        services.AddCryptoStuff(CoinMarketCapConfiguration());
        using var serviceProvider = services.BuildServiceProvider();

        serviceProvider.GetService<ICoinGeckoClient>().Should().BeNull();
    }

    [Fact]
    public void Should_ApplyBaseAddressKeyAndTimeout_When_CoinMarketCapHttpClientCreated()
    {
        var services = new ServiceCollection();
        services.AddCryptoStuff(CoinMarketCapConfiguration());
        using var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<IHttpClientFactory>();

        var httpClient = factory.CreateClient(CryptoStuffServiceCollectionExtensions.CoinMarketCapHttpClientName);

        httpClient.BaseAddress.Should().Be(new Uri(CoinMarketCapClientOptions.DefaultBaseAddress));
        httpClient.DefaultRequestHeaders.GetValues(CoinMarketCapClientOptions.ApiKeyHeaderName)
            .Should().ContainSingle().Which.Should().Be(CoinMarketCapApiKey);
        httpClient.Timeout.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Should_IncludeRateLimitRetryHandlerInPipeline_When_CoinMarketCapHttpMessageHandlerCreated()
    {
        var services = new ServiceCollection();
        services.AddCryptoStuff(CoinMarketCapConfiguration());
        using var serviceProvider = services.BuildServiceProvider();
        var factory = serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>();

        var handler = factory.CreateHandler(CryptoStuffServiceCollectionExtensions.CoinMarketCapHttpClientName);

        ContainsRateLimitRetryHandler(handler).Should().BeTrue();
    }

    [Theory]
    [InlineData(null, new[] { "USD" })]
    [InlineData("", new[] { "USD" })]
    [InlineData("   ", new[] { "USD" })]
    [InlineData("eur", new[] { "EUR" })]
    [InlineData("usd,eur", new[] { "USD", "EUR" })]
    [InlineData(" usd , eur ", new[] { "USD", "EUR" })]
    public async Task Should_QuoteCoinDetailInTheConfiguredCurrencies_When_CoinMarketCapIsSelected(
        string? detailCurrencies, string[] expectedConverts)
    {
        // Each currency is answered as one CoinMarketCap rejects, so the read
        // asks for every one, then settles in USD, whose 404 ends the call.
        var answers = expectedConverts
            .Select(currency => (Func<HttpResponseMessage>)(() => RejectedCurrency(currency)))
            .Append(() => new HttpResponseMessage(HttpStatusCode.NotFound))
            .ToArray();
        var primaryHandler = SequencedHttpMessageHandler.ReturningInOrder(answers);
        var services = new ServiceCollection();
        services.AddCryptoStuff(CoinMarketCapConfiguration(detailCurrencies));
        services.AddHttpClient(CryptoStuffServiceCollectionExtensions.CoinMarketCapHttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => primaryHandler);
        using var serviceProvider = services.BuildServiceProvider();
        var service = serviceProvider.GetRequiredService<ICryptocurrencyService>();

        await service.GetCoinAsync(new CoinQuery { CoinId = "bitcoin" }, CancellationToken.None);

        // `!` is safe: HttpClient gives every request it sends an absolute
        // URI, built from its base address and the client's relative one.
        primaryHandler.Requests.Select(request => ConvertOf(request.RequestUri!))
            .Should().Equal([.. expectedConverts, "USD"]);
    }

    [Theory]
    [InlineData("usd,,eur")]
    [InlineData("usd,")]
    [InlineData(",")]
    [InlineData("usd, ,eur")]
    public void Should_ThrowBeforeRegisteringAnything_When_DetailCurrenciesHaveABlankEntry(string detailCurrencies)
    {
        var services = new ServiceCollection();
        var configuration = CoinMarketCapConfiguration(detailCurrencies);

        var act = () => services.AddCryptoStuff(configuration);

        act.Should().Throw<InvalidOperationException>().WithMessage(
            $"CoinMarketCap:DetailCurrencies is set to '{detailCurrencies}', which has a blank entry. "
            + "Set it to a comma-separated list of currency codes, such as 'usd,eur', or remove it to quote "
            + "coin detail in usd alone.");
        services.Should().BeEmpty();
    }

    [Fact]
    public void Should_IgnoreDetailCurrencies_When_CoinGeckoIsSelected()
    {
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(new()
        {
            ["CoinGecko:ApiKey"] = CoinGeckoApiKey,
            ["CoinMarketCap:DetailCurrencies"] = "usd,,eur",
        });

        var act = () => services.AddCryptoStuff(configuration);

        act.Should().NotThrow();
    }

    private static HttpResponseMessage RejectedCurrency(string currency) => new(HttpStatusCode.BadRequest)
    {
        Content = new StringContent(
            $$$"""{"status":{"error_code":400,"error_message":"Invalid value for 'convert': '{{{currency}}}'"}}""",
            Encoding.UTF8,
            "application/json"),
    };

    private static string ConvertOf(Uri requestUri) =>
        requestUri.Query.TrimStart('?').Split('&')
            .Select(pair => pair.Split('=', 2))
            .Single(pair => pair[0] == "convert")[1];

    private static bool ContainsRateLimitRetryHandler(HttpMessageHandler handler)
    {
        var current = handler;
        while (current is DelegatingHandler delegatingHandler)
        {
            if (delegatingHandler is RateLimitRetryHandler)
            {
                return true;
            }

            current = delegatingHandler.InnerHandler;
        }

        return false;
    }
}

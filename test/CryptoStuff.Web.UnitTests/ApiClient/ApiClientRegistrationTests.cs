using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.ApiClient.MarketData;
using CryptoStuff.Web.ApiClient.Portfolios;
using CryptoStuff.Web.ApiClient.Watchlists;
using CryptoStuff.Web.UnitTests.TestSupport;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CryptoStuff.Web.UnitTests.ApiClient;

/// <summary>The clients as the web host registers them, each reaching the API with the configured address and key.</summary>
public class ApiClientRegistrationTests
{
    private const string ApiKey = "made-up-key";

    private readonly CollectingLoggerProvider _logs = new();

    [Theory]
    [InlineData("http://api.test", "http://api.test/")]
    [InlineData("http://proxy.test/api", "http://proxy.test/api/")]
    [InlineData("http://proxy.test/api/", "http://proxy.test/api/")]
    public async Task Should_SendEveryClientsRequestsBeneathTheBaseAddressWithTheKey_When_Registered(string baseAddress, string root)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var api = FakeApi.Answering(HttpStatusCode.OK);
        await using var services = Register(api, baseAddress);

        await services.GetRequiredService<MarketDataClient>().GetCoinAsync("bitcoin", cancellationToken);
        await services.GetRequiredService<WatchlistClient>().ListAsync(cancellationToken);
        await services.GetRequiredService<PortfolioClient>().GetAsync(1, cancellationToken);
        await services.GetRequiredService<AlertClient>().CheckAsync(cancellationToken);

        api.Requests.Select(request => request.Address).Should().Equal(
            $"{root}coins/bitcoin", $"{root}watchlists", $"{root}portfolios/1", $"{root}alerts/check");
        api.Requests.Select(request => request.Headers.GetValueOrDefault("X-Api-Key")).Should().OnlyContain(key => key == ApiKey);
    }

    [Fact]
    public async Task Should_NotWriteTheKeyToALog_When_RequestsSucceedAndFail()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var echo = $$"""{"detail":"{{ApiKey}}"}""";

        foreach (var api in new[]
        {
            FakeApi.Answering(HttpStatusCode.OK, "[]"),
            FakeApi.AnsweringProblem(HttpStatusCode.InternalServerError, echo),
            FakeApi.Failing(new HttpRequestException("Connection refused.")),
        })
        {
            await using var services = Register(api, "http://api.test");
            await services.GetRequiredService<WatchlistClient>().ListAsync(cancellationToken);
        }

        _logs.Entries.Should().Contain(entry => entry.Contains("X-Api-Key"), "the headers are logged, at the lowest level");
        _logs.Entries.Should().NotContain(entry => entry.Contains(ApiKey));
    }

    private ServiceProvider Register(FakeApi api, string baseAddress)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CryptoStuffApi:BaseAddress"] = baseAddress,
                ["CryptoStuffApi:ApiKey"] = ApiKey,
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(_logs).SetMinimumLevel(LogLevel.Trace));
        services.AddCryptoStuffApiClient(configuration);
        services.AddHttpClient(ApiClientServiceCollectionExtensions.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => api);
        return services.BuildServiceProvider();
    }
}

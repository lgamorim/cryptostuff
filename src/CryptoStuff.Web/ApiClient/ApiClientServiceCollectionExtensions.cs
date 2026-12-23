using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.ApiClient.MarketData;
using CryptoStuff.Web.ApiClient.Portfolios;
using CryptoStuff.Web.ApiClient.Watchlists;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CryptoStuff.Web.ApiClient;

/// <summary>Registers the clients of the REST API, the only thing this app calls.</summary>
public static class ApiClientServiceCollectionExtensions
{
    /// <summary>The named <see cref="HttpClient"/> every request to the API goes through.</summary>
    public const string HttpClientName = "CryptoStuffApi";

    private const string ApiKeyHeader = "X-Api-Key";

    /// <summary>Registers one client per group of the API's routes, all sharing its address and key.</summary>
    /// <exception cref="InvalidOperationException">
    /// <c>CryptoStuffApi:BaseAddress</c> or <c>CryptoStuffApi:ApiKey</c> is missing or unusable.
    /// </exception>
    public static IServiceCollection AddCryptoStuffApiClient(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = ApiSettings.Read(configuration);
        services
            .AddHttpClient(HttpClientName, httpClient =>
            {
                httpClient.BaseAddress = settings.BaseAddress;
                httpClient.DefaultRequestHeaders.Add(ApiKeyHeader, settings.ApiKey);
            })

            // Following a redirect would send the key on to wherever it points.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .AddTypedClient<ApiConnection>()
            .AddTypedClient<ApiReadinessProbe>();
        services.TryAddSingleton(TimeProvider.System);
        return services
            .AddTransient<MarketDataClient>()
            .AddTransient<WatchlistClient>()
            .AddTransient<PortfolioClient>()
            .AddTransient<AlertClient>();
    }
}

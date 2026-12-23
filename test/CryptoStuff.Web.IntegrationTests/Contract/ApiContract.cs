using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.ApiClient.MarketData;
using CryptoStuff.Web.ApiClient.Portfolios;
using CryptoStuff.Web.ApiClient.Watchlists;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Web.IntegrationTests.Contract;

/// <summary>
/// The web host's own clients, registered as it registers them, over the real
/// API. One pair of hosts serves a whole test class, whose tests xunit runs
/// one at a time, so each works on records of its own.
/// </summary>
public sealed class ApiContract : IAsyncLifetime
{
    private readonly CryptoStuffApiFactory _api = new();
    private WebApplicationFactory<Program>? _web;

    /// <summary>The market data routes' client.</summary>
    public MarketDataClient MarketData => Get<MarketDataClient>();

    /// <summary>The watchlist routes' client.</summary>
    public WatchlistClient Watchlists => Get<WatchlistClient>();

    /// <summary>The portfolio routes' client.</summary>
    public PortfolioClient Portfolios => Get<PortfolioClient>();

    /// <summary>The alert routes' client.</summary>
    public AlertClient Alerts => Get<AlertClient>();

    /// <summary>The status line's probe.</summary>
    public ApiReadinessProbe Readiness => Get<ApiReadinessProbe>();

    /// <summary>Every request the API answered so far, by the route it ran.</summary>
    public IReadOnlyCollection<string> RoutesRun => _api.RoutesRun;

    /// <summary>Every route the API maps.</summary>
    public IReadOnlyList<string> RoutesMapped => _api.RoutesMapped;

    /// <summary>A web host over the same API, but sending it another key.</summary>
    public WebApplicationFactory<Program> CreateWebHostWithKey(string apiKey) => _api.CreateWebHost(("CryptoStuffApi:ApiKey", apiKey));

    /// <summary>A web host over the same API, but looking for it at another address.</summary>
    public WebApplicationFactory<Program> CreateWebHostAt(string baseAddress) => _api.CreateWebHost(("CryptoStuffApi:BaseAddress", baseAddress));

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        _web = _api.CreateWebHost();
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_web is not null)
        {
            await _web.DisposeAsync();
        }

        await _api.DisposeAsync();
    }

    // `!` is safe: xunit awaits InitializeAsync before any test runs.
    private TClient Get<TClient>()
        where TClient : notnull => _web!.Services.GetRequiredService<TClient>();
}

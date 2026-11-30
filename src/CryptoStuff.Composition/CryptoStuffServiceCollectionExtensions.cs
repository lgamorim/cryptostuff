using System.Diagnostics.Metrics;
using System.Globalization;
using CryptoStuff.CoinGecko;
using CryptoStuff.CoinMarketCap;
using CryptoStuff.Core;
using CryptoStuff.Core.Alerts;
using CryptoStuff.Core.Portfolios;
using CryptoStuff.Core.Watchlists;
using CryptoStuff.Persistence;
using CryptoStuff.Persistence.Alerts;
using CryptoStuff.Persistence.Portfolios;
using CryptoStuff.Persistence.Watchlists;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CryptoStuff.Composition;

/// <summary>
/// Registers everything <c>CryptoStuff</c> needs to serve cryptocurrency data:
/// the <see cref="ICryptocurrencyService"/> backed by the market data provider
/// <c>MarketData:Provider</c> selects (CoinGecko or CoinMarketCap), wrapped in its
/// negative-price guard and then its caching decorator, wired to that provider's
/// <see cref="HttpClient"/> with the rate-limit retry handler attached, and the
/// scoped SQLite-backed features over <see cref="CryptoStuffDbContext"/>.
/// </summary>
public static class CryptoStuffServiceCollectionExtensions
{
    /// <summary>The named <see cref="HttpClient"/> registered for CoinGecko requests when CoinGecko is the selected provider.</summary>
    public const string CoinGeckoHttpClientName = "CoinGecko";

    /// <summary>The named <see cref="HttpClient"/> registered for CoinMarketCap requests when CoinMarketCap is the selected provider.</summary>
    public const string CoinMarketCapHttpClientName = "CoinMarketCap";

    /// <summary>The service key under which the undecorated <see cref="ICryptocurrencyService"/> is registered.</summary>
    public const string CryptocurrencyServiceKey = "undecorated";

    private const int MaxRetryAttempts = 3;
    private const int DefaultCacheSeconds = 300;
    private const int DefaultEvaluationSeconds = 60;

    // The longest whole-second period a PeriodicTimer accepts: its limit is
    // 4294967294 ms, and a longer one would only fail once the host started.
    private const int MaxEvaluationSeconds = 4294967;

    private static readonly TimeSpan ConstantBackoff = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan HttpClientTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Registers <see cref="ICryptocurrencyService"/> and its dependencies as
    /// singletons, <see cref="TimeProvider.System"/> as the singleton
    /// <see cref="TimeProvider"/> unless one is already registered, and
    /// <see cref="CryptoStuffDbContext"/>,
    /// <see cref="IWatchlistRepository"/>, <see cref="IWatchlistService"/>,
    /// <see cref="IPortfolioRepository"/>, <see cref="IPortfolioService"/>,
    /// <see cref="IAlertRepository"/>, <see cref="IAlertService"/>, and
    /// <see cref="IAlertEvaluator"/> as scoped. The provider is
    /// <c>MarketData:Provider</c>'s, <c>coingecko</c> or <c>coinmarketcap</c>
    /// in any case, or CoinGecko when it is absent or blank; only its own
    /// settings are read. The selected provider's client, the
    /// rate-limit retry handler and the caching decorator record their
    /// upstream-call metrics on the container's <see cref="IMeterFactory"/>,
    /// which <c>AddHttpClient</c> registers when nothing has. The database is
    /// located by <see cref="DatabaseConnectionString.Resolve"/>; nothing here
    /// opens it.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// <c>MarketData:Provider</c> names no supported provider, the selected
    /// provider's key (<c>CoinGecko:ApiKey</c> or <c>CoinMarketCap:ApiKey</c>)
    /// is missing or blank, CoinMarketCap is selected and
    /// <c>CoinMarketCap:DetailCurrencies</c> has a blank entry,
    /// <c>MarketData:CacheSeconds</c>
    /// is present and non-blank but not a positive whole number, the renamed
    /// <c>CoinGecko:CacheSeconds</c> is still present, or the database
    /// connection string cannot be resolved.
    /// </exception>
    public static IServiceCollection AddCryptoStuff(this IServiceCollection services, IConfiguration configuration)
    {
        var addMarketDataProvider = ReadMarketDataProvider(configuration);
        var cacheDuration = ReadCacheDuration(configuration);
        var connectionString = DatabaseConnectionString.Resolve(
            configuration,
            // DoNotVerify: the folder may not exist yet on a fresh machine, and
            // migrating creates the database's directory anyway.
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify));

        // The selected provider's undecorated service is registered as a
        // singleton, keyed so CachingCryptocurrencyService below can resolve it
        // by key. Both must be singletons for the cache to be useful across
        // calls — a scoped/transient CachingCryptocurrencyService would create a
        // fresh, empty cache on every resolution. CachingCryptocurrencyService's
        // constructor (already reviewed in milestone 3.4) takes the inner
        // service directly rather than a factory, so there's no seam to resolve
        // a fresh inner service per call without changing that type.
        addMarketDataProvider(services);

        // NegativePriceGuard sits inside the cache, so nothing the cache keeps
        // has skipped it. The two cover different operations today (the guard
        // filters prices and token prices; the cache holds coin detail and
        // developer data), and the guard has no state to keep.
        services.AddSingleton<ICryptocurrencyService>(sp =>
            new CachingCryptocurrencyService(
                new NegativePriceGuard(sp.GetRequiredKeyedService<ICryptocurrencyService>(CryptocurrencyServiceKey)),
                cacheDuration,
                meterFactory: sp.GetRequiredService<IMeterFactory>()));

        // The clock the portfolio rules read. TryAdd leaves one a host or a
        // test registered first in place.
        services.TryAddSingleton(TimeProvider.System);

        services.AddDbContext<CryptoStuffDbContext>(dbContextOptions => dbContextOptions.UseSqlite(connectionString));
        services.AddScoped<IWatchlistRepository, WatchlistRepository>();
        services.AddScoped<IWatchlistService, WatchlistService>();
        services.AddScoped<IPortfolioRepository, PortfolioRepository>();
        services.AddScoped<IPortfolioService, PortfolioService>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IAlertEvaluator, AlertEvaluator>();

        return services;
    }

    /// <summary>
    /// Registers the singleton <see cref="AlertEvaluationSchedule"/> the API
    /// host's background alert evaluation runs on: every
    /// <c>Alerts:EvaluationSeconds</c> seconds, or every 60 when that is absent
    /// or blank. Only the API host evaluates in the background, so only it
    /// calls this; the CLI never reads the setting.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// <c>Alerts:EvaluationSeconds</c> is present and non-blank but not a whole
    /// number from 1 to 4294967, the longest period a <see cref="PeriodicTimer"/> accepts.
    /// </exception>
    public static IServiceCollection AddAlertEvaluationSchedule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(new AlertEvaluationSchedule { Interval = ReadEvaluationInterval(configuration) });
        return services;
    }

    /// <summary>
    /// Reads <c>MarketData:Provider</c> and the selected provider's own
    /// settings, and returns what registers that provider's typed client and
    /// undecorated service, so every setting is checked before anything is
    /// registered.
    /// </summary>
    private static Action<IServiceCollection> ReadMarketDataProvider(IConfiguration configuration)
    {
        var provider = configuration["MarketData:Provider"];
        var selected = string.IsNullOrWhiteSpace(provider) ? CoinGeckoClient.ProviderName : provider.Trim();
        if (string.Equals(selected, CoinGeckoClient.ProviderName, StringComparison.OrdinalIgnoreCase))
        {
            return ReadCoinGecko(configuration);
        }

        if (string.Equals(selected, CoinMarketCapClient.ProviderName, StringComparison.OrdinalIgnoreCase))
        {
            return ReadCoinMarketCap(configuration);
        }

        throw new InvalidOperationException(
            $"MarketData:Provider is set to '{provider}', which is not a supported market data provider. "
            + $"Set it to one of: {CoinGeckoClient.ProviderName}, {CoinMarketCapClient.ProviderName}, "
            + $"or remove it to use {CoinGeckoClient.ProviderName}.");
    }

    private static Action<IServiceCollection> ReadCoinGecko(IConfiguration configuration)
    {
        var options = new CoinGeckoClientOptions { ApiKey = ReadApiKey(configuration, "CoinGecko") };
        return services =>
        {
            AddMarketDataHttpClient<ICoinGeckoClient, CoinGeckoClient>(
                services, CoinGeckoHttpClientName, CoinGeckoClient.ProviderName, options.ApplyTo);
            services.AddKeyedSingleton<ICryptocurrencyService, CryptocurrencyService>(CryptocurrencyServiceKey);
        };
    }

    private static Action<IServiceCollection> ReadCoinMarketCap(IConfiguration configuration)
    {
        var options = new CoinMarketCapClientOptions { ApiKey = ReadApiKey(configuration, "CoinMarketCap") };
        var serviceOptions = new CoinMarketCapServiceOptions { DetailCurrencies = ReadDetailCurrencies(configuration) };
        return services =>
        {
            AddMarketDataHttpClient<ICoinMarketCapClient, CoinMarketCapClient>(
                services, CoinMarketCapHttpClientName, CoinMarketCapClient.ProviderName, options.ApplyTo);
            services.AddKeyedSingleton<ICryptocurrencyService>(CryptocurrencyServiceKey, (sp, _) =>
                new CoinMarketCapCryptocurrencyService(
                    sp.GetRequiredService<ICoinMarketCapClient>(),
                    sp.GetRequiredService<TimeProvider>(),
                    serviceOptions));
        };
    }

    private static void AddMarketDataHttpClient<TClient, TImplementation>(
        IServiceCollection services,
        string httpClientName,
        string providerName,
        Action<HttpClient> applyOptions)
        where TClient : class
        where TImplementation : class, TClient
    {
        services.AddHttpClient<TClient, TImplementation>(httpClientName, httpClient =>
            {
                applyOptions(httpClient);
                httpClient.Timeout = HttpClientTimeout;
            })
            .AddHttpMessageHandler(sp => new RateLimitRetryHandler(
                providerName,
                MaxRetryAttempts,
                ConstantBackoff,
                meterFactory: sp.GetRequiredService<IMeterFactory>()))
            // The keyed undecorated service is registered as a singleton, so it
            // resolves and holds this typed client once for the app's whole
            // lifetime instead of getting a fresh one every couple of minutes the
            // way IHttpClientFactory normally rotates handlers. Setting the pooled
            // connection lifetime here keeps the underlying connections (and DNS
            // resolution) refreshing on the same schedule the factory would have
            // used, even though the outer HttpClient instance itself never changes.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            });
    }

    /// <summary>Reads the API key of the provider whose settings live under <paramref name="section"/>.</summary>
    private static string ReadApiKey(IConfiguration configuration, string section)
    {
        var apiKey = configuration[$"{section}:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                $"{section} API key is missing. Set it locally by running "
                + $"'dotnet user-secrets set {section}:ApiKey <your-api-key>' from the host "
                + $"project directory, or set the {section}__ApiKey environment variable in "
                + "deployment.");
        }

        return apiKey;
    }

    /// <summary>
    /// Reads <c>CoinMarketCap:DetailCurrencies</c>, a comma-separated list of
    /// currency codes, each trimmed, or <c>usd</c> alone when it is absent or
    /// blank.
    /// </summary>
    private static IReadOnlyList<string> ReadDetailCurrencies(IConfiguration configuration)
    {
        var detailCurrencies = configuration["CoinMarketCap:DetailCurrencies"];
        if (string.IsNullOrWhiteSpace(detailCurrencies))
        {
            return new CoinMarketCapServiceOptions().DetailCurrencies;
        }

        var currencies = detailCurrencies.Split(',', StringSplitOptions.TrimEntries);
        if (currencies.Any(currency => currency.Length == 0))
        {
            throw new InvalidOperationException(
                $"CoinMarketCap:DetailCurrencies is set to '{detailCurrencies}', which has a blank entry. "
                + "Set it to a comma-separated list of currency codes, such as 'usd,eur', or remove it to quote "
                + "coin detail in usd alone.");
        }

        return currencies;
    }

    private static TimeSpan ReadEvaluationInterval(IConfiguration configuration)
    {
        var evaluationSeconds = configuration["Alerts:EvaluationSeconds"];
        if (string.IsNullOrWhiteSpace(evaluationSeconds))
        {
            return TimeSpan.FromSeconds(DefaultEvaluationSeconds);
        }

        if (!int.TryParse(evaluationSeconds, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed is <= 0 or > MaxEvaluationSeconds)
        {
            throw new InvalidOperationException(
                $"Alerts:EvaluationSeconds is set to '{evaluationSeconds}', which is not a whole number of seconds from 1 to {MaxEvaluationSeconds}. "
                + $"Set it to the number of seconds between background alert evaluations, or remove it to evaluate every {DefaultEvaluationSeconds} seconds.");
        }

        return TimeSpan.FromSeconds(parsed);
    }

    private static TimeSpan ReadCacheDuration(IConfiguration configuration)
    {
        // Present at all, even blank, means a configuration written for the old
        // name, which would otherwise be silently ignored.
        if (configuration["CoinGecko:CacheSeconds"] is not null)
        {
            throw new InvalidOperationException(
                "CoinGecko:CacheSeconds has been renamed MarketData:CacheSeconds, since the cache covers whichever "
                + "market data provider is selected. Set MarketData:CacheSeconds (MarketData__CacheSeconds in "
                + "deployment) instead, and remove CoinGecko:CacheSeconds.");
        }

        var cacheSeconds = configuration["MarketData:CacheSeconds"];
        if (string.IsNullOrWhiteSpace(cacheSeconds))
        {
            return TimeSpan.FromSeconds(DefaultCacheSeconds);
        }

        if (!int.TryParse(cacheSeconds, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed <= 0)
        {
            throw new InvalidOperationException(
                $"MarketData:CacheSeconds is set to '{cacheSeconds}', which is not a positive whole number.");
        }

        return TimeSpan.FromSeconds(parsed);
    }
}

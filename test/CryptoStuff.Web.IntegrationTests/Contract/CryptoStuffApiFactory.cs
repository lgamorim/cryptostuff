extern alias Api;

using System.Collections.Concurrent;
using CryptoStuff.CoinGecko;
using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CryptoStuff.Web.IntegrationTests.Contract;

/// <summary>
/// The real <c>CryptoStuff.Api</c>, in this process, with only the market data
/// provider's client substituted and a database file of its own. It is mounted
/// under a path, as a reverse proxy would have it, so a call that resolved
/// outside that path is seen.
/// </summary>
internal sealed class CryptoStuffApiFactory : WebApplicationFactory<Api::Program>
{
    private const string PathBase = "/api";

    private readonly ConcurrentQueue<string> _routesRun = new();

    /// <summary>The database file, deleted with the host.</summary>
    public string DatabaseFile { get; } = Path.Combine(Path.GetTempPath(), "cryptostuff-tests", $"{Guid.NewGuid():N}.db");

    /// <summary>The address the web host is given, without the slash its user may well leave off.</summary>
    public const string BaseAddress = $"http://localhost{PathBase}";

    /// <summary>Every request answered: the route it ran, such as <c>GET /watchlists/{id:int}</c>, or its address when that is not under the path.</summary>
    public IReadOnlyCollection<string> RoutesRun => _routesRun;

    /// <summary>Every route the API maps, written as in <see cref="RoutesRun"/>.</summary>
    public IReadOnlyList<string> RoutesMapped =>
        [.. Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(endpoint =>
                (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"]).Select(method => NameOf(method, endpoint)))];

    /// <summary>A web host whose client reaches this API.</summary>
    /// <param name="settings">Settings of the web host to change.</param>
    public WebApplicationFactory<Program> CreateWebHost(params (string Name, string Value)[] settings) =>
        new CryptoStuffWebFactory(Server.CreateHandler, BaseAddress).WithWebHostBuilder(builder =>
        {
            foreach (var (name, value) in settings)
            {
                builder.UseSetting(name, value);
            }
        });

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        File.Delete(DatabaseFile);
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("PathBase", PathBase);
        builder.UseSetting("Api:Key", CryptoStuffWebFactory.ApiKey);
        builder.UseSetting("MarketData:Provider", "coingecko");
        builder.UseSetting("CoinGecko:ApiKey", "made-up-provider-key");

        // Without pooling, so that no connection still holds the file on
        // Windows once the host is disposed.
        builder.UseSetting("ConnectionStrings:CryptoStuff", $"Data Source={DatabaseFile};Pooling=False");

        // The longest interval there is: no background evaluation runs beside a test's own.
        builder.UseSetting("Alerts:EvaluationSeconds", "4294967");
        builder.UseSetting("Alerts:ChecksPerMinute", "1");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICoinGeckoClient>();
            services.AddSingleton<ICoinGeckoClient, CannedCoinGeckoClient>();
            services.AddSingleton<IStartupFilter>(new RouteRecorder(_routesRun));
        });
    }

    private static string NameOf(string method, RouteEndpoint endpoint) =>
        $"{method} /{endpoint.RoutePattern.RawText?.Trim('/')}";

    private sealed class RouteRecorder(ConcurrentQueue<string> routesRun) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use(async (context, run) =>
                {
                    var isUnderPathBase = context.Request.Path.StartsWithSegments(PathBase);
                    await run(context);
                    routesRun.Enqueue(isUnderPathBase && context.GetEndpoint() is RouteEndpoint endpoint
                        ? NameOf(context.Request.Method, endpoint)
                        : $"{context.Request.Method} {context.Request.Path}");
                });
                next(app);
            };
    }
}

using CryptoStuff.Web.ApiClient;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Web.IntegrationTests.TestSupport;

/// <summary>
/// Hosts <c>CryptoStuff.Web</c> with the settings it cannot start without and
/// an API of the test's choosing behind its client's <see cref="HttpMessageHandler"/>.
/// </summary>
/// <param name="createApiHandler">Creates what answers the client's requests in the API's place; one that is ready when null.</param>
/// <param name="baseAddress">The API's address. <c>.invalid</c> never resolves, so a request that escaped the handler would reach nothing.</param>
internal sealed class CryptoStuffWebFactory(
    Func<HttpMessageHandler>? createApiHandler = null, string baseAddress = "http://api.invalid") : WebApplicationFactory<Program>
{
    /// <summary>The API key the web host is configured with.</summary>
    public const string ApiKey = "made-up-web-test-key";

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("CryptoStuffApi:BaseAddress", baseAddress);
        builder.UseSetting("CryptoStuffApi:ApiKey", ApiKey);
        builder.ConfigureTestServices(services => services
            .AddHttpClient(ApiClientServiceCollectionExtensions.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(createApiHandler ?? (() => FakeApi.For(ApiReadiness.Ready))));
    }
}

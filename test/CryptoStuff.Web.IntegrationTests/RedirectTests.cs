using System.Collections.Concurrent;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Watchlists;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>
/// An address that answers with a redirect. Over real connections, since what
/// follows a redirect is the handler every other test replaces.
/// </summary>
public class RedirectTests
{
    [Fact]
    public async Task Should_NotTakeTheKeyElsewhere_When_TheConfiguredAddressRedirects()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var keysReceivedElsewhere = new ConcurrentQueue<string>();
        await using var elsewhere = await ServeAsync(
            context =>
            {
                keysReceivedElsewhere.Enqueue(context.Request.Headers["X-Api-Key"].ToString());
                return context.Response.WriteAsync("[]");
            },
            cancellationToken);
        await using var redirecting = await ServeAsync(
            context =>
            {
                context.Response.Redirect(elsewhere.Urls.Single());
                return Task.CompletedTask;
            },
            cancellationToken);
        await using var services = Register(redirecting.Urls.Single());

        var result = await services.GetRequiredService<WatchlistClient>().ListAsync(cancellationToken);

        keysReceivedElsewhere.Should().BeEmpty();
        result.Failure.Should().BeEquivalentTo(new ApiFailure { Code = ApiErrorCode.Unexpected });
    }

    private static async Task<WebApplication> ServeAsync(RequestDelegate handler, CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        app.Run(handler);
        await app.StartAsync(cancellationToken);
        return app;
    }

    private static ServiceProvider Register(string baseAddress) =>
        new ServiceCollection()
            .AddCryptoStuffApiClient(new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["CryptoStuffApi:BaseAddress"] = baseAddress,
                    ["CryptoStuffApi:ApiKey"] = "made-up-key",
                })
                .Build())
            .BuildServiceProvider();
}

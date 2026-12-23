using System.Diagnostics;
using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.IntegrationTests.TestSupport;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>The status line as the server writes it, which is all a browser without JavaScript has.</summary>
public class StatusLineTests
{
    [Theory]
    [InlineData(ApiReadiness.Ready, "API ready", "The API is reachable and its database is ready")]
    [InlineData(ApiReadiness.DatabaseNotReady, "Database not ready", "The API is reachable, but its database is not ready")]
    [InlineData(ApiReadiness.Unreachable, "API unreachable", "The API cannot be reached")]
    public async Task Should_SayTheStateInWords_When_PageOpened(ApiReadiness readiness, string shortWords, string longWords)
    {
        await using var factory = new CryptoStuffWebFactory(() => FakeApi.For(readiness));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/", TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        html.Should().Contain($">{shortWords}<").And.Contain($">{longWords}<");
        html.Should().NotContain(CryptoStuffWebFactory.ApiKey);
    }

    [Fact]
    public async Task Should_AnswerWithinSeconds_When_TheApiNeverDoes()
    {
        // On the real clock, as what is measured is the page: two seconds are
        // the status line's, and the rest is room for a slow machine.
        await using var factory = new CryptoStuffWebFactory(FakeApi.Silent);
        using var client = factory.CreateClient();
        var stopwatch = Stopwatch.StartNew();

        var html = await client.GetStringAsync("/", TestContext.Current.CancellationToken);

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(20));
        html.Should().Contain(">API unreachable<");
    }
}

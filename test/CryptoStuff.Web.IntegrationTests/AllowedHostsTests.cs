using System.Net;
using CryptoStuff.Web.IntegrationTests.TestSupport;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>
/// The names the web UI answers to. It has no sign-in and will hold the API's
/// key, so a site whose own name is made to resolve to this machine (DNS
/// rebinding) must not be able to read it from the user's browser.
/// </summary>
public class AllowedHostsTests
{
    [Theory]
    [InlineData("localhost:5300", HttpStatusCode.OK)]
    [InlineData("127.0.0.1:5300", HttpStatusCode.OK)]
    [InlineData("[::1]:5300", HttpStatusCode.OK)]
    [InlineData("attacker.example:5300", HttpStatusCode.BadRequest)]
    public async Task Should_AnswerOnlyToTheLocalMachinesNames_When_NoOtherIsConfigured(string host, HttpStatusCode expected)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new CryptoStuffWebFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = host;

        using var response = await client.SendAsync(request, cancellationToken);

        response.StatusCode.Should().Be(expected);
    }
}

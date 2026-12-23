using System.Net;
using CryptoStuff.Web.ApiClient;

namespace CryptoStuff.Web.IntegrationTests.TestSupport;

/// <summary>
/// Stands in for the REST API behind the web host's client, for tests of pages
/// rather than of the contract. It answers the status line alone so far.
/// </summary>
internal sealed class FakeApi(Func<CancellationToken, Task<HttpResponseMessage>> answerReadiness) : HttpMessageHandler
{
    /// <summary>An API the status line reports as <paramref name="readiness"/>.</summary>
    public static FakeApi For(ApiReadiness readiness) =>
        readiness switch
        {
            ApiReadiness.Ready => new(_ => Answer(HttpStatusCode.OK, "Healthy")),
            ApiReadiness.DatabaseNotReady => new(_ => Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy")),
            _ => new(_ => throw new HttpRequestException("Nothing listens at the address.")),
        };

    /// <summary>An API that takes a request and never answers it.</summary>
    public static FakeApi Silent() =>
        new(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("An infinite delay ends only by cancellation.");
        });

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        request.RequestUri?.AbsolutePath == "/health/ready"
            ? answerReadiness(cancellationToken)
            : throw new InvalidOperationException($"No answer is faked for {request.Method} {request.RequestUri}.");

    private static Task<HttpResponseMessage> Answer(HttpStatusCode status, string body) =>
        Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
}

using System.Net;

namespace CryptoStuff.Web.ApiClient;

/// <summary>Asks the API whether it is ready, for the status line on every page.</summary>
public sealed class ApiReadinessProbe(HttpClient httpClient, TimeProvider timeProvider)
{
    // A page waits for this before it is sent, so it is far shorter than the
    // limit on the requests a page is about.
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(2);

    /// <summary>
    /// <c>GET /health/ready</c>, given up after two seconds. Its two answers
    /// are recognised by their text as well as their status, so that another
    /// site at the configured address, or a proxy with no API behind it, does
    /// not pass for the API.
    /// </summary>
    /// <returns>The API's state; it fails only by the caller's own cancellation.</returns>
    public async Task<ApiReadiness> CheckAsync(CancellationToken cancellationToken)
    {
        using var timeLimit = new CancellationTokenSource(TimeLimit, timeProvider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeLimit.Token);
        try
        {
            using var response = await httpClient.GetAsync("health/ready", either.Token);

            // As bytes: reading text fails on a character set it does not know.
            var body = await response.Content.ReadAsByteArrayAsync(either.Token);
            return response.StatusCode switch
            {
                HttpStatusCode.OK when body.AsSpan().SequenceEqual("Healthy"u8) => ApiReadiness.Ready,
                HttpStatusCode.ServiceUnavailable when body.AsSpan().SequenceEqual("Unhealthy"u8) => ApiReadiness.DatabaseNotReady,
                _ => ApiReadiness.Unreachable,
            };
        }
        catch (Exception exception) when (
            exception is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return ApiReadiness.Unreachable;
        }
    }
}

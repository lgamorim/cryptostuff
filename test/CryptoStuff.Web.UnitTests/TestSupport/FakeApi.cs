using System.Net;
using System.Net.Http.Headers;

namespace CryptoStuff.Web.UnitTests.TestSupport;

/// <summary>
/// Stands in for the REST API behind the client's <see cref="HttpClient"/>:
/// records each request as it would go out and gives the answer a test set.
/// </summary>
internal sealed class FakeApi : HttpMessageHandler
{
    private readonly Func<CancellationToken, Task<HttpResponseMessage>> _answer;

    private FakeApi(Func<CancellationToken, Task<HttpResponseMessage>> answer) => _answer = answer;

    /// <summary>Every request sent, in order.</summary>
    public List<SentRequest> Requests { get; } = [];

    /// <summary>An API that gives every request the same answer, naming its body's type unless that is null.</summary>
    public static FakeApi Answering(
        HttpStatusCode status, string body = "", string? contentType = "application/json", params (string Name, string Value)[] headers) =>
        new(_ =>
        {
            var response = new HttpResponseMessage(status) { Content = new StringContent(body) };
            response.Content.Headers.ContentType = contentType is null ? null : MediaTypeHeaderValue.Parse(contentType);
            foreach (var (name, value) in headers)
            {
                response.Headers.TryAddWithoutValidation(name, value).Should().BeTrue();
            }

            return Task.FromResult(response);
        });

    /// <summary>An API that answers every request with a ProblemDetails body.</summary>
    public static FakeApi AnsweringProblem(HttpStatusCode status, string body, params (string Name, string Value)[] headers) =>
        Answering(status, body, "application/problem+json", headers);

    /// <summary>An API no request gets an answer from.</summary>
    public static FakeApi Failing(Exception exception) => new(_ => Task.FromException<HttpResponseMessage>(exception));

    /// <summary>An API that takes every request and never answers, until the request is given up.</summary>
    public static FakeApi Silent() =>
        new(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("An infinite delay ends only by cancellation.");
        });

    /// <summary>A client of this API, at <paramref name="baseAddress"/>.</summary>
    public HttpClient CreateClient(string baseAddress = "http://api.test/") =>
        new(this, disposeHandler: false) { BaseAddress = new Uri(baseAddress) };

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        // `!` is safe: HttpClient resolves the address before its handler runs.
        Requests.Add(new SentRequest(
            request.Method.Method,
            request.RequestUri!.AbsoluteUri,
            body,
            request.Headers.ToDictionary(header => header.Key, header => string.Join(", ", header.Value))));
        return await _answer(cancellationToken);
    }
}

/// <summary>A request as <see cref="FakeApi"/> received it.</summary>
internal sealed record SentRequest(string Method, string Address, string? Body, IReadOnlyDictionary<string, string> Headers);

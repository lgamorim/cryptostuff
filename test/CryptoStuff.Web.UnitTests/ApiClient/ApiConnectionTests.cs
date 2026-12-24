using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Watchlists;
using CryptoStuff.Web.UnitTests.TestSupport;

namespace CryptoStuff.Web.UnitTests.ApiClient;

/// <summary>How the client reads each answer the API, or something in its place, can give.</summary>
public class ApiConnectionTests
{
    private const string Watchlist = """{"id":1,"name":"majors","coinIds":["bitcoin"]}""";

    private static readonly ApiFailure Unreadable = new() { Code = ApiErrorCode.UnreadableAnswer };
    private static readonly ApiFailure Unexpected = new() { Code = ApiErrorCode.Unexpected };
    private static readonly ApiFailure Unreachable = new() { Code = ApiErrorCode.Unreachable };

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    public async Task Should_ReturnTheValue_When_TheApiAnswersWithOne(HttpStatusCode status)
    {
        var result = await SendAsync(FakeApi.Answering(status, Watchlist));

        result.IsSuccess.Should().BeTrue();
        result.Failure.Should().BeNull();
        result.Value.Should().BeEquivalentTo(new WatchlistView { Id = 1, Name = "majors", CoinIds = ["bitcoin"] });
    }

    [Theory]
    [InlineData(404, ApiErrorCode.NotFound)]
    [InlineData(429, ApiErrorCode.RateLimited)]
    [InlineData(504, ApiErrorCode.RequestTimedOut)]
    [InlineData(502, ApiErrorCode.UpstreamUnavailable)]
    [InlineData(409, ApiErrorCode.Conflict)]
    [InlineData(422, ApiErrorCode.RuleViolated)]
    [InlineData(412, ApiErrorCode.PreconditionFailed)]
    [InlineData(501, ApiErrorCode.Unsupported)]
    [InlineData(503, ApiErrorCode.DatabaseBusy)]
    [InlineData(401, ApiErrorCode.KeyRejected)]
    public async Task Should_ReturnTheStatussErrorCodeWithItsDetail_When_TheApiReportsAFailure(int status, ApiErrorCode code)
    {
        var body = $$"""{"type":"about:blank","title":"Some title","status":{{status}},"detail":"What went wrong."}""";

        var result = await SendAsync(FakeApi.AnsweringProblem((HttpStatusCode)status, body));

        result.IsSuccess.Should().BeFalse();
        result.Value.Should().BeNull();
        result.Failure.Should().BeEquivalentTo(new ApiFailure { Code = code, Detail = "What went wrong." });
    }

    [Fact]
    public async Task Should_ReturnEveryFieldsErrors_When_TheApiFindsTheRequestInvalid()
    {
        const string Body = """
            {"title":"One or more validation errors occurred.","status":400,
             "errors":{"coinId":["coinId is required."],"quantity":["Too small.","Too odd."]}}
            """;

        var result = await SendAsync(FakeApi.AnsweringProblem(HttpStatusCode.BadRequest, Body));

        result.Failure.Should().BeEquivalentTo(new ApiFailure
        {
            Code = ApiErrorCode.RequestInvalid,
            FieldErrors = new Dictionary<string, IReadOnlyList<string>>
            {
                ["coinId"] = ["coinId is required."],
                ["quantity"] = ["Too small.", "Too odd."],
            },
        });
    }

    [Theory]
    [InlineData(429, ApiErrorCode.RateLimited, 60)]
    [InlineData(503, ApiErrorCode.DatabaseBusy, 5)]
    public async Task Should_SayHowLongToWait_When_TheApiSendsRetryAfter(int status, ApiErrorCode code, int seconds)
    {
        var api = FakeApi.AnsweringProblem((HttpStatusCode)status, """{"detail":"Wait."}""", ("Retry-After", $"{seconds}"));

        var result = await SendAsync(api);

        result.Failure.Should().BeEquivalentTo(
            new ApiFailure { Code = code, Detail = "Wait.", RetryAfter = TimeSpan.FromSeconds(seconds) });
    }

    // A status alone is not the API's word: a wrong base address answers 404,
    // and a proxy in front of a stopped API answers 502 or 503, which would
    // otherwise read as an unknown coin, a failing provider or a busy database.
    [Theory]
    [InlineData(404, "text/html", "<h1>Not Found</h1>")]
    [InlineData(404, "application/problem+json", """{"title":"Not Found","status":404}""")]
    [InlineData(404, "application/problem+json", """{"title":"Not Found","status":404,"detail":" "}""")]
    [InlineData(404, "application/json", """{"detail":"Not Found"}""")]
    [InlineData(502, "text/html", "<h1>Bad Gateway</h1>")]
    [InlineData(503, "text/plain", "Unhealthy")]
    [InlineData(502, "application/problem+json", "")]
    [InlineData(502, "application/problem+json", "{")]
    [InlineData(502, "application/problem+json", "null")]
    [InlineData(400, "text/plain", "Bad Request")]
    [InlineData(400, "application/problem+json", """{"title":"Bad Request","detail":"Failed to read a parameter."}""")]
    [InlineData(400, "application/problem+json", """{"errors":{}}""")]
    [InlineData(400, "application/problem+json", """{"errors":{"name":null}}""")]
    [InlineData(400, "application/problem+json", """{"errors":{"name":[null]}}""")]
    [InlineData(401, "text/html", "<h1>Sign in</h1>")]
    public async Task Should_ReturnUnexpected_When_AKnownStatusDoesNotComeFromTheApi(int status, string mediaType, string body)
    {
        var result = await SendAsync(FakeApi.Answering((HttpStatusCode)status, body, mediaType));

        result.Failure.Should().BeEquivalentTo(Unexpected);
    }

    // In Development an unhandled exception's problem carries its message and
    // repeats the request's headers, the key among them, so none of it is kept.
    [Theory]
    [InlineData(500)]
    [InlineData(418)]
    [InlineData(403)]
    [InlineData(302)]
    public async Task Should_KeepNothingOfTheAnswer_When_ItsStatusMeansNothingInTheContract(int status)
    {
        const string Body = """
            {"title":"System.InvalidOperationException","detail":"C:/secret/cryptostuff.db",
             "exception":{"headers":{"X-Api-Key":["made-up-key"]}}}
            """;

        var result = await SendAsync(FakeApi.AnsweringProblem((HttpStatusCode)status, Body));

        result.Failure.Should().BeEquivalentTo(Unexpected);
        result.ToString().Should().NotContainAny("secret", "made-up-key");
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("<html></html>")]
    [InlineData("{}")]
    [InlineData("""{"id":1,"name":null,"coinIds":[]}""")]
    [InlineData("[]")]
    public async Task Should_ReturnUnreadableAnswer_When_ASuccessHasNoReadableValue(string body)
    {
        var result = await SendAsync(FakeApi.Answering(HttpStatusCode.OK, body));

        result.Failure.Should().BeEquivalentTo(Unreadable);
    }

    [Fact]
    public async Task Should_ReturnTheValueWithItsTag_When_TheAnswerIsTagged()
    {
        var api = FakeApi.Answering(HttpStatusCode.OK, Watchlist, headers: ("ETag", "\"3\""));

        var result = await SendForTaggedAsync(api);

        // `!` is safe: a tagged answer with a readable value succeeds.
        result.Value!.ETag.Should().Be("\"3\"");
        result.Value.Value.Name.Should().Be("majors");
    }

    // Without a tag that If-Match can compare, the next write would either
    // go out unconditional or be refused for ever.
    [Theory]
    [InlineData(null)]
    [InlineData("3")]
    [InlineData("W/\"3\"")]
    public async Task Should_ReturnUnreadableAnswer_When_ATaggedAnswersTagIsMissingMalformedOrWeak(string? tag)
    {
        var headers = tag is null ? [] : new[] { ("ETag", tag) };
        var api = FakeApi.Answering(HttpStatusCode.OK, Watchlist, headers: headers);

        var result = await SendForTaggedAsync(api);

        result.Failure.Should().BeEquivalentTo(Unreadable);
    }

    [Fact]
    public async Task Should_ReturnTheApisFailure_When_ATaggedRequestFails()
    {
        var api = FakeApi.AnsweringProblem(HttpStatusCode.PreconditionFailed, """{"detail":"It is at version 4."}""");

        var result = await SendForTaggedAsync(api);

        result.Failure.Should().BeEquivalentTo(new ApiFailure { Code = ApiErrorCode.PreconditionFailed, Detail = "It is at version 4." });
    }

    [Fact]
    public async Task Should_Succeed_When_ARequestForNothingIsAnsweredWithNoContent()
    {
        var result = await SendForNothingAsync(FakeApi.Answering(HttpStatusCode.NoContent));

        result.IsSuccess.Should().BeTrue();
        result.Failure.Should().BeNull();
    }

    // The API names the type of every value it sends, so a body without one is
    // not its own. An answer without a body has no type to name.
    [Theory]
    [InlineData("", ApiErrorCode.UnreadableAnswer)]
    [InlineData("<h1>Sign in</h1>", ApiErrorCode.Unexpected)]
    [InlineData("{", ApiErrorCode.Unexpected)]
    public async Task Should_ReadAsASavedWriteOnlyWhenEmpty_When_ASuccessHasNoContentType(string body, ApiErrorCode code)
    {
        var value = await SendAsync(FakeApi.Answering(HttpStatusCode.OK, body, contentType: null));
        var tagged = await SendForTaggedAsync(FakeApi.Answering(HttpStatusCode.OK, body, contentType: null, ("ETag", "\"3\"")));

        value.Failure.Should().BeEquivalentTo(new ApiFailure { Code = code });
        tagged.Failure.Should().BeEquivalentTo(new ApiFailure { Code = code });
    }

    // Such as a proxy's sign-in page: it says nothing about a write, so it
    // must not read as one that was saved.
    [Fact]
    public async Task Should_ReturnUnexpected_When_ASuccessIsAPage()
    {
        const string Page = "<h1>Sign in</h1>";

        var value = await SendAsync(FakeApi.Answering(HttpStatusCode.OK, Page, "text/html"));
        var tagged = await SendForTaggedAsync(FakeApi.Answering(HttpStatusCode.OK, Page, "text/html", ("ETag", "\"3\"")));
        var nothing = await SendForNothingAsync(FakeApi.Answering(HttpStatusCode.OK, Page, "text/html"));

        value.Failure.Should().BeEquivalentTo(Unexpected);
        tagged.Failure.Should().BeEquivalentTo(Unexpected);
        nothing.Failure.Should().BeEquivalentTo(Unexpected);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "")]
    [InlineData(HttpStatusCode.Accepted, "{}")]
    public async Task Should_ReturnUnexpected_When_ARequestForNothingIsAnsweredWithAnotherSuccess(HttpStatusCode status, string body)
    {
        var result = await SendForNothingAsync(FakeApi.Answering(status, body));

        result.Failure.Should().BeEquivalentTo(Unexpected);
    }

    [Fact]
    public async Task Should_ReturnTheApisFailure_When_ARequestForNothingFails()
    {
        var result = await SendForNothingAsync(FakeApi.AnsweringProblem(HttpStatusCode.NotFound, """{"detail":"No watchlist 7."}"""));

        result.IsSuccess.Should().BeFalse();
        result.Failure.Should().BeEquivalentTo(new ApiFailure { Code = ApiErrorCode.NotFound, Detail = "No watchlist 7." });
    }

    [Fact]
    public async Task Should_ReturnUnreachable_When_NoConnectionIsMade()
    {
        var result = await SendAsync(FakeApi.Failing(new HttpRequestException("Connection refused.")));

        result.Failure.Should().BeEquivalentTo(Unreachable);
    }

    [Fact]
    public async Task Should_ReturnUnreachable_When_TheApiDoesNotAnswerInTime()
    {
        // What HttpClient throws once its time limit passes, without waiting for one.
        var timedOut = new TaskCanceledException("The request was canceled.", new TimeoutException());

        var result = await SendAsync(FakeApi.Failing(timedOut));

        result.Failure.Should().BeEquivalentTo(Unreachable);
    }

    // Each way to fail, through each way to send: the API's word, an answer
    // that is not its own, a success nothing can be read from, and no answer.
    [Theory]
    [InlineData("GET", false)]
    [InlineData("POST", true)]
    [InlineData("PUT", true)]
    [InlineData("DELETE", true)]
    public async Task Should_SayWhetherTheRequestWasAWrite_When_ItFails(string method, bool isWrite)
    {
        var apis = new[]
        {
            FakeApi.AnsweringProblem(HttpStatusCode.ServiceUnavailable, """{"detail":"Busy."}"""),
            FakeApi.Answering(HttpStatusCode.InternalServerError),
            FakeApi.Answering(HttpStatusCode.OK),
            FakeApi.Failing(new HttpRequestException("Connection refused.")),
            FakeApi.Failing(new TaskCanceledException("Timed out.", new TimeoutException())),
        };
        var failures = new List<ApiFailure?>();

        foreach (var api in apis)
        {
            failures.Add((await SendAsync(api, method)).Failure);
            failures.Add((await SendForTaggedAsync(api, method)).Failure);
            failures.Add((await SendForNothingAsync(api, method)).Failure);
        }

        failures.Should().HaveCount(15).And.OnlyContain(failure => failure != null && failure.IsWrite == isWrite);
    }

    [Fact]
    public async Task Should_ThrowOperationCanceledException_When_TheCallerCancels()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var httpClient = FakeApi.Silent().CreateClient();

        var sending = new ApiConnection(httpClient).SendAsync<WatchlistView>(NewRequest(), cancellation.Token);
        await cancellation.CancelAsync();
        var act = () => sending;

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static async Task<ApiResult<WatchlistView>> SendAsync(FakeApi api, string method = "GET")
    {
        using var httpClient = api.CreateClient();
        return await new ApiConnection(httpClient).SendAsync<WatchlistView>(NewRequest(method), TestContext.Current.CancellationToken);
    }

    private static async Task<ApiResult<Tagged<WatchlistView>>> SendForTaggedAsync(FakeApi api, string method = "GET")
    {
        using var httpClient = api.CreateClient();
        return await new ApiConnection(httpClient).SendForTaggedAsync<WatchlistView>(NewRequest(method), TestContext.Current.CancellationToken);
    }

    private static async Task<ApiResult> SendForNothingAsync(FakeApi api, string method = "GET")
    {
        using var httpClient = api.CreateClient();
        return await new ApiConnection(httpClient).SendForNothingAsync(NewRequest(method), TestContext.Current.CancellationToken);
    }

    private static HttpRequestMessage NewRequest(string method = "GET") => new(new HttpMethod(method), "watchlists/1");
}

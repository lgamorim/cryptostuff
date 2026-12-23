using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.UnitTests.TestSupport;

namespace CryptoStuff.Web.UnitTests.ApiClient;

public class ApiReadinessProbeTests
{
    private readonly ManualTimeProvider _clock = new();

    [Fact]
    public async Task Should_AskTheReadinessRoute_When_Checking()
    {
        var api = FakeApi.Answering(HttpStatusCode.OK, "Healthy", "text/plain");
        var probe = new ApiReadinessProbe(api.CreateClient("http://api.test/base/"), _clock);

        await probe.CheckAsync(TestContext.Current.CancellationToken);

        api.Requests.Select(request => (request.Method, request.Address)).Should().Equal(("GET", "http://api.test/base/health/ready"));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "Healthy", ApiReadiness.Ready)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Unhealthy", ApiReadiness.DatabaseNotReady)]
    public async Task Should_ReturnWhatTheApiSays_When_ItAnswers(HttpStatusCode status, string body, ApiReadiness expected)
    {
        var probe = CreateProbe(FakeApi.Answering(status, body, "text/plain"));

        var readiness = await probe.CheckAsync(TestContext.Current.CancellationToken);

        readiness.Should().Be(expected);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "")]
    [InlineData(HttpStatusCode.OK, "<!DOCTYPE html><title>Another site</title>")]
    [InlineData(HttpStatusCode.OK, "Unhealthy")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "<h1>Service Unavailable</h1>")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Healthy")]
    [InlineData(HttpStatusCode.Redirect, "")]
    [InlineData(HttpStatusCode.NotFound, "")]
    [InlineData(HttpStatusCode.InternalServerError, "")]
    public async Task Should_ReturnUnreachable_When_TheAnswerIsNotOneTheApiGives(HttpStatusCode status, string body)
    {
        var probe = CreateProbe(FakeApi.Answering(status, body, "text/plain"));

        var readiness = await probe.CheckAsync(TestContext.Current.CancellationToken);

        readiness.Should().Be(ApiReadiness.Unreachable);
    }

    [Fact]
    public async Task Should_NotFail_When_TheAnswerNamesAnUnknownCharacterSet()
    {
        var probe = CreateProbe(FakeApi.Answering(HttpStatusCode.OK, "Healthy", "text/plain; charset=made-up"));

        var readiness = await probe.CheckAsync(TestContext.Current.CancellationToken);

        readiness.Should().Be(ApiReadiness.Ready);
    }

    [Fact]
    public async Task Should_ReturnUnreachable_When_TheConnectionFails()
    {
        var probe = CreateProbe(FakeApi.Failing(new HttpRequestException("No connection could be made.")));

        var readiness = await probe.CheckAsync(TestContext.Current.CancellationToken);

        readiness.Should().Be(ApiReadiness.Unreachable);
    }

    [Fact]
    public async Task Should_GiveUpAfterTwoSeconds_When_TheApiDoesNotAnswer()
    {
        var probe = CreateProbe(FakeApi.Silent());

        var check = probe.CheckAsync(TestContext.Current.CancellationToken);
        var isWaiting = !check.IsCompleted;
        var limits = _clock.Running;
        _clock.SetOffTimers();
        var readiness = await check;

        isWaiting.Should().BeTrue();
        limits.Should().Equal(TimeSpan.FromSeconds(2));
        readiness.Should().Be(ApiReadiness.Unreachable);
        _clock.Running.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_PropagateCancellation_When_TheCallerCancels()
    {
        var probe = CreateProbe(FakeApi.Silent());
        using var caller = new CancellationTokenSource();

        var check = probe.CheckAsync(caller.Token);
        await caller.CancelAsync();
        var awaiting = () => check;

        await awaiting.Should().ThrowAsync<OperationCanceledException>();
    }

    private ApiReadinessProbe CreateProbe(FakeApi api) => new(api.CreateClient(), _clock);
}

using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Portfolios;
using CryptoStuff.Web.UnitTests.TestSupport;

namespace CryptoStuff.Web.UnitTests.ApiClient;

public class PortfolioClientTests
{
    private const string Tag = "\"3\"";

    private static readonly TransactionRequest Transaction = new()
    {
        Kind = TransactionKind.Buy,
        CoinId = "bitcoin",
        Quantity = 0.5m,
        UnitPrice = 42000m,
        Fee = null,
        OccurredAt = new DateTimeOffset(2024, 1, 31, 16, 30, 0, TimeSpan.FromHours(2)),
    };

    private readonly FakeApi _api = FakeApi.Answering(HttpStatusCode.OK);

    [Fact]
    public async Task Should_SendEachRequestToItsRouteWithoutIfMatch_When_ItChangesNoPortfolio()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = NewClient();

        await client.ListAsync(cancellationToken);
        await client.CreateAsync(
            new CreatePortfolioRequest { Name = "main", VsCurrency = "usd", CostBasisMethod = CostBasisMethod.AverageCost }, cancellationToken);
        await client.GetAsync(7, cancellationToken);
        await client.GetTransactionAsync(7, 9, cancellationToken);
        await client.GetValuationAsync(7, cancellationToken);

        _api.Requests.Select(request => (request.Method, request.Address, request.Body)).Should().Equal(
            ("GET", "http://api.test/portfolios", null),
            ("POST", "http://api.test/portfolios", """{"name":"main","vsCurrency":"usd","costBasisMethod":"average-cost"}"""),
            ("GET", "http://api.test/portfolios/7", null),
            ("GET", "http://api.test/portfolios/7/transactions/9", null),
            ("GET", "http://api.test/portfolios/7/valuation", null));
        _api.Requests.Should().OnlyContain(request => !request.Headers.ContainsKey("If-Match"));
    }

    [Fact]
    public async Task Should_SendIfMatch_When_AWriteChangesAPortfolio()
    {
        const string Body = """
            {"kind":"buy","coinId":"bitcoin","quantity":0.5,"unitPrice":42000,"fee":null,"occurredAt":"2024-01-31T14:30:00Z"}
            """;
        var client = NewClient();

        foreach (var write in WritesTo(client, Tag))
        {
            await write();
        }

        _api.Requests.Select(request => (request.Method, request.Address, request.Body)).Should().Equal(
            ("PUT", "http://api.test/portfolios/7", """{"name":"main","costBasisMethod":"hifo"}"""),
            ("DELETE", "http://api.test/portfolios/7", null),
            ("POST", "http://api.test/portfolios/7/transactions", Body),
            ("PUT", "http://api.test/portfolios/7/transactions/9", Body),
            ("DELETE", "http://api.test/portfolios/7/transactions/9", null));
        _api.Requests.Select(request => request.Headers.GetValueOrDefault("If-Match")).Should().OnlyContain(tag => tag == Tag);
    }

    // The API takes an empty If-Match, or `*`, as leave to write whatever the
    // version, so a form that lost its tag would overwrite a newer portfolio.
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("*")]
    [InlineData("3")]
    [InlineData("\"3\", \"4\"")]
    [InlineData("\"3\"\r\nX-Other: 1")]
    public async Task Should_RefuseTheWriteAndSendNothing_When_TheTagIsNotOneEntityTag(string tag)
    {
        var client = NewClient();

        var failures = new List<ApiFailure?>();
        foreach (var write in WritesTo(client, tag))
        {
            failures.Add(await write());
        }

        failures.Should().HaveCount(5).And.AllBeEquivalentTo(
            ApiFailure.Refused("If-Match", "If-Match must be the entity tag the portfolio was read with."));
        _api.Requests.Should().BeEmpty();
    }

    private static IEnumerable<Func<Task<ApiFailure?>>> WritesTo(PortfolioClient client, string tag)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var update = new UpdatePortfolioRequest { Name = "main", CostBasisMethod = CostBasisMethod.Hifo };
        return
        [
            async () => (await client.UpdateAsync(7, update, tag, cancellationToken)).Failure,
            async () => (await client.DeleteAsync(7, tag, cancellationToken)).Failure,
            async () => (await client.AddTransactionAsync(7, Transaction, tag, cancellationToken)).Failure,
            async () => (await client.ReplaceTransactionAsync(7, 9, Transaction, tag, cancellationToken)).Failure,
            async () => (await client.RemoveTransactionAsync(7, 9, tag, cancellationToken)).Failure,
        ];
    }

    private PortfolioClient NewClient() => new(new ApiConnection(_api.CreateClient()));
}

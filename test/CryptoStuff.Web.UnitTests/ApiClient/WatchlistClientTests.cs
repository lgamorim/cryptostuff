using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Watchlists;
using CryptoStuff.Web.UnitTests.TestSupport;

namespace CryptoStuff.Web.UnitTests.ApiClient;

public class WatchlistClientTests
{
    private readonly FakeApi _api = FakeApi.Answering(HttpStatusCode.OK);

    [Fact]
    public async Task Should_SendEachRequestToItsRoute_When_ItHasNoBody()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = NewClient();

        await client.ListAsync(cancellationToken);
        await client.GetAsync(7, cancellationToken);
        await client.DeleteAsync(7, cancellationToken);
        await client.AddCoinAsync(7, "a/b", cancellationToken);
        await client.RemoveCoinAsync(7, "a/b", cancellationToken);
        await client.GetPricesAsync(7, "us d", cancellationToken);

        _api.Requests.Select(request => (request.Method, request.Address, request.Body)).Should().Equal(
            ("GET", "http://api.test/watchlists", null),
            ("GET", "http://api.test/watchlists/7", null),
            ("DELETE", "http://api.test/watchlists/7", null),
            ("PUT", "http://api.test/watchlists/7/coins/a%2Fb", null),
            ("DELETE", "http://api.test/watchlists/7/coins/a%2Fb", null),
            ("GET", "http://api.test/watchlists/7/prices?currency=us%20d", null));
    }

    [Fact]
    public async Task Should_SendTheName_When_CreatingAndRenaming()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = NewClient();

        await client.CreateAsync(new WatchlistRequest { Name = "majors" }, cancellationToken);
        await client.RenameAsync(7, new WatchlistRequest { Name = null }, cancellationToken);

        _api.Requests.Select(request => (request.Method, request.Address, request.Body)).Should().Equal(
            ("POST", "http://api.test/watchlists", """{"name":"majors"}"""),
            ("PUT", "http://api.test/watchlists/7", """{"name":null}"""));
    }

    // `DELETE watchlists/7/coins/..` is `DELETE watchlists/7/`, which deletes
    // the watchlist; an address is shortened that way even when it is escaped.
    [Theory]
    [InlineData("", "coin is required.")]
    [InlineData(" ", "coin is required.")]
    [InlineData(".", "coin must be a coin id, such as bitcoin.")]
    [InlineData("..", "coin must be a coin id, such as bitcoin.")]
    public async Task Should_RefuseTheCoinAndSendNothing_When_APathCannotCarryIt(string coin, string message)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = NewClient();

        var added = await client.AddCoinAsync(7, coin, cancellationToken);
        var removed = await client.RemoveCoinAsync(7, coin, cancellationToken);

        var refusal = ApiFailure.Refused("coin", message);
        added.Failure.Should().BeEquivalentTo(refusal);
        removed.Failure.Should().BeEquivalentTo(refusal);
        _api.Requests.Should().BeEmpty();
    }

    private WatchlistClient NewClient() => new(new ApiConnection(_api.CreateClient()));
}

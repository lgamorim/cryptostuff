using System.Net;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.UnitTests.TestSupport;

namespace CryptoStuff.Web.UnitTests.ApiClient;

public class AlertClientTests
{
    [Fact]
    public async Task Should_SendEachRequestToItsRoute_When_Called()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var api = FakeApi.Answering(HttpStatusCode.OK);
        var client = new AlertClient(new ApiConnection(api.CreateClient()));

        await client.ListAsync(cancellationToken);
        await client.CreateAsync(
            new CreateAlertRequest { CoinId = "bitcoin", VsCurrency = "usd", Direction = AlertDirection.Above, Threshold = 50000.5m }, cancellationToken);
        await client.GetAsync(7, cancellationToken);
        await client.UpdateAsync(7, new UpdateAlertRequest { Direction = null, Threshold = 1m }, cancellationToken);
        await client.DeleteAsync(7, cancellationToken);
        await client.RearmAsync(7, cancellationToken);
        await client.CheckAsync(cancellationToken);

        api.Requests.Select(request => (request.Method, request.Address, request.Body)).Should().Equal(
            ("GET", "http://api.test/alerts", null),
            ("POST", "http://api.test/alerts", """{"coinId":"bitcoin","vsCurrency":"usd","direction":"above","threshold":50000.5}"""),
            ("GET", "http://api.test/alerts/7", null),
            ("PUT", "http://api.test/alerts/7", """{"direction":null,"threshold":1}"""),
            ("DELETE", "http://api.test/alerts/7", null),
            ("POST", "http://api.test/alerts/7/rearm", null),
            ("POST", "http://api.test/alerts/check", null));
    }
}

using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.ApiClient.Portfolios;

namespace CryptoStuff.Web.IntegrationTests.Contract;

/// <summary>
/// The enumerations the API writes against the web project's own. Both sides
/// write a value as its name in kebab case, so equal names are equal tokens;
/// the route tests, which see one value each, would miss one added later.
/// </summary>
public class EnumerationContractTests
{
    [Fact]
    public void Should_HaveTheSameValues_When_ComparedWithTheApis()
    {
        Enum.GetNames<CostBasisMethod>().Should().BeEquivalentTo(Enum.GetNames<Core.Portfolios.CostBasisMethod>());
        Enum.GetNames<TransactionKind>().Should().BeEquivalentTo(Enum.GetNames<Core.Portfolios.TransactionKind>());
        Enum.GetNames<AlertDirection>().Should().BeEquivalentTo(Enum.GetNames<Core.Alerts.AlertDirection>());
        Enum.GetNames<AlertState>().Should().BeEquivalentTo(Enum.GetNames<Core.Alerts.AlertState>());
    }
}

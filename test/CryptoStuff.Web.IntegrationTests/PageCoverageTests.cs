using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>Keeps <see cref="CheckedPage.All"/>, which the layout check opens, in step with the app.</summary>
public class PageCoverageTests(WebHostFixture host)
{
    [Fact]
    public void Should_ListEveryPageTheAppServes_When_ComparedWithItsRoutes()
    {
        // A page is known by its name, not its route: the start page has two
        // routes, `/` and `/Index`, and one layout to check.
        var servedPages = host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Select(endpoint => endpoint.Metadata.GetMetadata<PageActionDescriptor>()?.ViewEnginePath)
            .OfType<string>()
            .Distinct();

        servedPages.Should().BeEquivalentTo(CheckedPage.All.Select(page => page.Page));
    }
}

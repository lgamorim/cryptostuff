using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>The web UI behind a reverse proxy that serves it under a path and forwards requests with that prefix on.</summary>
public class PathBaseTests
{
    [Fact]
    public async Task Should_KeepEveryLinkBeneathThePathBaseAndWorking_When_ServedUnderTheConfiguredOne()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new WebApplicationFactory<Program>();
        await using var mounted = factory.WithWebHostBuilder(builder => builder.UseSetting("PathBase", "/ui"));
        using var client = mounted.CreateClient();

        using var response = await client.GetAsync("/ui", cancellationToken);
        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var links = Regex.Matches(html, "href=\"(/[^\"]*)\"").Select(match => match.Groups[1].Value).Distinct().ToList();
        var answers = new List<HttpStatusCode>();
        foreach (var link in links.Append("/ui/fonts/Recursive-latin.woff2"))
        {
            using var answer = await client.GetAsync(link, cancellationToken);
            answers.Add(answer.StatusCode);
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        links.Should().Contain("/ui/css/ledger.css").And.OnlyContain(link => link.StartsWith("/ui"));
        answers.Should().OnlyContain(status => status == HttpStatusCode.OK);
    }

    [Fact]
    public async Task Should_ReturnNotFound_When_PathIsPrefixedButNoPathBaseIsConfigured()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/ui", cancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public void Should_FailToStart_When_ConfiguredPathBaseDoesNotStartWithASlash()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var mounted = factory.WithWebHostBuilder(builder => builder.UseSetting("PathBase", "ui"));

        var act = () => mounted.CreateClient();

        act.Should().Throw<ArgumentException>().WithMessage("*must start with '/'*");
    }
}

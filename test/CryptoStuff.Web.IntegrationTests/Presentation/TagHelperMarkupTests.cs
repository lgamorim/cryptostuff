using CryptoStuff.Web.IntegrationTests.TestSupport;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoStuff.Web.IntegrationTests.Presentation;

/// <summary>The tag helpers for figures and times as Razor finds and binds them, since no page uses them yet.</summary>
public class TagHelperMarkupTests
{
    [Fact]
    public async Task Should_BindEveryElementAndAttribute_When_AViewUsesThem()
    {
        await using var app = new CryptoStuffWebFactory();
        await using var withTestViews = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services
            .AddRazorPages()
            .ConfigureApplicationPartManager(parts =>
                parts.ApplicationParts.Add(new CompiledRazorAssemblyPart(typeof(TagHelperMarkupTests).Assembly)))));
        var time = new DateTimeOffset(2026, 12, 3, 7, 10, 0, TimeSpan.Zero);

        var markup = await PartialRenderer.RenderAsync(withTestViews.Services, "/Presentation/TagHelpers.cshtml", time);

        markup.ReplaceLineEndings("\n").Trim().Split('\n').Should().Equal(
            """<span class="amount amount--loss"><span class="fig">(1,005.69)</span> <span class="cur">eur</span></span>""",
            """<span class="absent">unpriced</span>""",
            "<span>4,000</span>",
            """<span class="absent">none held</span>""",
            """<time datetime="2026-12-03T07:10:00Z">3 Dec 2026, 07:10 UTC</time>""",
            """<time datetime="2026-12-03T07:10:00Z">3 Dec 2026, 07:10</time>""");
    }
}

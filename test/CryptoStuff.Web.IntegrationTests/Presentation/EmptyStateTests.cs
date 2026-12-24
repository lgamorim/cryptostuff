using CryptoStuff.Web.IntegrationTests.TestSupport;
using CryptoStuff.Web.Presentation;

namespace CryptoStuff.Web.IntegrationTests.Presentation;

public class EmptyStateTests(WebHostFixture host)
{
    [Fact]
    public async Task Should_NameTheSectionByItsHeadingAndEndWithTheNextStep_When_Rendered()
    {
        var emptyState = new EmptyState("none", "No <coins>", "Their prices show here.", "Add one below.");

        var markup = await PartialRenderer.RenderAsync(host.Services, "/Pages/Shared/_EmptyState.cshtml", emptyState);

        markup.ReplaceLineEndings("\n").Trim().Should().Be(
            """
            <section class="section" aria-labelledby="none">
              <h2 id="none">No &lt;coins&gt;</h2>
              <p>Their prices show here.</p>
              <p class="note">Add one below.</p>
            </section>
            """.ReplaceLineEndings("\n"));
    }
}

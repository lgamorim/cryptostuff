using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.IntegrationTests.TestSupport;
using CryptoStuff.Web.Presentation;
using Microsoft.Playwright;

namespace CryptoStuff.Web.IntegrationTests.Presentation;

/// <summary>The problem panel, put into a page of the app, since no page shows one yet.</summary>
public class ProblemPanelTests(WebHostFixture host)
{
    private const string Red = "rgb(168, 38, 27)";

    [Fact]
    public async Task Should_OpenWithWhatDidNotHappenAndSayWhatToDo_When_ARequestFailed()
    {
        var panel = await ShowAsync(new ApiFailure { Code = ApiErrorCode.Unreachable }, Widths.Desktop);

        (await panel.InnerTextAsync()).Trim().Should().Be("Not recorded. The API did not answer. Check that it is running, then try again.");
        (await panel.Locator("strong").InnerTextAsync()).Should().Be("Not recorded.");
        (await panel.GetByRole(AriaRole.List).CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Should_ListWhatIsWrongWithEveryField_When_TheRequestWasInvalid()
    {
        var failure = new ApiFailure
        {
            Code = ApiErrorCode.RequestInvalid,
            FieldErrors = new Dictionary<string, IReadOnlyList<string>>
            {
                ["coins"] = ["coins is required."],
                ["days"] = ["days is too small.", "days is odd."],
            },
        };

        var panel = await ShowAsync(failure, Widths.Desktop);

        (await panel.GetByRole(AriaRole.Listitem).AllInnerTextsAsync())
            .Should().Equal("coins is required.", "days is too small.", "days is odd.");
    }

    [Fact]
    public async Task Should_ShowMarkupAsText_When_TheApisWordsHoldSome()
    {
        const string Markup = "<img src=x onerror=alert(1)>";
        var ruleViolated = new ApiFailure { Code = ApiErrorCode.RuleViolated, Detail = Markup };

        var detail = await ShowAsync(ruleViolated, Widths.Desktop);
        var fields = await ShowAsync(ApiFailure.Refused("coin", Markup), Widths.Desktop);

        (await detail.InnerTextAsync()).Should().Contain(Markup);
        (await fields.InnerTextAsync()).Should().Contain(Markup);
        (await detail.Locator("img").CountAsync()).Should().Be(0);
        (await fields.Locator("img").CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Should_CarryARedBarBesideRedOpeningWords_When_Shown()
    {
        var panel = await ShowAsync(new ApiFailure { Code = ApiErrorCode.NotFound }, Widths.Desktop);

        var bar = await panel.EvaluateAsync<string[]>(
            "panel => { const style = getComputedStyle(panel); return [style.borderLeftStyle, style.borderLeftWidth, style.borderLeftColor]; }");
        var opening = await panel.Locator("strong").EvaluateAsync<string>("words => getComputedStyle(words).color");

        bar.Should().Equal("solid", "4px", Red);
        opening.Should().Be(Red);
    }

    [Fact]
    public async Task Should_NotScrollSideways_When_TheApisWordsHoldALongIdOnAPhone()
    {
        var failure = new ApiFailure { Code = ApiErrorCode.RuleViolated, Detail = $"No coin has id '{new string('x', 90)}'." };

        var panel = await ShowAsync(failure, Widths.Phone);

        (await LayoutProblems.FindSidewaysOverflowAsync(panel.Page, Widths.Phone)).Should().BeEmpty();
    }

    private async Task<ILocator> ShowAsync(ApiFailure failure, int width)
    {
        var markup = await PartialRenderer.RenderAsync(host.Services, "/Pages/Shared/_Problem.cshtml", new ProblemPanel("Not recorded.", failure));
        var page = await host.OpenAsync("/", width);
        await page.GetByRole(AriaRole.Main).EvaluateAsync("(main, markup) => { main.innerHTML = markup; }", markup);

        // The role is the panel's own, so a panel that is not there is found missing by it.
        var panel = page.GetByRole(AriaRole.Alert);
        (await panel.CountAsync()).Should().Be(1);
        return panel;
    }
}

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web.UnitTests;

public class NavScreenTagHelperTests
{
    [Fact]
    public void Should_MarkTheLinkAsTheCurrentPage_When_ItsScreenIsShowing()
    {
        var output = Render(linkScreen: "Market", showing: "Market");

        output.Attributes.Should().ContainSingle()
            .Which.Should().Be(new TagHelperAttribute("aria-current", "page"));
    }

    [Theory]
    [InlineData("Alerts")]
    [InlineData("market")]
    [InlineData("")]
    [InlineData(null)]
    public void Should_LeaveTheLinkUnmarked_When_AnotherScreenOrNoneIsShowing(string? showing)
    {
        var output = Render(linkScreen: "Market", showing);

        output.Attributes.Should().BeEmpty();
    }

    private static TagHelperOutput Render(string linkScreen, string? showing)
    {
        var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
        {
            ["Screen"] = showing,
        };
        var tagHelper = new NavScreenTagHelper
        {
            Screen = linkScreen,
            ViewContext = new ViewContext { ViewData = viewData },
        };
        var context = new TagHelperContext([], new Dictionary<object, object>(), uniqueId: "link");
        var output = new TagHelperOutput("a", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        tagHelper.Process(context, output);

        return output;
    }
}

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web;

/// <summary>
/// Marks a navigation link as the current one while the screen it names is
/// showing: <c>aria-current</c> tells assistive technology, and the stylesheet
/// draws the mark from the same attribute, so the two cannot disagree.
/// </summary>
/// <remarks>
/// A page names its screen in <c>ViewData["Screen"]</c> rather than being
/// matched by its address, since a page without a navigation entry of its own
/// belongs to another page's screen, as the Coin page will to Market.
/// </remarks>
[HtmlTargetElement("a", Attributes = ScreenAttribute)]
public sealed class NavScreenTagHelper : TagHelper
{
    private const string ScreenAttribute = "nav-screen";

    /// <summary>The screen the link leads to.</summary>
    [HtmlAttributeName(ScreenAttribute)]
    public required string Screen { get; set; }

    /// <summary>The view being rendered, whose data names the screen showing.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public required ViewContext ViewContext { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (Screen.Equals(ViewContext.ViewData["Screen"]))
        {
            output.Attributes.SetAttribute("aria-current", "page");
        }
    }
}

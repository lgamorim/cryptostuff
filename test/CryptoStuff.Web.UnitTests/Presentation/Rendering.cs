using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web.UnitTests.Presentation;

/// <summary>Runs a tag helper as a page would and gives the markup it writes.</summary>
internal static class Rendering
{
    /// <summary>The markup <paramref name="tagHelper"/> writes in place of <paramref name="element"/>.</summary>
    public static async Task<string> RenderAsync(this TagHelper tagHelper, string element, params TagHelperAttribute[] attributes)
    {
        var context = new TagHelperContext([], new Dictionary<object, object>(), uniqueId: "element");
        var output = new TagHelperOutput(element, [.. attributes], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()))
        {
            TagMode = TagMode.SelfClosing,
        };

        await tagHelper.ProcessAsync(context, output);

        await using var markup = new StringWriter();
        output.WriteTo(markup, HtmlEncoder.Default);
        return markup.ToString();
    }
}

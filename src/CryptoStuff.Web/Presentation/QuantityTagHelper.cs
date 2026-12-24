using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web.Presentation;

/// <summary>Writes a quantity of a coin, or a count, in full: <c>&lt;quantity value="holding.Quantity" /&gt;</c>.</summary>
[HtmlTargetElement("quantity", Attributes = "value")]
public sealed class QuantityTagHelper : TagHelper
{
    /// <summary>The quantity; null when there is none.</summary>
    public decimal? Value { get; set; }

    /// <summary>What to say when there is no quantity.</summary>
    public string Missing { get; set; } = MissingFigure.DefaultWords;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        if (Value is { } value)
        {
            output.Content.SetContent(Figures.Quantity(value));
        }
        else
        {
            MissingFigure.Write(output, Missing);
        }
    }
}

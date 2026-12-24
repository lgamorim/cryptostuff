using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web.Presentation;

/// <summary>
/// Writes an amount of money in the accounting style, such as
/// <c>&lt;amount value="total" currency="usd" can-be-loss="true" missing="unpriced" /&gt;</c>.
/// The stylesheet lines up a column's digits by the classes written here.
/// </summary>
[HtmlTargetElement("amount", Attributes = "value")]
public sealed class AmountTagHelper : TagHelper
{
    /// <summary>The amount; null when there is none.</summary>
    public decimal? Value { get; set; }

    /// <summary>The code of the currency it is in; null where the column heading or the text around it says.</summary>
    public string? Currency { get; set; }

    /// <summary>
    /// Whether a negative amount is a loss, written red and in parentheses.
    /// Any other negative amount keeps its minus sign: it is an error to be
    /// seen, not a loss.
    /// </summary>
    public bool CanBeLoss { get; set; }

    /// <summary>What to say when there is no amount, such as <c>unpriced</c>.</summary>
    public string Missing { get; set; } = MissingFigure.DefaultWords;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        if (Value is not { } value)
        {
            MissingFigure.Write(output, Missing);
            return;
        }

        var isLoss = CanBeLoss && value < 0;
        output.AddClass("amount", HtmlEncoder.Default);
        if (isLoss)
        {
            output.AddClass("amount--loss", HtmlEncoder.Default);
        }

        output.Content.SetHtmlContent(Span("fig", isLoss ? $"({Figures.Amount(-value)})" : Figures.Amount(value)));
        if (Currency is not null)
        {
            output.Content.Append(" ").AppendHtml(Span("cur", Currency.ToLowerInvariant()));
        }
    }

    private static TagBuilder Span(string cssClass, string text)
    {
        var span = new TagBuilder("span");
        span.AddCssClass(cssClass);
        span.InnerHtml.Append(text);
        return span;
    }
}

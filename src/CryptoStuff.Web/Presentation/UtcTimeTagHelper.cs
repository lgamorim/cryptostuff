using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web.Presentation;

/// <summary>Writes a point in time in UTC, to the minute, and to the second for machines: <c>&lt;utc-time value="alert.TriggeredAt" /&gt;</c>.</summary>
[HtmlTargetElement("utc-time", Attributes = "value")]
public sealed class UtcTimeTagHelper : TagHelper
{
    /// <summary>The time, at any offset.</summary>
    public DateTimeOffset Value { get; set; }

    /// <summary>Whether the text says it is in UTC; false only where the column heading does.</summary>
    public bool Labelled { get; set; } = true;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "time";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("datetime", Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
        output.Content.SetContent(Labelled ? $"{Figures.UtcTime(Value)} UTC" : Figures.UtcTime(Value));
    }
}

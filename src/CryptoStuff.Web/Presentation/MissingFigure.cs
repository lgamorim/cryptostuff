using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CryptoStuff.Web.Presentation;

/// <summary>Says in words that there is no figure, so that none reads as zero or a blank.</summary>
internal static class MissingFigure
{
    /// <summary>The words that are true of any missing figure, for a page that names no better ones.</summary>
    public const string DefaultWords = "not reported";

    /// <summary>Writes <paramref name="words"/> where the figure would have been.</summary>
    public static void Write(TagHelperOutput output, string words)
    {
        output.AddClass("absent", HtmlEncoder.Default);
        output.Content.SetContent(words);
    }
}

namespace CryptoStuff.Web.IntegrationTests.TestSupport;

/// <summary>A page the browser tests open, and a path that reaches it.</summary>
/// <param name="Page">The page's name, as Razor Pages knows it: its path under <c>Pages/</c>, without the extension.</param>
/// <param name="Path">The path to open, with a value in place of each route parameter.</param>
public sealed record CheckedPage(string Page, string Path)
{
    /// <summary>
    /// Every page the app serves. A new page is added here with the milestone
    /// that brings it: <see cref="PageCoverageTests"/> fails until it is.
    /// </summary>
    public static IReadOnlyList<CheckedPage> All { get; } =
    [
        new("/Index", "/"),
    ];
}

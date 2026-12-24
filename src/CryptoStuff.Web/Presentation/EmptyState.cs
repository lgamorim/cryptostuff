namespace CryptoStuff.Web.Presentation;

/// <summary>What the <c>_EmptyState</c> partial shows in place of content that is not there yet.</summary>
/// <param name="HeadingId">The heading's id, unique on the page, which names the section to a screen reader.</param>
/// <param name="Heading">What there is none of.</param>
/// <param name="Explanation">What will show here.</param>
/// <param name="NextStep">What to do about it now.</param>
public sealed record EmptyState(string HeadingId, string Heading, string Explanation, string NextStep);

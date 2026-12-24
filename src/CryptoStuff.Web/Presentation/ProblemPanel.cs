using CryptoStuff.Web.ApiClient;

namespace CryptoStuff.Web.Presentation;

/// <summary>What the <c>_Problem</c> partial shows of a failed request.</summary>
/// <param name="Opening">
/// The words the panel opens with, which say what did not happen, such as
/// <c>Not recorded.</c>: only the page knows what was attempted.
/// </param>
/// <param name="Failure">Why it did not happen.</param>
public sealed record ProblemPanel(string Opening, ApiFailure Failure);

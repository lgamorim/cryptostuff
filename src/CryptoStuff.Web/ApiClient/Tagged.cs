namespace CryptoStuff.Web.ApiClient;

/// <summary>A value with the entity tag it was read under, which its next write sends back in <c>If-Match</c>.</summary>
/// <param name="Value">The value the API answered with.</param>
/// <param name="ETag">Its strong entity tag as the API wrote it, quotes included, such as <c>"3"</c>.</param>
public sealed record Tagged<TValue>(TValue Value, string ETag)
    where TValue : class;

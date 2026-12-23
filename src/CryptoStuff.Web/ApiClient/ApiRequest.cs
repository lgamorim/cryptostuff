namespace CryptoStuff.Web.ApiClient;

/// <summary>Builds the requests the clients send.</summary>
internal static class ApiRequest
{
    /// <summary>
    /// A request to <paramref name="route"/>, relative to the API's base
    /// address and written the same under any culture, with
    /// <paramref name="body"/> as its JSON when there is one.
    /// </summary>
    public static HttpRequestMessage To(HttpMethod method, FormattableString route, object? body = null) =>
        new(method, FormattableString.Invariant(route))
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType(), options: ApiJson.Options),
        };
}

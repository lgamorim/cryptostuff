using System.Net;
using CryptoStuff.Core;

namespace CryptoStuff.CoinMarketCap;

/// <summary>Maps a failed <see cref="CoinMarketCapResponse{TValue}"/> to a <see cref="ServiceErrorCode"/>.</summary>
internal static class CoinMarketCapErrorMapper
{
    /// <summary>
    /// Maps <paramref name="response"/> to a <see cref="ServiceErrorCode"/>: a
    /// timeout becomes <see cref="ServiceErrorCode.RequestTimedOut"/>, `429`
    /// becomes <see cref="ServiceErrorCode.RateLimited"/>, and anything else —
    /// a `400` the caller has not told apart, the `401`, `402` and `403` plan
    /// refusals, any `5xx`, or no response at all — becomes
    /// <see cref="ServiceErrorCode.UpstreamUnavailable"/>. CoinMarketCap
    /// answers an unknown coin or a bad argument with `400`, never `404`, so
    /// no status maps to <see cref="ServiceErrorCode.NotFound"/> here.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="response"/> is successful.</exception>
    public static ServiceErrorCode Map<TValue>(CoinMarketCapResponse<TValue> response)
    {
        if (response.IsSuccess)
        {
            throw new ArgumentException("Cannot map a successful response to an error code.", nameof(response));
        }

        return (response.IsTimeout, response.StatusCode) switch
        {
            (true, _) => ServiceErrorCode.RequestTimedOut,
            (false, HttpStatusCode.TooManyRequests) => ServiceErrorCode.RateLimited,
            _ => ServiceErrorCode.UpstreamUnavailable,
        };
    }

    /// <summary>
    /// Whether <paramref name="response"/> is a `400` whose error message
    /// starts <c>Invalid value for '<paramref name="parameter"/>'</c>, the form
    /// Milestone `8.7`'s live run saw CoinMarketCap reject an argument in
    /// (<c>Invalid value for 'convert': 'XYZ'</c>), telling a rejected argument
    /// apart from other bad requests, such as a plan refusing a second
    /// <c>convert</c> currency.
    /// </summary>
    public static bool RejectsParameter<TValue>(CoinMarketCapResponse<TValue> response, string parameter) =>
        response.StatusCode == HttpStatusCode.BadRequest
        && response.ErrorMessage?.StartsWith($"Invalid value for '{parameter}'", StringComparison.Ordinal) == true;

    /// <summary>
    /// The value <paramref name="response"/> rejects for
    /// <paramref name="parameter"/>, from a `400` worded
    /// <c>Invalid value for 'slug': 'notacoin'</c>, or null when it rejects no
    /// non-empty value of that parameter in that form. A rejected <c>slug</c>
    /// names the first unknown slug alone, however many there are.
    /// </summary>
    public static string? RejectedValue<TValue>(CoinMarketCapResponse<TValue> response, string parameter)
    {
        var prefix = $"Invalid value for '{parameter}': '";
        return response.StatusCode == HttpStatusCode.BadRequest
            && response.ErrorMessage is { } message
            && message.Length > prefix.Length + 1
            && message.StartsWith(prefix, StringComparison.Ordinal)
            && message.EndsWith('\'')
            ? message[prefix.Length..^1]
            : null;
    }
}

namespace CryptoStuff.Web.ApiClient;

/// <summary>A coin id as one segment of a route's path.</summary>
internal static class CoinSegment
{
    /// <summary>
    /// Refuses a coin no path can carry; null when it can be sent. An address
    /// drops a <c>..</c> with the segment before it, escaped or not, so
    /// removing the coin <c>..</c> from watchlist 7 would be
    /// <c>DELETE watchlists/7/</c>, which deletes the watchlist.
    /// </summary>
    public static ApiFailure? Refuse(string coin)
    {
        if (string.IsNullOrWhiteSpace(coin))
        {
            return ApiFailure.Refused("coin", "coin is required.");
        }

        return coin is "." or ".." ? ApiFailure.Refused("coin", "coin must be a coin id, such as bitcoin.") : null;
    }

    /// <summary>Escapes a coin that <see cref="Refuse"/> did not.</summary>
    public static string Escape(string coin) => Uri.EscapeDataString(coin);
}

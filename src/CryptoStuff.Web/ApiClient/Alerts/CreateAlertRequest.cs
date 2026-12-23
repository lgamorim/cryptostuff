namespace CryptoStuff.Web.ApiClient.Alerts;

/// <summary>What <c>POST /alerts</c> is sent. The API reports a missing value as a field error.</summary>
public sealed record CreateAlertRequest
{
    /// <summary>The id of the coin to watch, in any case; it never changes.</summary>
    public required string? CoinId { get; init; }

    /// <summary>The currency to read the price in, in any case; it never changes.</summary>
    public required string? VsCurrency { get; init; }

    /// <summary>Which way the price has to move past the threshold.</summary>
    public required AlertDirection? Direction { get; init; }

    /// <summary>The price at which the alert is met; greater than zero.</summary>
    public required decimal? Threshold { get; init; }
}

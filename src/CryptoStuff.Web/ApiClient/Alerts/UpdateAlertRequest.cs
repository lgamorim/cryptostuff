namespace CryptoStuff.Web.ApiClient.Alerts;

/// <summary>What <c>PUT /alerts/{id}</c> is sent. The API reports a missing value as a field error.</summary>
public sealed record UpdateAlertRequest
{
    /// <summary>The new direction.</summary>
    public required AlertDirection? Direction { get; init; }

    /// <summary>The new threshold; greater than zero.</summary>
    public required decimal? Threshold { get; init; }
}

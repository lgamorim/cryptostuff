namespace CryptoStuff.Web.ApiClient.Alerts;

/// <summary>A price alert, as the <c>/alerts</c> routes answer it.</summary>
public sealed record AlertView
{
    /// <summary>The alert's id.</summary>
    public required int Id { get; init; }

    /// <summary>The id of the coin it watches.</summary>
    public required string CoinId { get; init; }

    /// <summary>The lowercase code of the currency it reads the price in.</summary>
    public required string VsCurrency { get; init; }

    /// <summary>Which way the price has to move past the threshold.</summary>
    public required AlertDirection Direction { get; init; }

    /// <summary>The price at which it is met.</summary>
    public required decimal Threshold { get; init; }

    /// <summary>Whether it still waits for its price.</summary>
    public required AlertState State { get; init; }

    /// <summary>Whether it was re-armed and waits for the price to come back past the threshold before it can trigger again.</summary>
    public required bool AwaitingReset { get; init; }

    /// <summary>When it triggered, in UTC; null while it is armed.</summary>
    public required DateTimeOffset? TriggeredAt { get; init; }

    /// <summary>The price it triggered at; null while it is armed.</summary>
    public required decimal? TriggeredPrice { get; init; }

    /// <summary>The alert's version, one higher after every change.</summary>
    public required int Version { get; init; }
}

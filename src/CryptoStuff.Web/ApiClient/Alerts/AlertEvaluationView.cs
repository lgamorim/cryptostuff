namespace CryptoStuff.Web.ApiClient.Alerts;

/// <summary>What <c>POST /alerts/check</c> answers.</summary>
public sealed record AlertEvaluationView
{
    /// <summary>The alerts the check triggered; empty when none did.</summary>
    public required IReadOnlyList<TriggeredAlertView> Triggered { get; init; }

    /// <summary>The armed alerts that had no price, which stay armed; empty when every one had.</summary>
    public required IReadOnlyList<UnpricedAlertView> Unpriced { get; init; }
}

/// <summary>An alert a check triggered.</summary>
public sealed record TriggeredAlertView
{
    /// <summary>The alert's id.</summary>
    public required int Id { get; init; }

    /// <summary>The id of the coin it watches.</summary>
    public required string CoinId { get; init; }

    /// <summary>The lowercase code of the currency it reads the price in.</summary>
    public required string VsCurrency { get; init; }

    /// <summary>Which way the price had to move past the threshold.</summary>
    public required AlertDirection Direction { get; init; }

    /// <summary>The price at which it was met.</summary>
    public required decimal Threshold { get; init; }

    /// <summary>The price that met it.</summary>
    public required decimal Price { get; init; }

    /// <summary>When it triggered, in UTC.</summary>
    public required DateTimeOffset TriggeredAt { get; init; }
}

/// <summary>An alert a check had no price for.</summary>
public sealed record UnpricedAlertView
{
    /// <summary>The alert's id.</summary>
    public required int Id { get; init; }

    /// <summary>The id of the coin it watches.</summary>
    public required string CoinId { get; init; }

    /// <summary>The lowercase code of the currency it had no price in.</summary>
    public required string VsCurrency { get; init; }
}

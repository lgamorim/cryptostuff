namespace CryptoStuff.Web.ApiClient.Alerts;

/// <summary>Which way a price has to move past an alert's threshold.</summary>
public enum AlertDirection
{
    /// <summary>To the threshold or higher (<c>above</c>).</summary>
    Above,

    /// <summary>To the threshold or lower (<c>below</c>).</summary>
    Below,
}

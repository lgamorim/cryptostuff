namespace CryptoStuff.Web.ApiClient.Alerts;

/// <summary>Whether an alert still waits for its price.</summary>
public enum AlertState
{
    /// <summary>Waiting (<c>armed</c>).</summary>
    Armed,

    /// <summary>Met (<c>triggered</c>).</summary>
    Triggered,
}

namespace CryptoStuff.Web.ApiClient;

/// <summary>What the status line can say of the API.</summary>
public enum ApiReadiness
{
    /// <summary>The API answers and its database is ready.</summary>
    Ready,

    /// <summary>The API answers, but its database cannot serve it.</summary>
    DatabaseNotReady,

    /// <summary>The API gave no answer in time, or none it is known to give.</summary>
    Unreachable,
}

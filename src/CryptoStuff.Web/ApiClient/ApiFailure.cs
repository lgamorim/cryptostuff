using System.Collections.ObjectModel;

namespace CryptoStuff.Web.ApiClient;

/// <summary>A request to the REST API that gave no value, and what is known about why.</summary>
public sealed record ApiFailure
{
    /// <summary>Why it failed.</summary>
    public required ApiErrorCode Code { get; init; }

    /// <summary>The API's own words for this failure, written for its clients; null when it gave none.</summary>
    public string? Detail { get; init; }

    /// <summary>What is wrong with each field of an invalid request, by the name the API gives the field; empty for any other failure.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> FieldErrors { get; init; } =
        ReadOnlyDictionary<string, IReadOnlyList<string>>.Empty;

    /// <summary>How long the API asks to wait before the request is sent again; null when it does not say.</summary>
    public TimeSpan? RetryAfter { get; init; }

    /// <summary>
    /// Whether the request was a write, so that a page can say what became of
    /// the change; false for a request that never left.
    /// </summary>
    public bool IsWrite { get; init; }

    /// <summary>The failure of a request that never left, for the reason the API would have given for <paramref name="field"/>.</summary>
    public static ApiFailure Refused(string field, string message) =>
        new()
        {
            Code = ApiErrorCode.RequestInvalid,
            FieldErrors = new Dictionary<string, IReadOnlyList<string>> { [field] = [message] },
        };
}

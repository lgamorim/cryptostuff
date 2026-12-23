using System.Diagnostics.CodeAnalysis;

namespace CryptoStuff.Web.ApiClient;

/// <summary>The outcome of a request to the REST API that answers with no body.</summary>
public sealed record ApiResult
{
    private ApiResult(ApiFailure? failure) => Failure = failure;

    /// <summary>Why the request failed; null when it succeeded.</summary>
    public ApiFailure? Failure { get; }

    /// <summary>Whether the request succeeded.</summary>
    [MemberNotNullWhen(false, nameof(Failure))]
    public bool IsSuccess => Failure is null;

    /// <summary>The outcome of a request that succeeded.</summary>
    public static ApiResult Success() => new(failure: null);

    /// <summary>The outcome of a request that failed.</summary>
    public static ApiResult Failed(ApiFailure failure) => new(failure);
}

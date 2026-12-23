using System.Diagnostics.CodeAnalysis;

namespace CryptoStuff.Web.ApiClient;

/// <summary>The outcome of a request to the REST API: the value it answered with, or why there is none.</summary>
public sealed record ApiResult<TValue>
    where TValue : class
{
    private ApiResult(TValue? value, ApiFailure? failure)
    {
        Value = value;
        Failure = failure;
    }

    /// <summary>What the API answered; null when the request failed.</summary>
    public TValue? Value { get; }

    /// <summary>Why the request failed; null when it succeeded.</summary>
    public ApiFailure? Failure { get; }

    /// <summary>Whether the request succeeded.</summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Failure))]
    public bool IsSuccess => Failure is null;

    /// <summary>The outcome of a request answered with <paramref name="value"/>.</summary>
    public static ApiResult<TValue> Success(TValue value) => new(value, failure: null);

    /// <summary>The outcome of a request that failed.</summary>
    public static ApiResult<TValue> Failed(ApiFailure failure) => new(value: null, failure);
}

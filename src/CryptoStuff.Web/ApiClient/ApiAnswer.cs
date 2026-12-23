using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text.Json;

namespace CryptoStuff.Web.ApiClient;

/// <summary>Reads what a response to a request means under the API's contract.</summary>
internal static class ApiAnswer
{
    /// <summary>An answer the API does not give; nothing of it is kept.</summary>
    public static readonly ApiFailure Unexpected = new() { Code = ApiErrorCode.Unexpected };

    private static readonly ApiFailure UnreadableAnswer = new() { Code = ApiErrorCode.UnreadableAnswer };

    /// <summary>
    /// Reads a failed response. A status is taken as the API's word only with
    /// the ProblemDetails the API sends it with, holding field errors for a
    /// <c>400</c> and a detail otherwise: a wrong base address or a proxy
    /// answers with the same statuses.
    /// </summary>
    public static ApiFailure ReadFailure(HttpResponseMessage response, byte[] body)
    {
        // Nothing of an unexpected answer is kept: in Development, the body of
        // the API's 500 holds the exception and the request's headers, the key
        // among them.
        if (CodeOf(response.StatusCode) is not { } code || ReadProblem(response, body) is not { } problem)
        {
            return Unexpected;
        }

        var fieldErrors = ReadFieldErrors(problem);
        var isExplained = code == ApiErrorCode.RequestInvalid ? fieldErrors.Count > 0 : !string.IsNullOrWhiteSpace(problem.Detail);
        return isExplained
            ? new ApiFailure
            {
                Code = code,
                Detail = problem.Detail,
                FieldErrors = fieldErrors,
                RetryAfter = response.Headers.RetryAfter?.Delta,
            }
            : Unexpected;
    }

    /// <summary>Reads a body as <typeparamref name="TValue"/>; null when it holds none the wire type accepts.</summary>
    public static TValue? ReadValue<TValue>(byte[] body)
        where TValue : class
    {
        try
        {
            return JsonSerializer.Deserialize<TValue>(body, ApiJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// What a success without a readable value means. The API sends a value as
    /// JSON and says so. A body of another type, or one that names none, is not
    /// its answer, such as a proxy's sign-in page, and says nothing of whether
    /// a write was saved.
    /// </summary>
    public static ApiFailure ReadUnreadableSuccess(HttpResponseMessage response, byte[] body)
    {
        var mayBeTheApis = response.Content.Headers.ContentType is { } type
            ? type.MediaType == MediaTypeNames.Application.Json
            : body.Length == 0;
        return mayBeTheApis ? UnreadableAnswer : Unexpected;
    }

    /// <summary>
    /// Reads a response's entity tag; null when it has none a later
    /// <c>If-Match</c> could match, which compares strongly and so never
    /// matches a weak one.
    /// </summary>
    public static string? ReadStrongTag(HttpResponseHeaders headers) =>
        headers.ETag is { IsWeak: false } tag ? tag.Tag : null;

    private static ApiErrorCode? CodeOf(HttpStatusCode status) =>
        status switch
        {
            HttpStatusCode.BadRequest => ApiErrorCode.RequestInvalid,
            HttpStatusCode.Unauthorized => ApiErrorCode.KeyRejected,
            HttpStatusCode.NotFound => ApiErrorCode.NotFound,
            HttpStatusCode.Conflict => ApiErrorCode.Conflict,
            HttpStatusCode.PreconditionFailed => ApiErrorCode.PreconditionFailed,
            HttpStatusCode.UnprocessableEntity => ApiErrorCode.RuleViolated,
            HttpStatusCode.TooManyRequests => ApiErrorCode.RateLimited,
            HttpStatusCode.NotImplemented => ApiErrorCode.Unsupported,
            HttpStatusCode.BadGateway => ApiErrorCode.UpstreamUnavailable,
            HttpStatusCode.ServiceUnavailable => ApiErrorCode.DatabaseBusy,
            HttpStatusCode.GatewayTimeout => ApiErrorCode.RequestTimedOut,
            _ => null,
        };

    private static Problem? ReadProblem(HttpResponseMessage response, byte[] body) =>
        response.Content.Headers.ContentType?.MediaType == MediaTypeNames.Application.ProblemJson ? ReadValue<Problem>(body) : null;

    // The serializer refuses a null among a field's messages, but not one in
    // place of them.
    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ReadFieldErrors(Problem problem) =>
        (problem.Errors ?? [])
        .Where(error => error.Value is not null)
        .ToDictionary(error => error.Key, error => error.Value);

    private sealed record Problem
    {
        public string? Detail { get; init; }

        public Dictionary<string, IReadOnlyList<string>>? Errors { get; init; }
    }
}

using System.Net;

namespace CryptoStuff.Web.ApiClient;

/// <summary>
/// Sends a request to the REST API and reads its answer. Every failure but the
/// caller's own cancellation comes back as an <see cref="ApiFailure"/>, so one
/// failed request never takes down the page that made it.
/// </summary>
/// <param name="httpClient">
/// A client whose base address is the API's and whose headers carry its key.
/// Its time limit is left at the default 100 seconds: the API may wait 30 on
/// the market data provider, and as long again on its database.
/// </param>
public sealed class ApiConnection(HttpClient httpClient)
{
    private static readonly ApiFailure Unreachable = new() { Code = ApiErrorCode.Unreachable };

    /// <summary>Sends a request that is answered with a <typeparamref name="TValue"/>.</summary>
    public Task<ApiResult<TValue>> SendAsync<TValue>(HttpRequestMessage request, CancellationToken cancellationToken)
        where TValue : class =>
        ExchangeAsync(
            request,
            (response, body, fail) => ApiAnswer.ReadValue<TValue>(body) is { } value
                ? ApiResult<TValue>.Success(value)
                : fail(ApiAnswer.ReadUnreadableSuccess(response, body)),
            ApiResult<TValue>.Failed,
            cancellationToken);

    /// <summary>Sends a request that is answered with a <typeparamref name="TValue"/> under an entity tag.</summary>
    public Task<ApiResult<Tagged<TValue>>> SendForTaggedAsync<TValue>(HttpRequestMessage request, CancellationToken cancellationToken)
        where TValue : class =>
        ExchangeAsync(
            request,
            (response, body, fail) => ApiAnswer.ReadValue<TValue>(body) is { } value && ApiAnswer.ReadStrongTag(response.Headers) is { } tag
                ? ApiResult<Tagged<TValue>>.Success(new Tagged<TValue>(value, tag))
                : fail(ApiAnswer.ReadUnreadableSuccess(response, body)),
            ApiResult<Tagged<TValue>>.Failed,
            cancellationToken);

    /// <summary>Sends a request that is answered with no body.</summary>
    public Task<ApiResult> SendForNothingAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        ExchangeAsync(
            request,
            (response, _, fail) => response.StatusCode == HttpStatusCode.NoContent ? ApiResult.Success() : fail(ApiAnswer.Unexpected),
            ApiResult.Failed,
            cancellationToken);

    private async Task<TResult> ExchangeAsync<TResult>(
        HttpRequestMessage request,
        Func<HttpResponseMessage, byte[], Func<ApiFailure, TResult>, TResult> readSuccess,
        Func<ApiFailure, TResult> toResult,
        CancellationToken cancellationToken)
    {
        // The API reads with GET alone.
        var isWrite = request.Method != HttpMethod.Get;
        TResult Fail(ApiFailure failure) => toResult(failure with { IsWrite = isWrite });

        try
        {
            using (request)
            {
                using var response = await httpClient.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                return response.IsSuccessStatusCode ? readSuccess(response, body, Fail) : Fail(ApiAnswer.ReadFailure(response, body));
            }
        }
        catch (HttpRequestException)
        {
            return Fail(Unreachable);
        }

        // Cancelled, but not by the caller: the client's own time limit passed.
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Fail(Unreachable);
        }
    }
}

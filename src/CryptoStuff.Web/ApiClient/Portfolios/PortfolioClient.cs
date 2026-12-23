using System.Net.Http.Headers;

namespace CryptoStuff.Web.ApiClient.Portfolios;

/// <summary>
/// The API's <c>/portfolios</c> routes. A portfolio comes with the entity tag
/// it was read under, and every write to one takes that tag back: the API
/// would let a write without it overwrite a change made since.
/// </summary>
public sealed class PortfolioClient(ApiConnection connection)
{
    /// <summary><c>GET /portfolios</c>: every portfolio, ordered by id. The list has no entity tags.</summary>
    public Task<ApiResult<IReadOnlyList<PortfolioView>>> ListAsync(CancellationToken cancellationToken) =>
        connection.SendAsync<IReadOnlyList<PortfolioView>>(ApiRequest.To(HttpMethod.Get, $"portfolios"), cancellationToken);

    /// <summary><c>POST /portfolios</c>: creates an empty portfolio.</summary>
    public Task<ApiResult<Tagged<PortfolioView>>> CreateAsync(CreatePortfolioRequest portfolio, CancellationToken cancellationToken) =>
        connection.SendForTaggedAsync<PortfolioView>(ApiRequest.To(HttpMethod.Post, $"portfolios", portfolio), cancellationToken);

    /// <summary><c>GET /portfolios/{id}</c>: one portfolio.</summary>
    public Task<ApiResult<Tagged<PortfolioView>>> GetAsync(int id, CancellationToken cancellationToken) =>
        connection.SendForTaggedAsync<PortfolioView>(ApiRequest.To(HttpMethod.Get, $"portfolios/{id}"), cancellationToken);

    /// <summary><c>PUT /portfolios/{id}</c>: replaces a portfolio's name and cost-basis method.</summary>
    public Task<ApiResult<Tagged<PortfolioView>>> UpdateAsync(
        int id, UpdatePortfolioRequest portfolio, string etag, CancellationToken cancellationToken) =>
        ChangeAsync(ApiRequest.To(HttpMethod.Put, $"portfolios/{id}", portfolio), etag, cancellationToken);

    /// <summary><c>DELETE /portfolios/{id}</c>: deletes a portfolio with its transactions.</summary>
    public Task<ApiResult> DeleteAsync(int id, string etag, CancellationToken cancellationToken)
    {
        var request = ApiRequest.To(HttpMethod.Delete, $"portfolios/{id}");
        return RefuseOrAttach(request, etag) is { } refusal
            ? Task.FromResult(ApiResult.Failed(refusal))
            : connection.SendForNothingAsync(request, cancellationToken);
    }

    /// <summary><c>POST /portfolios/{id}/transactions</c>: records a transaction; the answer is the whole portfolio.</summary>
    public Task<ApiResult<Tagged<PortfolioView>>> AddTransactionAsync(
        int id, TransactionRequest transaction, string etag, CancellationToken cancellationToken) =>
        ChangeAsync(ApiRequest.To(HttpMethod.Post, $"portfolios/{id}/transactions", transaction), etag, cancellationToken);

    /// <summary><c>GET /portfolios/{id}/transactions/{txId}</c>: one transaction, under its portfolio's entity tag.</summary>
    public Task<ApiResult<Tagged<PortfolioTransactionView>>> GetTransactionAsync(int id, int transactionId, CancellationToken cancellationToken) =>
        connection.SendForTaggedAsync<PortfolioTransactionView>(
            ApiRequest.To(HttpMethod.Get, $"portfolios/{id}/transactions/{transactionId}"), cancellationToken);

    /// <summary><c>PUT /portfolios/{id}/transactions/{txId}</c>: replaces a transaction; the answer is the whole portfolio.</summary>
    public Task<ApiResult<Tagged<PortfolioView>>> ReplaceTransactionAsync(
        int id, int transactionId, TransactionRequest transaction, string etag, CancellationToken cancellationToken) =>
        ChangeAsync(
            ApiRequest.To(HttpMethod.Put, $"portfolios/{id}/transactions/{transactionId}", transaction), etag, cancellationToken);

    /// <summary><c>DELETE /portfolios/{id}/transactions/{txId}</c>: deletes a transaction; the answer is the whole portfolio.</summary>
    public Task<ApiResult<Tagged<PortfolioView>>> RemoveTransactionAsync(
        int id, int transactionId, string etag, CancellationToken cancellationToken) =>
        ChangeAsync(ApiRequest.To(HttpMethod.Delete, $"portfolios/{id}/transactions/{transactionId}"), etag, cancellationToken);

    /// <summary><c>GET /portfolios/{id}/valuation</c>: a portfolio's holdings at live prices.</summary>
    public Task<ApiResult<PortfolioValuationView>> GetValuationAsync(int id, CancellationToken cancellationToken) =>
        connection.SendAsync<PortfolioValuationView>(ApiRequest.To(HttpMethod.Get, $"portfolios/{id}/valuation"), cancellationToken);

    private Task<ApiResult<Tagged<PortfolioView>>> ChangeAsync(HttpRequestMessage request, string etag, CancellationToken cancellationToken) =>
        RefuseOrAttach(request, etag) is { } refusal
            ? Task.FromResult(ApiResult<Tagged<PortfolioView>>.Failed(refusal))
            : connection.SendForTaggedAsync<PortfolioView>(request, cancellationToken);

    /// <summary>
    /// Makes a write conditional on <paramref name="etag"/>, or refuses it when
    /// that is not one entity tag. The API reads an empty <c>If-Match</c>, and
    /// <c>*</c>, as leave to write over any version, so a form that lost its
    /// tag must not get that far.
    /// </summary>
    private static ApiFailure? RefuseOrAttach(HttpRequestMessage request, string etag)
    {
        if (!EntityTagHeaderValue.TryParse(etag, out var tag) || tag.Equals(EntityTagHeaderValue.Any))
        {
            return ApiFailure.Refused("If-Match", "If-Match must be the entity tag the portfolio was read with.");
        }

        request.Headers.IfMatch.Add(tag);
        return null;
    }
}

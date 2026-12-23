namespace CryptoStuff.Web.ApiClient.Alerts;

/// <summary>The API's <c>/alerts</c> routes.</summary>
public sealed class AlertClient(ApiConnection connection)
{
    /// <summary><c>GET /alerts</c>: every alert, ordered by id.</summary>
    public Task<ApiResult<IReadOnlyList<AlertView>>> ListAsync(CancellationToken cancellationToken) =>
        connection.SendAsync<IReadOnlyList<AlertView>>(ApiRequest.To(HttpMethod.Get, $"alerts"), cancellationToken);

    /// <summary><c>POST /alerts</c>: creates an armed alert.</summary>
    public Task<ApiResult<AlertView>> CreateAsync(CreateAlertRequest alert, CancellationToken cancellationToken) =>
        connection.SendAsync<AlertView>(ApiRequest.To(HttpMethod.Post, $"alerts", alert), cancellationToken);

    /// <summary><c>GET /alerts/{id}</c>: one alert.</summary>
    public Task<ApiResult<AlertView>> GetAsync(int id, CancellationToken cancellationToken) =>
        connection.SendAsync<AlertView>(ApiRequest.To(HttpMethod.Get, $"alerts/{id}"), cancellationToken);

    /// <summary><c>PUT /alerts/{id}</c>: replaces an alert's direction and threshold, which re-arms it.</summary>
    public Task<ApiResult<AlertView>> UpdateAsync(int id, UpdateAlertRequest alert, CancellationToken cancellationToken) =>
        connection.SendAsync<AlertView>(ApiRequest.To(HttpMethod.Put, $"alerts/{id}", alert), cancellationToken);

    /// <summary><c>DELETE /alerts/{id}</c>: deletes an alert.</summary>
    public Task<ApiResult> DeleteAsync(int id, CancellationToken cancellationToken) =>
        connection.SendForNothingAsync(ApiRequest.To(HttpMethod.Delete, $"alerts/{id}"), cancellationToken);

    /// <summary><c>POST /alerts/{id}/rearm</c>: arms a triggered alert again.</summary>
    public Task<ApiResult<AlertView>> RearmAsync(int id, CancellationToken cancellationToken) =>
        connection.SendAsync<AlertView>(ApiRequest.To(HttpMethod.Post, $"alerts/{id}/rearm"), cancellationToken);

    /// <summary><c>POST /alerts/check</c>: evaluates every armed alert once, within the API's own limit a minute.</summary>
    public Task<ApiResult<AlertEvaluationView>> CheckAsync(CancellationToken cancellationToken) =>
        connection.SendAsync<AlertEvaluationView>(ApiRequest.To(HttpMethod.Post, $"alerts/check"), cancellationToken);
}

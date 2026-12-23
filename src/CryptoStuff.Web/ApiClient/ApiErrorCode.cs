namespace CryptoStuff.Web.ApiClient;

/// <summary>
/// Why a request to the REST API gave no value: the reasons the API itself
/// reports by status, then the ones only its client can tell.
/// </summary>
public enum ApiErrorCode
{
    /// <summary>The API knows no such coin, token, platform or stored record (<c>404</c>).</summary>
    NotFound,

    /// <summary>The market data provider's rate limit, or the API's own on alert checks, was exceeded (<c>429</c>).</summary>
    RateLimited,

    /// <summary>The market data provider did not answer the API in time (<c>504</c>).</summary>
    RequestTimedOut,

    /// <summary>The market data provider failed for any other reason (<c>502</c>).</summary>
    UpstreamUnavailable,

    /// <summary>The write conflicts with stored state, such as a duplicate name or a lost race (<c>409</c>).</summary>
    Conflict,

    /// <summary>The request breaks a domain rule, such as an oversell or an unknown coin (<c>422</c>).</summary>
    RuleViolated,

    /// <summary>The portfolio changed since the tag sent in <c>If-Match</c> was read (<c>412</c>).</summary>
    PreconditionFailed,

    /// <summary>The market data provider cannot serve the operation (<c>501</c>).</summary>
    Unsupported,

    /// <summary>
    /// The database stayed locked by another writer (<c>503</c>). Nothing was
    /// written, so the same request can be sent again after the wait given.
    /// </summary>
    DatabaseBusy,

    /// <summary>The request was malformed; the field errors say where (<c>400</c>, or refused before it was sent).</summary>
    RequestInvalid,

    /// <summary>The API rejected the key this app sends (<c>401</c>).</summary>
    KeyRejected,

    /// <summary>
    /// The API did not answer: no connection, one cut midway, or no answer in
    /// time. A write may have been saved all the same.
    /// </summary>
    Unreachable,

    /// <summary>
    /// The API reported success in an answer this app cannot read, so a write
    /// was saved: sending it again could save it twice.
    /// </summary>
    UnreadableAnswer,

    /// <summary>
    /// The answer means nothing in the API's contract: its own <c>500</c>, or
    /// one something else gave in its place. Whether a write was saved is
    /// unknown.
    /// </summary>
    Unexpected,
}

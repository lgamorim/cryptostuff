using System.Diagnostics;
using CryptoStuff.Web.ApiClient;

namespace CryptoStuff.Web.Presentation;

/// <summary>Says what a failed request to the REST API means to the person who made it, and what to do next.</summary>
public static class FailureSentences
{
    /// <summary>
    /// The words that explain <paramref name="failure"/>: the API's own where
    /// only it knows the reason, such as which name is taken, and this app's
    /// otherwise. The API sends a detail with nearly every failure, but the
    /// rest are written for its clients: they name headers and versions, or
    /// give no next step.
    /// </summary>
    public static string For(ApiFailure failure) =>
        failure switch
        {
            { Code: ApiErrorCode.Conflict or ApiErrorCode.RuleViolated or ApiErrorCode.Unsupported, Detail: { } detail } => detail,
            { IsWrite: true } => AfterAWrite(failure.Code) ?? For(failure.Code),
            _ => For(failure.Code),
        };

    private static string For(ApiErrorCode code) =>
        code switch
        {
            ApiErrorCode.NotFound =>
                "Nothing was found under that id. A coin's id is the provider's own, such as bitcoin; anything else may have been deleted.",
            ApiErrorCode.RateLimited =>
                "Too many requests were made in a short time. Wait a moment, then try again.",
            ApiErrorCode.RequestTimedOut =>
                "The market data provider took too long to answer. Wait a moment, then try again.",
            ApiErrorCode.UpstreamUnavailable =>
                "The market data provider could not answer. Try again in a few minutes; if it goes on, check the API's log.",
            ApiErrorCode.Conflict =>
                "This clashes with something already saved, or that changed a moment ago. Reload the page, then try again.",
            ApiErrorCode.RuleViolated =>
                "This breaks one of the API's rules, so it was refused. Check what was entered, then try again.",
            ApiErrorCode.PreconditionFailed =>
                "This portfolio changed since you opened it. Reload it, then make your change again.",
            ApiErrorCode.Unsupported =>
                "The market data provider does not offer this, so trying again will not help. The API can be set to use another provider.",
            ApiErrorCode.DatabaseBusy =>
                "The database is busy. Wait a moment, then try again.",
            ApiErrorCode.RequestInvalid =>
                "The API could not accept what was entered. Correct it, then try again.",
            ApiErrorCode.KeyRejected =>
                "The API rejected this app's key. Set CryptoStuffApi:ApiKey to the key the API reads from Api:Key, then restart this app.",
            ApiErrorCode.Unreachable =>
                "The API did not answer. Check that it is running, then try again.",
            ApiErrorCode.UnreadableAnswer =>
                "The API's answer could not be read. Check that the API and this app are the same version.",
            ApiErrorCode.Unexpected =>
                "Something other than the expected answer came back. Check the API's address and its log.",
            _ => throw new UnreachableException($"{code} has no sentence."),
        };

    /// <summary>What to say when a write failed in a way that leaves its outcome in question; null when the code's one sentence serves.</summary>
    private static string? AfterAWrite(ApiErrorCode code) =>
        code switch
        {
            ApiErrorCode.DatabaseBusy =>
                "The database is busy. Nothing was saved. Wait a moment, then try again.",
            ApiErrorCode.Unreachable =>
                "The API did not answer. Your change may have been saved: reload and check before trying again.",
            ApiErrorCode.UnreadableAnswer =>
                "Your change was saved, but the answer could not be read. Reload to see it; do not send it again.",
            ApiErrorCode.Unexpected =>
                "Something other than the expected answer came back. Your change may have been saved: reload and check before trying again.",
            _ => null,
        };
}

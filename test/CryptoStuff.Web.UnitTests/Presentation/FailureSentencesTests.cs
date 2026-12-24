using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.Presentation;

namespace CryptoStuff.Web.UnitTests.Presentation;

public class FailureSentencesTests
{
    private const string Detail = "What the API said.";

    public static TheoryData<ApiErrorCode, bool> EveryFailure { get; } = new(
        from code in Enum.GetValues<ApiErrorCode>()
        from isWrite in new[] { false, true }
        select (code, isWrite));

    // Reads every member of the enumeration, so a code added without a
    // sentence fails here.
    [Theory]
    [MemberData(nameof(EveryFailure))]
    public void Should_HaveASentenceOfItsOwn_When_TheApiGaveNoDetail(ApiErrorCode code, bool isWrite)
    {
        var sentence = For(code, isWrite);

        var others = Enum.GetValues<ApiErrorCode>().Where(other => other != code).Select(other => For(other, isWrite));
        sentence.Should().EndWith(".");
        others.Should().NotContain(sentence);
    }

    [Theory]
    [InlineData(ApiErrorCode.NotFound, "Nothing was found under that id. A coin's id is the provider's own, such as bitcoin; anything else may have been deleted.")]
    [InlineData(ApiErrorCode.RateLimited, "Too many requests were made in a short time. Wait a moment, then try again.")]
    [InlineData(ApiErrorCode.RequestTimedOut, "The market data provider took too long to answer. Wait a moment, then try again.")]
    [InlineData(ApiErrorCode.UpstreamUnavailable, "The market data provider could not answer. Try again in a few minutes; if it goes on, check the API's log.")]
    [InlineData(ApiErrorCode.PreconditionFailed, "This portfolio changed since you opened it. Reload it, then make your change again.")]
    [InlineData(ApiErrorCode.RequestInvalid, "The API could not accept what was entered. Correct it, then try again.")]
    [InlineData(ApiErrorCode.KeyRejected, "The API rejected this app's key. Set CryptoStuffApi:ApiKey to the key the API reads from Api:Key, then restart this app.")]
    [InlineData(ApiErrorCode.DatabaseBusy, "The database is busy. Wait a moment, then try again.")]
    [InlineData(ApiErrorCode.Unreachable, "The API did not answer. Check that it is running, then try again.")]
    [InlineData(ApiErrorCode.UnreadableAnswer, "The API's answer could not be read. Check that the API and this app are the same version.")]
    [InlineData(ApiErrorCode.Unexpected, "Something other than the expected answer came back. Check the API's address and its log.")]
    public void Should_SayWhatToDoNextInsteadOfTheDetail_When_TheDetailIsWrittenForTheApisClients(ApiErrorCode code, string sentence)
    {
        For(code, isWrite: false, Detail).Should().Be(sentence);
    }

    [Theory]
    [InlineData(ApiErrorCode.Conflict, "This clashes with something already saved, or that changed a moment ago. Reload the page, then try again.")]
    [InlineData(ApiErrorCode.RuleViolated, "This breaks one of the API's rules, so it was refused. Check what was entered, then try again.")]
    [InlineData(ApiErrorCode.Unsupported, "The market data provider does not offer this, so trying again will not help. The API can be set to use another provider.")]
    public void Should_ShowTheDetailInPlaceOfTheSentence_When_OnlyTheApiKnowsTheReason(ApiErrorCode code, string sentence)
    {
        foreach (var isWrite in new[] { false, true })
        {
            For(code, isWrite).Should().Be(sentence);
            For(code, isWrite, Detail).Should().Be(Detail);
        }
    }

    [Theory]
    [InlineData(ApiErrorCode.DatabaseBusy, "The database is busy. Nothing was saved. Wait a moment, then try again.")]
    [InlineData(ApiErrorCode.Unreachable, "The API did not answer. Your change may have been saved: reload and check before trying again.")]
    [InlineData(ApiErrorCode.UnreadableAnswer, "Your change was saved, but the answer could not be read. Reload to see it; do not send it again.")]
    [InlineData(ApiErrorCode.Unexpected, "Something other than the expected answer came back. Your change may have been saved: reload and check before trying again.")]
    public void Should_SayWhatBecameOfTheChange_When_AWriteFails(ApiErrorCode code, string sentence)
    {
        For(code, isWrite: true).Should().Be(sentence);
        For(code, isWrite: true, Detail).Should().Be(sentence);
    }

    [Theory]
    [InlineData(ApiErrorCode.NotFound)]
    [InlineData(ApiErrorCode.RateLimited)]
    [InlineData(ApiErrorCode.RequestTimedOut)]
    [InlineData(ApiErrorCode.UpstreamUnavailable)]
    [InlineData(ApiErrorCode.PreconditionFailed)]
    [InlineData(ApiErrorCode.RequestInvalid)]
    [InlineData(ApiErrorCode.KeyRejected)]
    public void Should_KeepTheSentenceInsteadOfTheDetail_When_AWriteFailsAsAReadWould(ApiErrorCode code)
    {
        For(code, isWrite: true, Detail).Should().Be(For(code, isWrite: false));
    }

    private static string For(ApiErrorCode code, bool isWrite, string? detail = null) =>
        FailureSentences.For(new ApiFailure { Code = code, IsWrite = isWrite, Detail = detail });
}

using CryptoStuff.Web.ApiClient;
using Microsoft.Extensions.Configuration;

namespace CryptoStuff.Web.UnitTests.ApiClient;

public class ApiSettingsTests
{
    private const string BaseAddress = "http://localhost:5200";
    private const string ApiKey = "made-up-key";

    [Theory]
    [InlineData("http://localhost:5200", "http://localhost:5200/")]
    [InlineData("https://api.example/", "https://api.example/")]
    [InlineData("https://proxy.example/api", "https://proxy.example/api/")]
    [InlineData("https://proxy.example/api/", "https://proxy.example/api/")]
    [InlineData("  http://localhost:5200  ", "http://localhost:5200/")]
    public void Should_EndTheBaseAddressWithASlash_When_ReadingIt(string configured, string expected)
    {
        // Without the slash, resolving a route against the address would drop
        // the last segment of its path.
        var settings = Read(configured, ApiKey);

        settings.BaseAddress.Should().Be(new Uri(expected));
        settings.BaseAddress.AbsolutePath.Should().EndWith("/");
    }

    [Theory]
    [InlineData("made-up-key", "made-up-key")]
    [InlineData(" \tmade-up-key ", "made-up-key")]
    [InlineData("made up key", "made up key")]
    public void Should_ReadTheKeyWithoutThePaddingAroundIt_When_OneIsSet(string configured, string expected)
    {
        // The API ignores the padding around its own setting too, so the same
        // value pasted into both still matches.
        var settings = Read(BaseAddress, configured);

        settings.ApiKey.Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Should_SayHowToSetTheBaseAddress_When_ItIsMissing(string? configured)
    {
        var act = () => Read(configured, ApiKey);

        act.Should().Throw<InvalidOperationException>().WithMessage(
            "REST API base address is missing. Set it locally by running "
            + "'dotnet user-secrets set CryptoStuffApi:BaseAddress <address>' from the src/CryptoStuff.Web "
            + "project directory, or set the CryptoStuffApi__BaseAddress environment variable in deployment. "
            + "It is where CryptoStuff.Api listens, such as http://localhost:5200.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Should_SayHowToSetTheKey_When_ItIsMissing(string? configured)
    {
        var act = () => Read(BaseAddress, configured);

        act.Should().Throw<InvalidOperationException>().WithMessage(
            "REST API key is missing. Set it locally by running "
            + "'dotnet user-secrets set CryptoStuffApi:ApiKey <your-api-key>' from the src/CryptoStuff.Web "
            + "project directory, or set the CryptoStuffApi__ApiKey environment variable in deployment. "
            + "It is the key CryptoStuff.Api reads from Api:Key.");
    }

    [Theory]
    [InlineData("localhost:5201")]
    [InlineData("/api")]
    [InlineData("ftp://localhost")]
    [InlineData("http://localhost:5201/?key=value")]
    [InlineData("http://localhost:5201/#part")]
    [InlineData("a-key-pasted-into-the-wrong-setting")]
    public void Should_RejectTheBaseAddressWithoutRepeatingIt_When_NoRouteCanResolveBeneathIt(string configured)
    {
        // The two settings are easily swapped, so a rejected value may be the key.
        var act = () => Read(configured, ApiKey);

        act.Should().Throw<InvalidOperationException>().WithMessage(
                "CryptoStuffApi:BaseAddress is not an absolute http or https address without a query or fragment. "
                + "Set it to where CryptoStuff.Api listens, such as http://localhost:5200.")
            .Which.Message.Should().NotContain(configured);
    }

    [Theory]
    [InlineData("made-up\nkey")]
    [InlineData("made-up-kéy")]
    [InlineData("made-up\0key")]
    [InlineData("made-up\u007fkey")]
    public void Should_RejectTheKeyWithoutRepeatingIt_When_AHeaderCannotCarryIt(string configured)
    {
        var act = () => Read(BaseAddress, configured);

        act.Should().Throw<InvalidOperationException>().WithMessage(
                "CryptoStuffApi:ApiKey has a character an HTTP header cannot carry. "
                + "Set it to the key CryptoStuff.Api reads from Api:Key, in printable ASCII characters only.")
            .Which.Message.Should().NotContain("made-up");
    }

    private static ApiSettings Read(string? baseAddress, string? apiKey) =>
        ApiSettings.Read(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CryptoStuffApi:BaseAddress"] = baseAddress,
                ["CryptoStuffApi:ApiKey"] = apiKey,
            })
            .Build());
}

using CryptoStuff.Web.IntegrationTests.TestSupport;

namespace CryptoStuff.Web.IntegrationTests;

/// <summary>What stops the web UI before it serves anything.</summary>
public class StartUpTests
{
    // Blank rather than absent, so a user secret or an environment variable on
    // the machine running the test cannot supply the setting.
    [Theory]
    [InlineData("CryptoStuffApi:BaseAddress", "REST API base address is missing.*")]
    [InlineData("CryptoStuffApi:ApiKey", "REST API key is missing.*")]
    public void Should_FailToStart_When_AnApiSettingIsMissing(string setting, string message)
    {
        using var factory = new CryptoStuffWebFactory();
        using var unset = factory.WithWebHostBuilder(builder => builder.UseSetting(setting, ""));

        var act = () => unset.CreateClient();

        act.Should().Throw<InvalidOperationException>().WithMessage(message);
    }
}

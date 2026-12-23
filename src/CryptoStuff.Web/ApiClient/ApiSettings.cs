namespace CryptoStuff.Web.ApiClient;

/// <summary>Where the REST API is and the key it asks for, read once at start-up.</summary>
/// <remarks>
/// A class rather than a record, whose generated <c>ToString</c> would write
/// the key into any log or message it was formatted into.
/// </remarks>
public sealed class ApiSettings
{
    private const string BaseAddressName = "CryptoStuffApi:BaseAddress";
    private const string ApiKeyName = "CryptoStuffApi:ApiKey";

    /// <summary>The address every route resolves beneath; its path always ends in a slash.</summary>
    public required Uri BaseAddress { get; init; }

    /// <summary>The key sent with every request, without any whitespace around it.</summary>
    public required string ApiKey { get; init; }

    /// <summary>Reads <c>CryptoStuffApi:BaseAddress</c> and <c>CryptoStuffApi:ApiKey</c>.</summary>
    /// <exception cref="InvalidOperationException">
    /// Either is missing, blank or unusable. The message says how to set it,
    /// and never repeats a value: the two are easily swapped, so a rejected
    /// address may be the key.
    /// </exception>
    public static ApiSettings Read(IConfiguration configuration) =>
        new() { BaseAddress = ReadBaseAddress(configuration), ApiKey = ReadApiKey(configuration) };

    private static Uri ReadBaseAddress(IConfiguration configuration)
    {
        var configured = configuration[BaseAddressName];
        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                "REST API base address is missing. Set it locally by running "
                + $"'dotnet user-secrets set {BaseAddressName} <address>' from the src/CryptoStuff.Web "
                + "project directory, or set the CryptoStuffApi__BaseAddress environment variable in deployment. "
                + "It is where CryptoStuff.Api listens, such as http://localhost:5200.");
        }

        if (!Uri.TryCreate(configured, UriKind.Absolute, out var address)
            || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps)
            || address.Query.Length > 0
            || address.Fragment.Length > 0)
        {
            throw new InvalidOperationException(
                $"{BaseAddressName} is not an absolute http or https address without a query or fragment. "
                + "Set it to where CryptoStuff.Api listens, such as http://localhost:5200.");
        }

        // Resolving a route against an address whose path does not end in a
        // slash drops the path's last segment, so an API under `/api` would be
        // called at the root.
        return address.AbsolutePath.EndsWith('/') ? address : new Uri(address.AbsoluteUri + "/");
    }

    private static string ReadApiKey(IConfiguration configuration)
    {
        var configured = configuration[ApiKeyName];
        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                "REST API key is missing. Set it locally by running "
                + $"'dotnet user-secrets set {ApiKeyName} <your-api-key>' from the src/CryptoStuff.Web "
                + "project directory, or set the CryptoStuffApi__ApiKey environment variable in deployment. "
                + "It is the key CryptoStuff.Api reads from Api:Key.");
        }

        var apiKey = configured.Trim();
        if (apiKey.Any(character => character is < ' ' or > '~'))
        {
            throw new InvalidOperationException(
                $"{ApiKeyName} has a character an HTTP header cannot carry. "
                + "Set it to the key CryptoStuff.Api reads from Api:Key, in printable ASCII characters only.");
        }

        return apiKey;
    }
}

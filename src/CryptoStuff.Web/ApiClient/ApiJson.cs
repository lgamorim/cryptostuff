using System.Text.Json;
using System.Text.Json.Serialization;

namespace CryptoStuff.Web.ApiClient;

/// <summary>
/// The REST API's JSON conventions: camel-case names, enumerations as their
/// lowercase tokens and never as numbers, timestamps in UTC ending in
/// <c>Z</c>. What the API would not write is refused rather than guessed at.
/// </summary>
public static class ApiJson
{
    /// <summary>The options every body is read and written with.</summary>
    /// <remarks>
    /// <see cref="JsonSerializerOptions.RespectNullableAnnotations"/> refuses an
    /// explicit <c>null</c> in a member declared non-nullable, which
    /// <c>required</c> accepts, so no page has to check for one. It does not
    /// look inside a list; <see cref="NonNullItemsConverter"/> does.
    /// </remarks>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
        RespectNullableAnnotations = true,
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.KebabCaseLower, allowIntegerValues: false),
            new UtcTimestampConverter(),
            new NonNullItemsConverter(),
        },
    };
}

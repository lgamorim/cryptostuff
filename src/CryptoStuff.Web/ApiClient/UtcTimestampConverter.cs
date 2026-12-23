using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CryptoStuff.Web.ApiClient;

/// <summary>Reads and writes a point in time as the API does: UTC text ending in <c>Z</c>, with a fraction of a second only when there is one.</summary>
internal sealed class UtcTimestampConverter : JsonConverter<DateTimeOffset>
{
    private const string Pattern = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";

    /// <inheritdoc />
    // The serializer reports GetString's exception for a token that is not a
    // string as a JsonException too.
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        DateTimeOffset.TryParseExact(
            reader.GetString(), Pattern, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp)
            ? timestamp
            : throw new JsonException("Expected a UTC timestamp ending in Z.");

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToUniversalTime().ToString(Pattern, CultureInfo.InvariantCulture));
}

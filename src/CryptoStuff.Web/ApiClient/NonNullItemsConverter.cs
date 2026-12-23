using System.Text.Json;
using System.Text.Json.Serialization;

namespace CryptoStuff.Web.ApiClient;

/// <summary>
/// Refuses a <c>null</c> inside a list. No list the API answers with holds
/// one, and the serializer cannot tell from an item type declared
/// non-nullable that it must not.
/// </summary>
internal sealed class NonNullItemsConverter : JsonConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(IReadOnlyList<>);

    /// <inheritdoc />
    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter?)Activator.CreateInstance(typeof(ListConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()));

    private sealed class ListConverter<TItem> : JsonConverter<IReadOnlyList<TItem>>
    {
        // Read and written as an array, a type this factory does not convert,
        // so the serializer handles the items itself.
        public override IReadOnlyList<TItem>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var items = JsonSerializer.Deserialize<TItem[]>(ref reader, options);
            return items is not null && items.Any(item => item is null)
                ? throw new JsonException("Expected a list without a null in it.")
                : items;
        }

        public override void Write(Utf8JsonWriter writer, IReadOnlyList<TItem> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.ToArray(), options);
    }
}

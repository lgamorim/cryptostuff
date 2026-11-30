using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CryptoStuff.Persistence;

/// <summary>
/// Reads a stored decimal back without trailing zeros. SQLite's provider writes
/// a decimal as text with at least one decimal place, <c>40000.0</c> for
/// <c>40000</c>, and a decimal read from that text keeps the place, so the
/// value would print, and serialize to JSON, as <c>40000.0</c> once read back.
/// Writes pass through unchanged, so the stored text and the schema stay as
/// they are.
/// </summary>
internal static class NormalizedDecimalConverter
{
    /// <summary>The value converter for a decimal column.</summary>
    public static readonly ValueConverter<decimal, decimal> Instance = new(value => value, stored => Normalize(stored));

    // Dividing by one written with 28 decimal places, the most a decimal holds,
    // gives the same value at the smallest scale that still holds it exactly.
    private static decimal Normalize(decimal value) => value / 1.0000000000000000000000000000m;
}

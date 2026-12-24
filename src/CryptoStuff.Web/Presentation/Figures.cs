using System.Globalization;

namespace CryptoStuff.Web.Presentation;

/// <summary>Writes figures and times as every screen shows them, the same whatever the server's culture.</summary>
public static class Figures
{
    private const int SignificantDigits = 4;

    // A decimal holds no more places than this.
    private const int MaxDecimals = 28;

    private static readonly string AmountBelowOne = "0.00" + new string('#', MaxDecimals - 2);
    private static readonly string AnyQuantity = "#,##0." + new string('#', MaxDecimals);

    /// <summary>
    /// Writes an amount of money, grouped in thousands: to two decimals, or
    /// below one to four significant digits, so that small prices can be told
    /// apart and only zero reads as zero. Halves round away from zero, and no
    /// zero is written past the second decimal.
    /// </summary>
    public static string Amount(decimal value)
    {
        var magnitude = Math.Abs(value);
        var written = magnitude is > 0 and < 1
            ? Math.Round(magnitude, DecimalsBelowOne(magnitude), MidpointRounding.AwayFromZero)
                .ToString(AmountBelowOne, CultureInfo.InvariantCulture)
            : magnitude.ToString("N2", CultureInfo.InvariantCulture);
        return value < 0 ? $"-{written}" : written;
    }

    /// <summary>Writes a quantity, grouped in thousands, with every decimal it has and no trailing zero.</summary>
    public static string Quantity(decimal value) => value.ToString(AnyQuantity, CultureInfo.InvariantCulture);

    /// <summary>Writes a point in time in UTC, to the minute and without saying it is UTC, such as <c>3 Dec 2026, 07:10</c>.</summary>
    public static string UtcTime(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    /// <summary>How many decimals show the significant digits of a magnitude between zero and one.</summary>
    private static int DecimalsBelowOne(decimal magnitude)
    {
        var decimals = SignificantDigits;
        for (var shifted = magnitude * 10; shifted < 1; shifted *= 10)
        {
            decimals++;
        }

        return Math.Min(decimals, MaxDecimals);
    }
}

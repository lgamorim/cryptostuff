using System.Globalization;
using CryptoStuff.Web.Presentation;

namespace CryptoStuff.Web.UnitTests.Presentation;

public class FiguresTests
{
    // Decimals are written as text: an attribute cannot hold one.
    [Theory]
    [InlineData("0", "0.00")]
    [InlineData("-0.0", "0.00")]
    [InlineData("1", "1.00")]
    [InlineData("95812.44", "95,812.44")]
    [InlineData("290685729416560.13", "290,685,729,416,560.13")]
    [InlineData("79228162514264337593543950335", "79,228,162,514,264,337,593,543,950,335.00")]
    [InlineData("1.0049999", "1.00")]
    [InlineData("1.005", "1.01")]
    [InlineData("1.015", "1.02")]
    [InlineData("999.995", "1,000.00")]
    [InlineData("-1005.685", "-1,005.69")]
    public void Should_WriteTwoDecimalsAndGroupThousands_When_AnAmountIsZeroOrAtLeastOne(string value, string written)
    {
        Figures.Amount(Parse(value)).Should().Be(written);
    }

    [Theory]
    [InlineData("0.93", "0.93")]
    [InlineData("0.5", "0.50")]
    [InlineData("0.2315", "0.2315")]
    [InlineData("0.23145", "0.2315")]
    [InlineData("0.231", "0.231")]
    [InlineData("0.1", "0.10")]
    [InlineData("0.00001742", "0.00001742")]
    [InlineData("0.0000174249", "0.00001742")]
    [InlineData("0.00001300", "0.000013")]
    [InlineData("0.99994", "0.9999")]
    [InlineData("0.99995", "1.00")]
    [InlineData("0.0999951", "0.10")]
    [InlineData("0.004", "0.004")]
    [InlineData("-0.004", "-0.004")]
    [InlineData("0.0000000000000000000000000001", "0.0000000000000000000000000001")]
    [InlineData("0.0000000000000000000000012345", "0.000000000000000000000001235")]
    public void Should_WriteFourSignificantDigits_When_AnAmountIsBelowOne(string value, string written)
    {
        Figures.Amount(Parse(value)).Should().Be(written);
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("0.000", "0")]
    [InlineData("12.000", "12")]
    [InlineData("0.25", "0.25")]
    [InlineData("0.0500", "0.05")]
    [InlineData("250000000", "250,000,000")]
    [InlineData("1234.123456789012345678", "1,234.123456789012345678")]
    [InlineData("0.0000000000000000000000000001", "0.0000000000000000000000000001")]
    public void Should_WriteEveryDecimalButNoTrailingZero_When_WritingAQuantity(string value, string written)
    {
        Figures.Quantity(Parse(value)).Should().Be(written);
    }

    [Theory]
    [InlineData("2026-12-03T07:10:59Z", "3 Dec 2026, 07:10")]
    [InlineData("2026-12-21T00:00:00Z", "21 Dec 2026, 00:00")]
    [InlineData("2026-12-31T22:30:00-05:00", "1 Jan 2027, 03:30")]
    [InlineData("2026-05-01T01:15:00+02:00", "30 Apr 2026, 23:15")]
    public void Should_ConvertToUtc_When_WritingATime(string value, string written)
    {
        Figures.UtcTime(DateTimeOffset.Parse(value, CultureInfo.InvariantCulture)).Should().Be(written);
    }

    // German swaps the comma and the point, Indian English groups by two,
    // Swiss German groups with an apostrophe, and Arabic (Saudi Arabia) has
    // another calendar and other month names.
    [Theory]
    [InlineData("de-DE")]
    [InlineData("en-IN")]
    [InlineData("de-CH")]
    [InlineData("ar-SA")]
    public void Should_WriteTheSame_When_TheServersCultureDiffers(string culture)
    {
        // The culture flows with the test's own execution context, so no other test sees it.
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

        Figures.Amount(-1234567.891m).Should().Be("-1,234,567.89");
        Figures.Amount(0.00001742m).Should().Be("0.00001742");
        Figures.Quantity(1234567.5m).Should().Be("1,234,567.5");
        Figures.UtcTime(new DateTimeOffset(2026, 10, 3, 7, 10, 0, TimeSpan.Zero)).Should().Be("3 Oct 2026, 07:10");
    }

    private static decimal Parse(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
}

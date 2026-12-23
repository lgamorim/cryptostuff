using System.Text.Json;
using CryptoStuff.Web.ApiClient;
using CryptoStuff.Web.ApiClient.Alerts;
using CryptoStuff.Web.ApiClient.MarketData;
using CryptoStuff.Web.ApiClient.Portfolios;
using CryptoStuff.Web.ApiClient.Watchlists;

namespace CryptoStuff.Web.UnitTests.ApiClient;

/// <summary>The API's JSON conventions, as the wire types are read and written under them.</summary>
public class ApiJsonTests
{
    private const string Transaction =
        """{"id":1,"sequence":1,"kind":"buy","coinId":"bitcoin","quantity":0.5,"unitPrice":42000,"fee":2.5,"occurredAt":"2024-01-31T14:30:00Z"}""";

    [Theory]
    [InlineData("average-cost", CostBasisMethod.AverageCost)]
    [InlineData("fifo", CostBasisMethod.Fifo)]
    [InlineData("lifo", CostBasisMethod.Lifo)]
    [InlineData("hifo", CostBasisMethod.Hifo)]
    public void Should_ReadAndWriteACostBasisMethodAsItsToken_When_ItTravels(string token, CostBasisMethod method) =>
        AssertTravelsAs($"\"{token}\"", method);

    [Theory]
    [InlineData("buy", TransactionKind.Buy)]
    [InlineData("sell", TransactionKind.Sell)]
    public void Should_ReadAndWriteATransactionKindAsItsToken_When_ItTravels(string token, TransactionKind kind) =>
        AssertTravelsAs($"\"{token}\"", kind);

    [Theory]
    [InlineData("above", AlertDirection.Above)]
    [InlineData("below", AlertDirection.Below)]
    public void Should_ReadAndWriteAnAlertDirectionAsItsToken_When_ItTravels(string token, AlertDirection direction) =>
        AssertTravelsAs($"\"{token}\"", direction);

    [Theory]
    [InlineData("armed", AlertState.Armed)]
    [InlineData("triggered", AlertState.Triggered)]
    public void Should_ReadAndWriteAnAlertStateAsItsToken_When_ItTravels(string token, AlertState state) =>
        AssertTravelsAs($"\"{token}\"", state);

    [Fact]
    public void Should_ReadATimestampAsUtc_When_ItEndsInZ()
    {
        var read = JsonSerializer.Deserialize<DateTimeOffset>("\"2024-01-31T14:30:00.25Z\"", ApiJson.Options);

        read.Should().Be(new DateTimeOffset(2024, 1, 31, 14, 30, 0, 250, TimeSpan.Zero));
        read.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Should_WriteATimestampAsUtcEndingInZ_When_ItHasAnotherOffset()
    {
        var json = JsonSerializer.Serialize(new DateTimeOffset(2024, 1, 31, 16, 30, 0, TimeSpan.FromHours(2)), ApiJson.Options);

        json.Should().Be("\"2024-01-31T14:30:00Z\"");
    }

    [Theory]
    [InlineData("\"2024-01-31T14:30:00\"")]
    [InlineData("\"2024-01-31T14:30:00+02:00\"")]
    [InlineData("\"31/01/2024\"")]
    [InlineData("1706711400")]
    public void Should_RefuseATimestamp_When_TheApiWouldNotWriteItThatWay(string json) =>
        AssertRefused<DateTimeOffset>(json);

    [Theory]
    [InlineData("1")]
    [InlineData("\"weighted\"")]
    public void Should_RefuseAnEnumeration_When_ItIsNotOneOfItsTokens(string json) => AssertRefused<CostBasisMethod>(json);

    [Fact]
    public void Should_RefuseANumber_When_ItIsText() =>
        AssertRefused<CurrencyAmount>("""{"currency":"usd","amount":"43000"}""");

    [Fact]
    public void Should_KeepEveryDigitOfAnAmount_When_ReadingIt()
    {
        var read = JsonSerializer.Deserialize<CurrencyAmount>("""{"currency":"usd","amount":0.000000012345678901}""", ApiJson.Options);

        read.Should().Be(new CurrencyAmount { Currency = "usd", Amount = 0.000000012345678901m });
    }

    // `required` alone rejects only a missing member: an explicit null would
    // leave a non-nullable one null, to fail later in some page.
    [Theory]
    [InlineData("""{"id":1,"name":null,"coinIds":[]}""")]
    [InlineData("""{"id":1,"name":"majors","coinIds":null}""")]
    [InlineData("""{"id":1,"name":"majors","coinIds":["bitcoin",null]}""")]
    [InlineData("""{"id":1,"name":"majors"}""")]
    [InlineData("""{"id":null,"name":"majors","coinIds":[]}""")]
    public void Should_RefuseAWatchlist_When_AMemberIsNullOrMissing(string json) => AssertRefused<WatchlistView>(json);

    [Fact]
    public void Should_RefuseAPortfolio_When_OneOfItsTransactionsIsNull()
    {
        const string Portfolio = """{"id":1,"name":"main","vsCurrency":"usd","costBasisMethod":"fifo","version":1,"transactions":[$]}""";

        AssertRefused<PortfolioView>(Portfolio.Replace("$", $"{Transaction},null"));

        // `!` is safe: only the JSON null deserializes to null.
        JsonSerializer.Deserialize<PortfolioView>(Portfolio.Replace("$", Transaction), ApiJson.Options)!
            .Transactions.Should().ContainSingle();
    }

    [Fact]
    public void Should_RefuseAList_When_OneOfItsItemsIsNull() => AssertRefused<IReadOnlyList<WatchlistView>>("[null]");

    [Fact]
    public void Should_ReadNull_When_TheMemberMayBeNull()
    {
        const string Json = """{"id":"bitcoin","symbol":"btc","name":"Bitcoin","description":null,"imageUrl":null,"marketData":null}""";

        var read = JsonSerializer.Deserialize<CoinView>(Json, ApiJson.Options);

        read.Should().Be(new CoinView
        {
            Id = "bitcoin",
            Symbol = "btc",
            Name = "Bitcoin",
            Description = null,
            ImageUrl = null,
            MarketData = null,
        });
    }

    private static void AssertTravelsAs<TValue>(string json, TValue value)
    {
        JsonSerializer.Serialize(value, ApiJson.Options).Should().Be(json);
        JsonSerializer.Deserialize<TValue>(json, ApiJson.Options).Should().Be(value);
    }

    private static void AssertRefused<TValue>(string json)
    {
        var act = () => JsonSerializer.Deserialize<TValue>(json, ApiJson.Options);

        act.Should().Throw<JsonException>();
    }
}

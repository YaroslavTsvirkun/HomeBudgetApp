using HomeBudget.Application.Features.Transactions;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Tests;

public sealed class TransactionCursorTests
{
    [Fact]
    public void CursorSurvivesTheRoundTripThroughTheClient()
    {
        var cursor = new TransactionCursor(new DateOnly(2026, 12, 1), new DateTimeOffset(2026, 12, 1, 10, 15, 30, 123, TimeSpan.Zero), TransactionId.New());

        var decoded = TransactionCursor.Decode(cursor.Encode());

        Assert.Equal(cursor, decoded);
    }

    [Fact]
    public void EncodedCursorIsUrlSafe()
    {
        var encoded = new TransactionCursor(new DateOnly(2026, 12, 1), DateTimeOffset.UnixEpoch, TransactionId.New()).Encode();

        Assert.DoesNotContain(encoded, c => c is '+' or '/' or '=');
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("не base64")]
    [InlineData("MjAyNi0xMi0wMQ")]
    public void DamagedCursorIsRejected(string? value)
    {
        Assert.Null(TransactionCursor.Decode(value));
    }

    [Fact]
    public void ListValidatorRejectsADamagedCursorAndAnOversizedPage()
    {
        var query = new ListTransactions.Query(HouseholdId.New(), null, null, null, null, false, ListTransactions.MaxPageSize + 1, "rubbish!");

        var failures = new ListTransactions.Validator().Validate(query);

        Assert.Equal(["transactions.take.invalid", "transactions.cursor.invalid"], failures.Select(f => f.Code));
    }
}

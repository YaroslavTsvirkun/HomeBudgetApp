using HomeBudget.Application.Features.Transactions;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Tests;

public sealed class TransactionValidationTests
{
    private readonly HouseholdFixture _fixture = new();

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void IncomeDateMayBeAtMostOneDayAhead(int daysAhead, bool valid)
    {
        var command = new RecordIncome.Command(
            _fixture.Household.Id, CategoryId.New(), 1000m, null, HouseholdFixture.Today.AddDays(daysAhead), null, null);

        var failures = new RecordIncome.Validator(_fixture.Time).Validate(command);

        Assert.Equal(valid, failures.Count == 0);
    }

    [Fact]
    public void VeryOldDatesAreRejected()
    {
        var command = new RecordIncome.Command(
            _fixture.Household.Id, CategoryId.New(), 1000m, null, new DateOnly(1999, 12, 31), null, null);

        var failures = new RecordIncome.Validator(_fixture.Time).Validate(command);

        Assert.Contains(failures, f => f.Code == "transaction.date.invalid");
    }
}

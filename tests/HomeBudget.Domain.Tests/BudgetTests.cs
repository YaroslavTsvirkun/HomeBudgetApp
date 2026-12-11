using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Domain.Tests;

public sealed class BudgetTests
{
    private readonly HouseholdId _householdId = HouseholdId.New();

    [Fact]
    public void CreateRejectsIncomeCategory()
    {
        var income = TestData.Income(_householdId);

        var exception = Assert.Throws<DomainException>(() => Budget.Create(_householdId, income, Money.Create(100m, "UAH")));

        Assert.Equal("category.kind.mismatch", exception.Code);

    }

    [Fact]
    public void CreateRejectsCategoryOfAnotherHousehold()
    {
        var foreign = TestData.Expense(HouseholdId.New());

        Assert.Throws<DomainException>(() => Budget.Create(_householdId, foreign, Money.Create(100m, "UAH")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void AlertThresholdMustBeAPercentage(int threshold)
    {
        var category = TestData.Expense(_householdId);

        Assert.Throws<DomainException>(() => Budget.Create(_householdId, category, Money.Create(100m, "UAH"), threshold));
    }

    [Fact]
    public void EvaluateUsesTheMonthForTheForecast()
    {
        var budget = Budget.Create(_householdId, TestData.Expense(_householdId), Money.Create(3000m, "UAH"));
        var december = BudgetMonth.Create(2026, 12);

        var status = budget.Evaluate(1000m, december, new DateOnly(2026, 12, 10));

        Assert.Equal(2000m, status.Remaining);
        Assert.Equal(BudgetState.WithinLimit, status.State);
        Assert.Equal(3100m, status.ProjectedSpent);
        Assert.Equal(BudgetState.Exceeded, status.ProjectedState);
    }
}

public sealed class BudgetStatusTests
{
    [Theory]
    [InlineData(500, BudgetState.WithinLimit)]
    [InlineData(800, BudgetState.NearLimit)]
    [InlineData(1000, BudgetState.NearLimit)]
    [InlineData(1000.01, BudgetState.Exceeded)]
    public void StateDependsOnThresholdAndLimit(double spent, BudgetState expected)
    {
        var status = BudgetStatus.Calculate(1000m, (decimal)spent, 80, 31, 31);

        Assert.Equal(expected, status.State);
    }

    [Fact]
    public void ProjectionIsLinearAndRounded()
    {
        var status = BudgetStatus.Calculate(1000m, 100m, 80, 3, 31);

        Assert.Equal(1033.33m, status.ProjectedSpent);
        Assert.Equal(10.0m, status.UsedPercent);
    }

    [Fact]
    public void NothingElapsedMeansNoExtrapolation()
    {
        var status = BudgetStatus.Calculate(1000m, 0m, 80, 0, 30);

        Assert.Equal(0m, status.ProjectedSpent);
        Assert.Equal(BudgetState.WithinLimit, status.ProjectedState);
    }

    [Fact]
    public void RejectsInvalidPeriod() =>
        Assert.Throws<DomainException>(() => BudgetStatus.Calculate(1000m, 10m, 80, 32, 31));
}

public sealed class BudgetMonthTests
{
    [Fact]
    public void KnowsItsBoundaries()
    {
        var february = BudgetMonth.Create(2028, 2);

        Assert.Equal(new DateOnly(2028, 2, 1), february.Start);
        Assert.Equal(new DateOnly(2028, 2, 29), february.End);
        Assert.Equal(29, february.Days);
        Assert.Equal("2028-02", february.ToString());
        Assert.Equal(BudgetMonth.Create(2028, 1), february.Previous());
    }

    [Theory]
    [InlineData("2026-11-30", 0)]
    [InlineData("2026-12-01", 1)]
    [InlineData("2026-12-15", 15)]
    [InlineData("2027-01-05", 31)]
    public void CountsElapsedDays(string today, int expected) =>
        Assert.Equal(expected, BudgetMonth.Create(2026, 12).ElapsedDays(DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void RejectsInvalidMonth() => Assert.Throws<DomainException>(() => BudgetMonth.Create(2026, 13));
}

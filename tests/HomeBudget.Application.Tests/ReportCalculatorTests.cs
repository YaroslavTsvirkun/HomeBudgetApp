using HomeBudget.Application.Features.Reports;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Tests;

public sealed class ReportCalculatorTests
{
    private static readonly CategoryInfo Salary = new(CategoryId.New(), "Зарплата", CategoryKind.Income, null);
    private static readonly CategoryInfo Food = new(CategoryId.New(), "Їжа", CategoryKind.Expense, null);
    private static readonly CategoryInfo Taxi = new(CategoryId.New(), "Таксі", CategoryKind.Expense, null);

    private static readonly Dictionary<CategoryId, CategoryInfo> Categories = new[] { Salary, Food, Taxi }.ToDictionary(c => c.Id);

    [Fact]
    public void BalancesAreCalculatedPerCurrency()
    {
        CategoryAmount[] amounts =
        [
            new(Salary.Id, "UAH", 40000m, 1),
            new(Food.Id, "UAH", 30000m, 12),
            new(Food.Id, "EUR", 20m, 1),
        ];

        var balances = ReportCalculator.Balances(amounts, Categories);

        Assert.Equal(2, balances.Count);
        Assert.Equal(new CurrencyBalance("EUR", 0m, 20m, -20m, null), balances[0]);
        Assert.Equal(new CurrencyBalance("UAH", 40000m, 30000m, 10000m, 25.0m), balances[1]);
    }

    [Fact]
    public void TrendFillsEmptyMonthsAndAccumulatesTheBalance()
    {
        MonthlyCategoryAmount[] amounts =
        [
            new(2026, 10, Salary.Id, "UAH", 1000m),
            new(2026, 10, Food.Id, "UAH", 400m),
            new(2026, 12, Food.Id, "UAH", 300m),
        ];

        var trend = Assert.Single(ReportCalculator.Trend(amounts, Categories, new DateOnly(2026, 10, 1), 3));

        Assert.Equal(["2026-10", "2026-11", "2026-12"], trend.Months.Select(m => m.Month));
        Assert.Equal([600m, 600m, 300m], trend.Months.Select(m => m.CumulativeBalance));
        Assert.Equal(60.0m, trend.Months[0].SavingsRatePercent);
        Assert.Null(trend.Months[1].SavingsRatePercent);
        Assert.Equal(333.33m, trend.AverageMonthlyIncome);
    }

    [Fact]
    public void BreakdownComparesWithThePreviousPeriod()
    {
        CategoryAmount[] current = [new(Food.Id, "UAH", 3000m, 10), new(Salary.Id, "UAH", 9000m, 1)];
        CategoryAmount[] previous = [new(Food.Id, "UAH", 2000m, 8), new(Taxi.Id, "UAH", 1000m, 4)];

        var breakdown = Assert.Single(ReportCalculator.Breakdown(current, previous, Categories, CategoryKind.Expense, 30));

        Assert.Equal(3000m, breakdown.Total);
        Assert.Equal(3000m, breakdown.PreviousTotal);
        Assert.Equal(0.0m, breakdown.ChangePercent);
        Assert.Equal(100m, breakdown.AveragePerDay);
        Assert.Equal(["Їжа", "Таксі"], breakdown.Categories.Select(c => c.CategoryName));
        Assert.Equal(50.0m, breakdown.Categories[0].ChangePercent);
        Assert.Equal(100.0m, breakdown.Categories[0].SharePercent);
        Assert.Equal(-100.0m, breakdown.Categories[1].ChangePercent);
    }

    [Theory]
    [InlineData(150, 100, 50.0)]
    [InlineData(50, 100, -50.0)]
    public void ChangePercentIsRelativeToThePreviousValue(double current, double previous, double expected) =>
        Assert.Equal((decimal)expected, ReportCalculator.ChangePercent((decimal)current, (decimal)previous));

    [Fact]
    public void ChangeFromZeroIsUndefined() => Assert.Null(ReportCalculator.ChangePercent(100m, 0m));
}

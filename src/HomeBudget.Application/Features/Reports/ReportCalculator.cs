using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;

namespace HomeBudget.Application.Features.Reports;

/// <summary>Income, expenses and balance in one currency (amounts in different currencies are never added up).</summary>
public sealed record CurrencyBalance(string Currency, decimal Incomes, decimal Expenses, decimal Balance, decimal? SavingsRatePercent);

/// <summary>One month of the trend report.</summary>
public sealed record TrendPoint(string Month, decimal Incomes, decimal Expenses, decimal Balance, decimal? SavingsRatePercent, decimal CumulativeBalance);

public sealed record CurrencyTrend(string Currency, IReadOnlyList<TrendPoint> Months, decimal AverageMonthlyIncome, decimal AverageMonthlyExpense);

public sealed record CategoryShare(
    Guid CategoryId,
    string CategoryName,
    string? ParentName,
    decimal Amount,
    int Count,
    decimal SharePercent,
    decimal PreviousAmount,
    decimal? ChangePercent);

public sealed record CategoryBreakdown(
    string Currency,
    decimal Total,
    decimal PreviousTotal,
    decimal? ChangePercent,
    decimal AveragePerDay,
    IReadOnlyList<CategoryShare> Categories);

/// <summary>Pure report calculations (no I/O), shared by the report queries.</summary>
public static class ReportCalculator
{
    /// <summary>Savings rate = balance / incomes · 100 %; undefined without incomes.</summary>
    public static decimal? SavingsRate(decimal incomes, decimal expenses) =>
        incomes > 0 ? Round1((incomes - expenses) / incomes * 100m) : null;

    /// <summary>Relative change against the previous period; undefined when the previous value is zero.</summary>
    public static decimal? ChangePercent(decimal current, decimal previous) =>
        previous != 0 ? Round1((current - previous) / previous * 100m) : null;

    public static decimal SharePercent(decimal part, decimal total) =>
        total != 0 ? Round1(part / total * 100m) : 0m;

    public static IReadOnlyList<CurrencyBalance> Balances(
        IEnumerable<CategoryAmount> amounts, IReadOnlyDictionary<CategoryId, CategoryInfo> categories) =>
        amounts
            .GroupBy(a => a.Currency, StringComparer.Ordinal)
            .Select(g =>
            {
                var incomes = SumOfKind(g, categories, CategoryKind.Income);
                var expenses = SumOfKind(g, categories, CategoryKind.Expense);
                return new CurrencyBalance(g.Key, incomes, expenses, incomes - expenses, SavingsRate(incomes, expenses));
            })
            .OrderBy(b => b.Currency, StringComparer.Ordinal)
            .ToList();

    /// <summary>Monthly incomes, expenses, balance and running balance; months without data are reported as zero.</summary>
    public static IReadOnlyList<CurrencyTrend> Trend(
        IEnumerable<MonthlyCategoryAmount> amounts,
        IReadOnlyDictionary<CategoryId, CategoryInfo> categories,
        DateOnly firstMonth,
        int monthCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(monthCount);
        var months = Enumerable.Range(0, monthCount).Select(firstMonth.AddMonths).ToList();

        return amounts
            .GroupBy(a => a.Currency, StringComparer.Ordinal)
            .Select(currency =>
            {
                var cumulative = 0m;
                var points = months
                    .Select(month =>
                    {
                        var inMonth = currency.Where(a => a.Year == month.Year && a.Month == month.Month).ToList();
                        var incomes = inMonth.Where(a => KindOf(a.CategoryId, categories) == CategoryKind.Income).Sum(a => a.Total);
                        var expenses = inMonth.Where(a => KindOf(a.CategoryId, categories) == CategoryKind.Expense).Sum(a => a.Total);
                        cumulative += incomes - expenses;
                        return new TrendPoint($"{month:yyyy-MM}", incomes, expenses, incomes - expenses, SavingsRate(incomes, expenses), cumulative);
                    })
                    .ToList();

                return new CurrencyTrend(
                    currency.Key,
                    points,
                    Round2(points.Average(p => p.Incomes)),
                    Round2(points.Average(p => p.Expenses)));
            })
            .OrderBy(t => t.Currency, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Structure of incomes or expenses by category compared with the previous period of the same length.</summary>
    public static IReadOnlyList<CategoryBreakdown> Breakdown(
        IEnumerable<CategoryAmount> current,
        IEnumerable<CategoryAmount> previous,
        IReadOnlyDictionary<CategoryId, CategoryInfo> categories,
        CategoryKind kind,
        int days)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(days);
        var currentOfKind = OfKind(current, categories, kind);
        var previousOfKind = OfKind(previous, categories, kind);

        return currentOfKind
            .Select(a => a.Currency)
            .Concat(previousOfKind.Select(a => a.Currency))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(currency =>
            {
                var now = currentOfKind.Where(a => a.Currency == currency).ToList();
                var before = previousOfKind.Where(a => a.Currency == currency).ToList();
                var total = now.Sum(a => a.Total);
                var previousTotal = before.Sum(a => a.Total);

                var shares = now
                    .Select(a => a.CategoryId)
                    .Concat(before.Select(a => a.CategoryId))
                    .Distinct()
                    .Select(id =>
                    {
                        var amount = now.Where(a => a.CategoryId == id).Sum(a => a.Total);
                        var previousAmount = before.Where(a => a.CategoryId == id).Sum(a => a.Total);
                        var info = categories[id];
                        return new CategoryShare(
                            id.Value,
                            info.Name,
                            info.ParentId is { } parentId && categories.TryGetValue(parentId, out var parent) ? parent.Name : null,
                            amount,
                            now.Where(a => a.CategoryId == id).Sum(a => a.Count),
                            SharePercent(amount, total),
                            previousAmount,
                            ChangePercent(amount, previousAmount));
                    })
                    .OrderByDescending(s => s.Amount)
                    .ThenByDescending(s => s.PreviousAmount)
                    .ToList();

                return new CategoryBreakdown(currency, total, previousTotal, ChangePercent(total, previousTotal), Round2(total / days), shares);
            })
            .ToList();
    }

    private static List<CategoryAmount> OfKind(
        IEnumerable<CategoryAmount> amounts, IReadOnlyDictionary<CategoryId, CategoryInfo> categories, CategoryKind kind) =>
        amounts.Where(a => KindOf(a.CategoryId, categories) == kind).ToList();

    private static decimal SumOfKind(
        IEnumerable<CategoryAmount> amounts, IReadOnlyDictionary<CategoryId, CategoryInfo> categories, CategoryKind kind) =>
        amounts.Where(a => KindOf(a.CategoryId, categories) == kind).Sum(a => a.Total);

    private static CategoryKind? KindOf(CategoryId id, IReadOnlyDictionary<CategoryId, CategoryInfo> categories) =>
        categories.TryGetValue(id, out var info) ? info.Kind : null;

    private static decimal Round1(decimal value) => decimal.Round(value, 1, MidpointRounding.AwayFromZero);

    private static decimal Round2(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}

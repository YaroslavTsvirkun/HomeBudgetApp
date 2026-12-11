using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Budgets;

/// <summary>Calendar month a budget is evaluated for.</summary>
public readonly record struct BudgetMonth
{
    private BudgetMonth(int year, int month)
    {
        Year = year;
        Month = month;
    }

    public int Year { get; }

    public int Month { get; }

    public DateOnly Start => new(Year, Month, 1);

    public DateOnly End => Start.AddMonths(1).AddDays(-1);

    public int Days => DateTime.DaysInMonth(Year, Month);

    public static BudgetMonth Create(int year, int month)
    {
        if (year is < 1 or > 9999 || month is < 1 or > 12)
        {
            throw new DomainException("budget.month.invalid", "Month must be a valid calendar month.");
        }

        return new BudgetMonth(year, month);
    }

    public static BudgetMonth Of(DateOnly date) => new(date.Year, date.Month);

    public BudgetMonth Previous() => Of(Start.AddMonths(-1));

    /// <summary>How many days of the month have passed by <paramref name="today"/> (inclusive).</summary>
    public int ElapsedDays(DateOnly today) =>
        today < Start ? 0 : today > End ? Days : today.Day;

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}

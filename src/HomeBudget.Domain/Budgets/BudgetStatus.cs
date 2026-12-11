using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Budgets;

public enum BudgetState
{
    /// <summary>Spending is below the alert threshold.</summary>
    WithinLimit,

    /// <summary>Spending reached the alert threshold but not the limit.</summary>
    NearLimit,

    /// <summary>Spending is above the limit.</summary>
    Exceeded,
}

/// <summary>
/// Plan versus actual for one month. <see cref="ProjectedSpent"/> extrapolates the current pace of spending
/// to the end of the month (linear forecast), so overspending can be predicted before it happens.
/// </summary>
public sealed record BudgetStatus(
    decimal Limit,
    decimal Spent,
    decimal Remaining,
    decimal UsedPercent,
    BudgetState State,
    decimal ProjectedSpent,
    BudgetState ProjectedState)
{
    public static BudgetStatus Calculate(decimal limit, decimal spent, int alertThresholdPercent, int elapsedDays, int daysInPeriod)
    {
        if (limit <= 0)
        {
            throw new DomainException("budget.limit.invalid", "Limit must be greater than zero.");
        }

        if (spent < 0 || elapsedDays < 0 || daysInPeriod <= 0 || elapsedDays > daysInPeriod)
        {
            throw new DomainException("budget.status.invalid", "Spent amount and period must not be negative.");
        }

        var projected = elapsedDays == 0 ? spent : decimal.Round(spent / elapsedDays * daysInPeriod, 2, MidpointRounding.AwayFromZero);
        return new BudgetStatus(
            limit,
            spent,
            limit - spent,
            Percent(spent, limit),
            StateOf(spent, limit, alertThresholdPercent),
            projected,
            StateOf(projected, limit, alertThresholdPercent));
    }

    private static decimal Percent(decimal value, decimal limit) =>
        decimal.Round(value / limit * 100m, 1, MidpointRounding.AwayFromZero);

    private static BudgetState StateOf(decimal value, decimal limit, int alertThresholdPercent) =>
        value > limit ? BudgetState.Exceeded
        : Percent(value, limit) >= alertThresholdPercent ? BudgetState.NearLimit
        : BudgetState.WithinLimit;
}

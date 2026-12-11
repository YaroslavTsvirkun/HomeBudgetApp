using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Domain.Budgets;

/// <summary>
/// Monthly spending limit for one expense category. Expenses in other currencies are not counted
/// (amounts in different currencies cannot be added up without exchange rates).
/// </summary>
public sealed class Budget : AuditableEntity<BudgetId>, IHouseholdScoped
{
    public const int DefaultAlertThresholdPercent = 80;
    public const int MinAlertThresholdPercent = 1;
    public const int MaxAlertThresholdPercent = 100;

    /// <summary>EF Core materialization (complex types cannot be bound through constructors).</summary>
    private Budget()
        : base(default)
    {
        Limit = null!;
    }

    private Budget(BudgetId id, HouseholdId householdId, CategoryId categoryId, Money limit, int alertThresholdPercent)
        : base(id)
    {
        HouseholdId = householdId;
        CategoryId = categoryId;
        Limit = limit;
        AlertThresholdPercent = alertThresholdPercent;
    }

    public HouseholdId HouseholdId { get; private init; }

    public CategoryId CategoryId { get; private init; }

    /// <summary>Maximum spending per calendar month.</summary>
    public Money Limit { get; private set; }

    /// <summary>Share of the limit (in percent) after which the budget is reported as "near limit".</summary>
    public int AlertThresholdPercent { get; private set; }

    public static Budget Create(HouseholdId householdId, Category category, Money limit, int alertThresholdPercent = DefaultAlertThresholdPercent)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(limit);
        category.EnsureAcceptsTransactions(householdId, CategoryKind.Expense);
        return new Budget(BudgetId.New(), householdId, category.Id, limit, ValidateThreshold(alertThresholdPercent));
    }

    public void ChangeLimit(Money limit) => Limit = limit ?? throw new ArgumentNullException(nameof(limit));

    public void ChangeAlertThreshold(int alertThresholdPercent) =>
        AlertThresholdPercent = ValidateThreshold(alertThresholdPercent);

    /// <summary>Evaluates the month: <paramref name="spent"/> is the sum of the category's expenses in the limit currency.</summary>
    public BudgetStatus Evaluate(decimal spent, BudgetMonth month, DateOnly today) =>
        BudgetStatus.Calculate(Limit.Amount, spent, AlertThresholdPercent, month.ElapsedDays(today), month.Days);

    private static int ValidateThreshold(int value) =>
        value is >= MinAlertThresholdPercent and <= MaxAlertThresholdPercent
            ? value
            : throw new DomainException(
                "budget.threshold.invalid",
                $"Alert threshold must be between {MinAlertThresholdPercent} and {MaxAlertThresholdPercent} percent.");
}

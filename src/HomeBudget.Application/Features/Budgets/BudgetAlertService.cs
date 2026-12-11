using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Budgets;

/// <summary>Warning returned with a new expense when its category budget reaches the threshold or is exceeded.</summary>
public sealed record BudgetAlert(
    Guid BudgetId,
    Guid CategoryId,
    string CategoryName,
    string Month,
    string Currency,
    decimal Limit,
    decimal Spent,
    decimal Remaining,
    decimal UsedPercent,
    BudgetState State);

public interface IBudgetAlertService
{
    /// <summary>Evaluates the budgets that cover a not yet saved expense, including the expense itself.</summary>
    Task<BudgetAlert?> CheckAsync(Expense expense, CancellationToken cancellationToken);
}

internal sealed class BudgetAlertService(IBudgetReadStore store, TimeProvider timeProvider) : IBudgetAlertService
{
    public async Task<BudgetAlert?> CheckAsync(Expense expense, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(expense);
        var reader = new BudgetSpendingReader(store);
        var categories = await reader.CategoriesAsync(expense.HouseholdId, cancellationToken);
        var parentId = categories.Find(c => c.Id == expense.CategoryId)?.ParentId;

        var budgets = await store.Budgets
            .Where(b => b.HouseholdId == expense.HouseholdId
                        && (b.CategoryId == expense.CategoryId || (parentId != null && b.CategoryId == parentId)))
            .ToListAsync(cancellationToken);
        var relevant = budgets.Where(b => b.Limit.Currency == expense.Amount.Currency).ToList();
        if (relevant.Count == 0)
        {
            return null;
        }

        var month = BudgetMonth.Of(expense.OccurredOn);
        var spending = await reader.SpendingAsync(expense.HouseholdId, month, cancellationToken);
        spending.Add(new CategorySpending(expense.CategoryId, expense.Amount.Currency, expense.Amount.Amount));
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        return relevant
            .Select(budget => ToAlert(budget, categories, month, budget.Evaluate(BudgetCoverage.SpentFor(budget, categories, spending), month, today)))
            .Where(alert => alert.State != BudgetState.WithinLimit)
            .OrderByDescending(alert => alert.State)
            .ThenByDescending(alert => alert.UsedPercent)
            .FirstOrDefault();
    }

    private static BudgetAlert ToAlert(Budget budget, List<CategoryNode> categories, BudgetMonth month, BudgetStatus status) => new(
        budget.Id.Value,
        budget.CategoryId.Value,
        categories.Find(c => c.Id == budget.CategoryId)?.Name ?? string.Empty,
        month.ToString(),
        budget.Limit.Currency,
        status.Limit,
        status.Spent,
        status.Remaining,
        status.UsedPercent,
        status.State);
}

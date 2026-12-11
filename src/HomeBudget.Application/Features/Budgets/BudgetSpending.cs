using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Budgets;

/// <summary>Sum of expenses of one category in one currency.</summary>
public sealed record CategorySpending(CategoryId CategoryId, string Currency, decimal Total);

/// <summary>A category and its parent (enough to know which sub-categories a budget covers).</summary>
public sealed record CategoryNode(CategoryId Id, CategoryId? ParentId, string Name);

/// <summary>
/// Business rule: a budget set on a parent category also covers the expenses of its sub-categories
/// ("Transport" includes "Fuel" and "Taxi"). Only expenses in the limit currency are counted.
/// </summary>
public static class BudgetCoverage
{
    public static IReadOnlySet<CategoryId> CoveredCategories(CategoryId budgetCategory, IEnumerable<CategoryNode> categories) =>
        categories
            .Where(c => c.ParentId == budgetCategory)
            .Select(c => c.Id)
            .Append(budgetCategory)
            .ToHashSet();

    public static decimal SpentFor(Budget budget, IEnumerable<CategoryNode> categories, IEnumerable<CategorySpending> spending)
    {
        ArgumentNullException.ThrowIfNull(budget);
        var covered = CoveredCategories(budget.CategoryId, categories);
        return spending
            .Where(s => covered.Contains(s.CategoryId) && s.Currency == budget.Limit.Currency)
            .Sum(s => s.Total);
    }
}

/// <summary>Loads the data needed to evaluate budgets (read side).</summary>
internal sealed class BudgetSpendingReader(IBudgetReadStore store)
{
    public Task<List<CategoryNode>> CategoriesAsync(HouseholdId householdId, CancellationToken cancellationToken) =>
        store.Categories
            .Where(c => c.HouseholdId == householdId && c.Kind == CategoryKind.Expense)
            .Select(c => new CategoryNode(c.Id, c.ParentId, c.Name))
            .ToListAsync(cancellationToken);

    public Task<List<CategorySpending>> SpendingAsync(HouseholdId householdId, BudgetMonth month, CancellationToken cancellationToken) =>
        store.Transactions
            .OfType<Expense>()
            .Where(e => e.HouseholdId == householdId && e.OccurredOn >= month.Start && e.OccurredOn <= month.End)
            .GroupBy(e => new { e.CategoryId, e.Amount.Currency })
            .Select(g => new CategorySpending(g.Key.CategoryId, g.Key.Currency, g.Sum(e => e.Amount.Amount)))
            .ToListAsync(cancellationToken);
}

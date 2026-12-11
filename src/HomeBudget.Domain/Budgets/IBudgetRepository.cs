using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Budgets;

public interface IBudgetRepository
{
    Task<Budget?> FindAsync(BudgetId id, CancellationToken cancellationToken = default);

    Task<bool> ExistsForCategoryAsync(HouseholdId householdId, CategoryId categoryId, CancellationToken cancellationToken = default);

    void Add(Budget budget);

    void Remove(Budget budget);
}

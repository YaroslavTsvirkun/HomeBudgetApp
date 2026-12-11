using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Recurring;

public interface IRecurringTransactionRepository
{
    Task<RecurringTransaction?> FindAsync(RecurringTransactionId id, CancellationToken cancellationToken = default);

    /// <summary>Active templates with an occurrence due on or before <paramref name="today"/>.</summary>
    Task<IReadOnlyList<RecurringTransaction>> ListDueAsync(DateOnly today, HouseholdId? householdId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecurringTransaction>> ListByOwnerAsync(HouseholdId householdId, UserId ownerId, CancellationToken cancellationToken = default);

    void Add(RecurringTransaction recurringTransaction);


    void Remove(RecurringTransaction recurringTransaction);
}

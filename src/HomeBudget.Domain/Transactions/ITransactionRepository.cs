using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Transactions;

public interface ITransactionRepository
{
    Task<Transaction?> FindAsync(TransactionId id, CancellationToken cancellationToken = default);

    /// <summary>Also finds logically deleted transactions (for restore).</summary>
    Task<Transaction?> FindIncludingDeletedAsync(TransactionId id, CancellationToken cancellationToken = default);

    void Add(Transaction transaction);


    /// <summary>Requests deletion; the persistence layer turns it into a soft delete.</summary>
    void Remove(Transaction transaction);
}

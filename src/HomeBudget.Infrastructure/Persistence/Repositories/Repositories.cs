using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;
using HomeBudget.Infrastructure.Persistence.Configurations;
using HomeBudget.Infrastructure.Persistence.Interceptors;
using HomeBudget.Infrastructure.Security.Encryption;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(HomeBudgetDbContext db, IBlindIndexer indexer) : IUserRepository
{
    public Task<User?> FindAsync(UserId id, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        var index = ComputeIndex(email);
        return db.Users.FirstOrDefaultAsync(u => EF.Property<byte[]>(u, UserConfiguration.EmailIndex) == index, cancellationToken);
    }

    public Task<User?> FindByExternalSubjectAsync(string externalSubject, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(u => u.ExternalSubject == externalSubject, cancellationToken);

    public Task<bool> ExistsWithEmailAsync(EmailAddress email, CancellationToken cancellationToken = default)
    {
        var index = ComputeIndex(email);
        return db.Users.AnyAsync(u => EF.Property<byte[]>(u, UserConfiguration.EmailIndex) == index, cancellationToken);
    }

    public void Add(User user) => db.Users.Add(user);

    private byte[] ComputeIndex(EmailAddress email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return indexer.Compute(BlindIndexInterceptor.UserEmailPurpose, email.Value);
    }
}

internal sealed class HouseholdRepository(HomeBudgetDbContext db) : IHouseholdRepository
{
    public Task<Household?> FindAsync(HouseholdId id, CancellationToken cancellationToken = default) =>
        db.Households.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

    public void Add(Household household) => db.Households.Add(household);
}

internal sealed class CategoryRepository(HomeBudgetDbContext db) : ICategoryRepository
{
    public Task<Category?> FindAsync(CategoryId id, CancellationToken cancellationToken = default) =>
        db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> NameExistsAsync(HouseholdId householdId, CategoryKind kind, string name, CancellationToken cancellationToken = default)
    {
        var normalized = name?.Trim() ?? string.Empty;
        return db.Categories.AnyAsync(
            c => c.HouseholdId == householdId && c.Kind == kind && c.Name == normalized && !c.IsArchived,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Category>> ListAsync(IReadOnlyCollection<CategoryId> ids, CancellationToken cancellationToken = default) =>
        await db.Categories.Where(c => ids.Contains(c.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Category>> ListChildrenAsync(CategoryId parentId, CancellationToken cancellationToken = default) =>
        await db.Categories.Where(c => c.ParentId == parentId).ToListAsync(cancellationToken);

    public void Add(Category category) => db.Categories.Add(category);
}

internal sealed class TransactionRepository(HomeBudgetDbContext db) : ITransactionRepository
{
    public Task<Transaction?> FindAsync(TransactionId id, CancellationToken cancellationToken = default) =>
        db.Transactions.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<Transaction?> FindIncludingDeletedAsync(TransactionId id, CancellationToken cancellationToken = default) =>
        db.Transactions.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public void Add(Transaction transaction) => db.Transactions.Add(transaction);

    public void Remove(Transaction transaction) => db.Transactions.Remove(transaction);
}

internal sealed class BudgetRepository(HomeBudgetDbContext db) : IBudgetRepository
{
    public Task<Budget?> FindAsync(BudgetId id, CancellationToken cancellationToken = default) =>
        db.Budgets.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<bool> ExistsForCategoryAsync(HouseholdId householdId, CategoryId categoryId, CancellationToken cancellationToken = default) =>
        db.Budgets.AnyAsync(b => b.HouseholdId == householdId && b.CategoryId == categoryId, cancellationToken);

    public void Add(Budget budget) => db.Budgets.Add(budget);

    public void Remove(Budget budget) => db.Budgets.Remove(budget);
}

internal sealed class RecurringTransactionRepository(HomeBudgetDbContext db) : IRecurringTransactionRepository
{
    public Task<RecurringTransaction?> FindAsync(RecurringTransactionId id, CancellationToken cancellationToken = default) =>
        db.RecurringTransactions.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<RecurringTransaction>> ListDueAsync(
        DateOnly today, HouseholdId? householdId, CancellationToken cancellationToken = default)
    {
        var due = db.RecurringTransactions.Where(r => !r.IsPaused && r.NextOccurrenceOn <= today);
        if (householdId is { } id)
        {
            due = due.Where(r => r.HouseholdId == id);
        }

        var candidates = await due.OrderBy(r => r.NextOccurrenceOn).ToListAsync(cancellationToken);
        // Completion depends on the end date of the schedule, evaluated by the domain.
        return candidates.Where(r => r.IsDue(today)).ToList();
    }

    public async Task<IReadOnlyList<RecurringTransaction>> ListByOwnerAsync(
        HouseholdId householdId, UserId ownerId, CancellationToken cancellationToken = default) =>
        await db.RecurringTransactions
            .Where(r => r.HouseholdId == householdId && r.OwnerId == ownerId)
            .ToListAsync(cancellationToken);

    public void Add(RecurringTransaction recurringTransaction) => db.RecurringTransactions.Add(recurringTransaction);

    public void Remove(RecurringTransaction recurringTransaction) => db.RecurringTransactions.Remove(recurringTransaction);
}

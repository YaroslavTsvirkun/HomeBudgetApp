using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Tests;

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class FakeCurrentUser(UserId? id) : ICurrentUser
{
    public UserId? Id { get; set; } = id;
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeHouseholdRepository : IHouseholdRepository
{
    public List<Household> Items { get; } = [];

    public Task<Household?> FindAsync(HouseholdId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(h => h.Id == id));

    public void Add(Household household) => Items.Add(household);
}

internal sealed class FakeCategoryRepository : ICategoryRepository
{
    public List<Category> Items { get; } = [];

    public Task<Category?> FindAsync(CategoryId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(c => c.Id == id));

    public Task<bool> NameExistsAsync(HouseholdId householdId, CategoryKind kind, string name, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Exists(c => c.HouseholdId == householdId && c.Kind == kind && c.Name == name && !c.IsArchived));

    public Task<IReadOnlyList<Category>> ListAsync(IReadOnlyCollection<CategoryId> ids, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Category>>(Items.Where(c => ids.Contains(c.Id)).ToList());

    public Task<IReadOnlyList<Category>> ListChildrenAsync(CategoryId parentId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Category>>(Items.Where(c => c.ParentId == parentId).ToList());

    public void Add(Category category) => Items.Add(category);
}

internal sealed class FakeBudgetRepository : IBudgetRepository
{
    public List<Budget> Items { get; } = [];

    public Task<Budget?> FindAsync(BudgetId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(b => b.Id == id));

    public Task<bool> ExistsForCategoryAsync(HouseholdId householdId, CategoryId categoryId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Exists(b => b.HouseholdId == householdId && b.CategoryId == categoryId));

    public void Add(Budget budget) => Items.Add(budget);

    public void Remove(Budget budget) => Items.Remove(budget);
}

internal sealed class FakeTransactionRepository : ITransactionRepository
{
    public List<Transaction> Items { get; } = [];

    public Task<Transaction?> FindAsync(TransactionId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(t => t.Id == id && !t.IsDeleted));

    public Task<Transaction?> FindIncludingDeletedAsync(TransactionId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(t => t.Id == id));

    public void Add(Transaction transaction) => Items.Add(transaction);

    public void Remove(Transaction transaction) => Items.Remove(transaction);
}

internal sealed class FakeRecurringTransactionRepository : IRecurringTransactionRepository
{
    public List<RecurringTransaction> Items { get; } = [];

    public Task<RecurringTransaction?> FindAsync(RecurringTransactionId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(r => r.Id == id));

    public Task<IReadOnlyList<RecurringTransaction>> ListDueAsync(DateOnly today, HouseholdId? householdId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RecurringTransaction>>(
            Items.Where(r => r.IsDue(today) && (householdId is null || r.HouseholdId == householdId)).ToList());

    public Task<IReadOnlyList<RecurringTransaction>> ListByOwnerAsync(HouseholdId householdId, UserId ownerId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RecurringTransaction>>(Items.Where(r => r.HouseholdId == householdId && r.OwnerId == ownerId).ToList());

    public void Add(RecurringTransaction recurringTransaction) => Items.Add(recurringTransaction);

    public void Remove(RecurringTransaction recurringTransaction) => Items.Remove(recurringTransaction);
}

internal sealed class FakeUserRepository : HomeBudget.Domain.Users.IUserRepository
{
    public List<HomeBudget.Domain.Users.User> Items { get; } = [];

    public Task<HomeBudget.Domain.Users.User?> FindAsync(UserId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(u => u.Id == id));

    public Task<HomeBudget.Domain.Users.User?> FindByEmailAsync(HomeBudget.Domain.Users.EmailAddress email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(u => u.Email == email));

    public Task<HomeBudget.Domain.Users.User?> FindByExternalSubjectAsync(string externalSubject, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Find(u => u.ExternalSubject == externalSubject));

    public Task<bool> ExistsWithEmailAsync(HomeBudget.Domain.Users.EmailAddress email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Exists(u => u.Email == email));

    public void Add(HomeBudget.Domain.Users.User user) => Items.Add(user);
}

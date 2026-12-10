using HomeBudget.Domain.Auditing;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Infrastructure.Persistence;

/// <summary>Read side (CQRS queries): no-tracking projections only; cannot save.</summary>
public interface IBudgetReadStore
{
    IQueryable<User> Users { get; }

    IQueryable<Household> Households { get; }

    IQueryable<HouseholdMember> HouseholdMembers { get; }

    IQueryable<Category> Categories { get; }

    IQueryable<Transaction> Transactions { get; }

    IQueryable<AuditEntry> AuditEntries { get; }
}

internal sealed class BudgetReadStore(HomeBudgetDbContext db) : IBudgetReadStore
{
    public IQueryable<User> Users => db.Users.AsNoTracking();

    public IQueryable<Household> Households => db.Households.AsNoTracking();

    public IQueryable<HouseholdMember> HouseholdMembers => db.HouseholdMembers.AsNoTracking();

    public IQueryable<Category> Categories => db.Categories.AsNoTracking();

    public IQueryable<Transaction> Transactions => db.Transactions.AsNoTracking();

    public IQueryable<AuditEntry> AuditEntries => db.AuditEntries.AsNoTracking();
}

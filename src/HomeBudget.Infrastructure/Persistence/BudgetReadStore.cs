using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Auditing;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Infrastructure.Persistence;

internal sealed class BudgetReadStore(HomeBudgetDbContext db) : IBudgetReadStore
{
    public IQueryable<User> Users => db.Users.AsNoTracking();

    public IQueryable<Household> Households => db.Households.AsNoTracking();

    public IQueryable<HouseholdMember> HouseholdMembers => db.HouseholdMembers.AsNoTracking();

    public IQueryable<Category> Categories => db.Categories.AsNoTracking();

    public IQueryable<Transaction> Transactions => db.Transactions.AsNoTracking();

    public IQueryable<Budget> Budgets => db.Budgets.AsNoTracking();

    public IQueryable<RecurringTransaction> RecurringTransactions => db.RecurringTransactions.AsNoTracking();

    public IQueryable<AuditEntry> AuditEntries => db.AuditEntries.AsNoTracking();
}

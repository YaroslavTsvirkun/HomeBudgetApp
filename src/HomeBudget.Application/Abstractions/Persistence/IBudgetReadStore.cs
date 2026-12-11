using HomeBudget.Domain.Auditing;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;

namespace HomeBudget.Application.Abstractions.Persistence;

/// <summary>Read side (CQRS queries): no-tracking projections only; cannot save.</summary>
public interface IBudgetReadStore
{
    IQueryable<User> Users { get; }

    IQueryable<Household> Households { get; }

    IQueryable<HouseholdMember> HouseholdMembers { get; }

    IQueryable<Category> Categories { get; }

    IQueryable<Transaction> Transactions { get; }

    IQueryable<Budget> Budgets { get; }

    IQueryable<RecurringTransaction> RecurringTransactions { get; }

    IQueryable<AuditEntry> AuditEntries { get; }
}

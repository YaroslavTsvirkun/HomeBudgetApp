using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;

namespace HomeBudget.Application.Common;

/// <summary>Not-found errors of the use cases. Objects of other households are reported as "not found" too.</summary>
public static class NotFoundFailures
{
    public static readonly Failure Category = Failure.NotFound("category.not_found", "Category not found.");
    public static readonly Failure Transaction = Failure.NotFound("transaction.not_found", "Transaction not found.");
    public static readonly Failure Budget = Failure.NotFound("budget.not_found", "Budget not found.");
    public static readonly Failure RecurringTransaction = Failure.NotFound("recurring.not_found", "Recurring transaction not found.");
    public static readonly Failure User = Failure.NotFound("user.not_found", "User not found.");
    public static readonly Failure Member = Failure.NotFound("household.member.not_found", "User is not a member of this household.");
}

/// <summary>Loads household-scoped aggregates and hides those of other households.</summary>
internal static class HouseholdScopedLookups
{
    public static async Task<Result<Category>> FindInHouseholdAsync(
        this ICategoryRepository categories, HouseholdId householdId, CategoryId id, CancellationToken cancellationToken)
    {
        var category = await categories.FindAsync(id, cancellationToken);
        return category is not null && category.HouseholdId == householdId ? category : NotFoundFailures.Category;
    }

    public static async Task<Result<Transaction>> FindInHouseholdAsync(
        this ITransactionRepository transactions, HouseholdId householdId, TransactionId id, bool includeDeleted, CancellationToken cancellationToken)
    {
        var transaction = includeDeleted
            ? await transactions.FindIncludingDeletedAsync(id, cancellationToken)
            : await transactions.FindAsync(id, cancellationToken);
        return transaction is not null && transaction.HouseholdId == householdId ? transaction : NotFoundFailures.Transaction;
    }

    public static async Task<Result<Budget>> FindInHouseholdAsync(
        this IBudgetRepository budgets, HouseholdId householdId, BudgetId id, CancellationToken cancellationToken)
    {
        var budget = await budgets.FindAsync(id, cancellationToken);
        return budget is not null && budget.HouseholdId == householdId ? budget : NotFoundFailures.Budget;
    }

    public static async Task<Result<RecurringTransaction>> FindInHouseholdAsync(
        this IRecurringTransactionRepository templates, HouseholdId householdId, RecurringTransactionId id, CancellationToken cancellationToken)
    {
        var template = await templates.FindAsync(id, cancellationToken);
        return template is not null && template.HouseholdId == householdId ? template : NotFoundFailures.RecurringTransaction;
    }
}

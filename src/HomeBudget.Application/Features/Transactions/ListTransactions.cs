using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Transactions;

public static class ListTransactions
{
    public const int MaxPageSize = 200;

    /// <param name="Deleted">Lists only logically deleted transactions (the "trash bin").</param>
    public sealed record Query(
        HouseholdId HouseholdId, DateOnly? From, DateOnly? To, CategoryKind? Kind, CategoryId? CategoryId, bool Deleted, int Take);

    public sealed record Response(
        Guid Id,
        CategoryKind Kind,
        Guid CategoryId,
        string CategoryName,
        decimal Amount,
        string Currency,
        DateOnly OccurredOn,
        string? Note,
        string? Counterparty,
        PaymentMethod? PaymentMethod,
        Guid? RecurringTransactionId,
        Guid RecordedById,
        string RecordedByName,
        DateTimeOffset CreatedAtUtc,
        Guid? ModifiedById,
        DateTimeOffset? ModifiedAtUtc,
        bool IsDeleted,
        DateTimeOffset? DeletedAtUtc);

    internal sealed class Validator : Validator<Query>
    {
        protected override void Define(Query query, RuleSet rules) => rules
            .Period(query.From, query.To, "transactions.period.invalid")
            .Range(query.Take, 1, MaxPageSize, "transactions.take.invalid", "take");
    }

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var source = query.Deleted ? store.Transactions.IgnoreQueryFilters().Where(t => t.IsDeleted) : store.Transactions;
            var transactions = source.Where(t => t.HouseholdId == query.HouseholdId);
            if (query.From is { } from)
            {
                transactions = transactions.Where(t => t.OccurredOn >= from);
            }

            if (query.To is { } to)
            {
                transactions = transactions.Where(t => t.OccurredOn <= to);
            }

            transactions = query.Kind switch
            {
                CategoryKind.Income => transactions.Where(t => t is Income),
                CategoryKind.Expense => transactions.Where(t => t is Expense),
                _ => transactions,
            };

            if (query.CategoryId is { } categoryId)
            {
                transactions = transactions.Where(t => t.CategoryId == categoryId);
            }

            var result = await transactions
                .Join(store.Categories, t => t.CategoryId, c => c.Id, (t, c) => new TransactionRow { Transaction = t, Category = c })
                .Join(store.Users, row => row.Transaction.RecordedById, u => u.Id, (row, u) => new TransactionRow
                {
                    Transaction = row.Transaction,
                    Category = row.Category,
                    RecordedBy = u,
                })
                .OrderByDescending(row => row.Transaction.OccurredOn)
                .ThenByDescending(row => row.Transaction.CreatedAtUtc)
                .Take(query.Take)
                .Select(row => new Response(
                    row.Transaction.Id.Value,
                    row.Category.Kind,
                    row.Category.Id.Value,
                    row.Category.Name,
                    row.Transaction.Amount.Amount,
                    row.Transaction.Amount.Currency,
                    row.Transaction.OccurredOn,
                    row.Transaction.Note,
                    row.Transaction is Income ? ((Income)row.Transaction).Source : ((Expense)row.Transaction).Payee,
                    row.Transaction is Expense ? ((Expense)row.Transaction).PaymentMethod : null,
                    row.Transaction.RecurringTransactionId.HasValue ? row.Transaction.RecurringTransactionId.Value.Value : null,
                    row.RecordedBy!.Id.Value,
                    row.RecordedBy.DisplayName,
                    row.Transaction.CreatedAtUtc,
                    row.Transaction.ModifiedById.HasValue ? row.Transaction.ModifiedById.Value.Value : null,
                    row.Transaction.ModifiedAtUtc,
                    row.Transaction.IsDeleted,
                    row.Transaction.DeletedAtUtc))
                .ToListAsync(cancellationToken);


            return Result.Success<IReadOnlyList<Response>>(result);
        }
    }
}

/// <summary>Intermediate join row (a named type instead of an anonymous one or a tuple).</summary>
internal sealed class TransactionRow
{
    public required Domain.Transactions.Transaction Transaction { get; init; }

    public required Domain.Categories.Category Category { get; init; }

    public Domain.Users.User? RecordedBy { get; init; }
}

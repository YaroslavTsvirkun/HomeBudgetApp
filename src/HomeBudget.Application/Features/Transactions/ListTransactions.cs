using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>
/// Сторінка транзакцій за фільтром, від найновіших. Наступну сторінку повертає <see cref="Response.NextCursor"/>,
/// а підсумки рахуються за всім фільтром, а не лише за завантаженими сторінками.
/// </summary>
public static class ListTransactions
{
    public const int MaxPageSize = 200;

    /// <param name="Deleted">Лише логічно видалені транзакції («кошик»).</param>
    /// <param name="Cursor">Позиція, після якої починається сторінка; <c>null</c> — перша сторінка.</param>
    public sealed record Query(
        HouseholdId HouseholdId,
        DateOnly? From,
        DateOnly? To,
        CategoryKind? Kind,
        CategoryId? CategoryId,
        bool Deleted,
        int Take,
        string? Cursor = null);

    public sealed record Item(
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

    /// <summary>Доходи й витрати за всім фільтром в одній валюті.</summary>
    public sealed record CurrencyTotal(string Currency, decimal Incomes, decimal Expenses, int Count);

    /// <param name="NextCursor">Курсор наступної сторінки або <c>null</c>, якщо це остання.</param>
    public sealed record Response(IReadOnlyList<Item> Items, string? NextCursor, IReadOnlyList<CurrencyTotal> Totals);

    internal sealed class Validator : Validator<Query>
    {
        protected override void Define(Query query, RuleSet rules) => rules
            .Period(query.From, query.To, "transactions.period.invalid")
            .Range(query.Take, 1, MaxPageSize, "transactions.take.invalid", "take")
            .Must(query.Cursor is null || TransactionCursor.Decode(query.Cursor) is not null, "transactions.cursor.invalid", "Cursor is invalid.");
    }

    private sealed record KindSum(string Currency, CategoryKind Kind, decimal Total, int Count);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var filtered = Filter(query);
            var totals = await TotalsAsync(filtered, cancellationToken);

            var page = filtered;
            if (TransactionCursor.Decode(query.Cursor) is { } after)
            {
                page = page.Where(t =>
                    t.OccurredOn < after.OccurredOn
                    || (t.OccurredOn == after.OccurredOn && t.CreatedAtUtc < after.CreatedAtUtc)
                    || (t.OccurredOn == after.OccurredOn && t.CreatedAtUtc == after.CreatedAtUtc && t.Id < after.Id));
            }

            // Беремо на один запис більше, ніж потрібно: так видно, чи є наступна сторінка, без окремого підрахунку.
            var items = await page
                .OrderByDescending(t => t.OccurredOn)
                .ThenByDescending(t => t.CreatedAtUtc)
                .ThenByDescending(t => t.Id)
                .Take(query.Take + 1)
                .WithDetails(store)
                .ToItems()
                .ToListAsync(cancellationToken);

            string? nextCursor = null;
            if (items.Count > query.Take)
            {
                items.RemoveAt(items.Count - 1);
                var last = items[^1];
                nextCursor = new TransactionCursor(last.OccurredOn, last.CreatedAtUtc, TransactionId.From(last.Id)).Encode();
            }

            return new Response(items, nextCursor, totals);
        }

        /// <summary>
        /// Суми за валютою й типом рахує база одним GROUP BY. Тип береться з категорії (він завжди збігається з типом
        /// транзакції): перевірку «is Income» всередині агрегату EF не перекладає в SQL.
        /// </summary>
        private async Task<List<CurrencyTotal>> TotalsAsync(IQueryable<Transaction> transactions, CancellationToken cancellationToken)
        {
            var sums = await transactions
                .Join(store.Categories, t => t.CategoryId, c => c.Id, (t, c) => new { t.Amount.Currency, c.Kind, t.Amount.Amount })
                .GroupBy(x => new { x.Currency, x.Kind })
                .Select(g => new KindSum(g.Key.Currency, g.Key.Kind, g.Sum(x => x.Amount), g.Count()))
                .ToListAsync(cancellationToken);

            return sums
                .GroupBy(s => s.Currency)
                .Select(g => new CurrencyTotal(
                    g.Key,
                    g.Where(s => s.Kind == CategoryKind.Income).Sum(s => s.Total),
                    g.Where(s => s.Kind == CategoryKind.Expense).Sum(s => s.Total),
                    g.Sum(s => s.Count)))
                .OrderBy(t => t.Currency, StringComparer.Ordinal)
                .ToList();
        }

        private IQueryable<Transaction> Filter(Query query)
        {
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

            return transactions;
        }
    }
}

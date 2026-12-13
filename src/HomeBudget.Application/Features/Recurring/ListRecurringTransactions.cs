using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>Templates with their next occurrence and the regular monthly burden per currency.</summary>
public static class ListRecurringTransactions
{
    public enum TemplateState
    {
        Active,
        Paused,
        Completed,
    }

    public sealed record Query(HouseholdId HouseholdId);

    public sealed record Item(
        Guid Id,
        CategoryKind Kind,
        Guid CategoryId,
        string CategoryName,
        decimal Amount,
        string Currency,
        RecurrenceFrequency Frequency,
        int Interval,
        DateOnly StartsOn,
        DateOnly? EndsOn,
        DateOnly? NextOccurrenceOn,
        int OccurrenceCount,
        decimal MonthlyEquivalent,
        string? Note,
        string? Counterparty,
        PaymentMethod? PaymentMethod,
        Guid OwnerId,
        TemplateState State);

    /// <summary>Regular incomes and expenses of active templates converted to an average month.</summary>
    public sealed record MonthlyTotal(string Currency, decimal Incomes, decimal Expenses, decimal Net);

    public sealed record Response(IReadOnlyList<Item> Templates, IReadOnlyList<MonthlyTotal> MonthlyTotals);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var templates = await store.RecurringTransactions
                .Where(r => r.HouseholdId == query.HouseholdId)
                .ToListAsync(cancellationToken);
            var categoryNames = await store.Categories
                .Where(c => c.HouseholdId == query.HouseholdId)
                .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

            var items = templates
                .Select(t => ToItem(t, categoryNames.GetValueOrDefault(t.CategoryId, string.Empty)))
                .OrderBy(i => i.State)
                .ThenBy(i => i.NextOccurrenceOn)
                .ToList();

            var totals = items
                .Where(i => i.State == TemplateState.Active)
                .GroupBy(i => i.Currency, StringComparer.Ordinal)
                .Select(g =>
                {
                    var incomes = g.Where(i => i.Kind == CategoryKind.Income).Sum(i => i.MonthlyEquivalent);
                    var expenses = g.Where(i => i.Kind == CategoryKind.Expense).Sum(i => i.MonthlyEquivalent);
                    return new MonthlyTotal(g.Key, incomes, expenses, incomes - expenses);
                })
                .OrderBy(t => t.Currency, StringComparer.Ordinal)
                .ToList();

            return new Response(items, totals);
        }

        internal static Item ToItem(RecurringTransaction t, string categoryName) => new(
            t.Id.Value,
            t.Kind,
            t.CategoryId.Value,
            categoryName,
            t.Amount.Amount,
            t.Amount.Currency,
            t.Schedule.Frequency,
            t.Schedule.Interval,
            t.Schedule.StartsOn,
            t.Schedule.EndsOn,
            t.IsCompleted ? null : t.NextOccurrenceOn,
            t.OccurrenceCount,
            t.MonthlyEquivalent,
            t.Note,
            t.Counterparty,
            t.PaymentMethod,
            t.OwnerId.Value,
            t.IsCompleted ? TemplateState.Completed : t.IsPaused ? TemplateState.Paused : TemplateState.Active);
    }
}

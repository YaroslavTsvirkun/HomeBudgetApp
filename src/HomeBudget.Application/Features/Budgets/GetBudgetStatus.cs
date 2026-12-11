using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Budgets;

/// <summary>Plan versus actual of every budget for a month, with an end-of-month forecast.</summary>
public static class GetBudgetStatus
{
    public sealed record Query(HouseholdId HouseholdId, int? Year, int? Month);

    public sealed record Item(
        Guid BudgetId,
        Guid CategoryId,
        string CategoryName,
        string Currency,
        int AlertThresholdPercent,
        decimal Limit,
        decimal Spent,
        decimal Remaining,
        decimal UsedPercent,
        BudgetState State,
        decimal ProjectedSpent,
        BudgetState ProjectedState);

    public sealed record Response(string Month, int ElapsedDays, int DaysInMonth, IReadOnlyList<Item> Budgets);

    internal sealed class Validator : Validator<Query>
    {
        protected override void Define(Query query, RuleSet rules) => rules
            .Must(query.Year.HasValue == query.Month.HasValue, "budget.month.invalid", "Specify both year and month, or neither.")
            .Must(query.Month is null or (>= 1 and <= 12), "budget.month.invalid", "Month must be between 1 and 12.")
            .Must(query.Year is null or (>= 2000 and <= 9999), "budget.month.invalid", "Year must be between 2000 and 9999.");
    }

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access, TimeProvider timeProvider)
        : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
            var month = query is { Year: { } year, Month: { } number } ? BudgetMonth.Create(year, number) : BudgetMonth.Of(today);

            var budgets = await store.Budgets.Where(b => b.HouseholdId == query.HouseholdId).ToListAsync(cancellationToken);
            var reader = new BudgetSpendingReader(store);
            var categories = await reader.CategoriesAsync(query.HouseholdId, cancellationToken);
            var spending = await reader.SpendingAsync(query.HouseholdId, month, cancellationToken);

            var items = budgets
                .Select(budget => ToItem(budget, categories, budget.Evaluate(BudgetCoverage.SpentFor(budget, categories, spending), month, today)))
                .OrderByDescending(item => item.State)
                .ThenByDescending(item => item.UsedPercent)
                .ToList();

            return new Response(month.ToString(), month.ElapsedDays(today), month.Days, items);
        }

        private static Item ToItem(Budget budget, List<CategoryNode> categories, BudgetStatus status) => new(
            budget.Id.Value,
            budget.CategoryId.Value,
            categories.Find(c => c.Id == budget.CategoryId)?.Name ?? string.Empty,
            budget.Limit.Currency,
            budget.AlertThresholdPercent,
            status.Limit,
            status.Spent,
            status.Remaining,
            status.UsedPercent,
            status.State,
            status.ProjectedSpent,
            status.ProjectedState);
    }
}

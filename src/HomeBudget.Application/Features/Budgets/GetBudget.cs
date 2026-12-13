using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Budgets;

/// <summary>Налаштування одного ліміту без розрахунку місяця (стан за місяць повертає <see cref="GetBudgetStatus"/>).</summary>
public static class GetBudget
{
    public sealed record Query(HouseholdId HouseholdId, BudgetId BudgetId);

    public sealed record Response(Guid Id, Guid CategoryId, string CategoryName, decimal Limit, string Currency, int AlertThresholdPercent);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var budget = await store.Budgets
                .Where(b => b.HouseholdId == query.HouseholdId && b.Id == query.BudgetId)
                .Join(store.Categories, b => b.CategoryId, c => c.Id, (b, c) => new Response(
                    b.Id.Value, c.Id.Value, c.Name, b.Limit.Amount, b.Limit.Currency, b.AlertThresholdPercent))
                .FirstOrDefaultAsync(cancellationToken);

            return budget is null ? NotFoundFailures.Budget : budget;
        }
    }
}

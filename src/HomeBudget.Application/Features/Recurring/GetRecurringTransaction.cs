using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Recurring;

/// <summary>Один шаблон регулярної операції з наступною датою та станом, як у списку.</summary>
public static class GetRecurringTransaction
{
    public sealed record Query(HouseholdId HouseholdId, RecurringTransactionId RecurringTransactionId);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, ListRecurringTransactions.Item>
    {
        public async Task<Result<ListRecurringTransactions.Item>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var template = await store.RecurringTransactions
                .FirstOrDefaultAsync(r => r.HouseholdId == query.HouseholdId && r.Id == query.RecurringTransactionId, cancellationToken);
            if (template is null)
            {
                return NotFoundFailures.RecurringTransaction;
            }

            var categoryName = await store.Categories
                .Where(c => c.Id == template.CategoryId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);
            return ListRecurringTransactions.Handler.ToItem(template, categoryName ?? string.Empty);
        }
    }
}

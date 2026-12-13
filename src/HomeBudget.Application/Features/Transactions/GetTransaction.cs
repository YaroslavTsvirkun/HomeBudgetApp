using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Transactions;

/// <summary>Одна транзакція домогосподарства, зокрема видалена (у ній <c>IsDeleted</c> = <c>true</c>).</summary>
public static class GetTransaction
{
    public sealed record Query(HouseholdId HouseholdId, TransactionId TransactionId);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, ListTransactions.Item>
    {
        public async Task<Result<ListTransactions.Item>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var item = await store.Transactions
                .IgnoreQueryFilters()
                .Where(t => t.HouseholdId == query.HouseholdId && t.Id == query.TransactionId)
                .WithDetails(store)
                .ToItems()
                .FirstOrDefaultAsync(cancellationToken);

            return item is null ? NotFoundFailures.Transaction : item;
        }
    }
}

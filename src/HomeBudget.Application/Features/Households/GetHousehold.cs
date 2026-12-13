using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Households;

/// <summary>Одне домогосподарство користувача з його роллю, як у списку.</summary>
public static class GetHousehold
{
    public sealed record Query(HouseholdId HouseholdId);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, GetMyHouseholds.Response>
    {
        public async Task<Result<GetMyHouseholds.Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            var userId = authorized.Value;
            return await store.Households
                .Where(h => h.Id == query.HouseholdId)
                .Select(h => new GetMyHouseholds.Response(
                    h.Id.Value,
                    h.Name,
                    h.BaseCurrency,
                    h.Members.First(m => m.UserId == userId).Role,
                    h.Members.Count))
                .FirstAsync(cancellationToken);
        }
    }
}

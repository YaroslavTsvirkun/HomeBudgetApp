using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Domain.Households;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Households;

public static class GetMyHouseholds
{
    public sealed record Query;

    public sealed record Response(Guid Id, string Name, string BaseCurrency, HouseholdRole MyRole, int MemberCount);

    internal sealed class Handler(IBudgetReadStore store, ICurrentUser currentUser) : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.Id is not { } userId)
            {
                return Failure.Unauthorized();
            }

            var result = await store.Households
                .Where(h => h.Members.Any(m => m.UserId == userId))
                .OrderBy(h => h.Name)
                .Select(h => new Response(
                    h.Id.Value,
                    h.Name,
                    h.BaseCurrency,
                    h.Members.First(m => m.UserId == userId).Role,
                    h.Members.Count))
                .ToListAsync(cancellationToken);

            return Result.Success<IReadOnlyList<Response>>(result);
        }
    }
}

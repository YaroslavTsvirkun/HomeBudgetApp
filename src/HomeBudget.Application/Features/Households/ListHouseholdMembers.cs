using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Households;

public static class ListHouseholdMembers
{
    public sealed record Query(HouseholdId HouseholdId);

    public sealed record Response(Guid UserId, string DisplayName, string Email, HouseholdRole Role, DateTimeOffset JoinedAtUtc);

    internal sealed class Handler(IBudgetReadStore store, IHouseholdReadAccess access) : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            var authorized = await access.AuthorizeAsync(query.HouseholdId, cancellationToken);
            if (!authorized.IsSuccess)
            {
                return authorized.Failure!;
            }

            // Names and e-mails are encrypted, so ordering happens after decryption (in memory).
            var members = await store.HouseholdMembers
                .Where(m => m.HouseholdId == query.HouseholdId)
                .Join(
                    store.Users,
                    m => m.UserId,
                    u => u.Id,
                    (m, u) => new Response(u.Id.Value, u.DisplayName, u.Email.Value, m.Role, m.JoinedAtUtc))
                .ToListAsync(cancellationToken);

            return Result.Success<IReadOnlyList<Response>>(members
                .OrderByDescending(m => m.Role)
                .ThenBy(m => m.DisplayName, StringComparer.CurrentCulture)
                .ToList());

        }
    }
}

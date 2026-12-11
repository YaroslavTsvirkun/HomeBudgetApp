using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Application.Features.Users;

public static class GetCurrentUser
{
    public sealed record Query;

    public sealed record Response(Guid Id, string DisplayName, string Email, bool IsActive, DateTimeOffset CreatedAtUtc);

    internal sealed class Handler(IBudgetReadStore store, ICurrentUser currentUser) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.Id is not { } userId)
            {
                return Failure.Unauthorized();
            }

            var user = await store.Users
                .Where(u => u.Id == userId)
                .Select(u => new Response(u.Id.Value, u.DisplayName, u.Email.Value, u.IsActive, u.CreatedAtUtc))
                .FirstOrDefaultAsync(cancellationToken);

            return user is null ? NotFoundFailures.User : user;
        }
    }
}

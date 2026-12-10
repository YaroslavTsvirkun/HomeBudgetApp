using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Infrastructure.Identity;
using HomeBudget.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Api.Features.Users;

public static class GetCurrentUser
{
    public sealed record Query : IQuery<Response>;

    public sealed record Response(Guid Id, string DisplayName, string Email, bool IsActive, DateTimeOffset CreatedAtUtc);

    internal sealed class Handler(IBudgetReadStore store, ICurrentUser currentUser) : IQueryHandler<Query, Response>
    {
        public async Task<Result<Response>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.Id is not { } userId)
            {
                return Error.Unauthorized();
            }

            var user = await store.Users
                .Where(u => u.Id == userId)
                .Select(u => new Response(u.Id.Value, u.DisplayName, u.Email.Value, u.IsActive, u.CreatedAtUtc))
                .FirstOrDefaultAsync(cancellationToken);

            return user is null ? Error.NotFound("user.not_found", "User not found.") : user;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/users/me", async (IQueryHandler<Query, Response> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new Query(), ct)).ToHttpResult())
                .WithTags("Users");
    }
}

using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Households;
using HomeBudget.Infrastructure.Identity;
using HomeBudget.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Api.Features.Households;

public static class GetMyHouseholds
{
    public sealed record Query : IQuery<IReadOnlyList<Response>>;

    public sealed record Response(Guid Id, string Name, string BaseCurrency, HouseholdRole MyRole, int MemberCount);

    internal sealed class Handler(IBudgetReadStore store, ICurrentUser currentUser) : IQueryHandler<Query, IReadOnlyList<Response>>
    {
        public async Task<Result<IReadOnlyList<Response>>> HandleAsync(Query query, CancellationToken cancellationToken)
        {
            if (currentUser.Id is not { } userId)
            {
                return Error.Unauthorized();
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

            return Result<IReadOnlyList<Response>>.Success(result);
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapGet("/households", async (IQueryHandler<Query, IReadOnlyList<Response>> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(new Query(), ct)).ToHttpResult())
                .WithTags("Households");
    }
}

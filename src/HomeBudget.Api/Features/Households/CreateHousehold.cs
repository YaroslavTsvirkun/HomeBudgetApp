using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using HomeBudget.Infrastructure.Identity;

namespace HomeBudget.Api.Features.Households;

public static class CreateHousehold
{
    public sealed record Command(string Name, string BaseCurrency) : ICommand<Guid>;

    internal sealed class Handler(
        IHouseholdRepository households,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        TimeProvider timeProvider) : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.Id is not { } userId)
            {
                return Error.Unauthorized();
            }

            var household = Household.Create(command.Name, command.BaseCurrency, userId, timeProvider.GetUtcNow());
            households.Add(household);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return household.Id.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/households", async (Command command, ICommandHandler<Command, Guid> handler, CancellationToken ct) =>
                    (await handler.HandleAsync(command, ct))
                        .ToHttpResult(id => TypedResults.Created($"/api/households/{id}", new { id })))
                .WithTags("Households");
    }
}

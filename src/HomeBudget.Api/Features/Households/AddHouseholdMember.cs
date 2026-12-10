using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Users;

namespace HomeBudget.Api.Features.Households;

public static class AddHouseholdMember
{
    public sealed record Request(string Email, HouseholdRole Role);

    public sealed record Command(HouseholdId HouseholdId, string Email, HouseholdRole Role) : ICommand<Unit>;

    internal sealed class Handler(
        IHouseholdAccess access,
        IUserRepository users,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Error!;
            }

            var user = await users.FindByEmailAsync(EmailAddress.Create(command.Email), cancellationToken);
            if (user is not { IsActive: true })
            {
                return Error.NotFound("user.not_found", "No active user with this e-mail.");
            }

            context.Value.Household.AddMember(user.Id, command.Role, timeProvider.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Unit.Value;
        }
    }

    internal sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) =>
            app.MapPost("/households/{householdId:guid}/members",
                    async (Guid householdId, Request request, ICommandHandler<Command, Unit> handler, CancellationToken ct) =>
                        (await handler.HandleAsync(new Command(HouseholdId.From(householdId), request.Email, request.Role), ct)).ToHttpResult())
                .WithTags("Households");
    }
}

using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Features.Households;

/// <summary>Any member may leave; the last owner must first hand over ownership.</summary>
public static class LeaveHousehold
{
    public sealed record Command(HouseholdId HouseholdId);

    internal sealed class Handler(IHouseholdAccess access, MembershipTermination termination) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Read, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            await termination.TerminateAsync(context.Value.Household, context.Value.UserId, cancellationToken);

            return Unit.Value;
        }
    }
}

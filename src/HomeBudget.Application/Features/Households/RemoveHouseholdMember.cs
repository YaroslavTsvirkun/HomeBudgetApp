using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Application.Features.Households;

public static class RemoveHouseholdMember
{
    public sealed record Command(HouseholdId HouseholdId, UserId UserId);

    internal sealed class Handler(IHouseholdAccess access, MembershipTermination termination) : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var household = context.Value.Household;
            if (household.FindMember(command.UserId) is null)
            {
                return NotFoundFailures.Member;
            }

            await termination.TerminateAsync(household, command.UserId, cancellationToken);
            return Unit.Value;
        }
    }
}

using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;

namespace HomeBudget.Application.Features.Households;

/// <summary>Owners promote or demote members. The domain keeps at least one owner.</summary>
public static class ChangeMemberRole
{
    public sealed record Command(HouseholdId HouseholdId, UserId UserId, HouseholdRole Role);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) =>
            rules.Defined(command.Role, "household.role.invalid", "Role");
    }

    internal sealed class Handler(IHouseholdAccess access) : ICommandHandler<Command, Unit>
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

            household.ChangeMemberRole(command.UserId, command.Role);
            return Unit.Value;
        }
    }
}

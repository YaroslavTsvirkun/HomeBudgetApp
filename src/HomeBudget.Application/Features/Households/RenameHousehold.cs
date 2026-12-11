using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;

namespace HomeBudget.Application.Features.Households;

public static class RenameHousehold
{
    public sealed record Command(HouseholdId HouseholdId, string Name);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) =>
            rules.Required(command.Name, Household.NameMaxLength, "household.name.invalid", "Household name");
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

            context.Value.Household.Rename(command.Name);
            return Unit.Value;
        }
    }
}

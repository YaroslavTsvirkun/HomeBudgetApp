using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Domain.Households;

namespace HomeBudget.Application.Features.Households;

public static class CreateHousehold
{
    public sealed record Command(string Name, string BaseCurrency);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Required(command.Name, Household.NameMaxLength, "household.name.invalid", "Household name")
            .Currency(command.BaseCurrency, "currency.invalid");
    }

    /// <summary>The creator becomes the first owner.</summary>
    internal sealed class Handler(IHouseholdRepository households, ICurrentUser currentUser, TimeProvider timeProvider)
        : ICommandHandler<Command, Guid>
    {
        public Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            if (currentUser.Id is not { } userId)
            {
                return Task.FromResult<Result<Guid>>(Failure.Unauthorized());
            }

            var household = Household.Create(command.Name, command.BaseCurrency, userId, timeProvider.GetUtcNow());
            households.Add(household);
            return Task.FromResult<Result<Guid>>(household.Id.Value);
        }
    }
}

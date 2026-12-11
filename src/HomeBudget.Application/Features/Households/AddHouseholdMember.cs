using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Users;

namespace HomeBudget.Application.Features.Households;

public static class AddHouseholdMember
{
    public sealed record Command(HouseholdId HouseholdId, string Email, HouseholdRole Role);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Required(command.Email, EmailAddress.MaxLength, "user.email.invalid", "E-mail")
            .Defined(command.Role, "household.role.invalid", "Role");
    }

    /// <summary>Finds the user through the e-mail blind index (no table-wide decryption).</summary>
    internal sealed class Handler(IHouseholdAccess access, IUserRepository users, TimeProvider timeProvider)
        : ICommandHandler<Command, Unit>
    {
        public async Task<Result<Unit>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var context = await access.AuthorizeAsync(command.HouseholdId, HouseholdAccessLevel.Manage, cancellationToken);
            if (!context.IsSuccess)
            {
                return context.Failure!;
            }

            var user = await users.FindByEmailAsync(EmailAddress.Create(command.Email), cancellationToken);
            if (user is not { IsActive: true })
            {
                return Failure.NotFound("user.not_found", "No active user with this e-mail.");
            }

            var household = context.Value.Household;
            if (household.FindMember(user.Id) is not null)
            {
                return Failure.Conflict("household.member.duplicate", "User is already a member of this household.");
            }

            household.AddMember(user.Id, command.Role, timeProvider.GetUtcNow());
            return Unit.Value;
        }
    }
}

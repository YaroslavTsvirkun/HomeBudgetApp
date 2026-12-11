using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Domain.Users;

namespace HomeBudget.Application.Features.Users;

public static class RegisterUser
{
    public sealed record Command(string DisplayName, string Email);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Required(command.DisplayName, User.DisplayNameMaxLength, "user.name.invalid", "Display name")
            .Required(command.Email, EmailAddress.MaxLength, "user.email.invalid", "E-mail");
    }

    internal sealed class Handler(IUserRepository users) : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var email = EmailAddress.Create(command.Email);
            if (await users.ExistsWithEmailAsync(email, cancellationToken))
            {
                return Failure.Conflict("user.email.taken", "A user with this e-mail already exists.");
            }

            var user = User.Register(command.DisplayName, email);
            users.Add(user);
            return user.Id.Value;
        }
    }
}

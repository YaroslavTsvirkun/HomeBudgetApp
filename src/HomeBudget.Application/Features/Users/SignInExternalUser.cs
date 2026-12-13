using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Domain.Users;

namespace HomeBudget.Application.Features.Users;

/// <summary>
/// Знаходить локального користувача за обліковим записом провайдера OpenID Connect або створює його під час першого входу.
/// Реєстрація відбувається в провайдері, тож окремого сценарію реєстрації в застосунку немає.
/// </summary>
public static class SignInExternalUser
{
    /// <param name="Subject">Claim <c>sub</c>: незмінний ідентифікатор облікового запису в провайдері.</param>
    /// <param name="EmailVerified">Чи підтвердив провайдер e-mail; лише підтверджений e-mail дозволяє зв'язати наявного користувача.</param>
    public sealed record Command(string Subject, string? Email, bool EmailVerified, string? DisplayName);

    internal sealed class Validator : Validator<Command>
    {
        protected override void Define(Command command, RuleSet rules) => rules
            .Required(command.Subject, User.ExternalSubjectMaxLength, "user.identity.invalid", "Subject")
            .Required(command.Email, EmailAddress.MaxLength, "user.email.invalid", "E-mail")
            .MaxLength(command.DisplayName, User.DisplayNameMaxLength, "user.name.invalid", "Display name");
    }

    internal sealed class Handler(IUserRepository users) : ICommandHandler<Command, Guid>
    {
        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken)
        {
            var linked = await users.FindByExternalSubjectAsync(command.Subject, cancellationToken);
            if (linked is not null)
            {
                return linked.IsActive ? linked.Id.Value : Failure.Forbidden("The user account is deactivated.");
            }

            var email = EmailAddress.Create(command.Email);
            var existing = await users.FindByEmailAsync(email, cancellationToken);
            if (existing is not null)
            {
                // Без підтвердження e-mail будь-хто міг би зареєструватися з чужою адресою й отримати доступ до чужих даних.
                if (!command.EmailVerified || existing.ExternalSubject is not null)
                {
                    return Failure.Conflict("user.email.taken", "A user with this e-mail already exists.");
                }

                existing.LinkExternalSubject(command.Subject);
                return existing.Id.Value;
            }

            var user = User.Register(DisplayNameOf(command, email), email, command.Subject);
            users.Add(user);
            return user.Id.Value;
        }

        private static string DisplayNameOf(Command command, EmailAddress email) =>
            string.IsNullOrWhiteSpace(command.DisplayName) ? email.Value.Split('@')[0] : command.DisplayName.Trim();
    }
}

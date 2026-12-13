using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Users;

/// <summary>
/// A person who records incomes and expenses. Personal data is encrypted at rest by the infrastructure layer.
/// </summary>
public sealed class User : AuditableEntity<UserId>
{
    public const int DisplayNameMaxLength = 100;
    public const int ExternalSubjectMaxLength = 255;

    private User(UserId id, string displayName, EmailAddress email, string? externalSubject) : base(id)
    {
        DisplayName = displayName;
        Email = email;
        ExternalSubject = externalSubject;
        IsActive = true;
    }

    public string DisplayName { get; private set; }

    public EmailAddress Email { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>
    /// Ідентифікатор користувача в провайдері OpenID Connect (claim <c>sub</c>). Порожній у користувачів,
    /// зареєстрованих до підключення провайдера: такий запис зв'язується з обліковим записом під час першого входу.
    /// </summary>
    public string? ExternalSubject { get; private set; }

    public static User Register(string displayName, EmailAddress email, string? externalSubject = null)
    {
        ArgumentNullException.ThrowIfNull(email);
        var subject = externalSubject is null ? null : ValidateSubject(externalSubject);
        return new User(UserId.New(), ValidateName(displayName), email, subject);
    }

    /// <summary>Пов'язує наявного користувача з обліковим записом провайдера; перепризначити зв'язок не можна.</summary>
    public void LinkExternalSubject(string externalSubject)
    {
        var subject = ValidateSubject(externalSubject);
        if (ExternalSubject is not null && !string.Equals(ExternalSubject, subject, StringComparison.Ordinal))
        {
            throw new DomainException("user.identity.conflict", "The user is already linked to another external account.");
        }

        ExternalSubject = subject;
    }

    public void Rename(string displayName) => DisplayName = ValidateName(displayName);

    public void ChangeEmail(EmailAddress email) => Email = email ?? throw new ArgumentNullException(nameof(email));

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private static string ValidateSubject(string externalSubject) =>
        Guard.NotEmpty(externalSubject, ExternalSubjectMaxLength, "user.identity.invalid", "External subject");

    private static string ValidateName(string displayName) =>
        Guard.NotEmpty(displayName, DisplayNameMaxLength, "user.name.invalid", "Display name");
}

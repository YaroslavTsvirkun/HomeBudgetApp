using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Users;

/// <summary>
/// A person who records incomes and expenses. Personal data is encrypted at rest by the infrastructure layer.
/// </summary>
public sealed class User : AuditableEntity<UserId>
{
    public const int DisplayNameMaxLength = 100;

    private User(UserId id, string displayName, EmailAddress email) : base(id)
    {
        DisplayName = displayName;
        Email = email;
        IsActive = true;
    }

    public string DisplayName { get; private set; }

    public EmailAddress Email { get; private set; }

    public bool IsActive { get; private set; }

    public static User Register(string displayName, EmailAddress email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return new User(UserId.New(), ValidateName(displayName), email);
    }

    public void Rename(string displayName) => DisplayName = ValidateName(displayName);

    public void ChangeEmail(EmailAddress email) => Email = email ?? throw new ArgumentNullException(nameof(email));

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private static string ValidateName(string displayName) =>
        Guard.NotEmpty(displayName, DisplayNameMaxLength, "user.name.invalid", "Display name");
}

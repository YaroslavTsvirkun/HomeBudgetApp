using System.Net.Mail;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Users;

/// <summary>
/// Normalized e-mail address value object.
/// </summary>
public sealed record EmailAddress
{
    public const int MaxLength = 254;

    private EmailAddress(string value) => Value = value;

    public string Value { get; }

    public static EmailAddress Create(string? raw)
    {
        var value = Guard.NotEmpty(raw, MaxLength, "user.email.invalid", "E-mail").ToLowerInvariant();
        if (!MailAddress.TryCreate(value, out var parsed) || !string.Equals(parsed.Address, value, StringComparison.Ordinal))
        {
            throw new DomainException("user.email.invalid", "E-mail has an invalid format.");
        }

        return new EmailAddress(value);
    }

    public override string ToString() => Value;
}

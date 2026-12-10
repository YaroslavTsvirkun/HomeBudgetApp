using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Households;

/// <summary>
/// ISO 4217 currency code helper.
/// </summary>
public static class Currency
{
    public const int CodeLength = 3;

    public static string Normalize(string? code)
    {
        var value = code?.Trim().ToUpperInvariant();
        if (value is not { Length: CodeLength } || !value.All(char.IsAsciiLetterUpper))
        {
            throw new DomainException("currency.invalid", "Currency must be a 3-letter ISO 4217 code.");
        }

        return value;
    }
}

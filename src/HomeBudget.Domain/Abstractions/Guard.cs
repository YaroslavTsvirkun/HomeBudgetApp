namespace HomeBudget.Domain.Abstractions;

internal static class Guard
{
    public static string NotEmpty(string? value, int maxLength, string code, string field)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException(code, $"{field} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException(code, $"{field} must be at most {maxLength} characters.");
        }

        return trimmed;
    }

    public static string? Optional(string? value, int maxLength, string code, string field)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length > maxLength
            ? throw new DomainException(code, $"{field} must be at most {maxLength} characters.")
            : trimmed;
    }
}

using HomeBudget.Application.Abstractions.Messaging;

namespace HomeBudget.Application.Abstractions.Validation;

/// <summary>Checks the shape of a request before its handler runs (business invariants stay in the domain).</summary>
public interface IValidator<in T>
{
    IReadOnlyList<Failure> Validate(T instance);
}

/// <summary>Base class for request validators: subclasses describe their rules declaratively.</summary>
public abstract class Validator<T> : IValidator<T>
{
    public IReadOnlyList<Failure> Validate(T instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        var rules = new RuleSet();
        Define(instance, rules);
        return rules.Failures;
    }

    protected abstract void Define(T instance, RuleSet rules);
}

/// <summary>Collects validation failures.</summary>
public sealed class RuleSet
{
    private readonly List<Failure> _failures = [];

    public IReadOnlyList<Failure> Failures => _failures;

    public RuleSet Must(bool condition, string code, string message)
    {
        if (!condition)
        {
            _failures.Add(Failure.Validation(code, message));
        }

        return this;
    }

    public RuleSet Required(string? value, int maxLength, string code, string field) =>
        Must(!string.IsNullOrWhiteSpace(value), code, $"{field} is required.")
            .MaxLength(value, maxLength, code, field);

    public RuleSet MaxLength(string? value, int maxLength, string code, string field) =>
        Must(value is null || value.Trim().Length <= maxLength, code, $"{field} must be at most {maxLength} characters.");

    public RuleSet Positive(decimal value, string code, string field) =>
        Must(value > 0, code, $"{field} must be greater than zero.");

    public RuleSet Range(int value, int min, int max, string code, string field) =>
        Must(value >= min && value <= max, code, $"{field} must be between {min} and {max}.");

    public RuleSet Defined<TEnum>(TEnum value, string code, string field)
        where TEnum : struct, Enum =>
        Must(Enum.IsDefined(value), code, $"{field} has an unknown value.");

    public RuleSet Currency(string? value, string code, bool optional = false) =>
        Must(
            (optional && value is null) || (value?.Trim() is { Length: 3 } c && c.All(char.IsAsciiLetter)),
            code,
            "Currency must be a 3-letter ISO 4217 code.");

    public RuleSet Period(DateOnly? from, DateOnly? to, string code) =>
        Must(from is null || to is null || from <= to, code, "'from' must not be after 'to'.");
}

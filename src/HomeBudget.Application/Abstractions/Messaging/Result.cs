namespace HomeBudget.Application.Abstractions.Messaging;

public enum FailureKind
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
    Unauthorized,
}

/// <summary>An expected business failure. <see cref="Details"/> lists individual problems (e.g. invalid fields).</summary>
public sealed record Failure(string Code, string Message, FailureKind Kind)
{
    public IReadOnlyList<Failure> Details { get; init; } = [];

    public static Failure NotFound(string code, string message) => new(code, message, FailureKind.NotFound);

    public static Failure Conflict(string code, string message) => new(code, message, FailureKind.Conflict);

    public static Failure Forbidden(string message = "You do not have access to this resource.") => new("access.forbidden", message, FailureKind.Forbidden);

    public static Failure Validation(string code, string message) => new(code, message, FailureKind.Validation);

    public static Failure Unauthorized() => new("auth.required", "Authentication is required.", FailureKind.Unauthorized);

    /// <summary>Combines several validation failures into one.</summary>
    public static Failure Invalid(IReadOnlyList<Failure> details)
    {
        ArgumentNullException.ThrowIfNull(details);
        return details.Count == 1
            ? details[0]
            : new Failure("validation.failed", "One or more values are invalid.", FailureKind.Validation) { Details = details };
    }
}

/// <summary>Outcome of a command or query: either a value or an expected (business) failure.</summary>
public sealed class Result<T>
{
    private readonly T? _value;

    internal Result(T value)
    {
        _value = value;
        IsSuccess = true;
    }

    internal Result(Failure failure)
    {
        Failure = failure ?? throw new ArgumentNullException(nameof(failure));
        IsSuccess = false;
    }

    public bool IsSuccess { get; }

    public Failure? Failure { get; }

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Result has no value.");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Failure failure) => new(failure);
}

/// <summary>Factories for <see cref="Result{T}"/>.</summary>
public static class Result
{
    public static Result<T> Success<T>(T value) => new(value);

    public static Result<T> Fail<T>(Failure failure) => new(failure);
}

/// <summary>Value for commands that return nothing.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value;
}

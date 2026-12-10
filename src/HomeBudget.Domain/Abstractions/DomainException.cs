namespace HomeBudget.Domain.Abstractions;

/// <summary>
/// Thrown when a business invariant would be violated.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string code, string message) : base(message) => Code = code;

    public DomainException()
    {
        Code = "domain.error";
    }

    public DomainException(string message) : base(message) => Code = "domain.error";

    public DomainException(string message, Exception innerException) : base(message, innerException) => Code = "domain.error";

    public string Code { get; }
}

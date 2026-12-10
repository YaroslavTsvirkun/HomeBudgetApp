namespace HomeBudget.Domain.Abstractions;

/// <summary>Non-generic view of an identifier (for infrastructure such as auditing).</summary>
public interface IEntityIdentifier
{
    Guid Value { get; }
}

/// <summary>
/// Strongly typed identifier backed by a <see cref="Guid"/>. Prevents accidental mixing of ids of different aggregates.
/// </summary>
public interface IStronglyTypedId<TSelf> : IEntityIdentifier
    where TSelf : struct, IStronglyTypedId<TSelf>
{
    static abstract TSelf From(Guid value);
}

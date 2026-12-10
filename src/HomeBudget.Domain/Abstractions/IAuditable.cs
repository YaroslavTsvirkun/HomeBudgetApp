namespace HomeBudget.Domain.Abstractions;

/// <summary>
/// Entity that remembers who created it and who changed it last.
/// Stamps are applied by the persistence layer, never by callers.
/// </summary>
public interface IAuditable
{
    DateTimeOffset CreatedAtUtc { get; }
    UserId? CreatedById { get; }
    DateTimeOffset? ModifiedAtUtc { get; }
    UserId? ModifiedById { get; }

    void StampCreated(UserId? by, DateTimeOffset at);
    void StampModified(UserId? by, DateTimeOffset at);
}

/// <summary>
/// Entity that is never physically removed; deletion is a recorded fact.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTimeOffset? DeletedAtUtc { get; }
    UserId? DeletedById { get; }

    void MarkDeleted(UserId? by, DateTimeOffset at);
}

/// <summary>
/// Entity that belongs to exactly one household (used for authorization and audit scoping).
/// </summary>
public interface IHouseholdScoped
{
    HouseholdId HouseholdId { get; }
}

namespace HomeBudget.Domain.Abstractions;

public abstract class AuditableEntity<TId> : Entity<TId>, IAuditable
    where TId : struct, IStronglyTypedId<TId>
{
    protected AuditableEntity(TId id) : base(id)
    {
    }

    public DateTimeOffset CreatedAtUtc { get; private set; }
    public UserId? CreatedById { get; private set; }
    public DateTimeOffset? ModifiedAtUtc { get; private set; }
    public UserId? ModifiedById { get; private set; }

    /// <summary>Optimistic concurrency token (mapped to PostgreSQL <c>xmin</c>).</summary>
    public uint Version { get; private set; }

    void IAuditable.StampCreated(UserId? by, DateTimeOffset at)
    {
        CreatedById = by;
        CreatedAtUtc = at;
    }

    void IAuditable.StampModified(UserId? by, DateTimeOffset at)
    {
        ModifiedById = by;
        ModifiedAtUtc = at;
    }
}

using System.Globalization;
using System.Text;
using HomeBudget.Domain.Abstractions;

namespace HomeBudget.Domain.Auditing;

/// <summary>
/// Immutable, digitally signed record of a single change made by a user.
/// </summary>
public sealed class AuditEntry : Entity<AuditEntryId>
{
    public const int EntityTypeMaxLength = 64;
    public const int AlgorithmMaxLength = 32;

    private AuditEntry(
        AuditEntryId id,
        DateTimeOffset occurredAtUtc,
        UserId? actorId,
        HouseholdId? householdId,
        string entityType,
        Guid entityId,
        AuditAction action,
        string changes)
        : base(id)
    {
        OccurredAtUtc = occurredAtUtc;
        ActorId = actorId;
        HouseholdId = householdId;
        EntityType = entityType;
        EntityId = entityId;
        Action = action;
        Changes = changes;
        Signature = [];
        SignatureAlgorithm = string.Empty;
    }

    public DateTimeOffset OccurredAtUtc { get; private init; }

    /// <summary>The user who made the change; <c>null</c> for system processes.</summary>
    public UserId? ActorId { get; private init; }

    public HouseholdId? HouseholdId { get; private init; }

    public string EntityType { get; private init; }

    public Guid EntityId { get; private init; }

    public AuditAction Action { get; private init; }

    /// <summary>JSON document with old/new values. Encrypted at rest.</summary>
    public string Changes { get; private init; }

    /// <summary>Digital signature over <see cref="GetSigningPayload"/>.</summary>
    public byte[] Signature { get; private set; }

    public string SignatureAlgorithm { get; private set; }

    public bool IsSealed => Signature.Length > 0;

    public static AuditEntry Create(
        DateTimeOffset occurredAtUtc,
        UserId? actorId,
        HouseholdId? householdId,
        string entityType,
        Guid entityId,
        AuditAction action,
        string changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        return new AuditEntry(
            AuditEntryId.New(),
            occurredAtUtc,
            actorId,
            householdId,
            Guard.NotEmpty(entityType, EntityTypeMaxLength, "audit.entity.invalid", "Entity type"),
            entityId,
            action,
            changes);
    }

    /// <summary>Attaches the signature. An entry can be sealed only once.</summary>
    public void Seal(byte[] signature, string algorithm)
    {
        ArgumentNullException.ThrowIfNull(signature);
        if (IsSealed)
        {
            throw new DomainException("audit.sealed", "Audit entry is already signed.");
        }

        if (signature.Length == 0)
        {
            throw new DomainException("audit.signature.empty", "Signature must not be empty.");
        }

        Signature = signature;
        SignatureAlgorithm = Guard.NotEmpty(algorithm, AlgorithmMaxLength, "audit.algorithm.invalid", "Algorithm");
    }

    /// <summary>Deterministic byte representation that is signed and verified.</summary>
    public byte[] GetSigningPayload() =>
        Encoding.UTF8.GetBytes(string.Join(
            '\u001F',
            Id.Value.ToString("N"),
            // Microsecond precision: what PostgreSQL timestamptz stores, so the payload survives a round-trip.
            (OccurredAtUtc.UtcTicks / TimeSpan.TicksPerMicrosecond).ToString(CultureInfo.InvariantCulture),
            ActorId?.Value.ToString("N") ?? "-",
            HouseholdId?.Value.ToString("N") ?? "-",
            EntityType,
            EntityId.ToString("N"),
            ((int)Action).ToString(CultureInfo.InvariantCulture),
            Changes));
}

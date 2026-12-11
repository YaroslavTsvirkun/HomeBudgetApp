using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Auditing;
using HomeBudget.Domain.Households;
using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Infrastructure.Security.KeyManagement;
using HomeBudget.Infrastructure.Security.Pqc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HomeBudget.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Before every save:
/// <list type="number">
/// <item>turns deletes of <see cref="ISoftDeletable"/> entities into soft deletes;</item>
/// <item>stamps <see cref="IAuditable"/> entities with the current user and time;</item>
/// <item>writes an <see cref="AuditEntry"/> per change, signed with ML-DSA.</item>
/// </list>
/// </summary>
internal sealed class AuditingInterceptor(
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditSigner signer) : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions JsonOptions = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    private static readonly HashSet<string> ExcludedProperties =
        [nameof(AuditableEntity<UserId>.Version), Configurations.UserConfiguration.EmailIndex];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        context.ChangeTracker.DetectChanges();
        var now = timeProvider.GetUtcNow();
        var actor = currentUser.Id;
        var audit = new List<AuditEntry>();

        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is AuditEntry or DataEncryptionKey || entry.State is EntityState.Unchanged or EntityState.Detached)
            {
                continue;
            }

            var action = Stamp(entry, actor, now);
            audit.Add(CreateAuditEntry(entry, action, actor, now));
        }

        context.AddRange(audit);
    }

    private static AuditAction Stamp(EntityEntry entry, UserId? actor, DateTimeOffset now)
    {
        if (entry is { State: EntityState.Deleted, Entity: ISoftDeletable softDeletable })
        {
            entry.State = EntityState.Modified;
            softDeletable.MarkDeleted(actor, now);
            entry.DetectChanges();
            StampModified(entry, actor, now);
            return AuditAction.Deleted;
        }

        switch (entry.State)
        {
            case EntityState.Added:
                if (entry.Entity is IAuditable created)
                {
                    created.StampCreated(actor, now);
                }

                return AuditAction.Created;
            case EntityState.Modified:
                StampModified(entry, actor, now);
                return AuditAction.Updated;
            default:
                return AuditAction.Deleted;
        }
    }

    private static void StampModified(EntityEntry entry, UserId? actor, DateTimeOffset now)
    {
        if (entry.Entity is IAuditable auditable)
        {
            auditable.StampModified(actor, now);
        }
    }

    private AuditEntry CreateAuditEntry(EntityEntry entry, AuditAction action, UserId? actor, DateTimeOffset now)
    {
        var record = AuditEntry.Create(
            now,
            actor,
            ResolveHouseholdId(entry.Entity),
            entry.Metadata.ClrType.Name,
            ResolveEntityId(entry),
            action,
            SerializeChanges(entry, action));

        record.Seal(signer.Sign(record.GetSigningPayload()), signer.Algorithm);
        return record;
    }

    private static HouseholdId? ResolveHouseholdId(object entity) => entity switch
    {
        Household household => household.Id,
        HouseholdMember member => member.HouseholdId,
        IHouseholdScoped scoped => scoped.HouseholdId,
        _ => null,
    };

    /// <summary>Uses the last key part (for composite keys such as household membership: the user id).</summary>
    private static Guid ResolveEntityId(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey()
            ?? throw new InvalidOperationException($"{entry.Metadata.DisplayName()} has no primary key.");
        return entry.Property(key.Properties[^1].Name).CurrentValue switch
        {
            IEntityIdentifier id => id.Value,
            Guid guid => guid,
            var other => throw new InvalidOperationException($"Unsupported key type {other?.GetType().Name}."),
        };
    }

    private static string SerializeChanges(EntityEntry entry, AuditAction action)
    {
        var changes = new SortedDictionary<string, object?>(StringComparer.Ordinal);

        IEnumerable<PropertyEntry> properties = entry.Properties
            .Concat(entry.ComplexProperties.SelectMany(c => c.Properties));

        foreach (var property in properties)
        {
            var name = property.Metadata.Name;
            if (ExcludedProperties.Contains(name) || property.Metadata.IsPrimaryKey())
            {
                continue;
            }

            if (property.Metadata.DeclaringType is Microsoft.EntityFrameworkCore.Metadata.IComplexType complex)
            {
                name = $"{complex.ComplexProperty.Name}.{name}";
            }

            switch (action)
            {
                case AuditAction.Created:
                    changes[name] = Normalize(property.CurrentValue);
                    break;
                case AuditAction.Updated or AuditAction.Deleted when property.IsModified:
                    changes[name] = new { Old = Normalize(property.OriginalValue), New = Normalize(property.CurrentValue) };
                    break;
            }
        }

        return JsonSerializer.Serialize(changes, JsonOptions);
    }

    private static object? Normalize(object? value) => value switch
    {
        IEntityIdentifier id => id.Value,
        Enum e => e.ToString(),
        _ => value is null || value.GetType().IsPrimitive || value is string or decimal or DateOnly or DateTimeOffset or Guid
            ? value
            : value.ToString(),
    };
}

using HomeBudget.Domain.Auditing;
using HomeBudget.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("audit_entries");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.OccurredAtUtc).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(AuditEntry.EntityTypeMaxLength).IsRequired();
        builder.Property(a => a.Action).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(a => a.Changes).IsRequired().IsEncrypted();
        builder.Property(a => a.Signature).IsRequired();
        builder.Property(a => a.SignatureAlgorithm).HasMaxLength(AuditEntry.AlgorithmMaxLength).IsRequired();
        builder.Ignore(a => a.IsSealed);

        // Deliberately no foreign keys: the audit log must outlive the rows it describes.
        builder.HasIndex(a => new { a.HouseholdId, a.OccurredAtUtc });
        builder.HasIndex(a => new { a.EntityType, a.EntityId });
        builder.HasIndex(a => a.ActorId);
    }
}

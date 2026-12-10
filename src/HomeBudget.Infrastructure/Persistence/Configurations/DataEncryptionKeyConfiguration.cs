using HomeBudget.Domain.Auditing;
using HomeBudget.Infrastructure.Security.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

internal sealed class DataEncryptionKeyConfiguration : IEntityTypeConfiguration<DataEncryptionKey>
{
    public void Configure(EntityTypeBuilder<DataEncryptionKey> builder)
    {
        builder.ToTable("data_encryption_keys", HomeBudgetDbContext.SecuritySchema);
        builder.HasKey(k => k.Id);
        builder.Property(k => k.Id).ValueGeneratedNever();

        builder.Property(k => k.KemAlgorithm).HasMaxLength(AuditEntry.AlgorithmMaxLength).IsRequired();
        builder.Property(k => k.Encapsulation).IsRequired();
        builder.Property(k => k.MasterKeyFingerprint).HasMaxLength(32).IsRequired();
        builder.Property(k => k.Attestation).IsRequired();
        builder.Property(k => k.AttestationAlgorithm).HasMaxLength(AuditEntry.AlgorithmMaxLength).IsRequired();
        builder.Property(k => k.CreatedAtUtc).IsRequired();

        // At most one active key at a time.
        builder.HasIndex(k => k.IsActive).IsUnique().HasFilter("is_active");
    }
}

using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

/// <summary>Shared mapping for "who/when created/changed" columns and the concurrency token.</summary>
internal static class AuditableConfiguration
{
    public static void ConfigureAuditing<TEntity, TId>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : AuditableEntity<TId>
        where TId : struct, IStronglyTypedId<TId>
    {
        builder.Property(e => e.CreatedAtUtc).IsRequired();
        builder.Property(e => e.Version).IsRowVersion();

        builder.HasOne<User>().WithMany().HasForeignKey(e => e.CreatedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.ModifiedById).OnDelete(DeleteBehavior.Restrict);
    }
}

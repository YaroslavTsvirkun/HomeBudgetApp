using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories", t =>
            t.HasCheckConstraint("ck_categories_kind", "kind IN ('Income', 'Expense')"));
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(Category.NameMaxLength).IsRequired();
        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(c => c.Color).HasMaxLength(7).IsFixedLength();
        builder.Property(c => c.Icon).HasMaxLength(Category.IconMaxLength);
        builder.Property(c => c.IsArchived).IsRequired();

        builder.HasOne<Household>().WithMany().HasForeignKey(c => c.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.HouseholdId, c.Kind, c.ParentId, c.Name })
            .IsUnique()
            .AreNullsDistinct(false);

        builder.ConfigureAuditing<Category, CategoryId>();
    }
}

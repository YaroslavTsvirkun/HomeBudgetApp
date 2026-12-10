using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

internal sealed class HouseholdConfiguration : IEntityTypeConfiguration<Household>
{
    public void Configure(EntityTypeBuilder<Household> builder)
    {
        builder.ToTable("households");
        builder.HasKey(h => h.Id);

        builder.Property(h => h.Name).HasMaxLength(Household.NameMaxLength).IsRequired();
        builder.Property(h => h.BaseCurrency).HasMaxLength(Currency.CodeLength).IsFixedLength().IsRequired();

        builder.HasMany(h => h.Members)
            .WithOne()
            .HasForeignKey(m => m.HouseholdId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(h => h.Members).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();

        builder.ConfigureAuditing<Household, HouseholdId>();
    }
}

internal sealed class HouseholdMemberConfiguration : IEntityTypeConfiguration<HouseholdMember>
{
    public void Configure(EntityTypeBuilder<HouseholdMember> builder)
    {
        builder.ToTable("household_members");
        builder.HasKey(m => new { m.HouseholdId, m.UserId });

        builder.Property(m => m.Role).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(m => m.JoinedAtUtc).IsRequired();
        builder.Ignore(m => m.CanWrite);
        builder.Ignore(m => m.CanManage);

        builder.HasOne<User>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(m => m.UserId);
    }
}

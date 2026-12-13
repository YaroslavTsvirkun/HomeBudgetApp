using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Users;
using HomeBudget.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>Shadow column: HMAC blind index of the e-mail for lookups and uniqueness.</summary>
    public const string EmailIndex = "EmailIndex";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.DisplayName).IsRequired().IsEncrypted();
        builder.Property(u => u.Email)
            .HasConversion(e => e.Value, v => EmailAddress.Create(v))
            .IsRequired()
            .IsEncrypted();

        builder.Property<byte[]>(EmailIndex).IsRequired().HasMaxLength(32);
        builder.HasIndex(EmailIndex).IsUnique();

        // Ідентифікатор провайдера входу не є персональними даними, тож не шифрується й придатний для пошуку.
        builder.Property(u => u.ExternalSubject).HasMaxLength(User.ExternalSubjectMaxLength);
        builder.HasIndex(u => u.ExternalSubject).IsUnique().HasFilter("external_subject IS NOT NULL");

        builder.Property(u => u.IsActive).IsRequired();
        builder.ConfigureAuditing<User, UserId>();
    }
}

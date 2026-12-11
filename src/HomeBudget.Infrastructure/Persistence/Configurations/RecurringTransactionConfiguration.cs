using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;
using HomeBudget.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

internal sealed class RecurringTransactionConfiguration : IEntityTypeConfiguration<RecurringTransaction>
{
    public void Configure(EntityTypeBuilder<RecurringTransaction> builder)
    {
        builder.ToTable("recurring_transactions", t =>
        {
            t.HasCheckConstraint("ck_recurring_transactions_amount_positive", "amount > 0");
            t.HasCheckConstraint("ck_recurring_transactions_kind", "kind IN ('Income', 'Expense')");
            t.HasCheckConstraint("ck_recurring_transactions_frequency", "frequency IN ('Daily', 'Weekly', 'Monthly', 'Yearly')");
            t.HasCheckConstraint("ck_recurring_transactions_interval", $"interval BETWEEN 1 AND {RecurrenceSchedule.MaxInterval}");
            t.HasCheckConstraint("ck_recurring_transactions_period", "ends_on IS NULL OR ends_on >= starts_on");
            t.HasCheckConstraint("ck_recurring_transactions_payment_method", "kind = 'Expense' OR payment_method IS NULL");
        });
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Kind).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.ComplexProperty(r => r.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("amount").HasPrecision(Money.Precision, Money.Scale).IsRequired();
            money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(Currency.CodeLength).IsFixedLength().IsRequired();
        });
        builder.ComplexProperty(r => r.Schedule, schedule =>
        {
            schedule.Property(s => s.Frequency).HasColumnName("frequency").HasConversion<string>().HasMaxLength(16).IsRequired();
            schedule.Property(s => s.Interval).HasColumnName("interval").IsRequired();
            schedule.Property(s => s.StartsOn).HasColumnName("starts_on").IsRequired();
            schedule.Property(s => s.EndsOn).HasColumnName("ends_on");
        });

        builder.Property(r => r.NextOccurrenceOn).IsRequired();
        builder.Property(r => r.OccurrenceCount).IsRequired();
        builder.Property(r => r.Note).IsEncrypted();
        builder.Property(r => r.Counterparty).IsEncrypted();
        builder.Property(r => r.PaymentMethod).HasConversion<string>().HasMaxLength(16);
        builder.Property(r => r.IsPaused).IsRequired();
        builder.Ignore(r => r.IsCompleted);
        builder.Ignore(r => r.MonthlyEquivalent);

        builder.HasOne<Household>().WithMany().HasForeignKey(r => r.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.OwnerId).OnDelete(DeleteBehavior.Restrict);

        // The scheduler looks for active templates whose next occurrence has come.
        builder.HasIndex(r => r.NextOccurrenceOn).HasFilter("NOT is_paused");
        builder.HasIndex(r => new { r.HouseholdId, r.OwnerId });
        builder.HasIndex(r => r.CategoryId);

        builder.ConfigureAuditing<RecurringTransaction, RecurringTransactionId>();
    }
}

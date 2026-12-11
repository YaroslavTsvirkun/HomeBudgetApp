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

/// <summary>Incomes and expenses share one table (TPH) discriminated by <c>kind</c>.</summary>
internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public const string Discriminator = "Kind";

    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions", t =>
        {
            t.HasCheckConstraint("ck_transactions_amount_positive", "amount > 0");
            t.HasCheckConstraint("ck_transactions_kind", "kind IN ('Income', 'Expense')");
        });
        builder.HasKey(t => t.Id);

        builder.HasDiscriminator<string>(Discriminator)
            .HasValue<Income>(nameof(CategoryKind.Income))
            .HasValue<Expense>(nameof(CategoryKind.Expense));
        builder.Property<string>(Discriminator).HasMaxLength(16);

        builder.ComplexProperty(t => t.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("amount").HasPrecision(Money.Precision, Money.Scale).IsRequired();
            money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(Currency.CodeLength).IsFixedLength().IsRequired();
        });

        builder.Property(t => t.OccurredOn).IsRequired();
        builder.Property(t => t.Note).IsEncrypted();
        builder.Property(t => t.IsDeleted).IsRequired();
        builder.Ignore(t => t.CategoryKind);

        builder.HasOne<Household>().WithMany().HasForeignKey(t => t.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(t => t.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.RecordedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(t => t.DeletedById).OnDelete(DeleteBehavior.Restrict);
        // Generated transactions stay in the history when their template is deleted.
        builder.HasOne<RecurringTransaction>().WithMany().HasForeignKey(t => t.RecurringTransactionId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(t => new { t.HouseholdId, t.OccurredOn }).HasFilter("NOT is_deleted");
        builder.HasIndex(t => t.CategoryId);
        // Idempotent generation: a template produces at most one transaction per date.
        builder.HasIndex(t => new { t.RecurringTransactionId, t.OccurredOn })
            .IsUnique()
            .HasFilter("recurring_transaction_id IS NOT NULL");

        builder.HasQueryFilter(t => !t.IsDeleted);
        builder.ConfigureAuditing<Transaction, TransactionId>();
    }
}

internal sealed class IncomeConfiguration : IEntityTypeConfiguration<Income>
{
    public void Configure(EntityTypeBuilder<Income> builder) =>
        builder.Property(i => i.Source).IsEncrypted();
}

internal sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.Property(e => e.Payee).IsEncrypted();
        builder.Property(e => e.PaymentMethod).HasConversion<string>().HasMaxLength(16);
    }
}

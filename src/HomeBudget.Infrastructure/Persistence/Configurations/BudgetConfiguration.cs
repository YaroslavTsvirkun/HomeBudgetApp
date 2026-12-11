using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HomeBudget.Infrastructure.Persistence.Configurations;

internal sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.ToTable("budgets", t =>
        {
            t.HasCheckConstraint("ck_budgets_limit_positive", "limit_amount > 0");
            t.HasCheckConstraint(
                "ck_budgets_alert_threshold",
                $"alert_threshold_percent BETWEEN {Budget.MinAlertThresholdPercent} AND {Budget.MaxAlertThresholdPercent}");
        });
        builder.HasKey(b => b.Id);

        builder.ComplexProperty(b => b.Limit, money =>
        {
            money.Property(m => m.Amount).HasColumnName("limit_amount").HasPrecision(Money.Precision, Money.Scale).IsRequired();
            money.Property(m => m.Currency).HasColumnName("limit_currency").HasMaxLength(Currency.CodeLength).IsFixedLength().IsRequired();
        });
        builder.Property(b => b.AlertThresholdPercent).IsRequired();

        builder.HasOne<Household>().WithMany().HasForeignKey(b => b.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(b => b.CategoryId).OnDelete(DeleteBehavior.Cascade);

        // One budget per category.
        builder.HasIndex(b => new { b.HouseholdId, b.CategoryId }).IsUnique();
        builder.HasIndex(b => b.CategoryId);

        builder.ConfigureAuditing<Budget, BudgetId>();
    }
}

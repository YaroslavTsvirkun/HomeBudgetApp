using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Auditing;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;
using HomeBudget.Infrastructure.Persistence.Converters;
using HomeBudget.Infrastructure.Security.Encryption;
using HomeBudget.Infrastructure.Security.KeyManagement;
using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Infrastructure.Persistence;

public sealed class HomeBudgetDbContext(DbContextOptions<HomeBudgetDbContext> options, IFieldEncryptor encryptor)
    : DbContext(options), IUnitOfWork
{
    public const string Schema = "budget";
    public const string SecuritySchema = "security";

    public DbSet<User> Users => Set<User>();

    public DbSet<Household> Households => Set<Household>();

    public DbSet<HouseholdMember> HouseholdMembers => Set<HouseholdMember>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<Income> Incomes => Set<Income>();

    public DbSet<Expense> Expenses => Set<Expense>();

    public DbSet<Budget> Budgets => Set<Budget>();

    public DbSet<RecurringTransaction> RecurringTransactions => Set<RecurringTransaction>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<DataEncryptionKey> DataEncryptionKeys => Set<DataEncryptionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<UserId>().HaveConversion<StronglyTypedIdConverter<UserId>>();
        configurationBuilder.Properties<HouseholdId>().HaveConversion<StronglyTypedIdConverter<HouseholdId>>();
        configurationBuilder.Properties<CategoryId>().HaveConversion<StronglyTypedIdConverter<CategoryId>>();
        configurationBuilder.Properties<TransactionId>().HaveConversion<StronglyTypedIdConverter<TransactionId>>();
        configurationBuilder.Properties<BudgetId>().HaveConversion<StronglyTypedIdConverter<BudgetId>>();
        configurationBuilder.Properties<RecurringTransactionId>().HaveConversion<StronglyTypedIdConverter<RecurringTransactionId>>();
        configurationBuilder.Properties<AuditEntryId>().HaveConversion<StronglyTypedIdConverter<AuditEntryId>>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HomeBudgetDbContext).Assembly);
        modelBuilder.ApplyFieldEncryption(encryptor);
    }
}

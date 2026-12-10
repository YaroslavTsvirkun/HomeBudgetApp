using Microsoft.EntityFrameworkCore;

namespace HomeBudget.Infrastructure.Persistence;

internal static class PersistenceRegistration
{
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public static DbContextOptionsBuilder ConfigureNpgsql(DbContextOptionsBuilder options, string? connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable(MigrationsHistoryTable, HomeBudgetDbContext.Schema);
                npgsql.MigrationsAssembly(typeof(HomeBudgetDbContext).Assembly.GetName().Name);
            })
            .UseSnakeCaseNamingConvention();
}

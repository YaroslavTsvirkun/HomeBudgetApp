using HomeBudget.Infrastructure.Security.Encryption;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace HomeBudget.Infrastructure.Persistence;

/// <summary>Used by <c>dotnet ef</c>. Only the model shape is needed, so no keys are loaded.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<HomeBudgetDbContext>
{
    public HomeBudgetDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__homebudgetdb")
            ?? "Host=localhost;Database=homebudgetdb;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<HomeBudgetDbContext>();
        PersistenceRegistration.ConfigureNpgsql(options, connectionString);
        return new HomeBudgetDbContext(options.Options, new UnavailableFieldEncryptor());
    }
}

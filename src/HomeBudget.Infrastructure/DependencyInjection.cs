using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Application.Abstractions.Persistence;
using HomeBudget.Application.Abstractions.Security;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Domain.Budgets;
using HomeBudget.Domain.Categories;
using HomeBudget.Domain.Households;
using HomeBudget.Domain.Recurring;
using HomeBudget.Domain.Transactions;
using HomeBudget.Domain.Users;
using HomeBudget.Infrastructure.Identity;
using HomeBudget.Infrastructure.Persistence;
using HomeBudget.Infrastructure.Persistence.Interceptors;
using HomeBudget.Infrastructure.Persistence.Repositories;
using HomeBudget.Infrastructure.Security.Encryption;
using HomeBudget.Infrastructure.Security.KeyManagement;
using HomeBudget.Infrastructure.Security.Pqc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace HomeBudget.Infrastructure;

public static class DependencyInjection
{
    public const string DatabaseResourceName = "homebudgetdb";

    /// <summary>Full infrastructure for the API: persistence, repositories, PQC security, auditing.</summary>
    public static IHostApplicationBuilder AddHomeBudgetInfrastructure(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var services = builder.Services;

        services.AddPqcSecurity(builder.Configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ICurrentUser, SystemCurrentUser>();

        services.AddScoped<BlindIndexInterceptor>();
        services.AddScoped<AuditingInterceptor>();

        var connectionString = builder.Configuration.GetConnectionString(DatabaseResourceName);
        services.AddDbContext<HomeBudgetDbContext>((sp, options) =>
            PersistenceRegistration.ConfigureNpgsql(options, connectionString)
                // Order matters: blind indexes first so the audit sees the final state.
                .AddInterceptors(sp.GetRequiredService<BlindIndexInterceptor>(), sp.GetRequiredService<AuditingInterceptor>()));
        builder.EnrichNpgsqlDbContext<HomeBudgetDbContext>();

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<HomeBudgetDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IHouseholdRepository, HouseholdRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IBudgetRepository, BudgetRepository>();
        services.AddScoped<IRecurringTransactionRepository, RecurringTransactionRepository>();
        services.AddScoped<IBudgetReadStore, BudgetReadStore>();

        return builder;
    }

    /// <summary>Persistence only (schema migrations). Encrypted data cannot be read or written.</summary>
    public static IHostApplicationBuilder AddHomeBudgetMigrations(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddSingleton<IFieldEncryptor, UnavailableFieldEncryptor>();

        var connectionString = builder.Configuration.GetConnectionString(DatabaseResourceName);
        builder.Services.AddDbContext<HomeBudgetDbContext>(options => PersistenceRegistration.ConfigureNpgsql(options, connectionString));
        builder.EnrichNpgsqlDbContext<HomeBudgetDbContext>(settings => settings.DisableRetry = true);
        return builder;
    }

    private static void AddPqcSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PqcOptions>(configuration.GetSection(PqcOptions.SectionName));
        services.AddSingleton<ConfigurationPqcKeyStore>();
        services.AddSingleton<FileSystemPqcKeyStore>();
        services.AddSingleton<IPqcKeyStore>(sp => sp.GetRequiredService<IOptions<PqcOptions>>().Value.KeySource switch
        {
            PqcKeySource.FileSystem => sp.GetRequiredService<FileSystemPqcKeyStore>(),
            _ => sp.GetRequiredService<ConfigurationPqcKeyStore>(),
        });
        services.AddSingleton(sp => sp.GetRequiredService<IPqcKeyStore>().Load());

        services.AddSingleton<IKeyEncapsulation, MLKemKeyEncapsulation>();
        services.AddSingleton<IAuditSigner, MLDsaDigitalSigner>();
        services.AddSingleton<IAuditSignatureVerifier, AuditSignatureVerifier>();
        services.AddSingleton<IKeyAttestationSigner, SlhDsaDigitalSigner>();

        services.AddSingleton<DataKeyRing>();
        services.AddSingleton<IDataKeyRing>(sp => sp.GetRequiredService<DataKeyRing>());
        services.AddSingleton<IFieldEncryptor, AesGcmFieldEncryptor>();
        services.AddSingleton<IBlindIndexer, HmacBlindIndexer>();
        services.AddHostedService<DataKeyRingInitializer>();
    }
}

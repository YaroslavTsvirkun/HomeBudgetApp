using HomeBudget.Application;
using HomeBudget.Application.Abstractions.Identity;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Domain.Abstractions;
using HomeBudget.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(HomeBudget.Infrastructure.Tests.PostgresFixture))]
// Поточний користувач спільний для всієї збірки, тож тести виконуються послідовно.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace HomeBudget.Infrastructure.Tests;

/// <summary>
/// Справжній PostgreSQL у контейнері (Testcontainers) і повна інфраструктура застосунку над ним:
/// міграції, шифрування полів, сліпі індекси, аудит із підписами. Один контейнер на всю збірку тестів;
/// тести не заважають одне одному, бо кожен працює у власному домогосподарстві.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    /// <summary>Фіксований час: усі записи отримують однаковий CreatedAtUtc, що перевіряє порядок за ідентифікатором.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly string _keyDirectory = Path.Combine(Path.GetTempPath(), "homebudget-tests-" + Guid.NewGuid().ToString("N"));
    private IHost? _host;

    public TestCurrentUser CurrentUser { get; } = new();

    public IServiceProvider Services => _host?.Services ?? throw new InvalidOperationException("Fixture is not initialized.");

    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // Development: дозволяє тимчасове файлове сховище ключів PQC замість секретів конфігурації.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:" + DependencyInjection.DatabaseResourceName] = ConnectionString,
            ["Security:Pqc:KeySource"] = "FileSystem",
            ["Security:Pqc:KeyDirectory"] = _keyDirectory,
        });
        // Реєструємо до інфраструктури: вона додає власні реалізації лише через TryAdd.
        builder.Services.AddSingleton<ICurrentUser>(CurrentUser);
        builder.Services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        builder.AddHomeBudgetInfrastructure();
        builder.Services.AddHomeBudgetApplication();
        _host = builder.Build();

        await using (var scope = _host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<HomeBudgetDbContext>().Database.MigrateAsync();
        }

        await _host.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        await _postgres.DisposeAsync();
        if (Directory.Exists(_keyDirectory))
        {
            Directory.Delete(_keyDirectory, recursive: true);
        }
    }

    /// <summary>Виконує команду через увесь конвеєр (валідація, одиниця роботи) в окремій області DI, як один HTTP-запит.</summary>
    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command)
        where TCommand : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>()
            .HandleAsync(command, TestContext.Current.CancellationToken);
    }

    public async Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query)
        where TQuery : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>()
            .HandleAsync(query, TestContext.Current.CancellationToken);
    }

    public async Task<T> WithDbAsync<T>(Func<HomeBudgetDbContext, Task<T>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<HomeBudgetDbContext>());
    }
}

/// <summary>Користувач, від імені якого виконуються команди; тести перемикають його між учасниками.</summary>
public sealed class TestCurrentUser : ICurrentUser
{
    public UserId? Id { get; set; }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

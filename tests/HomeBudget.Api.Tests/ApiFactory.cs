using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using HomeBudget.Infrastructure;
using HomeBudget.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(HomeBudget.Api.Tests.ApiFactory))]

namespace HomeBudget.Api.Tests;

/// <summary>
/// API цілком, як у продакшні (JWT Bearer, база PostgreSQL у контейнері), але токени підписує тестовий ключ
/// замість Keycloak: перевірка підпису, issuer, audience і строку дії лишається справжньою.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Issuer = "https://keycloak.test/realms/homebudget";
    public const string Audience = "homebudget-api";

    private static readonly SymmetricSecurityKey SigningKey = new(Encoding.UTF8.GetBytes("homebudget-api-tests-signing-key-0123456789"));

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly string _keyDirectory = Path.Combine(Path.GetTempPath(), "homebudget-api-tests-" + Guid.NewGuid().ToString("N"));

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        // Сервер стартує тут один раз: інакше паралельні тести можуть підняти його одночасно й мігрувати базу двічі.
        StartServer();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        if (Directory.Exists(_keyDirectory))
        {
            Directory.Delete(_keyDirectory, recursive: true);
        }
    }

    /// <summary>Клієнт від імені облікового запису провайдера; перший запит створює локального користувача.</summary>
    public HttpClient ClientFor(TestAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(account));
        return client;
    }

    public static string Token(TestAccount account, string audience = Audience, SecurityKey? key = null, DateTime? expires = null)
    {
        ArgumentNullException.ThrowIfNull(account);
        var now = DateTime.UtcNow;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            IssuedAt = now.AddMinutes(-10),
            NotBefore = now.AddMinutes(-10),
            Expires = expires ?? now.AddMinutes(5),
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", account.Subject),
                new Claim("email", account.Email),
                new Claim("email_verified", "true", ClaimValueTypes.Boolean),
                new Claim("name", account.Name),
            ]),
            SigningCredentials = new SigningCredentials(key ?? SigningKey, SecurityAlgorithms.HmacSha256),
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("ConnectionStrings:" + DependencyInjection.DatabaseResourceName, _postgres.GetConnectionString());
        builder.UseSetting("Authentication:Oidc:Authority", Issuer);
        builder.UseSetting("Security:Pqc:KeySource", "FileSystem");
        builder.UseSetting("Security:Pqc:KeyDirectory", _keyDirectory);
        builder.UseSetting("RecurringTransactions:Enabled", "false");
        builder.ConfigureTestServices(services =>
        {
            // Схему створює перший фоновий сервіс, ще до ініціалізації ключів шифрування, яка читає базу.
            // Окремий хост міграцій тут не годиться: EF кешує модель разом із шифрувальником полів.
            services.Insert(0, ServiceDescriptor.Singleton<IHostedService, MigrateOnStart>());
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                // Готова конфігурація замість завантаження метаданих Keycloak; правила перевірки ті самі.
                options.Configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                options.TokenValidationParameters.IssuerSigningKey = SigningKey;
                options.TokenValidationParameters.ValidIssuer = Issuer;
            });
        });
    }

    private sealed class MigrateOnStart(IServiceScopeFactory scopes) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<HomeBudgetDbContext>().Database.MigrateAsync(cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

/// <summary>Обліковий запис у провайдері OpenID Connect; кожен тест бере новий, щоб дані не перетиналися.</summary>
public sealed record TestAccount(string Subject, string Email, string Name)
{
    public static TestAccount Create(string name)
    {
        var subject = Guid.NewGuid().ToString("N");
        return new TestAccount(subject, $"{subject}@example.test", name);
    }
}

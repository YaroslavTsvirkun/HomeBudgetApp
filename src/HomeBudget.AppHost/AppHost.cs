var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("homebudget-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin();

var database = postgres.AddDatabase("homebudgetdb");

// Локальний провайдер OpenID Connect. Порт фіксований, бо від нього залежать issuer токенів і адреси повернення клієнта;
// том зберігає облікові записи між запусками, а реалм імпортується лише під час першого старту.
var keycloak = builder.AddKeycloak("keycloak", 8080)
    .WithDataVolume("homebudget-keycloak-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithRealmImport("./Realms");

var migrations = builder.AddDotnetProject("migrations", "../HomeBudget.MigrationService/HomeBudget.MigrationService.csproj")
    .WithReference(database)
    .WaitFor(database);

var api = builder.AddDotnetProject("api", "../HomeBudget.Api/HomeBudget.Api.csproj")
    .WithReference(database)
    .WithReference(keycloak)
    .WaitFor(keycloak)
    .WaitForCompletion(migrations)
    .WithExternalHttpEndpoints();

// Порт клієнта фіксований: він зареєстрований у Keycloak як адреса повернення після входу й виходу.
builder.AddViteApp("web", "../HomeBudget.Web")
    .WithEndpoint("http", endpoint => endpoint.Port = 5173)
    .WithReference(api)
    .WithReference(keycloak)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();

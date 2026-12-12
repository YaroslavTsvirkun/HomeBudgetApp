var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("homebudget-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin();

var database = postgres.AddDatabase("homebudgetdb");

var migrations = builder.AddDotnetProject("migrations", "../HomeBudget.MigrationService/HomeBudget.MigrationService.csproj")
    .WithReference(database)
    .WaitFor(database);

var api = builder.AddDotnetProject("api", "../HomeBudget.Api/HomeBudget.Api.csproj")
    .WithReference(database)
    .WaitForCompletion(migrations)
    .WithExternalHttpEndpoints();

builder.AddViteApp("web", "../HomeBudget.Web")
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();

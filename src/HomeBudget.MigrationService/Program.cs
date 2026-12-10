using HomeBudget.Infrastructure;
using HomeBudget.MigrationService;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();
builder.AddHomeBudgetMigrations();
builder.Services.AddHostedService<MigrationWorker>();
builder.Services.AddOpenTelemetry().WithTracing(t => t.AddSource(MigrationWorker.ActivitySourceName));

await builder.Build().RunAsync();

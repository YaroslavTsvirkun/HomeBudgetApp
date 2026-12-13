using System.Text.Json.Serialization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Errors;
using HomeBudget.Api.Common.Identity;
using HomeBudget.Api.Common.Scheduling;
using HomeBudget.Application;
using HomeBudget.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddHomeBudgetInfrastructure();
builder.Services.AddHomeBudgetApplication();

builder.Services.AddHomeBudgetAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddEndpoints(typeof(Program).Assembly);
builder.Services.Configure<RecurringTransactionsOptions>(builder.Configuration.GetSection(RecurringTransactionsOptions.SectionName));
builder.Services.AddHostedService<RecurringTransactionsScheduler>();

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapDefaultEndpoints();
app.MapEndpoints();

await app.RunAsync();

/// <summary>Точка входу; відкрита для <c>WebApplicationFactory</c> в інтеграційних тестах API.</summary>
public partial class Program;

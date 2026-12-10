using System.Text.Json.Serialization;
using HomeBudget.Api.Common.Authorization;
using HomeBudget.Api.Common.Endpoints;
using HomeBudget.Api.Common.Errors;
using HomeBudget.Api.Common.Identity;
using HomeBudget.Api.Common.Messaging;
using HomeBudget.Infrastructure;
using HomeBudget.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddHomeBudgetInfrastructure();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<IHouseholdAccess, HouseholdAccess>();
builder.Services.AddScoped<IHouseholdReadAccess, HouseholdReadAccess>();
builder.Services.AddCqrsHandlers(typeof(Program).Assembly);
builder.Services.AddEndpoints(typeof(Program).Assembly);

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();

if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "No production authentication is configured. Add OpenID Connect / JWT bearer before deploying.");
}

builder.Services
    .AddAuthentication(DevelopmentAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(DevelopmentAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapDefaultEndpoints();
app.MapEndpoints();

await app.RunAsync();

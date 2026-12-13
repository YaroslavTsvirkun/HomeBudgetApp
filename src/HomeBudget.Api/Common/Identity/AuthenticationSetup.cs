using HomeBudget.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace HomeBudget.Api.Common.Identity;

/// <summary>Налаштування провайдера OpenID Connect, токени якого приймає API.</summary>
public sealed class OidcOptions
{
    public const string SectionName = "Authentication:Oidc";

    /// <summary>Адреса реалму, напр. <c>https://localhost:8080/realms/homebudget</c>. Під Aspire обчислюється з адреси Keycloak.</summary>
    public string? Authority { get; set; }

    public string Realm { get; set; } = "homebudget";

    /// <summary>Значення claim <c>aud</c>, яке має містити токен доступу.</summary>
    public string Audience { get; set; } = "homebudget-api";
}

internal static class AuthenticationSetup
{
    /// <summary>
    /// JWT Bearer: API приймає лише токени доступу провайдера з правильними issuer, audience і підписом.
    /// Без адреси провайдера застосунок не стартує, щоб випадково не опинитися без автентифікації.
    /// </summary>
    public static IServiceCollection AddHomeBudgetAuthentication(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var options = configuration.GetSection(OidcOptions.SectionName).Get<OidcOptions>() ?? new OidcOptions();
        var authority = options.Authority ?? AuthorityFromServiceDiscovery(configuration, options.Realm)
            ?? throw new InvalidOperationException(
                $"Configure {OidcOptions.SectionName}:Authority (the OpenID Connect realm URL) or run the API under Aspire.");

        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<IClaimsTransformation, LocalUserClaimsTransformation>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.Authority = authority;
                jwt.Audience = options.Audience;
                jwt.MapInboundClaims = false;
                jwt.RequireHttpsMetadata = !environment.IsDevelopment();
                jwt.TokenValidationParameters.NameClaimType = "preferred_username";
            });
        services.AddAuthorization();
        return services;
    }

    private static string? AuthorityFromServiceDiscovery(IConfiguration configuration, string realm)
    {
        var keycloak = configuration["services:keycloak:https:0"] ?? configuration["services:keycloak:http:0"];
        return keycloak is null ? null : $"{keycloak.TrimEnd('/')}/realms/{realm}";
    }
}

using System.Reflection;

namespace HomeBudget.Api.Common.Endpoints;

/// <summary>Вертикальний зріз відкриває свої HTTP-маршрути, реалізуючи цей інтерфейс.</summary>
public interface IEndpoint
{
    void MapEndpoint(ApiRoutes routes);
}

/// <summary>Спільні групи маршрутів, до яких зрізи додають свої ендпоінти.</summary>
public sealed class ApiRoutes
{
    /// <summary><c>/api</c>: лише для автентифікованих користувачів.</summary>
    public required RouteGroupBuilder Api { get; init; }

    /// <summary><c>/api/households/{householdId:guid}</c>: ресурси одного домогосподарства, доступні лише його учасникам.</summary>
    public required RouteGroupBuilder Household { get; init; }
}

/// <summary>Імена маршрутів, на які посилаються заголовки <c>Location</c> відповідей 201 Created.</summary>
internal static class RouteNames
{
    public const string GetCurrentUser = nameof(GetCurrentUser);
    public const string GetHousehold = nameof(GetHousehold);
    public const string GetCategory = nameof(GetCategory);
    public const string GetTransaction = nameof(GetTransaction);
    public const string GetBudget = nameof(GetBudget);
    public const string GetRecurringTransaction = nameof(GetRecurringTransaction);
}

internal static class EndpointRegistration
{
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        foreach (var type in assembly.DefinedTypes.Where(t => t is { IsAbstract: false, IsInterface: false } && t.IsAssignableTo(typeof(IEndpoint))))
        {
            services.AddTransient(typeof(IEndpoint), type);
        }

        return services;
    }

    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        var household = api.MapGroup("/households/{householdId:guid}")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        var routes = new ApiRoutes { Api = api, Household = household };
        foreach (var endpoint in app.ServiceProvider.GetServices<IEndpoint>())
        {
            endpoint.MapEndpoint(routes);
        }

        return app;
    }
}

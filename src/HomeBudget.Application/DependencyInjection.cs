using System.Reflection;
using HomeBudget.Application.Abstractions.Messaging;
using HomeBudget.Application.Abstractions.Validation;
using HomeBudget.Application.Behaviors;
using HomeBudget.Application.Common.Authorization;
using HomeBudget.Application.Features.Budgets;
using HomeBudget.Application.Features.Households;
using HomeBudget.Application.Features.Recurring;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HomeBudget.Application;

public static class DependencyInjection
{
    private static readonly Assembly Assembly = typeof(DependencyInjection).Assembly;

    /// <summary>
    /// Registers the business logic layer. Every handler is wrapped in the pipeline
    /// <c>logging → validation → [unit of work] → handler</c> (Decorator pattern, open/closed: new use cases need no wiring).
    /// </summary>
    public static IServiceCollection AddHomeBudgetApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IHouseholdAccess, HouseholdAccess>();
        services.AddScoped<IHouseholdReadAccess, HouseholdReadAccess>();
        services.AddScoped<IBudgetAlertService, BudgetAlertService>();
        services.AddScoped<MembershipTermination>();
        services.AddScoped<RecurringAccess>();

        foreach (var registration in ServiceRegistration.Scan(Assembly, typeof(IValidator<>)))
        {
            services.AddScoped(registration.Contract, registration.Implementation);
        }

        foreach (var registration in ServiceRegistration.Scan(Assembly, typeof(ICommandHandler<,>)))
        {
            registration.AddDecorated(services,
                typeof(UnitOfWorkCommandDecorator<,>), typeof(ValidationCommandDecorator<,>), typeof(LoggingCommandDecorator<,>));
        }

        foreach (var registration in ServiceRegistration.Scan(Assembly, typeof(IQueryHandler<,>)))
        {
            registration.AddDecorated(services, typeof(ValidationQueryDecorator<,>), typeof(LoggingQueryDecorator<,>));
        }

        return services;
    }
}

/// <summary>A concrete type found in an assembly together with the closed generic contract it implements.</summary>
internal sealed record ServiceRegistration(Type Contract, Type Implementation)
{
    public static IEnumerable<ServiceRegistration> Scan(Assembly assembly, Type openContract) =>
        assembly.DefinedTypes
            .Where(type => type is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false })
            .SelectMany(type => type.ImplementedInterfaces
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == openContract)
                .Select(contract => new ServiceRegistration(contract, type.AsType())));

    /// <summary>Registers the implementation behind the given open generic decorators.</summary>
    /// <param name="decorators">Decorators from the innermost to the outermost.</param>
    public void AddDecorated(IServiceCollection services, params Type[] decorators)
    {
        services.AddScoped(Implementation);
        var arguments = Contract.GetGenericArguments();
        var closedDecorators = decorators.Select(decorator => decorator.MakeGenericType(arguments)).ToArray();

        services.AddScoped(Contract, provider => closedDecorators.Aggregate(
            provider.GetRequiredService(Implementation),
            (inner, decorator) => ActivatorUtilities.CreateInstance(provider, decorator, inner)));
    }
}

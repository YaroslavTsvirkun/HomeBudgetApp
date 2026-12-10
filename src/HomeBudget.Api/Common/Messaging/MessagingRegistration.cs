using System.Reflection;

namespace HomeBudget.Api.Common.Messaging;

internal static class MessagingRegistration
{
    private static readonly Type[] HandlerInterfaces = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    /// <summary>Registers every command and query handler in the assembly (open/closed: new slices need no wiring).</summary>
    public static IServiceCollection AddCqrsHandlers(this IServiceCollection services, Assembly assembly)
    {
        var registrations =
            from type in assembly.DefinedTypes
            where type is { IsAbstract: false, IsInterface: false }
            from contract in type.ImplementedInterfaces
            where contract.IsGenericType && HandlerInterfaces.Contains(contract.GetGenericTypeDefinition())
            select (contract, type);

        foreach (var (contract, implementation) in registrations)
        {
            services.AddScoped(contract, implementation);
        }

        return services;
    }
}

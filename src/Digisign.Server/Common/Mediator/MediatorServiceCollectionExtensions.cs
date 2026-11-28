using System.Reflection;

namespace Digisign.Server.Common.Mediator;

public static class MediatorServiceCollectionExtensions
{
    public static IServiceCollection AddCustomMediator(this IServiceCollection services, params Assembly[] assemblies)
    {
        services.AddScoped<IMediator, Mediator>();

        var openHandlerType = typeof(IRequestHandler<,>);

        foreach (var assembly in assemblies)
        {
            var registrations = assembly.GetTypes()
                .Where(t => t is { IsAbstract: false, IsInterface: false })
                .SelectMany(t => t.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == openHandlerType)
                    .Select(i => (Interface: i, Implementation: t)));

            foreach (var (iface, implementation) in registrations)
            {
                services.AddScoped(iface, implementation);
            }
        }

        return services;
    }
}

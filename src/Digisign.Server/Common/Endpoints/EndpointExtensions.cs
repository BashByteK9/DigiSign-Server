using System.Reflection;

namespace Digisign.Server.Common.Endpoints;

public static class EndpointExtensions
{
    public static void MapEndpoints(this WebApplication app, params Assembly[] assemblies)
    {
        var endpointTypes = assemblies.SelectMany(a => a.GetTypes())
            .Where(t => typeof(IEndpoint).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false });

        foreach (var type in endpointTypes)
        {
            var endpoint = (IEndpoint)Activator.CreateInstance(type)!;
            endpoint.MapEndpoint(app);
        }
    }
}

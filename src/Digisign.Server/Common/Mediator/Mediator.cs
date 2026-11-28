using System.Collections.Concurrent;
using System.Reflection;

namespace Digisign.Server.Common.Mediator;

public sealed class Mediator : IMediator
{
    private static readonly ConcurrentDictionary<Type, (Type HandlerType, MethodInfo HandleMethod)> HandlerCache = new();

    private readonly IServiceProvider _serviceProvider;

    public Mediator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var requestType = request.GetType();

        var (handlerType, handleMethod) = HandlerCache.GetOrAdd(requestType, rt =>
        {
            var ht = typeof(IRequestHandler<,>).MakeGenericType(rt, typeof(TResponse));
            var hm = ht.GetMethod(nameof(IRequestHandler<IRequest<TResponse>, TResponse>.Handle))
                     ?? throw new InvalidOperationException($"Could not resolve Handle method for {ht}.");
            return (ht, hm);
        });

        var handler = _serviceProvider.GetService(handlerType)
                      ?? throw new InvalidOperationException($"No handler registered for request type {requestType}.");

        return (Task<TResponse>)handleMethod.Invoke(handler, new object[] { request, cancellationToken })!;
    }
}

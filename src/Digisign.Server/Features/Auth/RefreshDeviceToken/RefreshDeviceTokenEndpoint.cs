using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Auth.RefreshDeviceToken;

public sealed record RefreshDeviceTokenRequest(string RefreshToken);

public sealed class RefreshDeviceTokenEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/device/token/refresh", async (RefreshDeviceTokenRequest dto, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new RefreshDeviceTokenCommand(dto.RefreshToken), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: result.ErrorMessage);
        })
        .AllowAnonymous()
        .WithTags("Device Auth");
    }
}

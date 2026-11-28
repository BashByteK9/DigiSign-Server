using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Auth.DeviceToken;

public sealed class DeviceTokenEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/device/token", async (DeviceTokenRequest dto, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var command = new DeviceTokenCommand(dto.LicenseKeyValue, dto.DeviceFingerprint, dto.DeviceName, dto.UserName);
            var result = await mediator.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: result.ErrorMessage);
        })
        .AllowAnonymous()
        .WithTags("Device Auth");
    }
}

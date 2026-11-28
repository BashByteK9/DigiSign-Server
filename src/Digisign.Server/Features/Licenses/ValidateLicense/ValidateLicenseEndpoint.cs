using System.Security.Claims;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.ValidateLicense;

public sealed class ValidateLicenseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/licenses/validate", async (
            ValidateLicenseCommand command, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken) =>
        {
            // license_id/device_id in the JWT are opaque server IDs the client never sees -
            // validation itself is keyed purely off LicenseKeyValue/DeviceFingerprint (the only
            // identifiers the desktop app holds), same as activate/deactivate's request shape.
            var result = await mediator.Send(command, cancellationToken);
            return Results.Ok(result.Value);
        })
        .RequireAuthorization("DeviceClient")
        .WithTags("Device License API");
    }
}

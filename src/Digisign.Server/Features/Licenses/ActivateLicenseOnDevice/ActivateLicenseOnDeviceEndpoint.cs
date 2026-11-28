using System.Security.Claims;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.ActivateLicenseOnDevice;

public sealed record ActivateLicenseRequest(string LicenseKeyValue, string DeviceFingerprint);

public sealed class ActivateLicenseOnDeviceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/licenses/activate", async (
            ActivateLicenseRequest dto, ClaimsPrincipal user, AppDbContext db, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var license = await db.Licenses.FirstOrDefaultAsync(l => l.LicenseKeyValue == dto.LicenseKeyValue, cancellationToken);
            if (license is null)
            {
                return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Invalid license key.");
            }

            var device = await db.Devices.FirstOrDefaultAsync(
                d => d.CustomerId == license.CustomerId && d.DeviceFingerprint == dto.DeviceFingerprint, cancellationToken);
            if (device is null)
            {
                return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Device not recognized. Request a new device token first.");
            }

            // The JWT was minted for a specific license/device pair - a token can't be replayed
            // to activate a different license or device than the one it was issued for.
            if (user.FindFirstValue("license_id") != license.Id.ToString() || user.FindFirstValue("device_id") != device.Id.ToString())
            {
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Token does not match the requested license/device.");
            }

            var result = await mediator.Send(new ActivateLicenseOnDeviceCommand(license.Id, device.Id, ActorUserId: null), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(statusCode: StatusCodes.Status409Conflict, title: result.ErrorMessage);
        })
        .RequireAuthorization("DeviceClient")
        .WithTags("Device License API");
    }
}

using System.Security.Cryptography;
using System.Text;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;
using Microsoft.Extensions.Options;

namespace Digisign.Server.Features.PartnerLicenseApi.CheckLicenseStatus;

public sealed record CheckLicenseStatusRequest(string LicenseKey, string DeviceId, string? DeviceName, string? UserName);

public sealed class CheckLicenseStatusEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // Route/casing/trailing-slash and request shape match the DigiSign desktop client's
        // HttpLicenseStatusClient exactly - this is a wire contract with an external app, not
        // something to "clean up" to match this project's usual /api/... conventions.
        app.MapPost("/license-status/", async (
            CheckLicenseStatusRequest dto, HttpContext httpContext, IOptions<PartnerApiOptions> options, IMediator mediator, CancellationToken cancellationToken) =>
        {
            if (!IsAuthorized(httpContext, options.Value.ApiKey))
            {
                return Results.Unauthorized();
            }

            var result = await mediator.Send(
                new CheckLicenseStatusCommand(dto.LicenseKey, dto.DeviceId, dto.DeviceName, dto.UserName), cancellationToken);
            return Results.Ok(result.Value);
        })
        .AllowAnonymous()
        .WithTags("Partner License API");
    }

    private static bool IsAuthorized(HttpContext httpContext, string? configuredKey)
    {
        if (string.IsNullOrEmpty(configuredKey))
        {
            return false;
        }

        if (!httpContext.Request.Headers.TryGetValue("X-Api-Key", out var provided) || provided.Count == 0)
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(provided[0] ?? string.Empty);
        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);
        return providedBytes.Length == configuredBytes.Length && CryptographicOperations.FixedTimeEquals(providedBytes, configuredBytes);
    }
}

using System.Security.Claims;
using System.Text;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.DownloadLicenseKey;

public sealed class DownloadLicenseKeyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/licenses/{id:guid}/download-key", async (Guid id, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var isAdmin = CurrentUserClaims.IsAdmin(user);
            var requestingCustomerId = isAdmin ? null : CurrentUserClaims.GetCustomerId(user);
            var actorUserId = CurrentUserClaims.GetUserId(user);

            var result = await mediator.Send(new DownloadLicenseKeyCommand(id, requestingCustomerId, actorUserId), cancellationToken);
            if (!result.IsSuccess)
            {
                return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: result.ErrorMessage);
            }

            var bytes = Encoding.UTF8.GetBytes(result.Value!.LicenseKeyValue);
            return Results.File(bytes, "text/plain", result.Value.FileName);
        })
        .RequireAuthorization("PortalUser")
        .WithTags("Licenses");
    }
}

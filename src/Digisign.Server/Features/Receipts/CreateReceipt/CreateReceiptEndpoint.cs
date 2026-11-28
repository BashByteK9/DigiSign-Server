using System.Security.Claims;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Features.Receipts.CreateReceipt;

public sealed record CreateReceiptRequest(Guid CustomerId, Guid? LicenseId, decimal Amount, DateOnly ReceiptDate, string ReferenceNumber, PaymentMode PaymentMode, string? Remarks);

public sealed class CreateReceiptEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/admin/receipts", async (CreateReceiptRequest dto, ClaimsPrincipal user, IMediator mediator, CancellationToken cancellationToken) =>
        {
            var actorUserId = CurrentUserClaims.GetUserId(user);
            var command = new CreateReceiptCommand(
                dto.CustomerId, dto.LicenseId, dto.Amount, dto.ReceiptDate, dto.ReferenceNumber, dto.PaymentMode, dto.Remarks, actorUserId);

            var result = await mediator.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: result.ErrorMessage);
        })
        .RequireAuthorization("Admin")
        .WithTags("Receipts");
    }
}

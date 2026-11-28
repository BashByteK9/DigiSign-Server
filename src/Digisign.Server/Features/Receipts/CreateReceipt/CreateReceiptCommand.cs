using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Features.Receipts.CreateReceipt;

public sealed record CreateReceiptCommand(
    Guid CustomerId,
    Guid? LicenseId,
    decimal Amount,
    DateOnly ReceiptDate,
    string ReferenceNumber,
    PaymentMode PaymentMode,
    string? Remarks,
    Guid ActorUserId
) : IRequest<Result<CreateReceiptResult>>;

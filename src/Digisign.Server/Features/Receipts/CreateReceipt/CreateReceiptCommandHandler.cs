using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Receipts.CreateReceipt;

public sealed class CreateReceiptCommandHandler : IRequestHandler<CreateReceiptCommand, Result<CreateReceiptResult>>
{
    private readonly AppDbContext _db;

    public CreateReceiptCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<CreateReceiptResult>> Handle(CreateReceiptCommand request, CancellationToken cancellationToken)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result<CreateReceiptResult>.Failure(ErrorCodes.NotFound, "Customer not found.");
        }

        License? targetLicense = null;
        if (request.LicenseId is { } licenseId)
        {
            targetLicense = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == licenseId && l.CustomerId == request.CustomerId, cancellationToken);
            if (targetLicense is null)
            {
                return Result<CreateReceiptResult>.Failure(ErrorCodes.NotFound, "License not found for this customer.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var receipt = new Receipt
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            LicenseId = request.LicenseId,
            Amount = request.Amount,
            ReceiptDate = request.ReceiptDate,
            ReferenceNumber = request.ReferenceNumber,
            PaymentMode = request.PaymentMode,
            Remarks = request.Remarks,
            CreatedBy = request.ActorUserId,
            Created = now
        };
        _db.Receipts.Add(receipt);

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "Receipt",
            EntityId = receipt.Id,
            Action = "Created",
            Details = $"Amount={request.Amount}, Ref={request.ReferenceNumber}, Mode={request.PaymentMode}",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = request.CustomerId
        });

        var upgraded = false;
        DateOnly? newEndDate = null;

        // Receipt entry directly triggers the trial->paid upgrade inline (not via a second
        // mediator.Send) so both writes land in the same SaveChangesAsync/transaction.
        if (targetLicense is not null && targetLicense.Status == LicenseStatus.Trial)
        {
            targetLicense.Status = LicenseStatus.Active;
            targetLicense.EndDate = request.ReceiptDate.AddMonths(12);
            targetLicense.UpdatedBy = request.ActorUserId;
            targetLicense.Updated = now;
            upgraded = true;
            newEndDate = targetLicense.EndDate;

            _db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                EntityName = "License",
                EntityId = targetLicense.Id,
                Action = "UpgradedToPaid",
                Details = $"TriggeredByReceipt={receipt.Id}, NewEndDate={targetLicense.EndDate:yyyy-MM-dd}",
                PerformedByUserId = request.ActorUserId,
                PerformedAt = now,
                CustomerId = request.CustomerId
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Result<CreateReceiptResult>.Success(new CreateReceiptResult(receipt.Id, upgraded, targetLicense?.Id, newEndDate));
    }
}

using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.EditLicenseEndDate;

public sealed class EditLicenseEndDateCommandHandler : IRequestHandler<EditLicenseEndDateCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public EditLicenseEndDateCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(EditLicenseEndDateCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == request.LicenseId, cancellationToken);
        if (license is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "License not found.");
        }

        if (license.Status is LicenseStatus.PendingApproval or LicenseStatus.Rejected or LicenseStatus.Revoked)
        {
            return Result<bool>.Failure(ErrorCodes.InvalidStateTransition, "This license's end date can't be edited in its current state.");
        }

        if (request.NewEndDate <= license.StartDate)
        {
            return Result<bool>.Failure(ErrorCodes.ValidationFailed, "End date must be after the start date.");
        }

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var oldEndDate = license.EndDate;
        var oldStatus = license.Status;

        license.EndDate = request.NewEndDate;

        // Self-heal the status to match the new date using the same rule the automatic expiry
        // check applies - Suspended is left alone either way, since un-suspending must go
        // through the explicit Reactivate action, not be a side effect of a date edit.
        if (request.NewEndDate < today && oldStatus is LicenseStatus.Trial or LicenseStatus.Active)
        {
            license.Status = LicenseStatus.Expired;
        }
        else if (request.NewEndDate >= today && oldStatus == LicenseStatus.Expired)
        {
            license.Status = LicenseStatus.Active;
        }

        license.UpdatedBy = request.ActorUserId;
        license.Updated = now;

        var details = $"OldEndDate={oldEndDate}, NewEndDate={request.NewEndDate}";
        if (license.Status != oldStatus)
        {
            details += $", Status {oldStatus}->{license.Status}";
        }

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "EndDateEdited",
            Details = details,
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = license.CustomerId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

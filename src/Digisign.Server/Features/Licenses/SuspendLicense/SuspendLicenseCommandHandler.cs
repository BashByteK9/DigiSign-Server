using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.SuspendLicense;

public sealed class SuspendLicenseCommandHandler : IRequestHandler<SuspendLicenseCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public SuspendLicenseCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(SuspendLicenseCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == request.LicenseId, cancellationToken);
        if (license is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "License not found.");
        }

        if (license.Status is not (LicenseStatus.Trial or LicenseStatus.Active))
        {
            return Result<bool>.Failure(ErrorCodes.InvalidStateTransition, "License must be Trial or Active to suspend.");
        }

        var now = DateTimeOffset.UtcNow;
        license.Status = LicenseStatus.Suspended;
        license.UpdatedBy = request.ActorUserId;
        license.Updated = now;

        // Same reasoning as revoking: a suspended license must not keep reading as "active on
        // a device". Reactivation deliberately does not re-open this binding - the device
        // simply re-activates cleanly on its next license-status check.
        var openActivation = await _db.Activations
            .FirstOrDefaultAsync(a => a.LicenseId == license.Id && a.DeactivatedAt == null, cancellationToken);
        if (openActivation is not null)
        {
            openActivation.DeactivatedAt = now;
            openActivation.DeactivatedByUserId = request.ActorUserId;
            openActivation.DeactivationReason = "License suspended";
        }

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "Suspended",
            Details = request.Reason,
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = license.CustomerId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

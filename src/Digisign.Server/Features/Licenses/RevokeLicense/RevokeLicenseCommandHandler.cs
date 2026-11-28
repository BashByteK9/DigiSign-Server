using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.RevokeLicense;

public sealed class RevokeLicenseCommandHandler : IRequestHandler<RevokeLicenseCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public RevokeLicenseCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(RevokeLicenseCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == request.LicenseId, cancellationToken);
        if (license is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "License not found.");
        }

        var now = DateTimeOffset.UtcNow;
        license.Status = LicenseStatus.Revoked;
        license.UpdatedBy = request.ActorUserId;
        license.Updated = now;

        // Revoking must also end any currently-open device binding - otherwise a revoked
        // license would still read as "active on a device" until the device happens to
        // deactivate itself.
        var openActivation = await _db.Activations
            .FirstOrDefaultAsync(a => a.LicenseId == license.Id && a.DeactivatedAt == null, cancellationToken);
        if (openActivation is not null)
        {
            openActivation.DeactivatedAt = now;
            openActivation.DeactivatedByUserId = request.ActorUserId;
            openActivation.DeactivationReason = "License revoked";
        }

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "Revoked",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = license.CustomerId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

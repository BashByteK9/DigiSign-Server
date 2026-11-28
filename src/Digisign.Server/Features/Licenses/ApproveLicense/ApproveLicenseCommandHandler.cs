using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.ApproveLicense;

public sealed class ApproveLicenseCommandHandler : IRequestHandler<ApproveLicenseCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public ApproveLicenseCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(ApproveLicenseCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == request.LicenseId, cancellationToken);
        if (license is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "License not found.");
        }

        if (license.Status != LicenseStatus.PendingApproval)
        {
            return Result<bool>.Failure(ErrorCodes.InvalidStateTransition, "License is not pending approval.");
        }

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        if (request.EndDate <= today)
        {
            return Result<bool>.Failure(ErrorCodes.ValidationFailed, "End date must be in the future.");
        }

        // The license clock starts at approval, not at signup - the placeholder dates written
        // during registration are overwritten here with the real, admin-chosen window.
        license.Status = LicenseStatus.Active;
        license.StartDate = today;
        license.EndDate = request.EndDate;
        license.UpdatedBy = request.ActorUserId;
        license.Updated = now;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "Approved",
            Details = $"EndDate={request.EndDate}",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = license.CustomerId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

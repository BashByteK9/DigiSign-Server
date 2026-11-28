using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.ReactivateLicense;

public sealed class ReactivateLicenseCommandHandler : IRequestHandler<ReactivateLicenseCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public ReactivateLicenseCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(ReactivateLicenseCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == request.LicenseId, cancellationToken);
        if (license is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "License not found.");
        }

        if (license.Status != LicenseStatus.Suspended)
        {
            return Result<bool>.Failure(ErrorCodes.InvalidStateTransition, "License is not currently suspended.");
        }

        var now = DateTimeOffset.UtcNow;
        license.Status = LicenseStatus.Active;
        license.UpdatedBy = request.ActorUserId;
        license.Updated = now;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "Reactivated",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = license.CustomerId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

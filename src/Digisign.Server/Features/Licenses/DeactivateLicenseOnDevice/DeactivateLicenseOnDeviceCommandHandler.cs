using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.DeactivateLicenseOnDevice;

public sealed class DeactivateLicenseOnDeviceCommandHandler : IRequestHandler<DeactivateLicenseOnDeviceCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public DeactivateLicenseOnDeviceCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(DeactivateLicenseOnDeviceCommand request, CancellationToken cancellationToken)
    {
        var activation = await _db.Activations.FirstOrDefaultAsync(
            a => a.LicenseId == request.LicenseId && a.DeviceId == request.DeviceId && a.DeactivatedAt == null,
            cancellationToken);

        if (activation is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "No active binding found for this device.");
        }

        var now = DateTimeOffset.UtcNow;
        activation.DeactivatedAt = now;
        activation.DeactivatedByUserId = request.ActorUserId;
        activation.DeactivationReason = request.ForcedByAdmin ? "Force-deactivated by admin" : "Deactivated by customer";

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = request.LicenseId,
            Action = request.ForcedByAdmin ? "ForceDeactivated" : "Deactivated",
            Details = $"DeviceId={request.DeviceId}",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = (await _db.Licenses.Where(l => l.Id == request.LicenseId).Select(l => l.CustomerId).FirstAsync(cancellationToken))
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

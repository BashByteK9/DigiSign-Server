using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Digisign.Server.Features.Licenses.ActivateLicenseOnDevice;

public sealed class ActivateLicenseOnDeviceCommandHandler : IRequestHandler<ActivateLicenseOnDeviceCommand, Result<ActivateLicenseOnDeviceResult>>
{
    private readonly AppDbContext _db;

    public ActivateLicenseOnDeviceCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ActivateLicenseOnDeviceResult>> Handle(ActivateLicenseOnDeviceCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == request.LicenseId, cancellationToken);
        if (license is null)
        {
            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.NotFound, "License not found.");
        }

        var device = await _db.Devices.FirstOrDefaultAsync(d => d.Id == request.DeviceId, cancellationToken);
        if (device is null || device.CustomerId != license.CustomerId)
        {
            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.NotFound, "Device not found for this license's customer.");
        }

        if (license.Status is LicenseStatus.Expired)
        {
            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.LicenseExpired, "License has expired.");
        }

        if (license.Status is LicenseStatus.Revoked)
        {
            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.LicenseRevoked, "License has been revoked.");
        }

        if (license.Status is LicenseStatus.PendingApproval or LicenseStatus.Rejected)
        {
            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.NotEligible, "License is not yet approved.");
        }

        if (license.Status is LicenseStatus.Suspended)
        {
            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.LicenseRevoked, "License has been suspended.");
        }

        var activeBinding = await _db.Activations
            .FirstOrDefaultAsync(a => a.LicenseId == license.Id && a.DeactivatedAt == null, cancellationToken);

        if (activeBinding is not null)
        {
            if (activeBinding.DeviceId == device.Id)
            {
                // Idempotent - already active on this exact device.
                return Result<ActivateLicenseOnDeviceResult>.Success(new ActivateLicenseOnDeviceResult(activeBinding.Id, activeBinding.ActivatedAt));
            }

            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.DeviceConflict,
                "License is active on another device. Deactivate it first.");
        }

        var now = DateTimeOffset.UtcNow;
        var activation = new Activation
        {
            Id = Guid.NewGuid(),
            LicenseId = license.Id,
            DeviceId = device.Id,
            ActivatedAt = now,
            ActivatedByUserId = request.ActorUserId
        };
        _db.Activations.Add(activation);

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "Activated",
            Details = $"DeviceId={device.Id}",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = license.CustomerId
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Race: another request activated a different device for this license between our
            // pre-check and SaveChanges - the DB's partial unique index is the real guarantee.
            return Result<ActivateLicenseOnDeviceResult>.Failure(ErrorCodes.DeviceConflict,
                "License is active on another device. Deactivate it first.");
        }

        return Result<ActivateLicenseOnDeviceResult>.Success(new ActivateLicenseOnDeviceResult(activation.Id, activation.ActivatedAt));
    }
}

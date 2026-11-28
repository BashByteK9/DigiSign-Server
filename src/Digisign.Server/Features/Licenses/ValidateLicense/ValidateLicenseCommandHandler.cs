using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.ValidateLicense;

public sealed class ValidateLicenseCommandHandler : IRequestHandler<ValidateLicenseCommand, Result<ValidateLicenseResult>>
{
    private readonly AppDbContext _db;

    public ValidateLicenseCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ValidateLicenseResult>> Handle(ValidateLicenseCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.LicenseKeyValue == request.LicenseKeyValue, cancellationToken);
        if (license is null)
        {
            return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(LicenseValidationStatus.Invalid, null));
        }

        if (license.Status == LicenseStatus.Revoked)
        {
            return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(LicenseValidationStatus.Revoked, license.EndDate));
        }

        // A license still awaiting admin approval (or already rejected) has no meaningful
        // EndDate yet and must never fall through to the expiry self-heal or device logic below.
        if (license.Status is LicenseStatus.PendingApproval or LicenseStatus.Rejected)
        {
            return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(LicenseValidationStatus.Invalid, null));
        }

        // Suspended has no dedicated LicenseValidationStatus - it reuses Revoked, matching the
        // same collapse the partner license-status endpoint does for the external client.
        if (license.Status == LicenseStatus.Suspended)
        {
            return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(LicenseValidationStatus.Revoked, license.EndDate));
        }

        // Self-heal: a license whose term has lapsed reads as Expired immediately, not just
        // after the hourly ExpireDueLicenses sweep catches up.
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        if (license.Status != LicenseStatus.Expired && license.EndDate < today)
        {
            license.Status = LicenseStatus.Expired;
            license.Updated = DateTimeOffset.UtcNow;
            _db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                EntityName = "License",
                EntityId = license.Id,
                Action = "Expired",
                Details = "Detected during validate call.",
                PerformedAt = DateTimeOffset.UtcNow,
                CustomerId = license.CustomerId
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        if (license.Status == LicenseStatus.Expired)
        {
            return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(LicenseValidationStatus.Expired, license.EndDate));
        }

        var device = await _db.Devices.FirstOrDefaultAsync(
            d => d.CustomerId == license.CustomerId && d.DeviceFingerprint == request.DeviceFingerprint, cancellationToken);

        if (device is null)
        {
            return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(LicenseValidationStatus.NotActivated, license.EndDate));
        }

        var activeBinding = await _db.Activations
            .Where(a => a.LicenseId == license.Id && a.DeactivatedAt == null)
            .Select(a => a.DeviceId)
            .FirstOrDefaultAsync(cancellationToken);

        if (activeBinding == default)
        {
            return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(LicenseValidationStatus.NotActivated, license.EndDate));
        }

        var status = activeBinding == device.Id ? LicenseValidationStatus.Valid : LicenseValidationStatus.DeviceMismatch;
        return Result<ValidateLicenseResult>.Success(new ValidateLicenseResult(status, license.EndDate));
    }
}

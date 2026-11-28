using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Digisign.Server.Features.PartnerLicenseApi.CheckLicenseStatus;

// Mirrors the DigiSign desktop client's expectations (see MockLicenseServer in the DigiSign
// repo, which is the spec this was built against): a single atomic check-and-bind call, no
// separate activate step - the license binds to whichever device asks first.
public sealed class CheckLicenseStatusCommandHandler : IRequestHandler<CheckLicenseStatusCommand, Result<CheckLicenseStatusResult>>
{
    private const string TransferMessage = "This license is active on another device - a transfer request has been submitted for approval.";

    private readonly AppDbContext _db;

    public CheckLicenseStatusCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<CheckLicenseStatusResult>> Handle(CheckLicenseStatusCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.LicenseKeyValue == request.LicenseKey, cancellationToken);
        if (license is null)
        {
            return Ok("Invalid", null, null, null);
        }

        // A license still awaiting admin approval (or already rejected) must never reach the
        // device-binding logic below - no Device and no Activation may be created for one.
        if (license.Status == LicenseStatus.PendingApproval)
        {
            return Ok("Pending", license.CustomerId.ToString(), null, "Registration awaiting approval.");
        }

        if (license.Status == LicenseStatus.Rejected)
        {
            return Ok("Invalid", null, null, null);
        }

        if (license.Status == LicenseStatus.Revoked)
        {
            return Ok("Suspended", license.CustomerId.ToString(), FormatDate(license.EndDate), "License has been revoked.");
        }

        // Revoked and Suspended deliberately collide on the external "Suspended" status string -
        // the desktop client has no separate state for a reversible block.
        if (license.Status == LicenseStatus.Suspended)
        {
            return Ok("Suspended", license.CustomerId.ToString(), FormatDate(license.EndDate), "License has been suspended.");
        }

        // Self-heal: a lapsed license reads as Expired immediately, not just after the next
        // ExpireDueLicenses sweep - same rule as the portal-facing ValidateLicense handler.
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
                Details = "Detected during partner license-status check.",
                PerformedAt = DateTimeOffset.UtcNow,
                CustomerId = license.CustomerId
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        if (license.Status == LicenseStatus.Expired)
        {
            return Ok("Expired", license.CustomerId.ToString(), FormatDate(license.EndDate), null);
        }

        var device = await _db.Devices.FirstOrDefaultAsync(
            d => d.CustomerId == license.CustomerId && d.DeviceFingerprint == request.DeviceId, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        if (device is null)
        {
            device = new Device
            {
                Id = Guid.NewGuid(),
                CustomerId = license.CustomerId,
                DeviceFingerprint = request.DeviceId,
                DeviceName = request.DeviceName,
                UserName = request.UserName,
                RegistrationDate = now,
                Status = DeviceStatus.Active,
                Created = now
            };
            _db.Devices.Add(device);
        }

        var activeBinding = await _db.Activations
            .FirstOrDefaultAsync(a => a.LicenseId == license.Id && a.DeactivatedAt == null, cancellationToken);

        string status;
        string? message = null;
        if (activeBinding is null)
        {
            // First-come binds - matches the mock server's "Approved on first check" behavior.
            _db.Activations.Add(new Activation
            {
                Id = Guid.NewGuid(),
                LicenseId = license.Id,
                DeviceId = device.Id,
                ActivatedAt = now
            });
            _db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                EntityName = "License",
                EntityId = license.Id,
                Action = "Activated",
                Details = $"DeviceId={device.Id} (auto-activated via partner license-status check)",
                PerformedAt = now,
                CustomerId = license.CustomerId
            });
            status = "Approved";
        }
        else if (activeBinding.DeviceId == device.Id)
        {
            status = "Approved";
        }
        else
        {
            status = "Pending";
            message = TransferMessage;
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Race: another request activated a different device for this license between our
            // pre-check and SaveChanges - the DB's partial unique index is the real guarantee.
            status = "Pending";
            message = TransferMessage;
        }

        return Ok(status, license.CustomerId.ToString(), status == "Approved" ? FormatDate(license.EndDate) : null, message);
    }

    private static Result<CheckLicenseStatusResult> Ok(string status, string? customerId, string? validUntil, string? message) =>
        Result<CheckLicenseStatusResult>.Success(new CheckLicenseStatusResult(status, customerId, validUntil, message));

    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd");
}

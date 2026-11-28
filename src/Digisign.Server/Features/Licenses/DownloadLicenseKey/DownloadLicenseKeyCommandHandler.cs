using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.DownloadLicenseKey;

public sealed class DownloadLicenseKeyCommandHandler : IRequestHandler<DownloadLicenseKeyCommand, Result<DownloadLicenseKeyResult>>
{
    private readonly AppDbContext _db;

    public DownloadLicenseKeyCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<DownloadLicenseKeyResult>> Handle(DownloadLicenseKeyCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.Id == request.LicenseId, cancellationToken);
        if (license is null)
        {
            return Result<DownloadLicenseKeyResult>.Failure(ErrorCodes.NotFound, "License not found.");
        }

        if (request.RequestingCustomerId is { } customerId && license.CustomerId != customerId)
        {
            return Result<DownloadLicenseKeyResult>.Failure(ErrorCodes.Forbidden, "This license does not belong to your account.");
        }

        if (license.Status is not (LicenseStatus.Trial or LicenseStatus.Active) || license.LicenseKeyValue is null)
        {
            return Result<DownloadLicenseKeyResult>.Failure(ErrorCodes.NotEligible, "License key is not available for download in its current state.");
        }

        license.IsKeyDownloaded = true;
        license.KeyDownloadedAt = DateTimeOffset.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "KeyDownloaded",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = DateTimeOffset.UtcNow,
            CustomerId = license.CustomerId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<DownloadLicenseKeyResult>.Success(new DownloadLicenseKeyResult(license.LicenseKeyValue, $"{license.LicenseKeyValue}.lic"));
    }
}

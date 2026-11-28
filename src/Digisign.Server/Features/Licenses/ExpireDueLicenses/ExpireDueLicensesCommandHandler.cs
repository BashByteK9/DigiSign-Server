using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.ExpireDueLicenses;

public sealed class ExpireDueLicensesCommandHandler : IRequestHandler<ExpireDueLicensesCommand, Result<ExpireDueLicensesResult>>
{
    private readonly AppDbContext _db;

    public ExpireDueLicensesCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ExpireDueLicensesResult>> Handle(ExpireDueLicensesCommand request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        var now = DateTimeOffset.UtcNow;

        var dueLicenses = await _db.Licenses
            .Where(l => (l.Status == LicenseStatus.Trial || l.Status == LicenseStatus.Active) && l.EndDate < today)
            .ToListAsync(cancellationToken);

        foreach (var license in dueLicenses)
        {
            license.Status = LicenseStatus.Expired;
            license.Updated = now;

            _db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                EntityName = "License",
                EntityId = license.Id,
                Action = "Expired",
                Details = "Detected by scheduled expiry sweep.",
                PerformedAt = now,
                CustomerId = license.CustomerId
            });
        }

        if (dueLicenses.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result<ExpireDueLicensesResult>.Success(new ExpireDueLicensesResult(dueLicenses.Count));
    }
}

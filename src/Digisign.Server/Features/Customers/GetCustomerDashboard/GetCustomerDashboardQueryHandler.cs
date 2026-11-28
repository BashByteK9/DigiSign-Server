using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Customers.GetCustomerDashboard;

public sealed class GetCustomerDashboardQueryHandler : IRequestHandler<GetCustomerDashboardQuery, Result<CustomerDashboardResult>>
{
    private readonly AppDbContext _db;

    public GetCustomerDashboardQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<CustomerDashboardResult>> Handle(GetCustomerDashboardQuery request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses
            .Where(l => l.CustomerId == request.CustomerId)
            .OrderByDescending(l => l.Created)
            .FirstOrDefaultAsync(cancellationToken);

        if (license is null)
        {
            return Result<CustomerDashboardResult>.Failure(ErrorCodes.NotFound, "No license found for this customer.");
        }

        var activeActivation = await _db.Activations
            .Where(a => a.LicenseId == license.Id && a.DeactivatedAt == null)
            .Select(a => new { a.DeviceId, DeviceName = a.Device!.DeviceName })
            .FirstOrDefaultAsync(cancellationToken);

        var deviceCount = await _db.Devices.CountAsync(d => d.CustomerId == request.CustomerId, cancellationToken);

        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        var daysRemaining = Math.Max(0, license.EndDate.DayNumber - today.DayNumber);
        var canDownload = license.Status is LicenseStatus.Trial or LicenseStatus.Active;

        var result = new CustomerDashboardResult(
            license.Id,
            license.Status.ToString(),
            license.LicenseKeyValue,
            license.StartDate,
            license.EndDate,
            daysRemaining,
            canDownload,
            activeActivation?.DeviceId,
            activeActivation?.DeviceName,
            deviceCount);

        return Result<CustomerDashboardResult>.Success(result);
    }
}

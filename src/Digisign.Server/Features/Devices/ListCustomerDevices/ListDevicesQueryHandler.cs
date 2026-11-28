using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Devices.ListCustomerDevices;

public sealed class ListDevicesQueryHandler : IRequestHandler<ListDevicesQuery, Result<ListDevicesResult>>
{
    private readonly AppDbContext _db;

    public ListDevicesQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ListDevicesResult>> Handle(ListDevicesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Devices.AsQueryable();

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(d => d.CustomerId == customerId);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = $"%{request.Search.Trim()}%";
            query = query.Where(d =>
                EF.Functions.ILike(d.DeviceFingerprint, term) ||
                (d.DeviceName != null && EF.Functions.ILike(d.DeviceName, term)) ||
                EF.Functions.ILike(d.Customer!.CustomerCode, term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(d => d.RegistrationDate)
            .Skip(request.Skip)
            .Take(request.Top)
            .Select(d => new DeviceListItemDto(
                d.Id,
                d.CustomerId,
                d.Customer!.CustomerCode,
                d.DeviceFingerprint,
                d.DeviceName,
                d.UserName,
                d.RegistrationDate,
                d.Status.ToString(),
                d.Activations.Where(a => a.DeactivatedAt == null).Select(a => (Guid?)a.LicenseId).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return Result<ListDevicesResult>.Success(new ListDevicesResult(items, totalCount));
    }
}

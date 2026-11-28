using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Customers.GetCustomerDetail;

public sealed class GetCustomerDetailQueryHandler : IRequestHandler<GetCustomerDetailQuery, Result<CustomerDetailResult>>
{
    private readonly AppDbContext _db;

    public GetCustomerDetailQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<CustomerDetailResult>> Handle(GetCustomerDetailQuery request, CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .Include(c => c.Company)
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

        if (customer is null)
        {
            return Result<CustomerDetailResult>.Failure(ErrorCodes.NotFound, "Customer not found.");
        }

        var email = await _db.Users
            .Where(u => u.CustomerId == customer.Id && u.Role == UserRole.CustomerUser)
            .OrderBy(u => u.Created)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        var latestLicense = await _db.Licenses
            .Where(l => l.CustomerId == customer.Id)
            .OrderByDescending(l => l.Created)
            .Select(l => new { l.Id, l.Status, l.EndDate })
            .FirstOrDefaultAsync(cancellationToken);

        var deviceCount = await _db.Devices.CountAsync(d => d.CustomerId == customer.Id, cancellationToken);

        var result = new CustomerDetailResult(
            customer.Id,
            customer.CustomerCode,
            customer.Status.ToString(),
            email,
            customer.Company?.Name,
            customer.Company?.Address,
            customer.Company?.ContactPerson,
            customer.Company?.Phone,
            customer.Created,
            latestLicense?.Id,
            latestLicense?.Status.ToString(),
            latestLicense?.EndDate,
            deviceCount);

        return Result<CustomerDetailResult>.Success(result);
    }
}

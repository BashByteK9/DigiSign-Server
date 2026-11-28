using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Customers.UpdateCustomerProfile;

public sealed class GetCustomerProfileQueryHandler : IRequestHandler<GetCustomerProfileQuery, Result<CustomerProfileResult>>
{
    private readonly AppDbContext _db;

    public GetCustomerProfileQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<CustomerProfileResult>> Handle(GetCustomerProfileQuery request, CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .Include(c => c.Company)
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

        if (customer is null)
        {
            return Result<CustomerProfileResult>.Failure(ErrorCodes.NotFound, "Customer not found.");
        }

        var primaryEmail = await _db.Users
            .Where(u => u.CustomerId == customer.Id && u.Role == UserRole.CustomerUser)
            .OrderBy(u => u.Created)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        var result = new CustomerProfileResult(
            customer.Id,
            customer.CustomerCode,
            primaryEmail,
            customer.Company?.Name,
            customer.Company?.Address,
            customer.Company?.ContactPerson,
            customer.Company?.Phone);

        return Result<CustomerProfileResult>.Success(result);
    }
}

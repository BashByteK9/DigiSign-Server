using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Customers.UpdateCustomerProfile;

public sealed class UpdateCustomerProfileCommandHandler : IRequestHandler<UpdateCustomerProfileCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public UpdateCustomerProfileCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(UpdateCustomerProfileCommand request, CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .Include(c => c.Company)
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

        if (customer is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "Customer not found.");
        }

        var now = DateTimeOffset.UtcNow;

        if (customer.Company is null)
        {
            if (!string.IsNullOrWhiteSpace(request.CompanyName))
            {
                var company = new Company
                {
                    Id = Guid.NewGuid(),
                    Name = request.CompanyName.Trim(),
                    Address = request.Address,
                    ContactPerson = request.ContactPerson,
                    Phone = request.Phone,
                    CreatedBy = request.ActorUserId,
                    Created = now
                };
                _db.Companies.Add(company);
                customer.CompanyId = company.Id;
            }
        }
        else
        {
            customer.Company.Name = request.CompanyName?.Trim() ?? customer.Company.Name;
            customer.Company.Address = request.Address;
            customer.Company.ContactPerson = request.ContactPerson;
            customer.Company.Phone = request.Phone;
            customer.Company.UpdatedBy = request.ActorUserId;
            customer.Company.Updated = now;
        }

        customer.UpdatedBy = request.ActorUserId;
        customer.Updated = now;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "Customer",
            EntityId = customer.Id,
            Action = "ProfileUpdated",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = customer.Id
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

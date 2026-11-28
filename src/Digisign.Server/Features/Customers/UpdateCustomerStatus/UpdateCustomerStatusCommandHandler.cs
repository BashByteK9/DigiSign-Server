using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Customers.UpdateCustomerStatus;

public sealed class UpdateCustomerStatusCommandHandler : IRequestHandler<UpdateCustomerStatusCommand, Result<bool>>
{
    private readonly AppDbContext _db;

    public UpdateCustomerStatusCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<bool>> Handle(UpdateCustomerStatusCommand request, CancellationToken cancellationToken)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result<bool>.Failure(ErrorCodes.NotFound, "Customer not found.");
        }

        var previousStatus = customer.Status;
        customer.Status = request.NewStatus;
        customer.UpdatedBy = request.ActorUserId;
        customer.Updated = DateTimeOffset.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "Customer",
            EntityId = customer.Id,
            Action = "StatusChanged",
            Details = $"{previousStatus} -> {request.NewStatus}",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = DateTimeOffset.UtcNow,
            CustomerId = customer.Id
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

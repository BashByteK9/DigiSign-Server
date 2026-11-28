using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.AuditLogs.ListAuditLogs;

public sealed class ListAuditLogsQueryHandler : IRequestHandler<ListAuditLogsQuery, Result<ListAuditLogsResult>>
{
    private readonly AppDbContext _db;

    public ListAuditLogsQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ListAuditLogsResult>> Handle(ListAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.EntityName))
        {
            query = query.Where(a => a.EntityName == request.EntityName);
        }

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            query = query.Where(a => EF.Functions.ILike(a.Action, $"%{request.Action.Trim()}%"));
        }

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(a => a.CustomerId == customerId);
        }

        if (request.FromDate is { } fromDate)
        {
            var fromUtc = new DateTimeOffset(fromDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(a => a.PerformedAt >= fromUtc);
        }

        if (request.ToDate is { } toDate)
        {
            var toUtcExclusive = new DateTimeOffset(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(a => a.PerformedAt < toUtcExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.PerformedAt)
            .Skip(request.Skip)
            .Take(request.Top)
            .Select(a => new AuditLogItemDto(
                a.Id,
                a.EntityName,
                a.EntityId,
                a.Action,
                a.Details,
                a.CustomerId != null
                    ? _db.Customers.Where(c => c.Id == a.CustomerId).Select(c => c.CustomerCode).FirstOrDefault()
                    : null,
                a.PerformedAt))
            .ToListAsync(cancellationToken);

        return Result<ListAuditLogsResult>.Success(new ListAuditLogsResult(items, totalCount));
    }
}

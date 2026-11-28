using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Receipts.ListReceiptsForCustomer;

public sealed class ListReceiptsForCustomerQueryHandler : IRequestHandler<ListReceiptsForCustomerQuery, Result<ListReceiptsResult>>
{
    private readonly AppDbContext _db;

    public ListReceiptsForCustomerQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ListReceiptsResult>> Handle(ListReceiptsForCustomerQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Receipts.AsQueryable();

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(r => r.CustomerId == customerId);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = $"%{request.Search.Trim()}%";
            query = query.Where(r =>
                EF.Functions.ILike(r.ReferenceNumber, term) ||
                EF.Functions.ILike(r.Customer!.CustomerCode, term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.Created)
            .Skip(request.Skip)
            .Take(request.Top)
            .Select(r => new ReceiptListItemDto(
                r.Id, r.CustomerId, r.Customer!.CustomerCode, r.Amount, r.ReceiptDate, r.ReferenceNumber,
                r.PaymentMode.ToString(), r.LicenseId, r.Created))
            .ToListAsync(cancellationToken);

        return Result<ListReceiptsResult>.Success(new ListReceiptsResult(items, totalCount));
    }
}

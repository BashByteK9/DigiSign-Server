using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Licenses.SearchLicenses;

public sealed class SearchLicensesQueryHandler : IRequestHandler<SearchLicensesQuery, Result<SearchLicensesResult>>
{
    private readonly AppDbContext _db;

    public SearchLicensesQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<SearchLicensesResult>> Handle(SearchLicensesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Licenses.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.StatusFilter) &&
            Enum.TryParse<LicenseStatus>(request.StatusFilter, ignoreCase: true, out var statusEnum))
        {
            query = query.Where(l => l.Status == statusEnum);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = $"%{request.Search.Trim()}%";
            query = query.Where(l =>
                (l.LicenseKeyValue != null && EF.Functions.ILike(l.LicenseKeyValue, term)) ||
                EF.Functions.ILike(l.Customer!.CustomerCode, term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(l => l.Created)
            .Skip(request.Skip)
            .Take(request.Top)
            .Select(l => new LicenseListItemDto(
                l.Id,
                l.CustomerId,
                l.Customer!.CustomerCode,
                l.LicenseKeyValue,
                l.Status.ToString(),
                l.StartDate,
                l.EndDate,
                l.Activations.Any(a => a.DeactivatedAt == null)))
            .ToListAsync(cancellationToken);

        return Result<SearchLicensesResult>.Success(new SearchLicensesResult(items, totalCount));
    }
}

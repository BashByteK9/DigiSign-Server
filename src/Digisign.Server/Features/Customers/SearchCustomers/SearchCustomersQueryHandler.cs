using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Customers.SearchCustomers;

public sealed class SearchCustomersQueryHandler : IRequestHandler<SearchCustomersQuery, Result<SearchCustomersResult>>
{
    private readonly AppDbContext _db;

    public SearchCustomersQueryHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<SearchCustomersResult>> Handle(SearchCustomersQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Customers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.StatusFilter) &&
            Enum.TryParse<CustomerStatus>(request.StatusFilter, ignoreCase: true, out var statusEnum))
        {
            query = query.Where(c => c.Status == statusEnum);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = $"%{request.Search.Trim()}%";
            query = query.Where(c =>
                EF.Functions.ILike(c.CustomerCode, term) ||
                (c.Company != null && EF.Functions.ILike(c.Company.Name, term)) ||
                c.Users.Any(u => EF.Functions.ILike(u.Email, term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Ordering must happen on the entity queryable, BEFORE projecting into the DTO record -
        // once a correlated subquery (the primary-user Email lookup below) is inside a Select,
        // EF Core can no longer translate an OrderBy applied afterwards against the projected type.
        query = ApplyOrdering(query, request.OrderBy);

        var projected = query.Select(c => new CustomerListItemDto(
            c.Id,
            c.CustomerCode,
            c.Company != null ? c.Company.Name : null,
            c.Users.Where(u => u.Role == UserRole.CustomerUser).OrderBy(u => u.Created).Select(u => u.Email).FirstOrDefault() ?? string.Empty,
            c.Status.ToString(),
            c.Created));

        var items = await projected.Skip(request.Skip).Take(request.Top).ToListAsync(cancellationToken);

        return Result<SearchCustomersResult>.Success(new SearchCustomersResult(items, totalCount));
    }

    private static IQueryable<Customer> ApplyOrdering(IQueryable<Customer> query, string? orderBy)
    {
        if (string.IsNullOrWhiteSpace(orderBy))
        {
            return query.OrderByDescending(c => c.Created);
        }

        var firstTerm = orderBy.Split(',')[0].Trim();
        var parts = firstTerm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var column = parts[0];
        var descending = parts.Length > 1 && parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase);

        return column switch
        {
            "CustomerCode" => descending ? query.OrderByDescending(c => c.CustomerCode) : query.OrderBy(c => c.CustomerCode),
            "CompanyName" => descending ? query.OrderByDescending(c => c.Company!.Name) : query.OrderBy(c => c.Company!.Name),
            "Email" => descending
                ? query.OrderByDescending(c => c.Users.Where(u => u.Role == UserRole.CustomerUser).OrderBy(u => u.Created).Select(u => u.Email).FirstOrDefault())
                : query.OrderBy(c => c.Users.Where(u => u.Role == UserRole.CustomerUser).OrderBy(u => u.Created).Select(u => u.Email).FirstOrDefault()),
            "Status" => descending ? query.OrderByDescending(c => c.Status) : query.OrderBy(c => c.Status),
            _ => descending ? query.OrderByDescending(c => c.Created) : query.OrderBy(c => c.Created)
        };
    }
}

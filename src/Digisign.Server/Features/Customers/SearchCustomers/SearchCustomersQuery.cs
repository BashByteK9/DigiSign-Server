using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Customers.SearchCustomers;

public sealed record SearchCustomersQuery(
    int Skip,
    int Top,
    string? Search,
    string? StatusFilter,
    string? OrderBy
) : IRequest<Result<SearchCustomersResult>>;

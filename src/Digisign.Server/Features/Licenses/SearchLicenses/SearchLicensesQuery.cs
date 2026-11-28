using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.SearchLicenses;

public sealed record SearchLicensesQuery(
    int Skip,
    int Top,
    string? Search,
    string? StatusFilter
) : IRequest<Result<SearchLicensesResult>>;

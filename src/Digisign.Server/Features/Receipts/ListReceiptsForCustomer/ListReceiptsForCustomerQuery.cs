using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Receipts.ListReceiptsForCustomer;

public sealed record ListReceiptsForCustomerQuery(Guid? CustomerId, string? Search, int Skip, int Top) : IRequest<Result<ListReceiptsResult>>;

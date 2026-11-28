using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Customers.GetCustomerDetail;

public sealed record GetCustomerDetailQuery(Guid CustomerId) : IRequest<Result<CustomerDetailResult>>;

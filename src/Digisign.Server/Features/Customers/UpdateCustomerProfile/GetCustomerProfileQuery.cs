using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Customers.UpdateCustomerProfile;

public sealed record GetCustomerProfileQuery(Guid CustomerId) : IRequest<Result<CustomerProfileResult>>;
